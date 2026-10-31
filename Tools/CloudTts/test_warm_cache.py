import io
import json
from pathlib import Path
import sys
import tempfile
import unittest
from unittest.mock import patch
import wave

import warm_cache as warm

sys.path.insert(0, str(Path(__file__).resolve().parents[1] / "TTSBackendPython"))
import app as backend


def wav_bytes(rate=24000):
    target = io.BytesIO()
    with wave.open(target, "wb") as audio:
        audio.setnchannels(1)
        audio.setsampwidth(2)
        audio.setframerate(rate)
        audio.writeframes(b"\x00\x00\xff\x7f")
    return target.getvalue()


class WarmCacheTests(unittest.TestCase):
    def setUp(self):
        directory = tempfile.TemporaryDirectory(prefix="cloud-cache-test-")
        self.addCleanup(directory.cleanup)
        self.root = Path(directory.name)
        self.cache = self.root / "cache"
        self.cache.mkdir()
        self.job = self.root / "job"
        self.job.mkdir()
        cache_patch = patch.object(backend, "CACHE_DIR", self.cache)
        cache_patch.start()
        self.addCleanup(cache_patch.stop)
        profiles_patch = patch.object(backend, "load_voice_profiles", return_value={
            "alex": {"voice": "ash", "instructions": "Read calmly."},
            "noah": {"voice": "ash", "instructions": "Read briskly."},
        })
        self.profiles = profiles_patch.start()
        self.addCleanup(profiles_patch.stop)
        self.snapshot = {"manifestSha256": "test", "model": backend.DEFAULT_MODEL}

    def entry(self, text="Hello.", speaker="Alex", voice="cedar", priority=2):
        return {"text": text, "speaker": speaker, "voice": voice, "priority": priority,
                "language": "en", "sources": [{"lineId": "line:test"}]}

    def plan(self, *entries):
        return warm.build_plan(backend, {"entries": list(entries or [self.entry()])}, backend.DEFAULT_MODEL)

    def run_job(self, entries, post, **kwargs):
        options = dict(min_free_gib=0, max_cache_gib=10, delay=0, sleep=lambda _: None, post=post)
        options.update(kwargs)
        return warm.run_job(entries, self.job, self.snapshot, lambda: None, **options)

    def successful_post(self, entry, timeout):
        self.assertEqual(warm.ENDPOINT, "http://127.0.0.1:8787/tts")
        Path(entry["path"]).write_bytes(wav_bytes())
        return 200, "MISS"

    def test_plan_uses_backend_hash_and_profile_instead_of_request_voice(self):
        entries = self.plan(self.entry(), self.entry(voice="coral", priority=0))
        expected = backend.get_cache_path(model=backend.DEFAULT_MODEL, voice="ash", speaker="Alex",
                                          text="Hello.", instructions="Read calmly.")
        self.assertEqual(1, len(entries))
        self.assertEqual(str(expected), entries[0]["path"])
        self.assertEqual(0, entries[0]["priority"])

    def test_roles_sharing_voice_are_not_merged(self):
        entries = self.plan(self.entry(), self.entry(speaker="Noah"))
        self.assertEqual(2, len(entries))
        self.assertNotEqual(entries[0]["key"], entries[1]["key"])

    def test_text_and_style_changes_select_new_paths(self):
        original = self.plan()[0]
        changed_text = self.plan(self.entry(text="Welcome."))[0]
        self.profiles.return_value["alex"]["instructions"] = "Read slowly."
        changed_style = self.plan()[0]
        self.assertEqual(3, len({entry["key"] for entry in (original, changed_text, changed_style)}))

    def test_existing_valid_audio_never_calls_tts(self):
        entries = self.plan()
        Path(entries[0]["path"]).write_bytes(wav_bytes())
        with patch.object(warm, "post_tts") as post:
            state = self.run_job(entries, post)
        post.assert_not_called()
        self.assertEqual("complete", state["status"])
        self.assertEqual(0, state["attemptedCharacters"])

    def test_success_is_resumable_without_regeneration(self):
        entries = self.plan()
        state = self.run_job(entries, self.successful_post)
        self.assertEqual("complete", state["status"])
        self.assertEqual(1, state["ready"])
        with patch.object(warm, "post_tts") as post:
            resumed = self.run_job(entries, post)
        post.assert_not_called()
        self.assertEqual(len("Hello."), resumed["attemptedCharacters"])

    def test_transient_failure_retries_are_bounded(self):
        calls = []
        def post(entry, timeout):
            calls.append(entry)
            return (502, "") if len(calls) == 1 else self.successful_post(entry, timeout)
        state = self.run_job(self.plan(), post)
        self.assertEqual(2, len(calls))
        self.assertEqual("complete", state["status"])

    def test_persistent_failure_does_not_get_unbounded_retries_on_resume(self):
        with patch.object(warm, "post_tts", return_value=(502, "")) as post:
            self.run_job(self.plan(), post)
            state = self.run_job(self.plan(), post)
        self.assertEqual(2, post.call_count)
        self.assertEqual("complete-with-failures", state["status"])

    def test_quota_failure_pauses_without_retrying_or_advancing(self):
        with patch.object(warm, "post_tts", return_value=(429, "")) as post:
            state = self.run_job(self.plan(self.entry(), self.entry(text="Next.")), post)
        self.assertEqual(1, post.call_count)
        self.assertEqual("service-http-429", state["reason"])

    def test_cached_successes_break_failure_streak_on_resume(self):
        entries = self.plan(*(self.entry(text=f"Line {index}.") for index in range(12)))
        for entry in entries[1::2]:
            Path(entry["path"]).write_bytes(wav_bytes())
        with patch.object(warm, "post_tts", return_value=(502, "")) as post:
            state = self.run_job(entries, post)
            resumed = self.run_job(entries, post)
        self.assertEqual(12, post.call_count)
        self.assertEqual("complete-with-failures", state["status"])
        self.assertEqual("complete-with-failures", resumed["status"])
        self.assertEqual(6, resumed["ready"])

    def test_character_budget_pauses_before_request(self):
        with patch.object(warm, "post_tts") as post:
            state = self.run_job(self.plan(), post, max_characters=1)
        post.assert_not_called()
        self.assertEqual("job-character-budget", state["reason"])

    def test_disk_reserve_pauses_before_request(self):
        with patch.object(warm.shutil, "disk_usage", return_value=type("Usage", (), {"free": 0})()), \
                patch.object(warm, "post_tts") as post:
            state = self.run_job(self.plan(), post, min_free_gib=10)
        post.assert_not_called()
        self.assertEqual("low-disk-space", state["reason"])

    def test_invalid_cached_audio_is_preserved_and_pauses_job(self):
        entries = self.plan()
        path = Path(entries[0]["path"])
        path.write_bytes(b"broken")
        with patch.object(warm, "post_tts") as post:
            state = self.run_job(entries, post)
        post.assert_not_called()
        self.assertTrue(state["reason"].startswith("invalid-existing-wav:"))
        self.assertEqual(b"broken", path.read_bytes())

    def test_stop_file_prevents_new_requests(self):
        (self.job / "STOP").touch()
        with patch.object(warm, "post_tts") as post:
            state = self.run_job(self.plan(), post)
        post.assert_not_called()
        self.assertEqual("stop-requested", state["reason"])

    def test_configuration_drift_pauses_before_request(self):
        with patch.object(warm, "post_tts") as post:
            with self.assertRaises(RuntimeError):
                warm.run_job(self.plan(), self.job, self.snapshot,
                             lambda: (_ for _ in ()).throw(RuntimeError("configuration changed")), post=post)
        post.assert_not_called()
        state = json.loads((self.job / "state.json").read_text())
        self.assertEqual("paused", state["status"])

    def test_repeated_failures_stop_the_batch(self):
        entries = self.plan(*(self.entry(text=f"Line {index}.") for index in range(8)))
        with patch.object(warm, "post_tts", return_value=(502, "")) as post:
            state = self.run_job(entries, post)
        self.assertEqual(10, post.call_count)
        self.assertEqual("five-consecutive-failed-lines", state["reason"])

    def test_resume_skips_exhausted_failures_and_reaches_new_work(self):
        entries = self.plan(*(self.entry(text=f"Line {index}.") for index in range(6)))
        with patch.object(warm, "post_tts", return_value=(502, "")) as post:
            stopped = self.run_job(entries, post)
        self.assertEqual("five-consecutive-failed-lines", stopped["reason"])
        self.assertEqual(10, post.call_count)
        with patch.object(warm, "post_tts", side_effect=self.successful_post) as post:
            resumed = self.run_job(entries, post)
        self.assertEqual(1, post.call_count)
        self.assertEqual(entries[5]["key"], post.call_args.args[0]["key"])
        self.assertEqual("complete-with-failures", resumed["status"])
        self.assertEqual(5, resumed["failed"])
        self.assertEqual(1, resumed["ready"])
        self.assertEqual(stopped["attemptedCharacters"] + len(entries[5]["text"]), resumed["attemptedCharacters"])
        for entry in entries[:5]:
            self.assertEqual(2, resumed["attempts"][entry["key"]])
            self.assertEqual("failed-http-502", resumed["results"][entry["key"]])

    def test_skipped_history_does_not_clear_new_failure_streak(self):
        entries = self.plan(*(self.entry(text=f"Line {index}.") for index in range(12)))
        historical = entries[1::2]
        old_characters = sum(2 * len(entry["text"]) for entry in historical)
        warm.atomic_json(self.job / "state.json", {
            "fingerprint": self.snapshot, "attemptedCharacters": old_characters,
            "attempts": {entry["key"]: 2 for entry in historical},
            "results": {entry["key"]: "failed-http-502" for entry in historical},
        })
        with patch.object(warm, "post_tts", return_value=(502, "")) as post:
            state = self.run_job(entries, post)
        self.assertEqual(10, post.call_count)
        self.assertEqual("five-consecutive-failed-lines", state["reason"])
        self.assertEqual(9, state["current"]["index"])
        self.assertNotIn(entries[10]["key"], state["attempts"])
        self.assertEqual(old_characters + sum(2 * len(entry["text"]) for entry in entries[:9:2]),
                         state["attemptedCharacters"])

    def test_wav_validation_rejects_truncation_and_wrong_format(self):
        path = self.cache / "sample.wav"
        for data in (wav_bytes()[:-1], wav_bytes(rate=16000), b"not audio"):
            path.write_bytes(data)
            self.assertFalse(warm.valid_wav(path))
        path.write_bytes(wav_bytes())
        self.assertTrue(warm.valid_wav(path))

    def test_manifest_rejects_unresolved_variables_and_player_alias(self):
        path = self.root / "manifest.json"
        for entry in (self.entry(text="Hello {0}."), self.entry(speaker="You")):
            path.write_text(json.dumps({"schemaVersion": 1, "profileSha256": "a" * 64,
                                        "backendSha256": "b" * 64, "entries": [entry]}))
            with self.assertRaises(ValueError):
                warm.load_manifest(path)


if __name__ == "__main__":
    unittest.main()
