"""Cross-check completed MP4 container clocks against native decoded evidence."""
import argparse
import json
from pathlib import Path
import struct

from inspect_mp4 import boxes, descendants, inspect


def presentation_starts(data):
    starts = {}
    for kind, start, end in boxes(data):
        if kind != "moov":
            continue
        for kind, track_start, track_end in boxes(data, start, end):
            if kind != "trak":
                continue
            handler, timescale, durations, offsets = None, None, [], []
            for kind, pos, stop in descendants(data, track_start, track_end):
                if kind == "hdlr":
                    handler = data[pos + 8:pos + 12].decode("ascii")
                elif kind == "mdhd":
                    timescale = struct.unpack_from(">I", data, pos + (12 if data[pos] == 0 else 20))[0]
                elif kind in ("stts", "ctts"):
                    count = struct.unpack_from(">I", data, pos + 4)[0]
                    values = []
                    for index in range(count):
                        number = struct.unpack_from(">I", data, pos + 8 + index * 8)[0]
                        value = struct.unpack_from(">i" if kind == "ctts" and data[pos] == 1 else ">I", data, pos + 12 + index * 8)[0]
                        values.extend([value] * number)
                    if kind == "stts":
                        durations = values
                    else:
                        offsets = values
                elif kind == "elst":
                    raise ValueError("This audit requires a native output without edit-list remapping; inspect the edit list before interpreting PTS.")
            if durations:
                offsets = offsets or [0] * len(durations)
                if len(durations) != len(offsets):
                    raise ValueError("Sample duration and composition tables differ in length")
                clock, lowest = 0, None
                for interval, offset in zip(durations, offsets):
                    pts = clock + offset
                    lowest = pts if lowest is None else min(lowest, pts)
                    clock += interval
                starts[handler] = lowest / timescale
    return starts


def main():
    parser = argparse.ArgumentParser()
    parser.add_argument("directory", type=Path)
    args = parser.parse_args()
    base = args.directory.resolve()
    report = json.loads((base / "composition-report.json").read_text(encoding="utf-8-sig"))
    if report["status"] != "completed" or not report["verificationPassed"]:
        raise SystemExit("Complete native composition and verification first")
    path = Path(report["output"])
    metadata = inspect(path)
    starts = presentation_starts(path.read_bytes())
    tracks = {track["handler"]: track for track in metadata["tracks"]}
    video, audio = tracks["vide"], tracks["soun"]
    errors, rows = [], []
    cursor, largest_drift = 0, 0
    for clip in report["clips"]:
        offset = abs(cursor - clip["firstOutputFrame"] * 3200) / 96000
        largest_drift = max(largest_drift, offset)
        if clip["writtenAudioValues"] != clip["keptFrames"] * 3200:
            errors.append(clip["id"] + " duration mismatch")
        rows.append(dict(id=clip["id"], sourcePath=clip["path"], videoStartSeconds=clip["firstOutputFrame"] / 30,
                         audioStartSeconds=cursor / 96000, offsetSeconds=offset,
                         outputSeconds=clip["keptFrames"] / 30))
        cursor += clip["writtenAudioValues"]
    if video["samples"] != report["verifiedFrames"]:
        errors.append("Container video sample count differs from full native decode")
    duration_error = abs(video["duration"] - report["outputFrames"] / 30)
    duration_tolerance = 1 / video["timescale"]
    if duration_error > duration_tolerance + 1e-9:
        errors.append("Container video duration differs from output frame clock by more than one container tick")
    if abs(audio["duration"] - video["duration"]) > 1024 / 48000 + duration_tolerance:
        errors.append("Audio/video container durations differ by more than one AAC packet")
    if largest_drift > 1e-9:
        errors.append("Cumulative clip audio/video clock drift")
    initial = abs(starts["vide"] - starts["soun"])
    if initial > 1 / 30 + 1e-6:
        errors.append("Initial composition offset exceeds one output frame")
    result = dict(passed=not errors, output=str(path), containerTracks=metadata["tracks"], movieBytes=metadata["bytes"],
                  videoDurationSeconds=video["duration"], audioDurationSeconds=audio["duration"],
                  containerTailDifferenceSeconds=audio["duration"] - video["duration"],
                  videoFrameClockDifferenceSeconds=duration_error, maximumVideoDurationRoundingSeconds=duration_tolerance,
                  maxAllowedAacPacketSeconds=1024 / 48000, nativeDecodedFrames=report["verifiedFrames"],
                  nativeDecodedAudioValues=report["verifiedAudioValues"], writtenAudioValues=report["audioValuesWritten"],
                  nativeAudioBoundaryDifferenceSeconds=abs(report["verifiedAudioValues"] - report["audioValuesWritten"]) / 96000,
                  initialPresentationStartSeconds=starts, initialCompositionOffsetSeconds=initial,
                  maximumPermittedInitialOffsetSeconds=1 / 30, maximumCumulativeClipClockDriftSeconds=largest_drift,
                  clips=rows, errors=errors,
                  scope="Container and native decoded timing checks. One video-frame initial composition offset and one AAC-packet tail rounding are permitted; cumulative per-clip clock drift must be zero. No subjective lip-sync or human-listening claim.")
    target = base / "av-timing-validation.json"
    target.write_text(json.dumps(result, indent=2) + "\n", encoding="utf-8")
    print(json.dumps({key: result[key] for key in ("passed", "videoDurationSeconds", "audioDurationSeconds", "containerTailDifferenceSeconds", "videoFrameClockDifferenceSeconds", "nativeAudioBoundaryDifferenceSeconds", "initialCompositionOffsetSeconds", "maximumCumulativeClipClockDriftSeconds", "errors")}, indent=2))
    if errors:
        raise SystemExit(1)


if __name__ == "__main__":
    main()
