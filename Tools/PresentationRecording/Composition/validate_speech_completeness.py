"""Reject cuts through recorded utterances using per-take lifecycle telemetry.

This complements level/clock QA. It does not transcribe speech or infer sentence
completion from silence, RMS, subtitles, or an encoder's successful finish.
"""
from __future__ import annotations

import argparse
import hashlib
import json
import math
from pathlib import Path


def resolve(base: Path, value: str) -> Path:
    path = Path(value)
    return (path if path.is_absolute() else base / path).resolve()


def same_path(left: str | Path, right: str | Path) -> bool:
    return str(Path(left).resolve()).casefold() == str(Path(right).resolve()).casefold()


def frame(event: dict) -> float:
    if "captureFrame" not in event or event["captureFrame"] is None:
        raise ValueError("Telemetry event lacks captureFrame")
    return float(event["captureFrame"])


def identity(event: dict) -> tuple:
    return tuple(event.get(key) for key in ("lineSequence", "clipInstanceId", "requestVersion"))


def check_clip(clip: dict, base: Path, pre_roll: float, tail: float) -> dict:
    path = resolve(base, clip["path"])
    begin = int(clip.get("trimStartFrame", 0))
    end = int(clip.get("trimEndFrame", 0) or clip["sourceFrameCount"])
    failures, utterances = [], []
    policy = clip.get("speechPolicy")
    result = {"id": clip["id"], "sourcePath": str(path), "speechPolicy": policy,
              "trimStartFrame": begin, "trimEndFrame": end, "utterances": utterances, "failures": failures}
    if not path.is_file():
        failures.append("Source MP4 is missing")
        return result
    with path.open("rb") as handle:
        result["sourceSha256"] = hashlib.file_digest(handle, "sha256").hexdigest()
    if policy not in ("complete", "none"):
        failures.append("Declare speechPolicy as complete or none for every clip")
        return result
    telemetry_name = clip.get("speechTelemetryPath")
    if not telemetry_name:
        evidence_name = clip.get("speechEvidencePath")
        if policy != "none" or not evidence_name:
            failures.append("Retained speech requires lifecycle telemetry; silent footage requires native evidence")
            return result
        evidence_path = resolve(base, evidence_name)
        evidence = json.loads(evidence_path.read_text(encoding="utf-8-sig"))
        matches = [item for item in evidence.get("clips", []) if item["id"] == clip["id"] and same_path(item["path"], path)]
        if len(matches) != 1:
            failures.append("Silent evidence does not identify this exact source file and clip")
            return result
        item = matches[0]
        if evidence.get("status") != "completed" or not evidence.get("verificationPassed"):
            failures.append("Silent source evidence did not complete native verification")
        if item["sourceAudioRms"] > 1e-7 or item["sourceAudioPeak"] > 1e-7:
            failures.append("The claimed silent source contains recorded audio")
        evidence_end = item.get("trimEndFrame", 0) or item["decodedFrames"]
        if begin < item["trimStartFrame"] or end > evidence_end:
            failures.append("New trim extends outside the range proved silent")
        result["evidencePath"] = str(evidence_path)
        return result

    telemetry_path = resolve(base, telemetry_name)
    events = [json.loads(line) for line in telemetry_path.read_text(encoding="utf-8-sig").splitlines() if line.strip()]
    result["telemetryPath"] = str(telemetry_path)
    if not events:
        failures.append("Telemetry is empty")
        return result
    for event in events:
        if event.get("sourceOutput") and not same_path(resolve(telemetry_path.parent, event["sourceOutput"]), path):
            failures.append("Telemetry sourceOutput names a different MP4")
            return result
    begins = [event for event in events if event.get("event") == "take_begin"]
    ends = [event for event in events if event.get("event") == "take_end"]
    if len(begins) != 1 or len(ends) != 1:
        failures.append("Telemetry requires exactly one take_begin and one take_end")
        return result
    if not begins[0].get("sourceOutput") or not ends[0].get("sourceOutput"):
        failures.append("Take boundaries must name the actual sourceOutput")
    if frame(begins[0]) > begin + 1 or frame(ends[0]) < end - 1:
        failures.append("Telemetry does not cover the complete retained frame range")
    inside = [event for event in events if begin <= frame(event) < end]
    if any(event.get("event") == "intentional_take_restart" for event in inside):
        failures.append("Intentional speech restart must occur before the retained source range")
    for event in inside:
        if event.get("event") not in ("audio_interrupted", "line_cancelled"):
            continue
        # Yarn releases the previous line token when Next starts the following
        # line. That release is safe only after independently logged natural
        # playback completion of the exact same clip/request identity.
        completed_release = event.get("event") == "line_cancelled" and event.get("reason") == "completed_line_released" and event.get("sourcePlaying") is False and any(
            previous.get("event") == "audio_finished" and identity(previous) == identity(event)
            and previous.get("reason") == "natural_end" and previous.get("tokenCancelled") is False
            and frame(previous) <= frame(event) for previous in events)
        if not completed_release:
            failures.append("Retained frames contain interrupted/cancelled speech (including a restart inside the retained range)")
    take_end = ends[0]
    if take_end.get("pending") is not False or take_end.get("sourcePlaying") is not False:
        failures.append("Take ended without explicit synthesis-idle and playback-idle evidence")
    if not any(event.get("event") == "take_ready_to_stop" for event in events):
        failures.append("No take_ready_to_stop event proves a safe recording endpoint")

    starts = [event for event in events if event.get("event") == "audio_started"]
    finishes = [event for event in events if event.get("event") == "audio_finished"]
    retained_sequences = set()
    for start in starts:
        matching = [finish for finish in finishes if identity(finish) == identity(start) and frame(finish) >= frame(start)]
        finish = matching[0] if len(matching) == 1 else None
        finish_frame = frame(finish) if finish else float("inf")
        if frame(start) >= end or finish_frame < begin:
            continue
        if policy == "none":
            failures.append("A no-voice clip contains an audible utterance")
        if any(value is None for value in identity(start)):
            failures.append("audio_started lacks line/clip/request identity")
        if not start.get("text") or not start.get("lineId"):
            failures.append("Audible utterance lacks its exact text or lineId")
        retained_sequences.add(start.get("lineSequence"))
        row = {"lineSequence": start.get("lineSequence"), "lineId": start.get("lineId"),
               "speaker": start.get("speaker"), "text": start.get("text"), "startFrame": frame(start),
               "endFrame": frame(finish) if finish else None, "clipInstanceId": start.get("clipInstanceId"),
               "requestVersion": start.get("requestVersion")}
        utterances.append(row)
        if frame(start) < begin + pre_roll * 30:
            failures.append(f"Line {start.get('lineId')}: speech starts before the required {pre_roll:g}s source preroll")
        if not finish:
            failures.append(f"Line {start.get('lineId')}: no unique natural completion event")
            continue
        if finish_frame > end - tail * 30:
            failures.append(f"Line {start.get('lineId')}: speech ends inside the required {tail:g}s source tail")
        if finish.get("reason") != "natural_end" or finish.get("tokenCancelled") is not False or finish.get("sourcePlaying") is not False:
            failures.append(f"Line {start.get('lineId')}: completion was not an uncancelled natural audio end")
        samples, rate, pitch = start.get("samples", 0), start.get("frequency", 0), abs(start.get("pitch", 1))
        if samples <= 0 or rate <= 0 or pitch <= 0:
            failures.append(f"Line {start.get('lineId')}: invalid audio duration metadata")
        else:
            expected = samples / rate / pitch
            elapsed = finish.get("dspTime", -1) - start.get("dspTime", 0)
            near_end = finish.get("maxSample", -1) >= samples - rate * .07
            enough_time = elapsed >= expected - .04
            row.update(expectedDurationSeconds=expected, observedDspSeconds=elapsed, maxSample=finish.get("maxSample"))
            if not near_end and not enough_time:
                failures.append(f"Line {start.get('lineId')}: stopped before its audio reached the end")
            if finish.get("paused", False):
                failures.append(f"Line {start.get('lineId')}: paused audio cannot be counted as completed")
        row["naturalEndConfirmed"] = finish.get("reason") == "natural_end"

    for event in inside:
        kind, sequence = event.get("event"), event.get("lineSequence")
        if kind == "line_presented" and event.get("text") and event.get("speechEligible", True) and sequence not in retained_sequences:
            failures.append(f"Line {event.get('lineId')}: visible spoken line has no complete recorded utterance")
        if kind == "advance_requested":
            if event.get("pending") is not False or event.get("sourcePlaying") is not False:
                failures.append(f"Line {event.get('lineId')}: Next was requested while synthesis/playback was unresolved")
            if sequence in retained_sequences and not any(finish.get("lineSequence") == sequence and frame(finish) <= frame(event) for finish in finishes):
                failures.append(f"Line {event.get('lineId')}: Next preceded natural completion")
    if policy == "complete" and not utterances:
        failures.append("A complete-speech clip retained no auditable spoken line")
    if policy == "none" and any(event.get("event") == "synthesis_pending" for event in inside):
        failures.append("A no-voice clip has unresolved speech synthesis activity")
    return result


def main():
    parser = argparse.ArgumentParser()
    parser.add_argument("manifest", type=Path)
    parser.add_argument("--source-preroll", type=float, default=.15)
    parser.add_argument("--source-tail", type=float, default=.20)
    args = parser.parse_args()
    path = args.manifest.resolve()
    manifest = json.loads(path.read_text(encoding="utf-8-sig"))
    rows = []
    for clip in manifest["clips"]:
        try:
            rows.append(check_clip(clip, path.parent, args.source_preroll, args.source_tail))
        except (OSError, ValueError, KeyError, TypeError) as error:
            rows.append({"id": clip["id"], "failures": [str(error)]})
    failures = [row["id"] + ": " + error for row in rows for error in row["failures"]]
    frames = sum(math.ceil(((clip.get("trimEndFrame", 0) or clip["sourceFrameCount"]) - clip.get("trimStartFrame", 0)) / manifest.get("playbackSpeed", 1)) for clip in manifest["clips"])
    if frames / 30 > 300:
        failures.append("The final baked output exceeds five minutes")
    result = {"passed": not failures, "manifest": str(path), "outputSeconds": frames / 30,
              "sourcePrerollSeconds": args.source_preroll, "sourceTailSeconds": args.source_tail,
              "clips": rows, "failures": failures,
              "scope": "Lifecycle-backed full-utterance coverage and trim boundaries. Natural playback completion does not establish TTS pronunciation quality or replace a human listening review."}
    target = path.parent / "speech-completeness-qa.json"
    target.write_text(json.dumps(result, ensure_ascii=False, indent=2) + "\n", encoding="utf-8")
    lines = ["语句完整性检查：" + ("通过" if not failures else "未通过"),
             f"输出时长 {frames / 30:.3f} 秒；完整语音必须保留句首和句尾余量。", ""]
    for row in rows:
        lines.append(f"{row['id']}: " + ("通过" if not row["failures"] else "；".join(row["failures"])))
        for line in row.get("utterances", []):
            lines.append(f"  {line.get('speaker', '')}: {line.get('text', '')}")
    lines += ["", result["scope"]]
    (path.parent / "speech-completeness-qa.txt").write_text("\n".join(lines) + "\n", encoding="utf-8-sig")
    print(json.dumps({"passed": result["passed"], "outputSeconds": result["outputSeconds"], "report": str(target), "failures": failures}, ensure_ascii=False))
    if failures:
        raise SystemExit(1)


if __name__ == "__main__":
    main()
