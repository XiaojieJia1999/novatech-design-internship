using System;
using System.IO;
using System.Reflection;
using Unity.Collections;
using UnityEditor;
using UnityEditor.Media;
using UnityEngine;

public static class ValidatePresentationCapture
{
    public static string Execute()
    {
        string path = SessionState.GetString("NovaTech.PresentationRecording.output", "");
        return ExecuteFile(path);
    }

    // Validate an existing take without changing the current Recorder output.
    public static string ExecuteFile(string path)
    {
        if (!File.Exists(path)) throw new FileNotFoundException("No recorded file", path);
        var type = typeof(MediaEncoder).Assembly.GetType("UnityEditorInternal.Media.MediaDecoder", true);
        var getFrame = type.GetMethod("GetNextFrame");
        var getSamples = type.GetMethod("GetNextSamples");
        var result = new Report { file = path, bytes = new FileInfo(path).Length };
        object decoder = Activator.CreateInstance(type, new object[] {path});
        var texture = new Texture2D(1920, 1080, TextureFormat.RGBA32, false);
        var samples = new NativeArray<float>(96000, Allocator.Persistent);
        double sum = 0;
        long measured = 0;
        float peak = 0;
        try {
            var args = new object[] {texture, default(MediaTime)};
            int frames = 0;
            while (frames < 1000 && (bool)getFrame.Invoke(decoder, args)) {
                if (frames == 0 || frames == 225 || frames == 448 || frames == 449) {
                    string imagePath = Path.ChangeExtension(path, null) + "_frame_" + frames.ToString("D3") + ".png";
                    File.WriteAllBytes(imagePath, texture.EncodeToPNG());
                }
                ReadAudio(decoder, getSamples, samples, ref sum, ref measured, ref peak);
                frames++;
            }
            ReadAudio(decoder, getSamples, samples, ref sum, ref measured, ref peak);
            result.decodedFrames = frames;
            File.WriteAllBytes(Path.ChangeExtension(path, null) + "_last.png", texture.EncodeToPNG());
            result.width = texture.width;
            result.height = texture.height;
            result.audioValues = measured;
            result.audioPeak = peak;
            result.audioRms = measured == 0 ? 0 : Math.Sqrt(sum / measured);
        } finally {
            samples.Dispose();
            ((IDisposable)decoder).Dispose();
            UnityEngine.Object.DestroyImmediate(texture);
        }
        string json = JsonUtility.ToJson(result, true);
        File.WriteAllText(Path.ChangeExtension(path, ".validation.json"), json);
        return json;
    }

    static void ReadAudio(object decoder, MethodInfo method, NativeArray<float> samples,
        ref double sum, ref long measured, ref float peak)
    {
        // Native decoder demultiplexes packets while advancing video frames.
        for (int chunk = 0; chunk < 100; chunk++) {
            int count = (int)method.Invoke(decoder, new object[] {(ushort)0, samples});
            if (count <= 0) break;
            int values = Math.Min(count, samples.Length);
            for (int i = 0; i < values; i++) {
                float sample = samples[i];
                peak = Mathf.Max(peak, Mathf.Abs(sample));
                sum += sample * sample;
            }
            measured += values;
        }
    }

    [Serializable] class Report {
        public string file;
        public long bytes;
        public int decodedFrames;
        public int width;
        public int height;
        public long audioValues;
        public float audioPeak;
        public double audioRms;
    }
}
