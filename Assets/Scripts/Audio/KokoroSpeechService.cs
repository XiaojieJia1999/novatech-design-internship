using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.IO.Compression;
using System.Security.Cryptography;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using UnityEngine;

public static class KokoroSpeechService
{
    [Serializable]
    private sealed class Request { public string id; public string text; public int speakerId; public float speed; }
    [Serializable]
    private sealed class Response
    {
        public bool ready = false;
        public bool ok = false;
        public string id = null;
        public string file = null;
        public string error = null;
        public long elapsedMs = 0;
        public bool cached = false;
    }

    public sealed class SpeechResult
    {
        public byte[] Audio;
        public string Source;
        public long QueueMs;
        public long StartupMs;
        public long GenerationMs;
        public long TotalMs;
    }

    public sealed class SpeechRequest
    {
        internal readonly TaskCompletionSource<SpeechResult> Completion = new TaskCompletionSource<SpeechResult>(TaskCreationOptions.RunContinuationsAsynchronously);
        internal KokoroSpeechPriority Priority;
        internal SharedSpeech Shared;
        public Task<SpeechResult> Task => Completion.Task;
        public void Promote()
        {
            SetPriority(KokoroSpeechPriority.CurrentLine);
        }
        public void Demote()
        {
            SetPriority(KokoroSpeechPriority.NextLine);
        }
        private void SetPriority(KokoroSpeechPriority priority)
        {
            lock (RequestLock) { Priority = priority; Shared?.UpdatePriority(); }
        }
    }

    internal sealed class SharedSpeech
    {
        internal string Key;
        internal readonly CancellationTokenSource Cancellation = new CancellationTokenSource();
        internal readonly List<SpeechRequest> Clients = new List<SpeechRequest>();
        internal KokoroSynthesisQueue<SpeechResult>.Ticket Ticket;
        internal KokoroSpeechPriority Priority
        {
            get
            {
                var priority = KokoroSpeechPriority.Room;
                foreach (var client in Clients) if (client.Priority < priority) priority = client.Priority;
                return priority;
            }
        }
        internal void UpdatePriority() => Ticket?.SetPriority(Priority);
    }

    private static readonly object RequestLock = new object();
    private static readonly Dictionary<string, SharedSpeech> Requests = new Dictionary<string, SharedSpeech>();
    private static readonly SemaphoreSlim Gate = new SemaphoreSlim(1, 1);
    private static readonly KokoroSynthesisQueue<SpeechResult> SynthesisQueue = new KokoroSynthesisQueue<SpeechResult>();
    private static readonly object ProcessLock = new object();
    private static Process worker;
    private static string executable;
    private static string runtimeArchive;
    private static string modelDirectory;
    private static string cacheDirectory;
    private static string bakedDirectory;
    private static int parentId;
    private static int generation;
    private static Task warmup;
    private static int workerStarts;
    public static int WorkerStarts => Volatile.Read(ref workerStarts);
    public static bool IsReady { get; private set; }
    public static string LastError { get; private set; }
    public static bool IsSupported => Application.platform == RuntimePlatform.WindowsPlayer
        || Application.platform == RuntimePlatform.WindowsEditor;

#if UNITY_EDITOR || DEVELOPMENT_BUILD
    private static string validationRoot;

    // The dedicated latency player can keep its generated files in its writable
    // test output. This hook is absent from normal release builds and cannot be
    // enabled in the Editor or under the game's production player identity.
    public static void SetValidationRoot(string path)
    {
        if (Application.isEditor || Application.companyName != "OfflineTtsValidation"
            || !Application.productName.StartsWith("KokoroLatency20261020_", StringComparison.Ordinal))
            throw new InvalidOperationException("Validation paths require the dedicated development test player.");
        string root = Path.GetFullPath(path);
        string allowed = Directory.GetParent(Path.GetDirectoryName(Application.dataPath)).FullName
            .TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar) + Path.DirectorySeparatorChar;
        if (!root.StartsWith(allowed, StringComparison.OrdinalIgnoreCase))
            throw new InvalidOperationException("Validation output must stay inside the test workspace.");
        lock (RequestLock)
            if (Requests.Count != 0 || IsReady)
                throw new InvalidOperationException("Set validation paths before requesting speech.");
        validationRoot = root;
    }
#endif

    // Capture Unity paths on the main thread; all process I/O and synthesis run off-thread.
    private static void Configure()
    {
        if (!IsSupported) throw new PlatformNotSupportedException("Offline Kokoro requires Windows x64.");
        string dataRoot = Application.persistentDataPath;
#if UNITY_EDITOR || DEVELOPMENT_BUILD
        if (!string.IsNullOrEmpty(validationRoot)) dataRoot = validationRoot;
#endif
        executable = Path.Combine(dataRoot, "TTS/Runtime-v1/KokoroWorker.exe");
        runtimeArchive = Path.Combine(Application.streamingAssetsPath, "TTS/Windows/KokoroRuntime.zip");
        modelDirectory = Path.Combine(Application.streamingAssetsPath, "TTS/Kokoro");
        cacheDirectory = Path.Combine(dataRoot, "TTS/Kokoro-v1");
        bakedDirectory = Path.Combine(Application.streamingAssetsPath, "TTS/Prebaked");
        parentId = Process.GetCurrentProcess().Id;
    }

    public static void WarmUp()
    {
        if (!IsSupported || IsReady || (warmup != null && !warmup.IsCompleted)) return;
        Configure();
        int version = generation;
        warmup = Task.Run(async () =>
        {
            await Gate.WaitAsync();
            try { if (version == generation) await EnsureWorker(version); }
            catch (Exception exception) { LastError = exception.Message; StopWorker(); }
            finally { Gate.Release(); }
        });
    }

    public static async Task<byte[]> Synthesize(string text, int speakerId, float speed, CancellationToken cancellation)
        => (await RequestSpeech(text, speakerId, speed, cancellation, true).Task).Audio;

    public static SpeechRequest RequestSpeech(string text, int speakerId, float speed, CancellationToken cancellation, bool foreground)
        => RequestSpeech(text, speakerId, speed, cancellation,
            foreground ? KokoroSpeechPriority.CurrentLine : KokoroSpeechPriority.NextLine);

    public static SpeechRequest RequestSpeech(string text, int speakerId, float speed, CancellationToken cancellation, KokoroSpeechPriority priority)
    {
        Configure();
        string id = Guid.NewGuid().ToString("N");
        string json = JsonUtility.ToJson(new Request { id = id, text = text, speakerId = speakerId, speed = speed });
        string key = KokoroCacheKey.Compute(text, speakerId, speed);
        var request = new SpeechRequest { Priority = priority };
        int version = generation;
        bool start;
        SharedSpeech shared;
        lock (RequestLock)
        {
            start = !Requests.TryGetValue(key, out shared);
            if (start) { shared = new SharedSpeech { Key = key }; Requests.Add(key, shared); }
            request.Shared = shared;
            shared.Clients.Add(request);
            shared.UpdatePriority();
        }
        _ = ObserveCancellation(request, cancellation);
        if (start) _ = ResolveSpeech(shared, key, id, json, version);
        return request;
    }

    private static async Task ObserveCancellation(SpeechRequest request, CancellationToken cancellation)
    {
        using (cancellation.Register(() =>
        {
            lock (RequestLock)
            {
                var shared = request.Shared;
                if (shared == null) return;
                shared.Clients.Remove(request);
                request.Shared = null;
                request.Completion.TrySetCanceled();
                if (shared.Clients.Count == 0)
                {
                    if (Requests.TryGetValue(shared.Key, out var current) && current == shared) Requests.Remove(shared.Key);
                    shared.Cancellation.Cancel();
                }
                else shared.UpdatePriority();
            }
        }))
        {
            try { await request.Task; }
            catch (Exception) { /* The caller observes the original completion. */ }
        }
    }

    private static async Task ResolveSpeech(SharedSpeech shared, string key, string id, string json, int version)
    {
        var watch = Stopwatch.StartNew();
        CancellationToken cancellation = shared.Cancellation.Token;
        SpeechResult result = null;
        Exception failure = null;
        try
        {
            cancellation.ThrowIfCancellationRequested();
            result = await Task.Run(() => ReadCached(key), cancellation);
            if (version != generation) throw new OperationCanceledException();
            cancellation.ThrowIfCancellationRequested();
            if (result == null)
            {
                var queued = Stopwatch.StartNew();
                lock (RequestLock)
                    shared.Ticket = SynthesisQueue.Enqueue(
                        () => GenerateSpeech(key, id, json, version, cancellation, queued), shared.Priority, cancellation);
                result = await shared.Ticket.Task;
            }
            cancellation.ThrowIfCancellationRequested();
            if (version != generation) throw new OperationCanceledException();
            result.TotalMs = watch.ElapsedMilliseconds;
            LastError = null;
        }
        catch (OperationCanceledException exception) { failure = exception; }
        catch (Exception exception) { LastError = exception.Message; failure = exception; }
        lock (RequestLock)
        {
            if (Requests.TryGetValue(key, out var current) && current == shared) Requests.Remove(key);
            foreach (var client in shared.Clients)
            {
                client.Shared = null;
                if (failure is OperationCanceledException) client.Completion.TrySetCanceled();
                else if (failure != null) client.Completion.TrySetException(failure);
                else client.Completion.TrySetResult(result);
            }
            shared.Clients.Clear();
            shared.Cancellation.Dispose();
        }
    }

    private static SpeechResult ReadCached(string key)
    {
        foreach (string directory in new[] { bakedDirectory, cacheDirectory })
        {
            string path = Path.Combine(directory, key + ".wav");
            try
            {
                if (!File.Exists(path)) continue;
                byte[] audio = File.ReadAllBytes(path);
                if (!KokoroCacheKey.IsWave(audio)) continue;
                if (directory == cacheDirectory)
                {
                    try { File.SetLastWriteTimeUtc(path, DateTime.UtcNow); }
                    catch (IOException) { }
                    catch (UnauthorizedAccessException) { }
                }
                return new SpeechResult { Audio = audio, Source = directory == bakedDirectory ? "bundled" : "disk" };
            }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }
        }
        return null;
    }

    private static async Task<SpeechResult> GenerateSpeech(string key, string id, string json, int version, CancellationToken cancellation, Stopwatch queued)
    {
        await Gate.WaitAsync(cancellation);
        try
        {
            if (version != generation) throw new OperationCanceledException();
            cancellation.ThrowIfCancellationRequested();
            // Another controller may have populated this cache while this request was queued.
            SpeechResult cached = ReadCached(key);
            if (cached != null) { cached.QueueMs = queued.ElapsedMilliseconds; return cached; }
            long queueMs = queued.ElapsedMilliseconds;
            var startup = Stopwatch.StartNew();
            await EnsureWorker(version);
            startup.Stop();
            cancellation.ThrowIfCancellationRequested();
            Process current = worker;
            // Windows console code pages must not alter punctuation before the worker hashes the text.
            byte[] requestBytes = Encoding.UTF8.GetBytes(json + "\n");
            await current.StandardInput.BaseStream.WriteAsync(requestBytes, 0, requestBytes.Length);
            await current.StandardInput.BaseStream.FlushAsync();
            // Finish reading active synthesis after cancellation so later responses stay aligned.
            Response result = await ReadResponse(current, 60000);
            cancellation.ThrowIfCancellationRequested();
            if (result.id != id || !result.ok) throw new IOException(result.error ?? "Offline speech failed.");
            string expected = Path.GetFullPath(Path.Combine(cacheDirectory, key + ".wav"));
            string path = Path.GetFullPath(result.file ?? string.Empty);
            if (!string.Equals(expected, path, StringComparison.OrdinalIgnoreCase))
                throw new IOException("Offline worker returned an invalid audio path.");
            byte[] audio = File.ReadAllBytes(path);
            if (!KokoroCacheKey.IsWave(audio)) throw new IOException("Offline worker returned invalid WAV audio.");
            return new SpeechResult { Audio = audio, Source = result.cached ? "worker-cache" : "generated",
                QueueMs = queueMs, StartupMs = startup.ElapsedMilliseconds, GenerationMs = result.elapsedMs };
        }
        catch (OperationCanceledException) { throw; }
        catch { StopWorker(); throw; }
        finally { Gate.Release(); }
    }

    private static async Task EnsureWorker(int version)
    {
        if (worker != null && !worker.HasExited && IsReady) return;
        PrepareRuntime();
        if (!File.Exists(executable)) throw new FileNotFoundException("The bundled Kokoro Windows runtime is missing.", executable);
        if (!File.Exists(Path.Combine(modelDirectory, "model.int8.onnx")))
            throw new FileNotFoundException("The bundled Kokoro model is missing.");
        var start = new ProcessStartInfo(executable)
        {
            Arguments = Quote(modelDirectory) + " " + Quote(cacheDirectory) + " " + parentId,
            WorkingDirectory = Path.GetDirectoryName(executable),
            UseShellExecute = false,
            CreateNoWindow = true,
            WindowStyle = ProcessWindowStyle.Hidden,
            RedirectStandardInput = true,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            StandardOutputEncoding = Encoding.UTF8,
            StandardErrorEncoding = Encoding.UTF8
        };
        Process current;
        lock (ProcessLock)
        {
            if (version != generation) throw new OperationCanceledException();
            StopWorker();
            current = new Process { StartInfo = start };
            current.ErrorDataReceived += (_, args) => { if (!string.IsNullOrWhiteSpace(args.Data)) LastError = args.Data; };
            current.Start();
            Interlocked.Increment(ref workerStarts);
            worker = current;
            current.BeginErrorReadLine();
        }
        Response ready = await ReadResponse(current, 90000);
        if (!ready.ready) throw new IOException(ready.error ?? LastError ?? "Offline model initialization failed.");
        if (version != generation || worker != current) throw new OperationCanceledException();
        IsReady = true;
        LastError = null;
    }

    private static void PrepareRuntime()
    {
        if (!File.Exists(runtimeArchive)) throw new FileNotFoundException("The bundled Kokoro runtime archive is missing.");
        string directory = Path.GetDirectoryName(executable);
        string signature;
        using (var sha = SHA256.Create())
        using (var stream = File.OpenRead(runtimeArchive))
            signature = BitConverter.ToString(sha.ComputeHash(stream));
        string stamp = Path.Combine(directory, "runtime.sha256");
        if (File.Exists(executable) && File.Exists(stamp) && File.ReadAllText(stamp) == signature) return;
        Directory.CreateDirectory(directory);
        string root = Path.GetFullPath(directory).TrimEnd(Path.DirectorySeparatorChar) + Path.DirectorySeparatorChar;
        using (ZipArchive archive = ZipFile.OpenRead(runtimeArchive))
        {
            foreach (ZipArchiveEntry entry in archive.Entries)
            {
                string path = Path.GetFullPath(Path.Combine(directory, entry.FullName));
                if (!path.StartsWith(root, StringComparison.OrdinalIgnoreCase)) throw new IOException("Invalid runtime archive path.");
                if (string.IsNullOrEmpty(entry.Name)) { Directory.CreateDirectory(path); continue; }
                Directory.CreateDirectory(Path.GetDirectoryName(path));
                entry.ExtractToFile(path, true);
            }
        }
        File.WriteAllText(stamp, signature);
    }

    private static async Task<Response> ReadResponse(Process process, int timeoutMs)
    {
        Task<string> read = process.StandardOutput.ReadLineAsync();
        if (await Task.WhenAny(read, Task.Delay(timeoutMs)) != read) throw new TimeoutException("Offline speech timed out.");
        string line = await read;
        if (line == null) throw new IOException(LastError ?? "Offline speech process exited.");
        return JsonUtility.FromJson<Response>(line) ?? throw new IOException("Invalid offline speech response.");
    }

    private static string Quote(string path) => "\"" + path.TrimEnd('\\', '/') + "\"";

    private static void StopWorker()
    {
        lock (ProcessLock)
        {
            IsReady = false;
            if (worker == null) return;
            try { if (!worker.HasExited) worker.Kill(); } catch (InvalidOperationException) { }
            catch (System.ComponentModel.Win32Exception) { }
            worker.Dispose();
            worker = null;
        }
    }

    public static void Shutdown()
    {
        Interlocked.Increment(ref generation);
        lock (RequestLock)
        {
            foreach (var shared in Requests.Values) shared.Cancellation.Cancel();
            Requests.Clear();
        }
        SynthesisQueue.CancelPending();
        StopWorker();
    }
}
