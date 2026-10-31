using System;
using System.IO;
using Unity.Collections;
using UnityEditor;
using UnityEditor.Media;
using UnityEngine;

// External edit-mode utility: encode a presentation chapter card, never game state.
public static class EncodeSectionTransition
{
    public static string Execute(string cardPath, string outputPath)
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
            throw new InvalidOperationException("Encode chapter graphics in Edit Mode only.");
        cardPath = Path.GetFullPath(cardPath);
        outputPath = Path.GetFullPath(outputPath);
        if (!File.Exists(cardPath)) throw new FileNotFoundException("Chapter card missing", cardPath);
        if (File.Exists(outputPath)) throw new InvalidOperationException("Refusing to overwrite an existing source video.");
        Directory.CreateDirectory(Path.GetDirectoryName(outputPath));
        const int width = 1920, height = 1080, frames = 108, fadeFrames = 12;
        var image = new Texture2D(2, 2, TextureFormat.RGBA32, false) { hideFlags = HideFlags.HideAndDontSave };
        var pixels = new NativeArray<byte>(width * height * 4, Allocator.Persistent);
        var silence = new NativeArray<float>(3200, Allocator.Persistent, NativeArrayOptions.ClearMemory);
        try
        {
            if (!image.LoadImage(File.ReadAllBytes(cardPath)) || image.width != width || image.height != height)
                throw new InvalidOperationException("Chapter card must be exactly 1920x1080.");
            var source = image.GetPixels32();
            // Only one PNG texture upload. All animated frames are composed in CPU memory.
            using (var encoder = new MediaEncoder(outputPath,
                new VideoTrackEncoderAttributes(new H264EncoderAttributes {
                    gopSize = 60, numConsecutiveBFrames = 2, profile = VideoEncodingProfile.H264High
                }) { width = width, height = height, frameRate = new MediaRational(30),
                    includeAlpha = false, bitRateMode = VideoBitrateMode.High, targetBitRate = 10000000 },
                new AudioTrackAttributes { channelCount = 2, sampleRate = new MediaRational(48000), language = "en" }))
            {
                for (int frame = 0; frame < frames; frame++)
                {
                    double edge = Math.Min(1.0, Math.Min(frame / (double)fadeFrames, (frames - 1 - frame) / (double)fadeFrames));
                    double opacity = edge * edge * (3.0 - 2.0 * edge);
                    for (int p = 0; p < source.Length; p++)
                    {
                        int offset = p * 4;
                        pixels[offset] = (byte)Math.Round(44 + (source[p].r - 44) * opacity);
                        pixels[offset + 1] = (byte)Math.Round(52 + (source[p].g - 52) * opacity);
                        pixels[offset + 2] = (byte)Math.Round(66 + (source[p].b - 66) * opacity);
                        pixels[offset + 3] = 255;
                    }
                    if (!encoder.AddFrame(width, height, 0, TextureFormat.RGBA32, pixels))
                        throw new InvalidOperationException("Native encoder rejected transition frame " + frame);
                    if (!encoder.AddSamples(silence))
                        throw new InvalidOperationException("Native encoder rejected silent samples at frame " + frame);
                }
            }
            return "Encoded 108 silent 30fps source frames with 12-frame CPU fade edges: " + outputPath;
        }
        finally
        {
            silence.Dispose();
            pixels.Dispose();
            UnityEngine.Object.DestroyImmediate(image);
        }
    }
}
