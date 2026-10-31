"""Check completed edit decisions incrementally while other takes are recording."""
import argparse
import json
from pathlib import Path

from validate_speech_completeness import check_clip, resolve


def main():
    parser = argparse.ArgumentParser()
    parser.add_argument("decisions", type=Path)
    args = parser.parse_args()
    path = args.decisions.resolve()
    decisions = json.loads(path.read_text(encoding="utf-8-sig"))["clips"]
    rows, selected_telemetry = [], set()
    for feature_id, decision in decisions.items():
        segments = decision.get("segments", [{}])
        for index, segment in enumerate(segments):
            clip = {**decision, **segment, "id": feature_id + (f"__part{index + 1:02}" if "segments" in decision else "")}
            if clip.get("speechTelemetryPath"):
                selected_telemetry.add(str(resolve(path.parent, clip["speechTelemetryPath"])).casefold())
            try:
                row = check_clip(clip, path.parent, .15, .20)
                source_frames = row["trimEndFrame"] - row["trimStartFrame"]
                speech_frames = sum(utterance["endFrame"] - utterance["startFrame"] for utterance in row["utterances"] if utterance["endFrame"] is not None)
                row.update(featureId=feature_id, retainedSourceSeconds=source_frames / 30,
                           spokenSourceSeconds=speech_frames / 30,
                           nonSpeechSourceSeconds=max(0, source_frames - speech_frames) / 30)
            except (OSError, ValueError, KeyError, TypeError) as error:
                row = {"id": clip["id"], "featureId": feature_id, "failures": [str(error)]}
            rows.append(row)
    takes = []
    for telemetry in sorted((path.parent / "telemetry").glob("*.jsonl")):
        events = []
        parse_error = None
        try:
            for line in telemetry.read_text(encoding="utf-8-sig").splitlines():
                if line.strip():
                    events.append(json.loads(line))
        except (OSError, ValueError) as error:
            parse_error = str(error)
        errors = [event for event in events if event.get("event") in ("audio_interrupted", "take_error", "take_failed", "error", "failure")
                  or event.get("reason") == "next_requested_before_natural_end"]
        begins = sum(event.get("event") == "audio_started" for event in events)
        finishes = sum(event.get("event") == "audio_finished" and event.get("reason") == "natural_end" for event in events)
        finished = any(event.get("event") == "take_end" for event in events)
        takes.append({"telemetryPath": str(telemetry), "selected": str(telemetry).casefold() in selected_telemetry,
                      "status": "complete" if finished else "in_progress_or_abandoned", "audioStarted": begins,
                      "naturalFinishes": finishes, "errors": errors, "parseError": parse_error})
    failures = [row["id"] + ": " + error for row in rows for error in row["failures"]]
    result = {"passed": not failures, "decisionFeatures": len(decisions), "retainedSegments": len(rows),
              "retainedSourceSeconds": sum(row.get("retainedSourceSeconds", 0) for row in rows),
              "spokenSourceSeconds": sum(row.get("spokenSourceSeconds", 0) for row in rows),
              "nonSpeechSourceSeconds": sum(row.get("nonSpeechSourceSeconds", 0) for row in rows),
              "clips": rows, "allTakes": takes, "failures": failures,
              "scope": "Partial edit check only. Non-speech time includes meaningful actions, reading, and required edge guards; it is not all removable. In-progress or unused failed takes do not certify or invalidate selected complete ranges."}
    target = path.parent / "partial-speech-qa.json"
    target.write_text(json.dumps(result, ensure_ascii=False, indent=2) + "\n", encoding="utf-8")
    print(json.dumps({key: result[key] for key in ("passed", "decisionFeatures", "retainedSegments", "retainedSourceSeconds", "spokenSourceSeconds", "nonSpeechSourceSeconds", "failures")}, ensure_ascii=False))
    for take in takes:
        if take["errors"] or take["parseError"]:
            print(json.dumps({"take": take["telemetryPath"], "selected": take["selected"], "errors": take["errors"], "parseError": take["parseError"]}, ensure_ascii=False))
    if failures:
        raise SystemExit(1)


if __name__ == "__main__":
    main()
