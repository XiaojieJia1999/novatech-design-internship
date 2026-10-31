using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Text;
using System.Text.RegularExpressions;
using Unity.Collections;
using UnityEditor.Media;
using UnityEngine;

// Read-only source-audio audit. Run through Coplay outside Assets.
public static class InspectAudioWindows
{
    static readonly HashSet<string> Selected = new HashSet<string> {
        "G2_story", "G5_flexible_choice", "G8_badge_review", "G9_new_day", "G10_certificate", "G11_transcript"
    };
    public static string ExportTrialWav(string path)
    {
        string output = Path.ChangeExtension(path, ".audio-preview.wav");
        if (File.Exists(output)) return output;
        Type type = typeof(MediaEncoder).Assembly.GetType("UnityEditorInternal.Media.MediaDecoder", true);
        var getFrame = type.GetMethod("GetNextFrame"); var getSamples = type.GetMethod("GetNextSamples");
        object decoder = Activator.CreateInstance(type, new object[] {path});
        var texture = new Texture2D(1920, 1080, TextureFormat.RGBA32, false);
        var samples = new NativeArray<float>(96000, Allocator.Persistent);
        int frames = 0; uint bytes = 0;
        try {
            using (var stream = new FileStream(output, FileMode.CreateNew)) using (var writer = new BinaryWriter(stream)) {
                writer.Write(Encoding.ASCII.GetBytes("RIFF")); writer.Write((uint)0); writer.Write(Encoding.ASCII.GetBytes("WAVEfmt "));
                writer.Write((uint)16); writer.Write((ushort)1); writer.Write((ushort)2); writer.Write((uint)48000);
                writer.Write((uint)192000); writer.Write((ushort)4); writer.Write((ushort)16);
                writer.Write(Encoding.ASCII.GetBytes("data")); writer.Write((uint)0);
                var args = new object[] {texture, default(MediaTime)};
                bool found;
                do {
                    found = (bool)getFrame.Invoke(decoder, args);
                    if (found) frames++;
                    if (frames > 900) throw new InvalidOperationException("WAV export is limited to short trials up to 30 seconds");
                    for (int chunk = 0; chunk < 100; chunk++) {
                        int count = (int)getSamples.Invoke(decoder, new object[] {(ushort)0, samples});
                        if (count <= 0) break;
                        for (int i = 0; i < count; i++) writer.Write((short)Math.Round(Math.Max(-1, Math.Min(32767.0 / 32768, samples[i])) * 32768));
                        bytes += (uint)count * 2;
                    }
                } while (found);
                stream.Position = 4; writer.Write(bytes + 36); stream.Position = 40; writer.Write(bytes);
            }
        } finally {
            samples.Dispose(); ((IDisposable)decoder).Dispose(); UnityEngine.Object.DestroyImmediate(texture);
        }
        return output;
    }
    public static string InspectManifest(string manifestPath)
    {
        var result = new StringBuilder("{\"windowSeconds\":0.5,\"clips\":[");
        bool comma = false;
        foreach (Match block in Regex.Matches(File.ReadAllText(manifestPath), @"\{[^{}]*\}")) {
            string id = Field(block.Value, "id");
            if (!Selected.Contains(id)) continue;
            string path = Field(block.Value, "path");
            if (!Path.IsPathRooted(path)) path = Path.Combine(Path.GetDirectoryName(manifestPath), path);
            if (comma) result.Append(',');
            result.Append(Inspect(id, path)); comma = true;
        }
        result.Append("]}");
        string output = Path.Combine(Path.GetDirectoryName(manifestPath), "audio-source-audit.json");
        File.WriteAllText(output, result.ToString());
        return output + "\n" + result;
    }
    static string Field(string text, string field)
    {
        var match = Regex.Match(text, "\\\"" + field + "\\\"\\s*:\\s*\\\"(?<value>(?:\\\\.|[^\\\"])*)\\\"");
        if (!match.Success) return "";
        return Regex.Unescape(match.Groups["value"].Value);
    }
    static string Inspect(string id, string path)
    {
        Type type = typeof(MediaEncoder).Assembly.GetType("UnityEditorInternal.Media.MediaDecoder", true);
        MethodInfo getFrame = type.GetMethod("GetNextFrame"), getSamples = type.GetMethod("GetNextSamples");
        object decoder = Activator.CreateInstance(type, new object[] {path});
        var texture = new Texture2D(1920, 1080, TextureFormat.RGBA32, false);
        var samples = new NativeArray<float>(96000, Allocator.Persistent);
        var windows = new List<double>(); var peaks = new List<double>();
        double sum = 0, peak = 0; int count = 0, frames = 0; long values = 0;
        try {
            var args = new object[] {texture, default(MediaTime)};
            bool found;
            do {
                found = (bool)getFrame.Invoke(decoder, args);
                if (found) frames++;
                for (int chunk = 0; chunk < 100; chunk++) {
                    int length = (int)getSamples.Invoke(decoder, new object[] {(ushort)0, samples});
                    if (length <= 0) break;
                    if (length > samples.Length) throw new InvalidOperationException("Invalid decoded audio length");
                    for (int i = 0; i < length; i++) {
                        double value = samples[i]; sum += value * value; peak = Math.Max(peak, Math.Abs(value)); count++; values++;
                        if (count == 48000) { windows.Add(Math.Sqrt(sum / count)); peaks.Add(peak); sum = peak = 0; count = 0; }
                    }
                }
                if (frames > 3600) throw new InvalidOperationException("Source exceeds this short-audit duration");
            } while (found);
            if (count > 0) { windows.Add(Math.Sqrt(sum / count)); peaks.Add(peak); }
        } finally {
            samples.Dispose(); ((IDisposable)decoder).Dispose(); UnityEngine.Object.DestroyImmediate(texture);
        }
        var output = new StringBuilder("{\"id\":").Append(Quote(id)).Append(",\"path\":").Append(Quote(path))
            .Append(",\"decodedFrames\":").Append(frames).Append(",\"audioValues\":").Append(values).Append(",\"rms\":[");
        for (int i = 0; i < windows.Count; i++) { if (i > 0) output.Append(','); output.Append(windows[i].ToString("R", System.Globalization.CultureInfo.InvariantCulture)); }
        output.Append("],\"peak\":[");
        for (int i = 0; i < peaks.Count; i++) { if (i > 0) output.Append(','); output.Append(peaks[i].ToString("R", System.Globalization.CultureInfo.InvariantCulture)); }
        return output.Append("]}").ToString();
    }
    static string Quote(string value) => "\"" + value.Replace("\\", "\\\\").Replace("\"", "\\\"") + "\"";
}
