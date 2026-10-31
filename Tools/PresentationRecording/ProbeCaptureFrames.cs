// External read-only video probe. Native decoder, exact zero-based source frames.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Unity.Collections;
using UnityEditor.Media;
using UnityEngine;
public static class ProbeCaptureFrames
{
    public static string Execute(string path, string frames)
    {
        var requested = new HashSet<int>(frames.Split(',').Select(int.Parse));
        if (requested.Count == 0 || requested.Min() < 0 || requested.Max() >= 18000) throw new InvalidOperationException("Invalid requested source frame.");
        var decoderType = typeof(MediaEncoder).Assembly.GetType("UnityEditorInternal.Media.MediaDecoder", true);
        var decoder = Activator.CreateInstance(decoderType, new object[] { path });
        var nextFrame = decoderType.GetMethod("GetNextFrame");
        var nextSamples = decoderType.GetMethod("GetNextSamples");
        var texture = new Texture2D(1920, 1080, TextureFormat.RGBA32, false);
        var samples = new NativeArray<float>(96000, Allocator.Persistent);
        var outputs = new List<string>();
        try
        {
            var frameArgs = new object[] { texture, default(MediaTime) };
            for (int frame = 0; frame <= requested.Max(); frame++)
            {
                if (!(bool)nextFrame.Invoke(decoder, frameArgs)) throw new InvalidOperationException("Video ended before requested frame " + frame);
                for (int i = 0; i < 100; i++) if ((int)nextSamples.Invoke(decoder, new object[] { (ushort)0, samples }) <= 0) break;
                if (requested.Contains(frame))
                {
                    string output = Path.ChangeExtension(path, null) + "_probe_" + frame.ToString("D4") + ".png";
                    File.WriteAllBytes(output, texture.EncodeToPNG()); outputs.Add(output);
                }
            }
        }
        finally { samples.Dispose(); ((IDisposable)decoder).Dispose(); UnityEngine.Object.DestroyImmediate(texture); }
        return string.Join("\n", outputs);
    }
}
