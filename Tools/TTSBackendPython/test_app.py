import base64
import io
import json
import os
import tempfile
import unittest
import wave
from pathlib import Path
from unittest.mock import patch

from fastapi import HTTPException, Request

import app


class TtsGuardrailTests(unittest.TestCase):
    def setUp(self) -> None:
        with app._rate_limit_guard:
            app._request_windows.clear()
        with app._generation_limit_guard:
            app._generation_usage_day = ""
            app._generated_characters_today = 0

    def test_rate_limit_rejects_requests_over_limit(self) -> None:
        with patch.dict(os.environ, {"TTS_RATE_LIMIT_PER_MINUTE": "2"}):
            app.enforce_request_rate_limit("198.51.100.10")
            app.enforce_request_rate_limit("198.51.100.10")

            with self.assertRaises(HTTPException) as raised:
                app.enforce_request_rate_limit("198.51.100.10")

        self.assertEqual(429, raised.exception.status_code)

    def test_daily_limit_only_allows_reserved_capacity(self) -> None:
        with patch.dict(os.environ, {"TTS_DAILY_GENERATION_CHARACTER_LIMIT": "5"}):
            app.reserve_generation_characters(3)

            with self.assertRaises(HTTPException) as raised:
                app.reserve_generation_characters(3)

            app.release_generation_characters(3)
            app.reserve_generation_characters(5)

        self.assertEqual(429, raised.exception.status_code)

    def test_invalid_limit_uses_default(self) -> None:
        with patch.dict(os.environ, {"TTS_RATE_LIMIT_PER_MINUTE": "invalid"}):
            self.assertEqual(
                app.DEFAULT_REQUESTS_PER_MINUTE,
                app.get_non_negative_int_env("TTS_RATE_LIMIT_PER_MINUTE", app.DEFAULT_REQUESTS_PER_MINUTE),
            )


class FakeRealtimeConnection:
    """A finite server-event stream; no socket or OpenAI client is constructed."""

    def __init__(self, events):
        self.events = list(events)
        self.sent = []
        self.receive_timeouts = []
        self.sent_counts_at_receive = []
        self.closed = False

    def __enter__(self):
        return self

    def __exit__(self, *_):
        self.closed = True

    def send(self, message):
        self.sent.append(json.loads(message))

    def recv(self, timeout):
        self.receive_timeouts.append(timeout)
        self.sent_counts_at_receive.append(len(self.sent))
        if not self.events:
            raise TimeoutError("Fake server has no more events.")
        event = self.events.pop(0)
        if isinstance(event, Exception):
            raise event
        return event if isinstance(event, str) else json.dumps(event)


def session_updated(audio_format=None):
    return {
        "type": "session.updated",
        "session": {"audio": {"output": {
            "format": audio_format or {"type": "audio/pcm", "rate": 24000},
            "voice": "coral",
        }}},
    }


def audio_delta(pcm):
    return {
        "type": "response.output_audio.delta",
        "response_id": "resp_test",
        "item_id": "item_test",
        "output_index": 0,
        "content_index": 0,
        "delta": base64.b64encode(pcm).decode("ascii"),
    }


def response_done(transcript="Hello, world!", status="completed"):
    content = [] if transcript is None else [{"type": "output_audio", "transcript": transcript}]
    return {
        "type": "response.done",
        "response": {
            "id": "resp_test",
            "status": status,
            "output": [{"type": "message", "role": "assistant", "content": content}],
        },
    }


def realtime_events(*response_events):
    return [
        {"type": "session.created"}, session_updated(),
        {"type": "response.created", "response": {"id": "resp_test"}},
        *response_events,
    ]


def pcm_wav(pcm=b"\x00\x00\xff\x7f\x00\x80\x01\x00"):
    buffer = io.BytesIO()
    with wave.open(buffer, "wb") as audio:
        audio.setnchannels(1)
        audio.setsampwidth(2)
        audio.setframerate(24000)
        audio.writeframes(pcm)
    return buffer.getvalue()


class RealtimeSynthesisTests(unittest.TestCase):
    def setUp(self):
        self.environment = patch.dict(os.environ, {"TTS_GENERATION_TIMEOUT_SECONDS": "12"})
        self.environment.start()
        self.addCleanup(self.environment.stop)

    def synthesize(self, events, text="Hello, world!"):
        connection = FakeRealtimeConnection(events)
        with patch.object(app, "connect_realtime", return_value=connection):
            audio = app.generate_realtime_wav(
                api_key="test-key", model="gpt-realtime-2.1-mini", voice="coral",
                text=text, instructions="Use a calm mentor tone.",
            )
        self.assertTrue(connection.closed)
        return audio

    def assert_synthesis_rejected(self, events, text="Hello, world!"):
        connection = FakeRealtimeConnection(events)
        with patch.object(app, "connect_realtime", return_value=connection):
            with self.assertRaises(app.RealtimeTtsError) as raised:
                app.generate_realtime_wav(
                    api_key="test-key", model=app.DEFAULT_MODEL, voice="coral", text=text,
                    instructions="Use a calm mentor tone.",
                )
        self.assertTrue(connection.closed)
        self.assertNotIn("test-key", str(raised.exception))
        return connection

    def test_ga_session_acknowledgment_precedes_response_and_pcm_becomes_wav(self):
        text = "Is the sensor ready? Set input to 5 V."
        first_pcm = b"\x00\x00\xff\x7f"
        second_pcm = b"\x00\x80\x01\x00"
        connection = FakeRealtimeConnection([
            {"type": "session.created"}, session_updated(),
            {"type": "response.created", "response": {"id": "resp_test"}},
            {"type": "rate_limits.updated"},
            audio_delta(first_pcm), audio_delta(second_pcm),
            {"type": "response.output_audio.done", "response_id": "resp_test"},
            response_done(text),
        ])
        with patch.object(app, "connect_realtime", return_value=connection) as connect:
            audio = app.generate_realtime_wav(
                api_key="test-key", model="gpt-realtime-2.1-mini", voice="coral",
                text=text, instructions="Use a calm mentor tone.",
            )

        uri = connect.call_args.args[0]
        settings = connect.call_args.kwargs
        self.assertEqual("wss://api.openai.com/v1/realtime?model=gpt-realtime-2.1-mini", uri)
        self.assertEqual({"Authorization": "Bearer test-key"}, settings["additional_headers"])
        self.assertGreater(settings["open_timeout"], 0)
        self.assertLessEqual(settings["close_timeout"], 1)
        self.assertTrue(connection.closed)
        self.assertEqual([1, 1], connection.sent_counts_at_receive[:2])
        self.assertTrue(all(count == 2 for count in connection.sent_counts_at_receive[2:]))
        self.assertTrue(all(0 < timeout <= 12 for timeout in connection.receive_timeouts))
        session_event, response_event = connection.sent
        self.assertEqual("session.update", session_event["type"])
        session = session_event["session"]
        self.assertEqual("realtime", session["type"])
        self.assertEqual(["audio"], session["output_modalities"])
        self.assertIsNone(session["audio"]["input"]["turn_detection"])
        self.assertEqual({"format": {"type": "audio/pcm", "rate": 24000}, "voice": "coral"},
                         session["audio"]["output"])
        self.assertIn("verbatim", session["instructions"])
        self.assertIn("Use a calm mentor tone.", session["instructions"])
        self.assertEqual("response.create", response_event["type"])
        response = response_event["response"]
        self.assertEqual("none", response["conversation"])
        self.assertEqual(["audio"], response["output_modalities"])
        self.assertEqual(1, len(response["input"]))
        message = response["input"][0]
        self.assertEqual("user", message["role"])
        self.assertEqual("input_text", message["content"][0]["type"])
        heading, payload = message["content"][0]["text"].split("\n", 1)
        self.assertIn("Do not answer", heading)
        self.assertEqual({"script": "Is the sensor ready? Set input to 5 volts."}, json.loads(payload))
        with wave.open(io.BytesIO(audio), "rb") as wav:
            self.assertEqual((1, 2, 24000), (wav.getnchannels(), wav.getsampwidth(), wav.getframerate()))
            self.assertEqual(first_pcm + second_pcm, wav.readframes(wav.getnframes()))

    def test_transcript_done_is_used_when_final_response_omits_transcript(self):
        audio = self.synthesize(realtime_events(
            audio_delta(b"\x00\x00"),
            {"type": "response.output_audio_transcript.done", "response_id": "resp_test",
             "item_id": "item_test", "output_index": 0, "content_index": 0, "transcript": "hello world"},
            response_done(None),
        ))
        self.assertTrue(audio.startswith(b"RIFF"))

    def test_script_boundary_preserves_quotes_newlines_and_first_person(self):
        text = 'I should not stop at "online."\nDo I need a review?'
        connection = FakeRealtimeConnection(realtime_events(audio_delta(b"\x00\x00"), response_done(text)))
        with patch.object(app, "connect_realtime", return_value=connection):
            app.generate_realtime_wav(api_key="test-key", model=app.DEFAULT_MODEL, voice="coral",
                                      text=text, instructions="Keep the same voice.")
        response = connection.sent[1]["response"]
        payload = response["input"][0]["content"][0]["text"].split("\n", 1)[1]
        self.assertEqual(text, json.loads(payload)["script"])
        self.assertIn("pronouns exactly as written", response["instructions"])

    def test_technical_notation_is_read_explicitly_and_matches_its_transcript(self):
        pairs = (
            ("Sample at >=2 kHz within 5 ms.", "Sample at greater than or equal to 2 kilohertz within 5 milliseconds."),
            ("Measure 0-10 bar to +/-0.05 bar.", "Measure 0 to 10 bars to plus or minus 0.05 bars."),
            ("Recall >=90%, false positives <=5% after 24 h.",
             "Recall greater than or equal to 90 percent, false positives less than or equal to 5 percent after 24 hours."),
            ("Load/temperature/supply.", "Load slash temperature slash supply."),
            ("Hybrid = discrete modes + continuous dynamics.", "Hybrid equals discrete modes plus continuous dynamics."),
            ("Wait 1 s, then 30 min at -5 C.", "Wait 1 second, then 30 minutes at minus 5 degrees Celsius."),
            ("Timestamp at source & actuator.", "Timestamp at source and actuator."),
            ("Use 1 Gb/s, 250 kb/s and 2 Mb/s.",
             "Use 1 gigabit per second, 250 kilobits per second and 2 megabits per second."),
        )
        for source, transcript in pairs:
            with self.subTest(source=source):
                self.assertEqual(app.narration_text(source), app.narration_text(transcript))
                connection = FakeRealtimeConnection(realtime_events(audio_delta(b"\x00\x00"), response_done(transcript)))
                with patch.object(app, "connect_realtime", return_value=connection):
                    audio = app.generate_realtime_wav(api_key="test-key", model=app.DEFAULT_MODEL, voice="coral",
                                                      text=source, instructions="")
                self.assertTrue(audio.startswith(b"RIFF"))
                payload = connection.sent[1]["response"]["input"][0]["content"][0]["text"].split("\n", 1)[1]
                self.assertEqual(app.spoken_script(source), json.loads(payload)["script"])

    def test_changed_math_operators_units_numbers_and_missing_words_are_rejected(self):
        source = "Measure >=2 kHz with +/-0.05 bar accuracy."
        for transcript in ("Measure 2 kHz with +/-0.05 bar accuracy.",
                           "Measure <=2 kHz with +/-0.05 bar accuracy.",
                           "Measure >=2 Hz with +/-0.05 bar accuracy.",
                           "Measure >=3 kHz with +/-0.05 bar accuracy.",
                           "Measure >=2 kHz with 0.05 bar accuracy.",
                           "Measure >=2 kHz with +/-0.05 bar."):
            with self.subTest(transcript=transcript):
                self.assert_synthesis_rejected(realtime_events(audio_delta(b"\x00\x00"), response_done(transcript)), text=source)

    def test_celsius_degree_symbol_matches_spoken_temperature_without_losing_sign_or_precision(self):
        for source, transcript in (
                ("20 °C", "twenty degrees Celsius"),
                ("20°C", "twenty degrees Celsius"),
                ("1 °C", "one degree Celsius"),
                ("-1°C", "minus one degree Celsius"),
                ("-0.05 °C", "minus zero point zero five degrees Celsius"),
                ("24.8 °C", "twenty four point eight degrees Celsius"),
                ("25.2°C", "twenty five point two degrees Celsius")):
            with self.subTest(source=source):
                self.assertEqual(app.narration_text(source), app.narration_text(transcript))
                self.assertNotIn("°", app.spoken_script(source))
        self.assertEqual(app.narration_text("20 °C"), app.narration_text("20 C"))
        for changed in ("21 °C", "-20 °C", "2.0 °C", "20 degrees Fahrenheit"):
            with self.subTest(changed=changed):
                self.assertNotEqual(app.narration_text("20 °C"), app.narration_text(changed))

    def test_repeatedly_failed_cooling_line_uses_explicit_celsius_in_the_sent_script(self):
        source = ("Correct. The controller stays in Cool because the return-to-Wait guard requires "
                  "temperature below 20 °C. Separate thresholds prevent chatter near the turn-on boundary.")
        transcript = source.replace("20 °C", "twenty degrees Celsius")
        connection = FakeRealtimeConnection(realtime_events(audio_delta(b"\x00\x00"), response_done(transcript)))
        with patch.object(app, "connect_realtime", return_value=connection):
            audio = app.generate_realtime_wav(api_key="test-key", model=app.DEFAULT_MODEL, voice="coral",
                                              text=source, instructions="")
        self.assertTrue(audio.startswith(b"RIFF"))
        payload = connection.sent[1]["response"]["input"][0]["content"][0]["text"].split("\n", 1)[1]
        self.assertEqual(source.replace("20 °C", "20 degrees Celsius"), json.loads(payload)["script"])
        for changed in (transcript.replace("twenty degrees", "twenty five degrees"),
                        transcript.replace("below", "above"),
                        transcript.replace("twenty degrees Celsius", "twenty c")):
            with self.subTest(changed=changed):
                self.assert_synthesis_rejected(realtime_events(audio_delta(b"\x00\x00"), response_done(changed)),
                                               text=source)

    def test_failed_recall_formula_line_sends_and_accepts_divided_by(self):
        source = ("Correct. Recall uses actual failures as its denominator: true positives plus false negatives. "
                  "Here recall is 30 / (30 + 20) = 0.60.")
        transcript = ("Correct. Recall uses actual failures as its denominator: true positives plus false negatives. "
                      "Here recall is thirty divided by thirty plus twenty equals zero point six zero.")
        connection = FakeRealtimeConnection(realtime_events(audio_delta(b"\x00\x00"), response_done(transcript)))
        with patch.object(app, "connect_realtime", return_value=connection):
            audio = app.generate_realtime_wav(api_key="test-key", model=app.DEFAULT_MODEL, voice="coral",
                                              text=source, instructions="")
        self.assertTrue(audio.startswith(b"RIFF"))
        payload = connection.sent[1]["response"]["input"][0]["content"][0]["text"].split("\n", 1)[1]
        self.assertEqual(source.replace(" / ", " divided by ").replace(" + ", " plus ").replace("=", " equals "),
                         json.loads(payload)["script"])
        for changed in (transcript.replace("divided by", "plus"),
                        transcript.replace("divided by ", ""),
                        transcript.replace("plus twenty", "divided by twenty"),
                        transcript.replace("plus twenty", "plus ten"),
                        transcript.replace("zero point six zero", "zero point zero six")):
            with self.subTest(changed=changed):
                self.assert_synthesis_rejected(realtime_events(audio_delta(b"\x00\x00"), response_done(changed)),
                                               text=source)

    def test_numeric_division_keeps_rates_and_non_math_slashes_on_their_existing_paths(self):
        self.assertEqual("30 divided by 50", app.spoken_script("30 / 50"))
        self.assertEqual("0.6 divided by 2", app.spoken_script("0.6 / 2"))
        for source, expected in (
                ("1 MB/s and 2 Gb/s", "1 megabyte per second and 2 gigabits per second"),
                ("Load/temperature/supply.", "Load slash temperature slash supply."),
                ("input / output", "input / output"),
                ("30/50", "30 slash 50"),
                ("2026/10/20", "2026 slash 10 slash 20"),
                ("https://example.com/20", "https://example.com slash 20"),
                ("A20 / B5", "A20 / B5"),
                ("30 / 20abc", "30 / 20abc")):
            with self.subTest(source=source):
                self.assertEqual(expected, app.spoken_script(source))

    def test_notation_renderer_does_not_change_ordinary_identifiers_or_dialogue(self):
        for source in ("I want your help.", "Set A1 and B2, then use C++.", 'Say "hello".\nStay here.'):
            with self.subTest(source=source):
                self.assertEqual(source, app.spoken_script(source))

    def test_failed_level1_greeting_sends_a_separated_label_and_accepts_equivalent_transcripts(self):
        source = ("Welcome to the data analytics center, Level1 Probe. I am Chris, "
                  "the company mentor for Big Data and Analytics.")
        for label in ("Level1", "Level 1", "level one"):
            with self.subTest(label=label):
                transcript = source.replace("Level1", label)
                connection = FakeRealtimeConnection(realtime_events(audio_delta(b"\x00\x00"), response_done(transcript)))
                with patch.object(app, "connect_realtime", return_value=connection):
                    audio = app.generate_realtime_wav(api_key="test-key", model=app.DEFAULT_MODEL, voice="coral",
                                                      text=source, instructions="")
                self.assertTrue(audio.startswith(b"RIFF"))
                payload = connection.sent[1]["response"]["input"][0]["content"][0]["text"].split("\n", 1)[1]
                self.assertEqual(source.replace("Level1", "Level 1"), json.loads(payload)["script"])

    def test_level_label_normalization_still_rejects_changed_numbers_and_missing_greeting_words(self):
        source = ("Welcome to the data analytics center, Level1 Probe. I am Chris, "
                  "the company mentor for Big Data and Analytics.")
        transcript = source.replace("Level1", "level one")
        for changed in (transcript.replace("level one", "level two"),
                        transcript.replace("level one", "level zero one"),
                        transcript.replace("level one", "level"),
                        transcript.replace("level one", "one"),
                        transcript.replace(" Probe", ""),
                        transcript.replace("Chris", "Jim")):
            with self.subTest(changed=changed):
                self.assert_synthesis_rejected(realtime_events(audio_delta(b"\x00\x00"), response_done(changed)),
                                               text=source)

    def test_level_label_boundaries_preserve_other_identifiers_and_numeric_precision(self):
        for source, transcript in (("level0", "level zero"), ("LEVEL10", "level ten"),
                                   ("Level01", "level zero one")):
            with self.subTest(source=source):
                self.assertEqual(app.narration_text(source), app.narration_text(transcript))
        self.assertNotEqual(app.narration_text("Level01"), app.narration_text("level one"))
        for source in ("A1 B2 5G", "mylevel1", "Level1a", "level1_code", "Level1.5", "level1\u00e9"):
            with self.subTest(source=source):
                self.assertEqual(source, app.spoken_script(source))
        self.assertEqual(["a1", "b2", "5g"], app.narration_text("A1 B2 5G"))
        for changed in ("A one B2 5G", "A1 B two 5G", "A1 B2 five G"):
            with self.subTest(changed=changed):
                self.assert_synthesis_rejected(realtime_events(audio_delta(b"\x00\x00"), response_done(changed)),
                                               text="A1 B2 5G")

    def test_number_transcription_accepts_digits_or_words_without_dropping_decimal_points(self):
        for source, transcript in (("0 to 10 bars", "zero to ten bars"),
                                   ("+/-0.05 bar", "plus or minus zero point zero five bars"),
                                   ("1.6 kHz", "one point six kilohertz"),
                                   ("1,000 samples", "one thousand samples"),
                                   ("24 hours", "twenty-four hours")):
            with self.subTest(source=source):
                self.assertEqual(app.narration_text(source), app.narration_text(transcript))
        for changed in ("0 05 bar", "0.5 bar", "5 bar", "-0.05 bar"):
            with self.subTest(changed=changed):
                self.assertNotEqual(app.narration_text("0.05 bar"), app.narration_text(changed))
        self.assertEqual(["a1", "b2"], app.narration_text("A1 B2"))

    def test_bits_and_bytes_are_not_interchangeable_and_grammar_is_not_auto_corrected(self):
        self.assertNotEqual(app.narration_text("1 Gb/s"), app.narration_text("1 GB/s"))
        self.assert_synthesis_rejected(realtime_events(audio_delta(b"\x00\x00"),
            response_done("I would choose a capacitive proximity sensor.")),
            text="I would choose Capacitive proximity sensor.")
        text = "I would choose Capacitive proximity sensor."
        connection = FakeRealtimeConnection(realtime_events(audio_delta(b"\x00\x00"), response_done(text)))
        with patch.object(app, "connect_realtime", return_value=connection):
            app.generate_realtime_wav(api_key="test-key", model=app.DEFAULT_MODEL, voice="coral",
                                      text=text, instructions="")
        self.assertIn("Do not correct grammar", connection.sent[1]["response"]["instructions"])

    def test_final_transcript_takes_precedence_over_an_earlier_matching_transcript(self):
        self.assert_synthesis_rejected(realtime_events(
            audio_delta(b"\x00\x00"),
            {"type": "response.output_audio_transcript.done", "response_id": "resp_test",
             "item_id": "item_test", "output_index": 0, "content_index": 0, "transcript": "Hello, world!"},
            response_done("Hello, world! How can I help?"),
        ))

    def test_punctuation_case_and_whitespace_do_not_reject_valid_narration(self):
        audio = self.synthesize(realtime_events(audio_delta(b"\x00\x00"), response_done("HELLO\n world.")))
        self.assertTrue(audio.startswith(b"RIFF"))

    def test_changed_missing_or_added_words_are_rejected(self):
        for transcript in ("Hello.", "Hello, earth!", "Hello, world! You're welcome."):
            with self.subTest(transcript=transcript):
                self.assert_synthesis_rejected(realtime_events(audio_delta(b"\x00\x00"), response_done(transcript)))

    def test_changed_word_boundaries_are_rejected(self):
        self.assert_synthesis_rejected(realtime_events(audio_delta(b"\x00\x00"),
                                                      response_done("Read the in put.")), text="Read the input.")

    def test_missing_transcript_is_rejected(self):
        self.assert_synthesis_rejected(realtime_events(audio_delta(b"\x00\x00"), response_done(None)))

    def test_incomplete_cancelled_and_failed_responses_reject_partial_audio(self):
        for status in ("incomplete", "cancelled", "failed"):
            with self.subTest(status=status):
                self.assert_synthesis_rejected(realtime_events(audio_delta(b"\x00\x00"), response_done(status=status)))

    def test_empty_unaligned_and_invalid_base64_audio_are_rejected(self):
        scenarios = (
            realtime_events(response_done()),
            realtime_events(audio_delta(b"\x00"), response_done()),
            realtime_events({"type": "response.output_audio.delta", "response_id": "resp_test",
                             "item_id": "item_test", "output_index": 0, "content_index": 0,
                             "delta": "not base64!"}),
        )
        for index, events in enumerate(scenarios):
            with self.subTest(scenario=index):
                self.assert_synthesis_rejected(events)

    def test_audio_duration_limit_is_enforced_while_receiving(self):
        with patch.object(app, "MAX_REALTIME_AUDIO_BYTES", 4):
            self.assert_synthesis_rejected(realtime_events(audio_delta(b"\x00\x00\x00\x00"),
                                                          audio_delta(b"\x00\x00"), response_done()))

    def test_incompatible_effective_format_is_rejected_before_inference(self):
        for audio_format in ({"type": "audio/pcmu"}, {"type": "audio/pcm", "rate": 16000}):
            with self.subTest(audio_format=audio_format):
                connection = self.assert_synthesis_rejected([session_updated(audio_format)])
                self.assertEqual(["session.update"], [event["type"] for event in connection.sent])

    def test_incompatible_effective_voice_is_rejected_before_inference(self):
        acknowledgment = session_updated()
        acknowledgment["session"]["audio"]["output"]["voice"] = "echo"
        connection = self.assert_synthesis_rejected([acknowledgment])
        self.assertEqual(["session.update"], [event["type"] for event in connection.sent])

    def test_unexpected_response_stream_is_rejected(self):
        unexpected_audio = audio_delta(b"\x00\x00")
        unexpected_audio["response_id"] = "resp_other"
        unexpected_transcript = {
            "type": "response.output_audio_transcript.done", "response_id": "resp_other",
            "item_id": "item_other", "output_index": 0, "content_index": 0,
            "transcript": "Hello, world!",
        }
        unexpected_done = response_done()
        unexpected_done["response"]["id"] = "resp_other"
        for event in (unexpected_audio, unexpected_transcript, unexpected_done):
            with self.subTest(event=event["type"]):
                self.assert_synthesis_rejected(realtime_events(event, audio_delta(b"\x00\x00"), response_done()))

    def test_upstream_error_is_private_and_connection_is_closed(self):
        connection = self.assert_synthesis_rejected([
            {"type": "error", "error": {"message": "Secret upstream body with test-key"}},
        ])
        self.assertEqual(1, len(connection.sent))

    def test_timeout_and_malformed_server_events_are_wrapped(self):
        for event in (TimeoutError("Upstream receive failed"), "{broken json", ["unexpected array"]):
            with self.subTest(event=type(event).__name__):
                self.assert_synthesis_rejected([event])

    def test_failure_codes_distinguish_timeout_and_transcript_mismatch(self):
        for events, expected in (([TimeoutError("private")], "timeout"),
                                 (realtime_events(audio_delta(b"\x00\x00"), response_done("Hello!")), "transcript_mismatch")):
            with patch.object(app, "connect_realtime", return_value=FakeRealtimeConnection(events)):
                with self.assertRaises(app.RealtimeTtsError) as failure:
                    app.generate_realtime_wav(api_key="test-key", model=app.DEFAULT_MODEL, voice="coral",
                                              text="Hello, world!", instructions="")
            self.assertEqual(expected, failure.exception.code)

    def test_total_receive_deadline_expires_before_another_read(self):
        connection = FakeRealtimeConnection([session_updated()])
        with patch.object(app, "connect_realtime", return_value=connection), \
                patch.object(app.time, "monotonic", side_effect=[100.0, 112.0]):
            with self.assertRaises(app.RealtimeTtsError):
                app.generate_realtime_wav(api_key="test-key", model=app.DEFAULT_MODEL,
                                          voice="coral", text="Hello, world!", instructions="")
        self.assertTrue(connection.closed)
        self.assertEqual([], connection.receive_timeouts)


class TtsMigrationRouteTests(unittest.TestCase):
    def setUp(self):
        with app._rate_limit_guard:
            app._request_windows.clear()
        with app._generation_limit_guard:
            app._generation_usage_day = ""
            app._generated_characters_today = 0
        self.temp = tempfile.TemporaryDirectory(prefix="novatech-tts-test-")
        self.addCleanup(self.temp.cleanup)
        self.cache_dir = Path(self.temp.name)
        self.environment = patch.dict(os.environ, {
            "OPENAI_API_KEY": "test-key", "OPENAI_TTS_MODEL": "gpt-realtime-2.1-mini",
            "TTS_RATE_LIMIT_PER_MINUTE": "0", "TTS_DAILY_GENERATION_CHARACTER_LIMIT": "1000",
        })
        self.environment.start()
        self.addCleanup(self.environment.stop)
        self.cache_patch = patch.object(app, "CACHE_DIR", self.cache_dir)
        self.cache_patch.start()
        self.addCleanup(self.cache_patch.stop)
        self.profiles_patch = patch.object(app, "load_voice_profiles", return_value={})
        self.profiles = self.profiles_patch.start()
        self.addCleanup(self.profiles_patch.stop)
        self.http_request = Request({"type": "http", "client": ("198.51.100.20", 12345)})
        with app._cache_locks_guard:
            app._cache_locks.clear()

    def call_tts(self, **kwargs):
        return app.create_tts(app.TtsRequest(text="Hello, world!", **kwargs), self.http_request)

    def test_realtime_route_caches_wav_and_cache_hit_spends_no_more_capacity(self):
        wav = pcm_wav()
        with patch.object(app, "generate_realtime_wav", return_value=wav) as generate:
            first = self.call_tts()
            second = self.call_tts()
        self.assertEqual(200, first.status_code)
        self.assertEqual("audio/wav", first.media_type)
        self.assertEqual("MISS", first.headers["X-TTS-Cache"])
        self.assertEqual(wav, first.body)
        self.assertEqual("HIT", second.headers["X-TTS-Cache"])
        self.assertEqual(wav, Path(second.path).read_bytes())
        self.assertEqual(1, generate.call_count)
        self.assertEqual(len("Hello, world!"), app._generated_characters_today)
        self.assertEqual(1, len(list(self.cache_dir.iterdir())))

    def test_realtime_failures_release_reserved_capacity_and_never_cache_audio(self):
        for failure in (app.RealtimeTtsError("Upstream private failure"), None):
            with self.subTest(failure=type(failure).__name__), \
                    patch.object(app, "generate_realtime_wav", side_effect=failure,
                                 return_value=b""):
                response = self.call_tts()
                self.assertEqual(502, response.status_code)
                self.assertNotIn(b"Upstream private failure", response.body)
                self.assertEqual(0, app._generated_characters_today)
                self.assertEqual([], list(self.cache_dir.iterdir()))

    def test_notation_changes_preserve_raw_script_cache_identity(self):
        for source in (
                "Correct. The controller stays in Cool because the return-to-Wait guard requires "
                "temperature below 20 °C. Separate thresholds prevent chatter near the turn-on boundary.",
                "Correct. Recall uses actual failures as its denominator: true positives plus false negatives. "
                "Here recall is 30 / (30 + 20) = 0.60.",
                "Welcome to the data analytics center, Level1 Probe. I am Chris, "
                "the company mentor for Big Data and Analytics."):
            expected_path = app.get_cache_path(model=app.DEFAULT_MODEL, voice="coral", speaker="",
                                              text=source, instructions=app.build_instructions(""))
            spoken_path = app.get_cache_path(model=app.DEFAULT_MODEL, voice="coral", speaker="",
                                            text=app.spoken_script(source), instructions=app.build_instructions(""))
            with self.subTest(source=source), patch.object(app, "generate_realtime_wav", return_value=pcm_wav()) as generate:
                first = app.create_tts(app.TtsRequest(text=source), self.http_request)
                cached = app.create_tts(app.TtsRequest(text=source), self.http_request)
            self.assertEqual("MISS", first.headers["X-TTS-Cache"])
            self.assertEqual("HIT", cached.headers["X-TTS-Cache"])
            self.assertEqual(expected_path, Path(cached.path))
            self.assertNotEqual(expected_path, spoken_path)
            self.assertEqual(source, generate.call_args.kwargs["text"])
            self.assertEqual(1, generate.call_count)

    def test_diagnostic_excerpts_require_explicit_key_opt_in_and_stay_out_of_http(self):
        path = self.cache_dir / "diagnostic.json"
        failure = app.RealtimeTtsError("private upstream", code="transcript_mismatch", details={"actual": ["private-token"]})
        with patch.object(app, "DIAGNOSTIC_KEYS_PATH", path), patch.object(app.logger, "warning") as log:
            app.log_synthesis_failure("selected", failure, 0)
            self.assertNotIn("private-token", log.call_args.args[1])
            path.write_text(json.dumps(["selected"]))
            app.log_synthesis_failure("selected", failure, 0)
            self.assertIn("private-token", log.call_args.args[1])
            app.log_synthesis_failure("other", failure, 0)
            self.assertNotIn("private-token", log.call_args.args[1])
            with patch.object(app, "generate_realtime_wav", side_effect=failure):
                response = self.call_tts()
            self.assertEqual(502, response.status_code)
            self.assertNotIn(b"private-token", response.body)
            self.assertNotIn(b"transcript_mismatch", response.body)

    def test_single_profile_voice_overrides_request_voice(self):
        self.profiles.return_value = {"mike": {"voice": "cedar",
                                              "instructions": "Speak as an experienced mentor."}}
        with patch.object(app, "generate_realtime_wav", return_value=pcm_wav()) as generate:
            response = self.call_tts(speaker="Mike", voice="coral")
        self.assertEqual(200, response.status_code)
        self.assertEqual("cedar", generate.call_args.kwargs["voice"])
        self.assertEqual("Speak as an experienced mentor.", generate.call_args.kwargs["instructions"])

    def test_supported_request_voices_are_sent_without_aliases(self):
        for voice in sorted(app.REALTIME_VOICES):
            with self.subTest(voice=voice), \
                    patch.object(app, "generate_realtime_wav", return_value=pcm_wav()) as generate:
                response = self.call_tts(voice=voice)
            self.assertEqual(200, response.status_code)
            self.assertEqual(voice, generate.call_args.kwargs["voice"])

    def test_unsupported_and_old_request_voices_reject_before_reserving_or_generating(self):
        for voice in ("unsupported-voice", "onyx", "nova", "fable"):
            with self.subTest(voice=voice), patch.object(app, "generate_realtime_wav") as generate:
                with self.assertRaises(HTTPException) as failure:
                    self.call_tts(voice=voice)
                self.assertEqual(400, failure.exception.status_code)
                self.assertEqual(0, app._generated_characters_today)
                self.assertEqual([], list(self.cache_dir.iterdir()))
                generate.assert_not_called()

    def test_invalid_configured_profile_voice_rejects_before_reserving_or_generating(self):
        self.profiles.return_value = {"mike": {"voice": "onyx", "instructions": "Speak warmly."}}
        with patch.object(app, "generate_realtime_wav") as generate:
            response = self.call_tts(speaker="Mike", voice="coral")
        self.assertEqual(500, response.status_code)
        self.assertEqual(0, app._generated_characters_today)
        self.assertEqual([], list(self.cache_dir.iterdir()))
        generate.assert_not_called()

    def test_old_speech_models_reject_before_reserving_or_generating(self):
        for model in ("gpt-4o-mini-tts", "tts-1", "tts-1-hd", "gpt-6.1-sol"):
            with self.subTest(model=model), patch.dict(os.environ, {"OPENAI_TTS_MODEL": model}), \
                    patch.object(app, "generate_realtime_wav") as generate:
                response = self.call_tts()
                self.assertEqual(500, response.status_code)
                self.assertEqual(0, app._generated_characters_today)
                self.assertEqual([], list(self.cache_dir.iterdir()))
                generate.assert_not_called()

    def test_configured_role_accepts_any_supported_voice_and_free_form_style(self):
        for voice in sorted(app.REALTIME_VOICES):
            profile = {"voice": voice, "instructions": "Read plainly, with short pauses."}
            self.profiles.return_value = {"custom_role": profile}
            with self.subTest(voice=voice), \
                    patch.object(app, "generate_realtime_wav", return_value=pcm_wav()) as generate:
                stale_voice = next(candidate for candidate in sorted(app.REALTIME_VOICES) if candidate != voice)
                response = self.call_tts(speaker="Custom_Role", voice=stale_voice)
                self.assertEqual(200, response.status_code)
                self.assertEqual(voice, generate.call_args.kwargs["voice"])
                self.assertEqual(profile["instructions"], generate.call_args.kwargs["instructions"])

    def test_multiple_roles_can_share_the_same_voice_and_delivery_instructions(self):
        profile = {"voice": "ash", "instructions": "Read plainly."}
        self.profiles.return_value = {speaker: dict(profile) for speaker in ("alex", "noah", "mentor")}
        for speaker in self.profiles.return_value:
            with self.subTest(speaker=speaker), \
                    patch.object(app, "generate_realtime_wav", return_value=pcm_wav()) as generate:
                response = self.call_tts(speaker=speaker, voice="cedar")
                self.assertEqual(200, response.status_code)
                self.assertEqual(profile["voice"], generate.call_args.kwargs["voice"])
                self.assertEqual(profile["instructions"], generate.call_args.kwargs["instructions"])

    def test_empty_style_uses_default_instructions_without_changing_configured_voice(self):
        self.profiles.return_value = {"custom_role": {"voice": "echo", "instructions": ""}}
        with patch.object(app, "generate_realtime_wav", return_value=pcm_wav()) as generate:
            response = self.call_tts(speaker="Custom_Role", voice="cedar")
        self.assertEqual(200, response.status_code)
        self.assertEqual("echo", generate.call_args.kwargs["voice"])
        self.assertEqual(app.build_instructions("Custom_Role"), generate.call_args.kwargs["instructions"])

    def test_known_roles_override_unsupported_client_voice_with_their_casting(self):
        configured = json.loads(app.VOICE_PROFILES_PATH.read_text(encoding="utf-8"))
        self.profiles.return_value = {speaker.strip().lower(): profile for speaker, profile in configured.items()}
        for speaker, profile in self.profiles.return_value.items():
            with self.subTest(speaker=speaker), \
                    patch.object(app, "generate_realtime_wav", return_value=pcm_wav()) as generate:
                response = self.call_tts(speaker="  " + speaker.upper() + "  ", voice="onyx")
                self.assertEqual(200, response.status_code)
                self.assertEqual(profile["voice"].strip(), generate.call_args.kwargs["voice"])
                expected_style = profile["instructions"].strip() or app.build_instructions(speaker)
                self.assertEqual(expected_style, generate.call_args.kwargs["instructions"])

    def test_profile_file_edits_take_effect_on_next_request_and_select_new_cache(self):
        self.profiles_patch.stop()
        profiles_path = self.cache_dir / "profiles.json"
        profiles = (
            {"voice": "cedar", "instructions": "Read slowly."},
            {"voice": "ash", "instructions": "Read slowly."},
            {"voice": "ash", "instructions": "Read briskly."},
        )
        cache_paths = set()
        with patch.object(app, "VOICE_PROFILES_PATH", profiles_path), \
                patch.object(app, "generate_realtime_wav", return_value=pcm_wav()) as generate:
            for profile in profiles:
                with self.subTest(profile=profile):
                    profiles_path.write_text(json.dumps({"custom_role": profile}), encoding="utf-8")
                    response = self.call_tts(speaker="Custom_Role", voice="alloy")
                    self.assertEqual(200, response.status_code)
                    self.assertEqual("MISS", response.headers["X-TTS-Cache"])
                    self.assertEqual(profile["voice"], generate.call_args.kwargs["voice"])
                    self.assertEqual(profile["instructions"], generate.call_args.kwargs["instructions"])
                    cached = self.call_tts(speaker="Custom_Role", voice="alloy")
                    self.assertEqual("HIT", cached.headers["X-TTS-Cache"])
                    cache_paths.add(Path(cached.path))
            self.assertEqual(len(profiles), generate.call_count)
        self.assertEqual(len(profiles), len(cache_paths))
        self.assertTrue(all(path.is_file() for path in cache_paths))

    def test_changing_profile_voice_or_style_generates_new_cache_without_replacing_old_audio(self):
        for field, replacement in (("voice", "echo"), ("instructions", "A young male intern with brisk phrasing.")):
            with self.subTest(field=field):
                speaker = "cast_" + field
                profile = {"voice": "cedar", "instructions": "A young male intern with measured phrasing."}
                self.profiles.return_value = {speaker: profile}
                original_wav = pcm_wav(b"\x01\x00\x02\x00")
                updated_wav = pcm_wav(b"\x03\x00\x04\x00")
                with patch.object(app, "generate_realtime_wav", side_effect=[original_wav, updated_wav]) as generate:
                    first = self.call_tts(speaker=speaker)
                    first_hit = self.call_tts(speaker=speaker)
                    old_path = Path(first_hit.path)
                    profile[field] = replacement
                    updated = self.call_tts(speaker=speaker)
                    updated_hit = self.call_tts(speaker=speaker)
                    self.assertEqual("MISS", first.headers["X-TTS-Cache"])
                    self.assertEqual("HIT", first_hit.headers["X-TTS-Cache"])
                    self.assertEqual("MISS", updated.headers["X-TTS-Cache"])
                    self.assertEqual("HIT", updated_hit.headers["X-TTS-Cache"])
                    self.assertEqual(2, generate.call_count)
                    self.assertEqual(profile["voice"], generate.call_args.kwargs["voice"])
                    self.assertEqual(profile["instructions"], generate.call_args.kwargs["instructions"])
                    self.assertNotEqual(old_path, Path(updated_hit.path))
                    self.assertEqual(original_wav, old_path.read_bytes())
                    self.assertEqual(updated_wav, Path(updated_hit.path).read_bytes())
                    profile[field] = "cedar" if field == "voice" else "A young male intern with measured phrasing."
                    restored = self.call_tts(speaker=speaker)
                    self.assertEqual("HIT", restored.headers["X-TTS-Cache"])
                    self.assertEqual(old_path, Path(restored.path))
                    self.assertEqual(2, generate.call_count)


class VoiceProfileConfigurationTests(unittest.TestCase):
    # Validate the file contract, not artistic casting choices or Unity defaults.
    def setUp(self):
        self.profiles = json.loads(app.VOICE_PROFILES_PATH.read_text(encoding="utf-8"))
        self.assertIsInstance(self.profiles, dict, "voice_profiles.json must contain an object keyed by speaker.")
        self.assertTrue(self.profiles, "The deployed character profile map must not be empty.")

    def test_profile_fields_have_valid_types_and_supported_voice_ids(self):
        for speaker, profile in self.profiles.items():
            with self.subTest(speaker=speaker):
                self.assertTrue(speaker.strip(), "Speaker keys must not be blank.")
                self.assertIsInstance(profile, dict)
                self.assertEqual({"voice", "instructions"}, set(profile))
                self.assertIsInstance(profile["voice"], str)
                self.assertIn(profile["voice"].strip(), app.REALTIME_VOICES)
                self.assertIsInstance(profile["instructions"], str)

    def test_speaker_keys_do_not_collide_after_runtime_normalization(self):
        normalized = [speaker.strip().lower() for speaker in self.profiles]
        self.assertEqual(len(normalized), len(set(normalized)), "Speaker keys collide after trim/lowercase.")

    def test_profile_loader_preserves_configured_roles_and_fields(self):
        expected = {speaker.strip().lower(): profile for speaker, profile in self.profiles.items()}
        self.assertEqual(expected, app.load_voice_profiles())


if __name__ == "__main__":
    unittest.main()
