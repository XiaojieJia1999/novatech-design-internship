"""Validate recorded music-mix metrics after native full-film verification."""
from __future__ import annotations
import argparse
import datetime
import json
import math
from pathlib import Path


def main():
    parser = argparse.ArgumentParser()
    parser.add_argument("directory", type=Path)
    args = parser.parse_args()
    directory = args.directory.resolve()
    report = json.loads((directory / "composition-report.json").read_text(encoding="utf-8-sig"))
    if report["status"] != "completed":
        raise SystemExit("The native composition has not completed; no final audio validation written.")
    manifest = json.loads((directory / "manifest.json").read_text(encoding="utf-8-sig"))
    config = {clip["id"]: clip for clip in manifest["clips"]}
    failures, notes, clips = [], [], []
    speed = manifest.get("playbackSpeed", 1)
    source_gain = manifest.get("sourceAudioGain", 1)
    expected_frames = sum(math.ceil(((clip.get("trimEndFrame", 0) or clip["sourceFrameCount"]) - clip.get("trimStartFrame", 0)) / speed)
                          for clip in manifest["clips"])
    if report["outputFrames"] != expected_frames:
        failures.append("Output frame total does not match the manifest playback speed and trims")
    expected_values = report["outputFrames"] * 3200
    if not report["verificationPassed"]:
        failures.append("Native whole-film verification failed")
    if report["audioValuesWritten"] != expected_values:
        failures.append("Audio duration does not match the video frame clock")
    difference = abs(report["verifiedAudioValues"] - expected_values)
    if difference > 4096:
        failures.append("Decoded AAC sample count exceeds boundary tolerance")
    if report["musicLimitedValues"]:
        failures.append("The quiet mix unexpectedly reached the soft limiter")
    if not 0 < report["verifiedAudioPeak"] < .95:
        failures.append("Decoded audio is silent or has an unexpectedly high peak")
    if report["addedMusicRms"] <= 0:
        failures.append("No added music was measured")
    for clip in report["clips"]:
        gain = config[clip["id"]].get("musicGain", 1)
        original, music, mixed = (clip[key] for key in ("sourceAudioRms", "addedMusicRms", "mixedAudioRms"))
        if clip["writtenAudioValues"] != clip["keptFrames"] * 3200:
            failures.append(clip["id"] + ": sample duration mismatch")
        source = config[clip["id"]]
        wanted_frames = math.ceil(((source.get("trimEndFrame", 0) or source["sourceFrameCount"]) - source.get("trimStartFrame", 0)) / speed)
        if clip["keptFrames"] != wanted_frames:
            failures.append(clip["id"] + ": playback speed frame count mismatch")
        adjusted = clip.get("adjustedSourceAudioRms", original)
        if adjusted > original * source_gain + 1e-7:
            failures.append(clip["id"] + ": source audio attenuation was not applied")
        if gain > 0 and music <= 1e-7:
            failures.append(clip["id"] + ": enabled music has no measured signal")
        if mixed <= 1e-7:
            failures.append(clip["id"] + ": entire clip is digitally silent")
        if gain == 0 and music > 0:
            notes.append(clip["id"] + ": only the bounded 600 ms fade from the preceding added bed is permitted")
        clips.append(dict(id=clip["id"], musicGain=gain, originalRms=original, adjustedSourceRms=adjusted, addedMusicRms=music,
                          mixedRms=mixed, mixedPeak=clip["mixedAudioPeak"],
                          musicRelativeToOriginalDb=20 * math.log10(music / original) if music > 0 and original > 0 else None))
    target = directory / "audio-validation.json"
    previous = json.loads(target.read_text(encoding="utf-8-sig")) if target.exists() else None
    if previous and previous.get("stage") == "native_trial":
        (directory / "audio-trial/audio-validation.json").write_text(json.dumps(previous, indent=2) + "\n", encoding="utf-8")
    result = dict(checkedUtc=datetime.datetime.now(datetime.timezone.utc).isoformat(), stage="final_film",
                  passed=not failures, report=str(directory / "composition-report.json"),
                  decodedFrames=report["verifiedFrames"], durationSeconds=report["durationSeconds"],
                  audioValuesWritten=report["audioValuesWritten"], audioValuesDecoded=report["verifiedAudioValues"],
                  aacBoundaryDifference=difference, aacBoundaryTolerance=4096,
                  mixedPcmPeak=report["mixedAudioPeak"], decodedPeak=report["verifiedAudioPeak"],
                  decodedRms=report["verifiedAudioRms"], limiterValues=report["musicLimitedValues"],
                  addedMusicRms=report["addedMusicRms"], musicSource=report["backgroundMusicPath"],
                  playbackSpeed=speed, sourceAudioGain=source_gain, sourceAudioFadeSeconds=manifest.get("sourceAudioFadeSeconds", 0),
                  musicSettings={key: manifest.get(key) for key in ("backgroundMusicGain", "backgroundMusicDuckGain", "backgroundMusicDuckThreshold", "backgroundMusicFadeSeconds")},
                  clipMeasurements=clips, failures=failures, notes=notes,
                  scope="Whole-film native decoding, sample-duration and numeric mix checks. Not a claim of human listening.")
    target.write_text(json.dumps(result, indent=2) + "\n", encoding="utf-8")
    print(json.dumps(dict(passed=result["passed"], durationSeconds=result["durationSeconds"],
                          decodedFrames=result["decodedFrames"], failures=failures, target=str(target))))
    if failures:
        raise SystemExit(1)


if __name__ == "__main__":
    main()
