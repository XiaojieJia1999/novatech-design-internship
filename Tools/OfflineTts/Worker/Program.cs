// SPDX-License-Identifier: GPL-3.0-or-later
// Standalone IPC worker. The Unity game does not load or link its native libraries.
using System.Diagnostics;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using SherpaOnnx;

internal static class Program
{
    private const string LegacyModelVersion = "kokoro-int8-v1.0-en-1";

    private sealed class Request
    {
        public string id { get; set; }
        public string text { get; set; }
        public int speakerId { get; set; } = 3;
        public float speed { get; set; } = 1f;
    }

    private static void Write(object value) => Console.WriteLine(JsonSerializer.Serialize(value));

    public static int Main(string[] args)
    {
        Console.InputEncoding = Encoding.UTF8;
        Console.OutputEncoding = new UTF8Encoding(false);
        // A parent crash must not leave a model process consuming memory indefinitely.
        if (args.Length < 3) return 2;
        string modelDirectory = Path.GetFullPath(args[0]);
        string cacheDirectory = Path.GetFullPath(args[1]);
        int parentId = int.Parse(args[2]);
        bool bake = args.Length > 3 && args[3] == "--bake";
        using var lifetime = new Timer(_ =>
        {
            try { if (Process.GetProcessById(parentId).HasExited) Environment.Exit(0); }
            catch (ArgumentException) { Environment.Exit(0); }
        }, null, 5000, 5000);

        try
        {
            Directory.CreateDirectory(cacheDirectory);
            // Native model paths stay ASCII even when the game folder contains Unicode.
            Directory.SetCurrentDirectory(modelDirectory);
            var config = new OfflineTtsConfig();
            config.Model.Kokoro.Model = "model.int8.onnx";
            config.Model.Kokoro.Voices = "voices.bin";
            config.Model.Kokoro.Tokens = "tokens.txt";
            config.Model.Kokoro.DataDir = "espeak-ng-data";
            config.Model.Kokoro.Lexicon = "lexicon-us-en.txt";
            config.Model.Kokoro.Lang = "en-us";
            config.Model.NumThreads = Math.Clamp(Environment.ProcessorCount / 2, 1, 2);
            config.Model.Provider = "cpu";
            config.MaxNumSentences = 1;
            using var tts = new OfflineTts(config);
            if (tts.SampleRate <= 0 || tts.NumSpeakers < 28)
                throw new InvalidOperationException("Kokoro could not load the bundled model.");
            Write(new { ready = true, sampleRate = tts.SampleRate, speakers = tts.NumSpeakers });

            string line;
            while ((line = Console.ReadLine()) != null)
            {
                Request request = null;
                try
                {
                    request = JsonSerializer.Deserialize<Request>(line);
                    if (request == null || string.IsNullOrWhiteSpace(request.text) || request.text.Length > 8000)
                        throw new InvalidOperationException("Speech text is empty or exceeds 8000 characters.");
                    if (request.speakerId < 0 || request.speakerId >= 28)
                        throw new InvalidOperationException("Select an English Kokoro voice (0-27).");
                    if (!float.IsFinite(request.speed) || request.speed < 0.5f || request.speed > 2f)
                        throw new InvalidOperationException("Speech speed must be between 0.5 and 2.");

                    var watch = Stopwatch.StartNew();
                    string key = KokoroCacheKey.Compute(request.text, request.speakerId, request.speed);
                    string path = Path.Combine(cacheDirectory, key + ".wav");
                    bool cached = ValidWave(path);
                    if (!cached)
                    {
                        string legacyKey = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(
                            LegacyModelVersion + "|" + JsonSerializer.Serialize(new { request.text, request.speakerId, request.speed }))));
                        string legacyPath = Path.Combine(cacheDirectory, legacyKey + ".wav");
                        if (ValidWave(legacyPath)) { File.Copy(legacyPath, path, true); cached = true; }
                    }
                    if (!cached)
                    {
                        OfflineTtsGeneratedAudio audio = tts.Generate(request.text, request.speed, request.speakerId);
                        try
                        {
                            if (audio.Handle == IntPtr.Zero || audio.NumSamples <= 0)
                                throw new InvalidOperationException("Kokoro returned no audio.");
                            string temporary = path + ".tmp";
                            WriteWave(temporary, audio.Samples, audio.SampleRate);
                            File.Move(temporary, path, true);
                        }
                        finally { audio.Dispose(); }
                    }
                    File.SetLastWriteTimeUtc(path, DateTime.UtcNow);
                    Write(new { id = request.id, ok = true, file = path, cached, elapsedMs = watch.ElapsedMilliseconds });
                    if (!bake) PruneCache(cacheDirectory, path);
                }
                catch (Exception exception)
                {
                    Write(new { id = request?.id, ok = false, error = exception.Message });
                }
            }
            return 0;
        }
        catch (Exception exception)
        {
            Write(new { ready = false, error = exception.Message });
            return 1;
        }
    }

    private static void WriteWave(string path, float[] samples, int sampleRate)
    {
        using var writer = new BinaryWriter(File.Create(path));
        writer.Write(Encoding.ASCII.GetBytes("RIFF"));
        writer.Write(36 + samples.Length * 2);
        writer.Write(Encoding.ASCII.GetBytes("WAVEfmt "));
        writer.Write(16);
        writer.Write((short)1);
        writer.Write((short)1);
        writer.Write(sampleRate);
        writer.Write(sampleRate * 2);
        writer.Write((short)2);
        writer.Write((short)16);
        writer.Write(Encoding.ASCII.GetBytes("data"));
        writer.Write(samples.Length * 2);
        foreach (float sample in samples) writer.Write((short)(Math.Clamp(sample, -1f, 1f) * short.MaxValue));
    }

    private static bool ValidWave(string path) => File.Exists(path) && KokoroCacheKey.IsWave(File.ReadAllBytes(path));

    private static void PruneCache(string directory, string currentFile)
    {
        try
        {
            FileInfo[] files = new DirectoryInfo(directory).GetFiles("*.wav");
            long size = files.Sum(file => file.Length);
            foreach (FileInfo file in files.OrderBy(file => file.LastWriteTimeUtc))
            {
                if (size <= 512L * 1024 * 1024) break;
                if (file.FullName == currentFile) continue;
                long length = file.Length;
                file.Delete();
                size -= length;
            }
        }
        catch (IOException) { }
        catch (UnauthorizedAccessException) { }
    }
}
