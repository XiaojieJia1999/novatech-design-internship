using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Reflection;
using System.Threading;
using System.Threading.Tasks;
using UnityEngine;
using Yarn.Unity;
using Debug = UnityEngine.Debug;

// Standalone diagnostic only. No production preferences or cache directories are used.
public sealed class OfflineTtsLatencyRunner : MonoBehaviour
{
    public TextAsset casesJson;
    public YarnProject dialogueProject;

    [Serializable] public sealed class Case
    {
        public string phase, id, room, speaker, text, lineId, key, project;
        public int speakerId;
        public float speed;
        public bool bundled;
    }
    [Serializable] private sealed class Cases { public Case[] cases; }
    [Serializable] public sealed class Result
    {
        public string phase, stage, id, room, lineId, key, source, error;
        public bool bundled, isFirstLine, workerReadyBefore, diskExistsBefore;
        public bool clipReady, playbackStarted, samplePositionAdvanced, fallback, passed;
        public int cloudRequests, workerStarts, textChars, clipSamples;
        public float clipSeconds, timeoutSeconds, frameSeconds;
        public double clipReadyMs = -1, firstLineGateMs = -1, playbackStartMs = -1, sampleAdvanceMs = -1, elapsedMs;
        public double preloadMs = -1;
        public string preloadSource;
        public long queueMs = -1, startupMs = -1, generationMs = -1, serviceTotalMs = -1;
    }
    [Serializable] public sealed class Report
    {
        public string startedUtc, finishedUtc, company, product, persistentDataPath, outputDirectory, validationDataRoot;
        public string unityVersion, processorType, operatingSystem, fatalError, baselineError, measurement;
        public int processorCount, systemMemoryMB, initialDiskWavs, inputCases, cloudRequests, workerStarts;
        public int audioSampleRate, dspBufferLength, dspBufferCount, targetFrameRate;
        public bool completed, passed;
        public List<Result> results = new List<Result>();
    }
    [Serializable] private sealed class Status
    {
        public string state, utc, id, stage, error;
        public int completed;
    }
    private sealed class Fixture
    {
        public GameObject Root;
        public DialogueTtsController Speech;
        public LocalizedLine Line;
        public object LineData;
        public string ControllerKey;
    }

    private const BindingFlags Private = BindingFlags.Instance | BindingFlags.NonPublic;
    private static readonly MethodInfo MakeLine = typeof(DialogueTtsController).GetMethod("TryCreateTtsLineData", Private);
    private static readonly MethodInfo Request = typeof(DialogueTtsController).GetMethod("GetOrStartSpeechRequest", Private);
    private static readonly MethodInfo Prepare = typeof(DialogueTtsController).GetMethod("PrepareFirstLineSpeechAsync", Private);
    private static readonly MethodInfo Queue = typeof(DialogueTtsController).GetMethod("QueueResolvedPreload", Private);
    private static readonly FieldInfo ClipCache = typeof(DialogueTtsController).GetField("clipCache", Private);
    private static readonly FieldInfo InFlight = typeof(DialogueTtsController).GetField("inFlightRequests", Private);
    private static readonly FieldInfo FailedFirstLine = typeof(DialogueTtsController).GetField("failedFirstLineCacheKey", Private);
    private static readonly FieldInfo DefaultsShared = typeof(GameAudioSettingsDefaults).GetField("shared", BindingFlags.Static | BindingFlags.NonPublic);
    private readonly Stopwatch runWatch = new Stopwatch();
    private Report report;
    private string outputDirectory;
    private string validationDataRoot;
    private string initializationError;
    private bool identityVerified;
    private GameAudioSettingsDefaults originalDefaults;
    private GameAudioSettingsDefaults validationDefaults;
    private int cloudAtStart;
    private int workersAtStart;

    private void Awake()
    {
        try
        {
            Require(!Application.isEditor && Application.companyName == "OfflineTtsValidation"
                && Application.productName.StartsWith("KokoroLatency20261020_", StringComparison.Ordinal),
                "Latency runner requires its unique, isolated standalone player identity.");
            identityVerified = true;
            // Only an in-memory clone is changed. No registry preferences or Resources asset are written.
            TtsModeSettings.NetworkProbe = () => false;
            TtsModeSettings.StopNetworkMonitoring();
            originalDefaults = GameAudioSettingsDefaults.Shared;
            Require(originalDefaults != null, "Shared audio defaults are missing.");
            validationDefaults = Instantiate(originalDefaults);
            validationDefaults.humanVoiceEnabled = false;
            validationDefaults.humanVoiceVolume = 0.9f;
            validationDefaults.offlineMode = true;
            validationDefaults.voiceEngine = TtsBackend.Kokoro;
            DefaultsShared.SetValue(null, validationDefaults);
            Require(!GameAudioSettingsPanel.SavedTtsEnabled && TtsModeSettings.OfflineModePreference
                && TtsModeSettings.PreferredBackend == TtsBackend.Kokoro,
                "Existing isolated player preferences override validation defaults; use a new product name.");
            string[] arguments = Environment.GetCommandLineArgs();
            for (int i = 0; i + 1 < arguments.Length; i++)
                if (arguments[i] == "-latencyOutput") outputDirectory = Path.GetFullPath(arguments[i + 1]);
            Require(!string.IsNullOrEmpty(outputDirectory), "Missing -latencyOutput directory.");
            Directory.CreateDirectory(outputDirectory);
            Require(!File.Exists(Path.Combine(outputDirectory, "results.jsonl")), "Output directory already contains a latency run.");
            validationDataRoot = Path.Combine(outputDirectory, "IsolatedData");
#if DEVELOPMENT_BUILD || UNITY_EDITOR
            KokoroSpeechService.SetValidationRoot(validationDataRoot);
#else
            throw new InvalidOperationException("Latency runner requires a development build.");
#endif
            string cache = Path.Combine(validationDataRoot, "TTS/Kokoro-v1");
            int initial = Directory.Exists(cache) ? Directory.GetFiles(cache, "*.wav").Length : 0;
            report = new Report
            {
                startedUtc = DateTime.UtcNow.ToString("O"), company = Application.companyName,
                product = Application.productName, persistentDataPath = Application.persistentDataPath,
                outputDirectory = outputDirectory, validationDataRoot = validationDataRoot, unityVersion = Application.unityVersion,
                processorType = SystemInfo.processorType, processorCount = SystemInfo.processorCount,
                systemMemoryMB = SystemInfo.systemMemorySize, operatingSystem = SystemInfo.operatingSystem,
                initialDiskWavs = initial, audioSampleRate = AudioSettings.outputSampleRate,
                measurement = "Real controller request, first-line gate when applicable, WAV-to-AudioClip and AudioSource playback. No Yarn VM/gameplay traversal. New controller cache is empty; OS file cache is not flushed. AudioListener is muted; no human listening. Validation defaults are an in-memory clone; no PlayerPrefs writes. Worker/runtime/cache outputs use validationDataRoot, not persistentDataPath."
            };
            AudioSettings.GetDSPBufferSize(out report.dspBufferLength, out report.dspBufferCount);
            Require(initial == 0, "Validation output already has disk WAVs; use a fresh output directory.");
            Application.runInBackground = true;
            QualitySettings.vSyncCount = 0;
            Application.targetFrameRate = 120;
            AudioListener.pause = false;
            AudioListener.volume = 0f;
            if (FindFirstObjectByType<AudioListener>() == null) gameObject.AddComponent<AudioListener>();
            WriteStatus("initialized", null, null, null);
        }
        catch (Exception exception) { initializationError = exception.ToString(); }
    }

    private async void Start()
    {
        // An accidentally attached diagnostic must never stop a normal game.
        if (!identityVerified)
        {
            enabled = false;
            return;
        }
        int exitCode = 2;
        try
        {
            if (identityVerified)
            {
                // Remove quit-time saves even when initialization failed before measurement.
                foreach (var saveRuntime in FindObjectsByType<GameSaveRuntime>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                    Destroy(saveRuntime.gameObject);
                await YarnTask.Yield();
            }
            if (initializationError != null) throw new InvalidOperationException(initializationError);
            foreach (var monitor in FindObjectsByType<TtsConnectionMonitor>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                monitor.enabled = false;
            foreach (var preload in FindObjectsByType<RoomEntryTtsPreloader>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                preload.enabled = false;
            TtsModeSettings.NetworkProbe = () => false;
            TtsModeSettings.StopNetworkMonitoring();
            KokoroSpeechService.Shutdown();
            await YarnTask.Yield();
            cloudAtStart = DialogueTtsController.CloudRequestsStarted;
            workersAtStart = KokoroSpeechService.WorkerStarts;
            Require(casesJson != null && dialogueProject != null, "Missing casesJson or dialogueProject.");
            Case[] inputs = JsonUtility.FromJson<Cases>(casesJson.text)?.cases;
            Require(inputs != null && inputs.Length > 0, "Cases JSON is empty.");
            report.inputCases = inputs.Length;
            report.targetFrameRate = Application.targetFrameRate;
            runWatch.Start();
            foreach (Case item in inputs)
            {
                if (item.phase == "unbundled") continue;
                Fixture fixture = null;
                try
                {
                    fixture = await CreateFixture(item);
                    await Measure(item, "cold-controller", fixture);
                    await Measure(item, "warm-memory", fixture);
                }
                catch (Exception exception) { RecordFailure(item, "fixture", exception); }
                finally { if (fixture != null) { Destroy(fixture.Root); await YarnTask.Yield(); } }
            }
            // No model warm-up is requested until a genuinely absent line requires synthesis.
            if (KokoroSpeechService.WorkerStarts != workersAtStart)
                report.baselineError = "Bundled cases unexpectedly started the model; cold-model baseline is invalid.";
            bool firstGeneration = true;
            foreach (Case item in inputs)
            {
                if (item.phase != "unbundled") continue;
                await WithFixture(item, firstGeneration ? "unbundled-cold-model" : "unbundled-model-retained");
                firstGeneration = false;
            }
            foreach (Case item in inputs)
            {
                if (item.phase != "unbundled") continue;
                if (File.Exists(DiskPath(item))) await WithFixture(item, "disk-reread");
                else RecordFailure(item, "disk-reread", new InvalidOperationException("No disk WAV after initial request; disk reread was skipped."));
                await WithFixture(item, "preloaded-ready", true);
            }
            report.completed = true;
            report.passed = report.baselineError == null && report.results.Count > 0 && report.results.TrueForAll(result => result.passed)
                && DialogueTtsController.CloudRequestsStarted == cloudAtStart;
            exitCode = report.passed ? 0 : 1;
        }
        catch (Exception exception)
        {
            if (report != null) report.fatalError = exception.ToString();
            Debug.LogError("LATENCY_FATAL " + exception);
        }
        finally
        {
            if (identityVerified) KokoroSpeechService.Shutdown();
            if (report != null)
            {
                report.finishedUtc = DateTime.UtcNow.ToString("O");
                report.cloudRequests = DialogueTtsController.CloudRequestsStarted - cloudAtStart;
                report.workerStarts = KokoroSpeechService.WorkerStarts - workersAtStart;
                File.WriteAllText(Path.Combine(outputDirectory, "report.json"), JsonUtility.ToJson(report, true));
                WriteStatus(report.completed ? "completed" : "failed", null, null, report.fatalError);
            }
            if (validationDefaults != null)
            {
                DefaultsShared.SetValue(null, originalDefaults);
                Destroy(validationDefaults);
            }
            Debug.Log("LATENCY_FINISHED exit=" + exitCode + " output=" + outputDirectory);
            Application.Quit(exitCode);
        }
    }

    private async Task<Fixture> CreateFixture(Case item)
    {
        Require(!string.IsNullOrWhiteSpace(item.key) && item.key == KokoroCacheKey.Compute(item.text, item.speakerId, item.speed), "Input cache key mismatch.");
        bool bundledFile = File.Exists(Path.Combine(Application.streamingAssetsPath, "TTS/Prebaked", item.key + ".wav"));
        Require(bundledFile == item.bundled, "Input bundled flag does not match deployed WAV.");
        var fixture = new Fixture { Root = new GameObject("Latency " + item.id) };
        try
        {
            var runner = fixture.Root.AddComponent<DialogueRunner>();
            runner.autoStart = false;
            runner.SetProject(dialogueProject);
            var provider = fixture.Root.AddComponent<BuiltinLocalisedLineProvider>();
            provider.YarnProject = dialogueProject;
            provider.LocaleCode = provider.AssetLocaleCode = "en";
            string raw = dialogueProject.GetLocalization("en").GetLocalizedString(item.lineId);
            Require(raw != null && raw.Trim() == "{0}", "Expected a single resolved-line Yarn substitution: " + item.lineId);
            string substitution = string.IsNullOrWhiteSpace(item.speaker) ? item.text : item.speaker + ": " + item.text;
            fixture.Line = await provider.GetLocalizedLineAsync(new Yarn.Line(item.lineId, new[] { substitution }), CancellationToken.None);
            Require(fixture.Line.CharacterName == item.speaker && fixture.Line.TextWithoutCharacterName.Text.Trim() == item.text,
                "Compiled Yarn provider changed canonical speaker/text.");
            fixture.Speech = fixture.Root.AddComponent<DialogueTtsController>();
            fixture.Speech.preloadPossibleNextLines = false;
            fixture.Speech.firstLineSpeechTimeoutSeconds = 60f;
            fixture.Speech.enableTts = true; // Deliberately avoid SetTtsEnabled's speculative WarmUp.
            fixture.Speech.ttsEndpoint = "http://127.0.0.1:9/no-cloud";
            fixture.Speech.logRequests = true;
            object[] args = { item.speaker, item.text, item.lineId, null };
            Require((bool)MakeLine.Invoke(fixture.Speech, args), "Controller rejected the line.");
            fixture.LineData = args[3];
            fixture.ControllerKey = (string)ReadField(fixture.LineData, "CacheKey");
            Require((int)ReadField(fixture.LineData, "LocalSpeakerId") == item.speakerId
                && Mathf.Abs((float)ReadField(fixture.LineData, "LocalSpeed") - item.speed) < 0.00001f,
                "Controller voice mapping does not match the cache entry.");
            await fixture.Speech.OnDialogueStartedAsync();
            return fixture;
        }
        catch { Destroy(fixture.Root); throw; }
    }

    private async Task WithFixture(Case item, string stage, bool preload = false)
    {
        Fixture fixture = null;
        try
        {
            fixture = await CreateFixture(item);
            double preloadMs = -1;
            string preloadSource = null;
            if (preload)
            {
                WriteStatus("running", item.id, "preparing-preload", null);
                var watch = Stopwatch.StartNew();
                fixture.Speech.preloadPossibleNextLines = true;
                Require((bool)Queue.Invoke(fixture.Speech, new object[] { item.speaker, item.text, item.lineId }), "Preload was rejected.");
                object pending = null;
                while (!((IDictionary)ClipCache.GetValue(fixture.Speech)).Contains(fixture.ControllerKey) && watch.Elapsed.TotalSeconds < 110)
                {
                    var requests = (IDictionary)InFlight.GetValue(fixture.Speech);
                    if (requests.Contains(fixture.ControllerKey)) pending = requests[fixture.ControllerKey];
                    if (pending != null && (bool)ReadField(pending, "IsComplete") && ReadField(pending, "Clip") == null) break;
                    await YarnTask.Yield();
                }
                preloadMs = watch.Elapsed.TotalMilliseconds;
                Require(((IDictionary)ClipCache.GetValue(fixture.Speech)).Contains(fixture.ControllerKey), "Preload did not produce a clip.");
                preloadSource = GetServiceResult(pending)?.Source ?? "memory";
                fixture.Speech.preloadPossibleNextLines = false;
            }
            await Measure(item, stage, fixture, preloadMs, preloadSource);
        }
        catch (Exception exception) { RecordFailure(item, stage, exception); }
        finally { if (fixture != null) { Destroy(fixture.Root); await YarnTask.Yield(); } }
    }

    private async Task Measure(Case item, string stage, Fixture fixture, double preloadMs = -1, string preloadSource = null)
    {
        var result = NewResult(item, stage);
        result.preloadMs = preloadMs;
        result.preloadSource = preloadSource;
        int clouds = DialogueTtsController.CloudRequestsStarted;
        int workers = KokoroSpeechService.WorkerStarts;
        var watch = Stopwatch.StartNew();
        object request = null;
        try
        {
            WriteStatus("running", item.id, stage, null);
            watch.Restart();
            request = Request.Invoke(fixture.Speech, new[] { fixture.LineData, result.isFirstLine ? "dynamic-priority" : "runtime" });
            if (result.isFirstLine)
            {
                // Preserve the real 60-second first-line fallback and its no-immediate-retry flag.
                Task preparation = AwaitYarn((YarnTask)Prepare.Invoke(fixture.Speech, new object[] { fixture.Line, CancellationToken.None }));
                while (!preparation.IsCompleted)
                {
                    ObserveReady(request, result, watch);
                    await YarnTask.Yield();
                }
                await preparation;
                result.firstLineGateMs = watch.Elapsed.TotalMilliseconds;
                ObserveReady(request, result, watch);
                result.fallback = FailedFirstLine.GetValue(fixture.Speech) != null;
            }
            await fixture.Speech.RunLineAsync(fixture.Line, default);
            while (!result.fallback && watch.Elapsed.TotalSeconds < result.timeoutSeconds + 5)
            {
                ObserveReady(request, result, watch);
                if (fixture.Speech.voiceAudioSource.isPlaying)
                {
                    result.playbackStarted = true;
                    result.playbackStartMs = watch.Elapsed.TotalMilliseconds;
                    int initialPosition = fixture.Speech.voiceAudioSource.timeSamples;
                    var progress = Stopwatch.StartNew();
                    while (progress.Elapsed.TotalMilliseconds < 150)
                    {
                        if (fixture.Speech.voiceAudioSource.timeSamples > initialPosition)
                        {
                            result.samplePositionAdvanced = true;
                            result.sampleAdvanceMs = watch.Elapsed.TotalMilliseconds;
                            break;
                        }
                        await YarnTask.Yield();
                    }
                    break;
                }
                if ((bool)ReadField(request, "IsComplete") && ReadField(request, "Clip") == null) break;
                await YarnTask.Yield();
            }
            KokoroSpeechService.SpeechResult service = GetServiceResult(request);
            if (service != null)
            {
                result.source = service.Source;
                result.queueMs = service.QueueMs;
                result.startupMs = service.StartupMs;
                result.generationMs = service.GenerationMs;
                result.serviceTotalMs = service.TotalMs;
            }
            else result.source = result.clipReady ? "memory" : "unavailable";
            if (result.fallback) result.error = "Real first-line gate released text without speech (unavailable or 60-second timeout).";
            else if (!result.playbackStarted) result.error = "AudioSource did not begin playing.";
            else if (!result.samplePositionAdvanced) result.error = "AudioSource reported playing but sample position did not advance.";
            if (stage == "disk-reread" && result.source != "disk") result.error = "Expected disk reread, observed " + result.source;
            if (item.bundled && stage == "cold-controller" && result.source != "bundled") result.error = "Expected bundled source, observed " + result.source;
            if ((stage == "warm-memory" || stage == "preloaded-ready") && result.source != "memory") result.error = "Expected prepared AudioClip in memory, observed " + result.source;
        }
        catch (Exception exception) { result.error = exception.GetBaseException().ToString(); }
        finally
        {
            fixture.Speech.voiceAudioSource.Stop();
            result.elapsedMs = watch.Elapsed.TotalMilliseconds;
            result.cloudRequests = DialogueTtsController.CloudRequestsStarted - clouds;
            result.workerStarts = KokoroSpeechService.WorkerStarts - workers;
            result.passed = result.error == null && result.clipReady && result.playbackStarted && result.samplePositionAdvanced && result.cloudRequests == 0;
            Record(result);
        }
    }

    private Result NewResult(Case item, string stage) => new Result
    {
        phase = item.phase, stage = stage, id = item.id, room = item.room, lineId = item.lineId,
        key = item.key, bundled = item.bundled, textChars = item.text?.Length ?? 0,
        isFirstLine = item.lineId == "line:tts_choice_question" || item.lineId == "line:tts_choice_feedback",
        timeoutSeconds = item.lineId == "line:tts_choice_question" || item.lineId == "line:tts_choice_feedback" ? 60f : 100f,
        workerReadyBefore = KokoroSpeechService.IsReady, diskExistsBefore = File.Exists(DiskPath(item)),
        frameSeconds = Time.unscaledDeltaTime
    };

    private static void ObserveReady(object request, Result result, Stopwatch watch)
    {
        if (result.clipReady || request == null || !(bool)ReadField(request, "IsComplete")) return;
        var clip = ReadField(request, "Clip") as AudioClip;
        if (clip == null) return;
        result.clipReady = true;
        result.clipReadyMs = watch.Elapsed.TotalMilliseconds;
        result.clipSamples = clip.samples;
        result.clipSeconds = clip.length;
    }
    private static KokoroSpeechService.SpeechResult GetServiceResult(object request)
    {
        var offline = request == null ? null : ReadField(request, "OfflineRequest") as KokoroSpeechService.SpeechRequest;
        return offline != null && offline.Task.Status == TaskStatus.RanToCompletion ? offline.Task.Result : null;
    }
    private static object ReadField(object value, string field) => value.GetType().GetField(field).GetValue(value);
    private static async Task AwaitYarn(YarnTask task) { await task; }
    private string DiskPath(Case item) => Path.Combine(validationDataRoot, "TTS/Kokoro-v1", item.key + ".wav");
    private static void Require(bool condition, string message) { if (!condition) throw new InvalidOperationException(message); }
    private void RecordFailure(Case item, string stage, Exception exception)
    {
        var result = NewResult(item, stage);
        result.error = exception.GetBaseException().ToString();
        Record(result);
    }
    private void Record(Result result)
    {
        report.results.Add(result);
        File.AppendAllText(Path.Combine(outputDirectory, "results.jsonl"), JsonUtility.ToJson(result) + Environment.NewLine);
        WriteStatus("running", result.id, result.stage, result.error);
        Debug.Log("LATENCY_RESULT " + JsonUtility.ToJson(result));
    }
    private void WriteStatus(string state, string id, string stage, string error)
    {
        File.WriteAllText(Path.Combine(outputDirectory, "status.json"), JsonUtility.ToJson(new Status
        { state = state, utc = DateTime.UtcNow.ToString("O"), id = id, stage = stage, error = error, completed = report?.results.Count ?? 0 }, true));
    }
}
