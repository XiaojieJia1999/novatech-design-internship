"""Audit full audio-prepass counts and bounded second video passes.

This reads a completed native composition report; it never opens Unity or
changes the media. Accelerated composition must still validate each complete
source even though its second video pass stops at the selected trim end.
"""
from __future__ import annotations

import argparse
import json
import math
from pathlib import Path


def main() -> None:
    parser = argparse.ArgumentParser()
    parser.add_argument("directory", type=Path)
    args = parser.parse_args()
    directory = args.directory.resolve()
    manifest = json.loads((directory / "manifest.json").read_text(encoding="utf-8-sig"))
    report = json.loads((directory / "composition-report.json").read_text(encoding="utf-8-sig"))
    failures = []
    if report.get("status") != "completed":
        raise SystemExit("Native rendering and decoding must complete before frame-pass QA.")
    speed = manifest.get("playbackSpeed", 1)
    configs = {clip["id"]: clip for clip in manifest["clips"]}
    rows = []
    if len(report.get("clips", [])) != len(configs):
        failures.append("Reported clip count differs from manifest")
    for clip in report.get("clips", []):
        source = configs[clip["id"]]
        source_count = source["sourceFrameCount"]
        end = source.get("trimEndFrame", 0) or source_count
        start = source.get("trimStartFrame", 0)
        expected_output = math.ceil((end - start) / speed)
        full_pass = clip.get("audioPrepassDecodedFrames", 0)
        video_pass = clip.get("videoPassDecodedFrames", 0)
        if clip.get("decodedFrames") != source_count:
            failures.append(clip["id"] + ": full verified source count differs from manifest")
        if speed != 1:
            if full_pass != source_count:
                failures.append(clip["id"] + ": audio prepass did not validate the complete source")
            if video_pass != end:
                failures.append(clip["id"] + ": second video pass did not stop at the selected end")
            if clip.get("preparedAudioValues") != expected_output * 3200:
                failures.append(clip["id"] + ": prepared audio does not match the output clock")
        elif video_pass != source_count:
            failures.append(clip["id"] + ": normal-speed pass did not decode the full source")
        if clip.get("keptFrames") != expected_output:
            failures.append(clip["id"] + ": output frames differ from selected range")
        if clip.get("writtenAudioValues") != expected_output * 3200:
            failures.append(clip["id"] + ": written audio differs from selected frame clock")
        rows.append(dict(id=clip["id"], sourcePath=clip["path"], sourceFrameCount=source_count,
                         fullVerifiedSourceFrames=clip.get("decodedFrames"),
                         audioPrepassDecodedFrames=full_pass, videoPassDecodedFrames=video_pass,
                         trimStartFrame=start, trimEndFrame=end,
                         skippedVideoTailFrames=source_count - video_pass,
                         outputFrames=clip["keptFrames"], writtenAudioValues=clip["writtenAudioValues"]))
    if report["outputFrames"] != sum(row["outputFrames"] for row in rows):
        failures.append("Output frame count differs from clip sum")
    if report["verifiedFrames"] != report["outputFrames"]:
        failures.append("Full native output decode differs from encoded frame count")
    result = dict(passed=not failures, clips=rows,
                  totalSkippedSecondPassFrames=sum(row["skippedVideoTailFrames"] for row in rows),
                  outputFrames=report["outputFrames"], failures=failures,
                  scope="Full sources are counted during the audio prepass; only unused second-pass video tails may be skipped. Audio mixing and acceleration are audited separately.")
    target = directory / "frame-pass-validation.json"
    target.write_text(json.dumps(result, indent=2) + "\n", encoding="utf-8")
    print(json.dumps({key: result[key] for key in ("passed", "totalSkippedSecondPassFrames", "outputFrames", "failures")}))
    if failures:
        raise SystemExit(1)


if __name__ == "__main__":
    main()
