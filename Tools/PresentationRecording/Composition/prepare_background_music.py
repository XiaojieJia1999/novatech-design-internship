"""Prepare the project's existing music as a seamless, quiet presentation bed.

Uses only the existing WAV, NumPy, and Python standard library. It does not
download music, modify Unity assets, or change the game's audio settings.
The native compositor performs the final sample-clock mix and voice ducking.
"""
from __future__ import annotations

import argparse
import hashlib
import json
from pathlib import Path
import wave

import numpy as np

ROOT = Path(__file__).resolve().parents[3]
RATE = 48000
SOURCE = ROOT / "Assets/Cosy Memories/Cosy Memories - 441-16.wav"


def write_wave(path: Path, samples: np.ndarray):
    pcm = np.round(np.clip(samples, -1, 32767 / 32768) * 32768).astype("<i2")
    with wave.open(str(path), "wb") as writer:
        writer.setnchannels(2)
        writer.setsampwidth(2)
        writer.setframerate(RATE)
        writer.writeframes(pcm.tobytes())


def main():
    parser = argparse.ArgumentParser()
    parser.add_argument("output", type=Path)
    args = parser.parse_args()
    directory = args.output.resolve()
    audio_dir = directory / "audio"
    audio_dir.mkdir(parents=True, exist_ok=True)
    with wave.open(str(SOURCE), "rb") as reader:
        if reader.getnchannels() != 2 or reader.getsampwidth() != 2:
            raise ValueError("Expected the project's stereo PCM16 music source")
        source_rate = reader.getframerate()
        original = np.frombuffer(reader.readframes(reader.getnframes()), dtype="<i2").reshape(-1, 2).astype(np.float32) / 32768
    frame_count = round(len(original) * RATE / source_rate)
    source_positions = np.arange(len(original), dtype=np.float64)
    output_positions = np.arange(frame_count, dtype=np.float64) * source_rate / RATE
    resampled = np.empty((frame_count, 2), dtype=np.float32)
    for channel in range(2):
        resampled[:, channel] = np.interp(output_positions, source_positions, original[:, channel])
    source_rms = float(np.sqrt(np.mean(original.astype(np.float64) ** 2)))
    source_peak = float(np.abs(original).max())
    del source_positions, output_positions, original

    # Eight seconds overlap the natural fade-out and fade-in. Starting the loop
    # after the overlap preserves sample continuity at both joins. The compositor
    # supplies the overall fade-in, so starting inside the music is intentional.
    crossfade = 8 * RATE
    angle = np.arange(crossfade, dtype=np.float64) / crossfade * np.pi / 2
    overlap = resampled[-crossfade:] * np.cos(angle)[:, None] + resampled[:crossfade] * np.sin(angle)[:, None]
    loop = np.concatenate((resampled[crossfade:-crossfade], overlap)).astype(np.float32)
    del resampled, overlap, angle
    rms = float(np.sqrt(np.mean(loop.astype(np.float64) ** 2)))
    peak = float(np.abs(loop).max())
    normalization = min(.10 / rms, .90 / peak)
    loop *= normalization
    target = audio_dir / "Cosy_Memories_presentation_loop_48k.wav"
    write_wave(target, loop)
    # A quiet audition file makes the new bed inspectable without opening Unity.
    audition = loop[:20 * RATE].copy() * .14
    ramp = np.minimum(1, np.arange(len(audition)) / (RATE * 2))
    ramp *= np.minimum(1, (len(audition) - 1 - np.arange(len(audition))) / (RATE * 2))
    audition *= ramp[:, None]
    write_wave(audio_dir / "background_music_audition_20s.wav", audition)
    boundary_jump = float(np.max(np.abs(loop[0] - loop[-1])))
    report = dict(source=str(SOURCE), sourceSha256=hashlib.sha256(SOURCE.read_bytes()).hexdigest(),
                  sourceDescription="Existing project background-music asset; no external music downloaded.",
                  sourceSeconds=139.2, sourceSampleRate=source_rate, sourceRms=source_rms, sourcePeak=source_peak,
                  output=str(target), sampleRate=RATE, channels=2, bits=16, loopFrames=len(loop),
                  loopSeconds=len(loop) / RATE, equalPowerCrossfadeSeconds=8,
                  normalizationGain=normalization, loopRms=float(np.sqrt(np.mean(loop.astype(np.float64) ** 2))),
                  loopPeak=float(np.abs(loop).max()), loopBoundarySampleDifference=boundary_jump,
                  defaultAddedRmsBeforeDucking=float(np.sqrt(np.mean(loop.astype(np.float64) ** 2))) * .14,
                  gameAudioPreserved=True)
    settings = dict(manifest=dict(backgroundMusicPath=str(target), backgroundMusicGain=.14,
                                 backgroundMusicDuckGain=.22, backgroundMusicDuckThreshold=.004,
                                 backgroundMusicFadeSeconds=2),
                    clipMusicGain={**{name: 1 for name in (
                        "G2_story", "G5_flexible_choice",
                        "G8_badge_review", "G9_new_day", "G10_certificate", "G11_transcript")},
                        **{name: 1 for name in ("G1_purpose", "G3_guide", "G4_navigation", "G6_reminder", "G6b_next_task", "G7_pause_resume", "G12_scoring_guide",
                        "L1_pid_temperature", "L2_multiple_choice", "L3_matching", "L4_sequence", "L5_assembly",
                        "L6_feedback_correction", "L7_adaptive_questions", "L8b_targeted_review", "L8a_progress_report",
                        "L9_requirements", "L10_diagnosis", "L11_learning_outcome")}},
                    note="Native source-window audits found digital-silence gaps in all game clips: enable the same quiet theme throughout the presentation and duck it under recorded speech/audio.")
    (directory / "music-settings.json").write_text(json.dumps(settings, indent=2) + "\n", encoding="utf-8")
    (audio_dir / "music-preparation-report.json").write_text(json.dumps(report, indent=2) + "\n", encoding="utf-8")
    print(json.dumps(report))


if __name__ == "__main__":
    main()

