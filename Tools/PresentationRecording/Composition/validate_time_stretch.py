"""Exercise the production pure-C# WSOLA without opening or changing Unity.

Uses PowerShell's C# compiler and NumPy already present in the local runtime.
Writes inspectable PCM trials and a numeric report, not a listening verdict.
"""
from __future__ import annotations

import argparse
import json
from pathlib import Path
import subprocess
import wave

import numpy as np


def main() -> None:
    parser = argparse.ArgumentParser()
    parser.add_argument("output_directory", type=Path)
    args = parser.parse_args()
    out = args.output_directory.resolve()
    out.mkdir(parents=True, exist_ok=True)
    source = (Path(__file__).parent.parent / "ComposePresentation.cs").read_text(encoding="utf-8-sig")
    pure = source.split("// BEGIN PURE PCM TIME STRETCH", 1)[1].split("// END PURE PCM TIME STRETCH", 1)[0]
    wrapper = r'''
using System;
using System.IO;
public static class ProductionAudioValidation {
PURE_CODE
    public static void Run(string directory) {
        foreach (double frequency in new double[] {220, 440, 880}) {
            var input = new float[48000 * 4 * 2];
            for (int i = 0; i < input.Length / 2; i++) {
                input[i * 2] = (float)(.4 * Math.Sin(2 * Math.PI * frequency * i / 48000));
                input[i * 2 + 1] = -input[i * 2] * .75f;
            }
            Write(Path.Combine(directory, "tone_" + frequency + ".f32"),
                PitchPreservingAudio.Compress(input, 1.5, 80 * 3200));
        }
        Write(Path.Combine(directory, "silence.f32"),
            PitchPreservingAudio.Compress(new float[48000 * 4 * 2], 1.5, 80 * 3200));
        var impulse = new float[48000 * 4 * 2];
        for (int i = 0; i < 480; i++) {
            int frame = 48000 * 2 + i;
            impulse[frame * 2] = impulse[frame * 2 + 1] = (float)(.4 * Math.Sin(2 * Math.PI * 440 * i / 48000));
        }
        Write(Path.Combine(directory, "transient.f32"),
            PitchPreservingAudio.Compress(impulse, 1.5, 80 * 3200));
        // The 1x path is exact and remains backward compatible.
        Write(Path.Combine(directory, "identity.f32"),
            PitchPreservingAudio.Compress(impulse, 1, impulse.Length));
        Write(Path.Combine(directory, "identity-source.f32"), impulse);
    }
    static void Write(string path, float[] values) {
        using (var stream = File.Create(path)) using (var writer = new BinaryWriter(stream))
            foreach (float value in values) writer.Write(value);
    }
}
'''.replace("PURE_CODE", pure)
    cs = out / "production-audio-validation.cs"
    cs.write_text(wrapper, encoding="utf-8")
    def literal(value: Path) -> str:
        return "'" + str(value).replace("'", "''") + "'"
    subprocess.run(
        ["powershell", "-NoProfile", "-Command", f"Add-Type -Path {literal(cs)}; [ProductionAudioValidation]::Run({literal(out)})"],
        check=True,
    )
    tones = []
    for frequency in (220, 440, 880):
        pcm = np.fromfile(out / f"tone_{frequency}.f32", dtype="<f4").reshape(-1, 2)
        center = pcm[4800:-4800, 0]
        transform = np.fft.rfft(center * np.hanning(len(center)), n=2**20)
        measured = float(np.argmax(np.abs(transform)) * 48000 / 2**20)
        channel_error = float(np.max(np.abs(pcm[:, 1] + pcm[:, 0] * .75)))
        assert len(pcm) == 128000
        assert abs(measured - frequency) / frequency < .005
        assert channel_error < 1e-6
        assert np.max(np.abs(pcm)) <= .401
        tones.append({"input_hz": frequency, "output_hz": measured, "stereo_coherence_max_error": channel_error, "frames": len(pcm)})
        with wave.open(str(out / f"tone_{frequency}_1.5x.wav"), "wb") as handle:
            handle.setnchannels(2)
            handle.setsampwidth(2)
            handle.setframerate(48000)
            handle.writeframes(np.round(pcm * 32767).astype("<i2").tobytes())
    silence = np.fromfile(out / "silence.f32", dtype="<f4")
    assert not np.any(silence)
    identity = np.fromfile(out / "identity.f32", dtype="<f4")
    assert np.array_equal(identity, np.fromfile(out / "identity-source.f32", dtype="<f4"))
    transient = np.fromfile(out / "transient.f32", dtype="<f4").reshape(-1, 2)
    positions = np.flatnonzero(np.abs(transient[:, 0]) > .001)
    assert len(positions) > 0
    transient_start = float(positions[0] / 48000)
    assert abs(transient_start - 2 / 1.5) < .04
    result = {
        "algorithm": "production C# stereo WSOLA extracted verbatim from ComposePresentation.cs",
        "speed": 1.5, "source_seconds": 4, "output_seconds": 128000 / 48000,
        "output_video_frames_at_30fps": 80, "output_stereo_values": 256000,
        "tones": tones, "silence_preserved": True, "identity_at_1x_exact": True,
        "transient_expected_seconds": 2 / 1.5, "transient_actual_seconds": transient_start,
        "passed": True, "note": "Numeric timing/pitch/channel checks; does not claim human listening or native MP4 validation.",
    }
    (out / "time-stretch-validation.json").write_text(json.dumps(result, indent=2) + "\n", encoding="utf-8")
    print(json.dumps(result, indent=2))


if __name__ == "__main__":
    main()
