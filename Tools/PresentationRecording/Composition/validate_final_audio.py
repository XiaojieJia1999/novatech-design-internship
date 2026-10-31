"""Final speed, voice attenuation, edit-boundary and native-audio QA.

Reads the actual native composition report and creates a readable Chinese
summary plus JSON evidence. It does not open Unity or claim a listening review.
"""
from __future__ import annotations

import argparse
import datetime as dt
import json
import math
from pathlib import Path
import subprocess
import sys


def db(ratio: float) -> float | None:
    return 20 * math.log10(ratio) if ratio > 0 else None


def duration(seconds: float) -> str:
    return f"{int(seconds) // 60}:{seconds % 60:05.2f}"


def main() -> None:
    parser = argparse.ArgumentParser()
    parser.add_argument("directory", type=Path)
    parser.add_argument("--max-seconds", type=float, default=300)
    args = parser.parse_args()
    directory = args.directory.resolve()
    manifest = json.loads((directory / "manifest.json").read_text(encoding="utf-8-sig"))
    report = json.loads((directory / "composition-report.json").read_text(encoding="utf-8-sig"))
    if report.get("status") != "completed":
        raise SystemExit("Native rendering and decoding must complete before final audio QA.")
    base_check = subprocess.run([sys.executable, str(Path(__file__).with_name("validate_music_mix.py")), str(directory)], check=False)
    audio_check = json.loads((directory / "audio-validation.json").read_text(encoding="utf-8-sig"))
    config = {clip["id"]: clip for clip in manifest["clips"]}
    speed = manifest.get("playbackSpeed", 1)
    source_gain = manifest.get("sourceAudioGain", 1)
    edge_seconds = manifest.get("sourceAudioFadeSeconds", 0)
    source_seconds = sum(((clip.get("trimEndFrame", 0) or clip["sourceFrameCount"]) - clip.get("trimStartFrame", 0)) / 30 for clip in manifest["clips"])
    failures = list(audio_check["failures"])
    if base_check.returncode and not failures:
        failures.append("Base native mix validation did not complete successfully")
    if report["durationSeconds"] > args.max_seconds:
        failures.append(f"Actual video exceeds {args.max_seconds:g} seconds")
    if report.get("playbackSpeed", 1) != speed or abs(report.get("sourceAudioGain", 1) - source_gain) > 1e-6:
        failures.append("Native report settings differ from the requested speed or voice gain")
    required = ("originalBoundaryJumpPeak", "adjustedBoundaryJumpPeak", "mixedBoundaryJumpPeak", "adjustedFirstSamplePeak", "adjustedLastSamplePeak")
    rows = []
    for index, clip in enumerate(report["clips"]):
        missing = [name for name in required if name not in clip]
        if missing:
            failures.append(f"{clip['id']}: missing native edge metrics: {', '.join(missing)}")
        original_rms, adjusted_rms = clip["sourceAudioRms"], clip["adjustedSourceAudioRms"]
        original_peak, adjusted_peak = clip["sourceAudioPeak"], clip["adjustedSourceAudioPeak"]
        gain = adjusted_rms / original_rms if original_rms > 1e-8 else None
        if adjusted_peak > original_peak * source_gain + 1e-7:
            failures.append(f"{clip['id']}: adjusted source peak exceeds the requested gain")
        if adjusted_rms > original_rms * source_gain + 1e-7:
            failures.append(f"{clip['id']}: adjusted source RMS exceeds the requested gain")
        if edge_seconds > 0:
            if clip.get("adjustedFirstSamplePeak", 1) > 1e-8 or clip.get("adjustedLastSamplePeak", 1) > 1e-8:
                failures.append(f"{clip['id']}: source clip edge did not reach zero after the fade")
            if clip.get("adjustedBoundaryJumpPeak", 1) > 1e-8:
                failures.append(f"{clip['id']}: recorded-audio jump remains at the cut")
        if clip.get("adjustedBoundaryJumpPeak", 0) > clip.get("originalBoundaryJumpPeak", 0) * source_gain + 1e-7:
            failures.append(f"{clip['id']}: clip-boundary jump increased after adjustment")
        source = config[clip["id"]]
        source_frames = (source.get("trimEndFrame", 0) or source["sourceFrameCount"]) - source.get("trimStartFrame", 0)
        rows.append({
            "id": clip["id"], "sourcePath": clip["path"], "sourceSeconds": source_frames / 30,
            "outputSeconds": clip["keptFrames"] / 30, "expectedOutputFrames": math.ceil(source_frames / speed),
            "actualOutputFrames": clip["keptFrames"], "originalRms": original_rms,
            "adjustedRms": adjusted_rms, "effectiveRmsGain": gain,
            "effectiveRmsChangeDb": db(gain) if gain is not None else None,
            "originalPeak": original_peak, "adjustedPeak": adjusted_peak,
            "musicRms": clip["addedMusicRms"], "mixedPeak": clip["mixedAudioPeak"],
            "musicRelativeToAdjustedSourceDb": db(clip["addedMusicRms"] / adjusted_rms) if adjusted_rms > 1e-8 else None,
            **{name: clip.get(name) for name in required},
        })
    warnings = list(report.get("warnings") or [])
    if warnings:
        failures.append("Native composition reported warnings; resolve or document each one before delivery")
    result = {
        "checkedUtc": dt.datetime.now(dt.timezone.utc).isoformat(), "passed": not failures,
        "output": report["output"], "speedAlreadyBakedIntoVideo": speed,
        "sourceSeconds": source_seconds, "actualOutputSeconds": report["durationSeconds"],
        "maximumAllowedSeconds": args.max_seconds, "decodedFrames": report["verifiedFrames"],
        "writtenAudioValues": report["audioValuesWritten"], "decodedAudioValues": report["verifiedAudioValues"],
        "aacBoundaryDifference": audio_check["aacBoundaryDifference"],
        "sourceAudioGain": source_gain, "sourceGainDb": db(source_gain), "clipEdgeFadeSeconds": edge_seconds,
        "backgroundMusicGain": manifest.get("backgroundMusicGain"), "backgroundMusicTempo": "original, on output sample clock",
        "duckDetector": "unattenuated time-compressed source before gain and fades",
        "maximumOriginalCutJump": report.get("originalBoundaryJumpPeak"),
        "maximumAdjustedCutJump": report.get("adjustedBoundaryJumpPeak"),
        "maximumMixedCutJump": report.get("mixedBoundaryJumpPeak"),
        "decodedMixPeak": report["verifiedAudioPeak"], "decodedMixRms": report["verifiedAudioRms"],
        "limiterValues": report["musicLimitedValues"], "clips": rows,
        "nativeWarnings": warnings, "failures": failures,
        "scope": "Native frame/sample verification, measured source attenuation and sample jumps at edits. No human listening claim; a within-clip voice entry or artistic pacing can still feel abrupt.",
    }
    json_path = directory / "final-audio-qa.json"
    json_path.write_text(json.dumps(result, ensure_ascii=False, indent=2) + "\n", encoding="utf-8")
    lines = [
        "最终视频：速度与声音检查", "",
        "结果：" + ("通过" if result["passed"] else "未通过，请先处理下列问题"),
        f"素材总长 {duration(source_seconds)} → 文件实际时长 {duration(report['durationSeconds'])}。",
        f"{speed:g} 倍速已写入视频，播放器按 1 倍速播放即可；上限 {duration(args.max_seconds)}。",
        f"完整解码 {report['verifiedFrames']:,} 帧；写入 {report['audioValuesWritten']:,} 个双声道浮点值；AAC 尾部差 {audio_check['aacBoundaryDifference']:,}，允许 4,096。",
        f"原录音音量系数 {source_gain:g}（{db(source_gain):.2f} dB）；每段首尾 {edge_seconds * 1000:g} ms 平滑淡入淡出。" if source_gain > 0 else "原录音静音。",
        f"背景音乐系数 {manifest.get('backgroundMusicGain', 0):g}，保持原始节奏；人声检测在原录音降音量前完成。",
        f"剪接处原录音最大相邻采样跳变：{report.get('originalBoundaryJumpPeak', float('nan')):.6f} → {report.get('adjustedBoundaryJumpPeak', float('nan')):.6f}。",
        f"最终 AAC 峰值 {report['verifiedAudioPeak']:.6f}；触发限幅 {report['musicLimitedValues']} 次。", "",
        "逐段测量（原录音包括人声和游戏音效；RMS 原值是在保留音高加速后、降低音量前测得）：",
        "片段 | 原时长→输出时长 | RMS 原→降低后 | 有效变化 | 峰值 原→降低后 | BGM RMS | 剪接跳变 原→降低后",
    ]
    for row in rows:
        change = f"{row['effectiveRmsChangeDb']:.2f} dB" if row["effectiveRmsChangeDb"] is not None else "原录音无声"
        cut_before = row.get("originalBoundaryJumpPeak") or 0
        cut_after = row.get("adjustedBoundaryJumpPeak") or 0
        lines.append(f"{row['id']} | {row['sourceSeconds']:.2f}→{row['outputSeconds']:.2f}s | {row['originalRms']:.6f}→{row['adjustedRms']:.6f} | {change} | {row['originalPeak']:.6f}→{row['adjustedPeak']:.6f} | {row['musicRms']:.6f} | {cut_before:.6f}→{cut_after:.6f}")
    if failures:
        lines += ["", "需要处理：", *["- " + failure for failure in failures]]
    lines += ["", "范围：以上为实际编码、完整解码及数值检查，没有声称经过人工试听。剪接淡化减少硬切跳变，但片段内部人声的进入、语气和整体节奏仍需主观听感判断。"]
    text_path = directory / "final-audio-qa.txt"
    text_path.write_text("\n".join(lines) + "\n", encoding="utf-8-sig")
    print(json.dumps({"passed": result["passed"], "summary": str(text_path), "evidence": str(json_path), "failures": failures}, ensure_ascii=False))
    if failures:
        raise SystemExit(1)


if __name__ == "__main__":
    main()
