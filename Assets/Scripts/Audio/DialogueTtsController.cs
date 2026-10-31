using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using System.Globalization;
using System.Text;
using System.Threading;
using GameBasedLearning.Avatar;
using UnityEngine;
using UnityEngine.Networking;
using Yarn.Unity;

public class DialogueTtsController : DialoguePresenterBase
{
    public const string DefaultTtsEndpoint = "https://seriousgame.polandcentral.cloudapp.azure.com/tts";

    private static readonly FieldInfo DialogueRunnerLineProviderField =
        typeof(DialogueRunner).GetField("lineProvider", BindingFlags.Instance | BindingFlags.NonPublic);
    private static readonly FieldInfo DialogueRunnerCancellationSourceField =
        typeof(DialogueRunner).GetField("dialogueCancellationSource", BindingFlags.Instance | BindingFlags.NonPublic);

    private static readonly string[] AutoInstallSceneNames =
    {
        "dialogue1",
        "GameScene",
        "RoomMechantronics",
        "RoomCPS",
        "RoomIoT",
        "RoomBigData",
        "Room1",
        "HRDepartment",
    };

    [Serializable]
    private class TtsRequest
    {
        public string speaker;
        public string text;
        public string language;
        public string voice;
        public string lineId;
    }

    [Serializable]
    private class TtsUrlResponse
    {
        public string audioUrl = string.Empty;
    }

    private readonly struct TtsLineData
    {
        public TtsLineData(
            string speaker,
            string text,
            string lineId,
            string language,
            string runtimeSpeaker,
            string voice,
            string cacheKey,
            TtsBackend backend,
            int localSpeakerId,
            float localSpeed)
        {
            Speaker = speaker;
            Text = text;
            LineId = lineId;
            Language = language;
            RuntimeSpeaker = runtimeSpeaker;
            Voice = voice;
            CacheKey = cacheKey;
            Backend = backend;
            LocalSpeakerId = localSpeakerId;
            LocalSpeed = localSpeed;
        }

        public readonly string Speaker;
        public readonly string Text;
        public readonly string LineId;
        public readonly string Language;
        public readonly string RuntimeSpeaker;
        public readonly string Voice;
        public readonly string CacheKey;
        public readonly TtsBackend Backend;
        public readonly int LocalSpeakerId;
        public readonly float LocalSpeed;
    }

    private sealed class InFlightSpeechRequest
    {
        public InFlightSpeechRequest(TtsLineData lineData, string source)
        {
            LineData = lineData;
            ResultLineData = lineData;
            Source = source;
            Foreground = IsForegroundSource(source);
        }

        public readonly TtsLineData LineData;
        public TtsLineData ResultLineData;
        public readonly string Source;
        public AudioClip Clip;
        public bool IsComplete;
        public Coroutine Coroutine;
        public readonly CancellationTokenSource Cancellation = new CancellationTokenSource();
        public UnityWebRequest WebRequest;
        public bool Foreground;
        public KokoroSpeechService.SpeechRequest OfflineRequest;
        public InFlightSpeechRequest SharedEntryRequest;
        public int CloudAttempts;
        public float CloudRetryDelay = -1f;
        public CloudVoiceFailure LastCloudFailure = CloudVoiceFailure.Service;
    }

    private readonly struct PreloadQueueItem
    {
        public PreloadQueueItem(TtsLineData lineData, bool highPriority)
        {
            LineData = lineData;
            HighPriority = highPriority;
        }

        public readonly TtsLineData LineData;
        public readonly bool HighPriority;
    }

    [Header("TTS")]
    [Tooltip("Runtime value. First-launch defaults are shared in the GameAudioSettingsPanel Inspector; saved player preferences take priority.")]
    public bool enableTts = true;
    public string ttsEndpoint = DefaultTtsEndpoint;
    public string defaultLanguage = "en";
    public string defaultVoice = "coral";

    [Header("Playback")]
    public AudioSource voiceAudioSource;
    [Range(0f, 1f)] public float volume = 0.9f;
    public bool stopPreviousLine = true;
    public bool reduceTypingSfxWhileSpeaking = true;
    [Range(0f, 1f)] public float typingSfxVolumeWhileSpeaking = 0.05f;

    [Header("Preload")]
    public bool preloadPossibleNextLines = true;
    [Min(1)] public int maxPreloadQueueSize = 24;
    [Min(1)] public int maxCachedClips = 32;
    [Min(1)] public int requestTimeoutSeconds = 15;
    [Min(0.1f)] public float firstLineSpeechTimeoutSeconds = 60f;

    [Header("Debug")]
    public bool logRequests = false;

    private DialogueRunner dialogueRunner;
    private DialogueTypingSfx typingSfx;
    private Coroutine activeRequest;
    private Coroutine activeCancellationWatch;
    private DialogueLoadingIndicator loadingIndicator;
    private IDisposable activeLoadingWait;
    private bool loadingIndicatorUnavailable;
    private int requestVersion;
    private int dialogueLifecycleVersion;
    private bool firstLineNeedsSpeech;
    private string failedFirstLineCacheKey;
    private readonly Dictionary<string, AudioClip> clipCache = new Dictionary<string, AudioClip>();
    private readonly Queue<string> clipCacheOrder = new Queue<string>();
    private readonly List<PreloadQueueItem> preloadQueue = new List<PreloadQueueItem>();
    private readonly HashSet<string> queuedPreloadKeys = new HashSet<string>();
    private readonly Dictionary<string, InFlightSpeechRequest> inFlightRequests =
        new Dictionary<string, InFlightSpeechRequest>();
    private Coroutine preloadWorker;
    private InFlightSpeechRequest currentSpeechRequest;
    private int announcedPreloadCount;
    private int dynamicPreloadCount;
    private int completedPreloadCount;
    private int runtimeCacheHitCount;
    private int runtimeJoinedRequestCount;
    private int runtimeMissCount;
    private int droppedPreloadCount;
    public static int CloudRequestsStarted { get; private set; }
    internal bool PreloadOnly { get; set; }
    private bool BackendConfigured => KokoroSpeechService.IsSupported
        || !string.IsNullOrWhiteSpace(ttsEndpoint);

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void InstallForDialogueScenes()
    {
        ConfigureActiveScene(UnityEngine.SceneManagement.SceneManager.GetActiveScene());
        UnityEngine.SceneManagement.SceneManager.sceneLoaded += (scene, _) => ConfigureActiveScene(scene);
    }

    private static void ConfigureActiveScene(UnityEngine.SceneManagement.Scene scene)
    {
        if (!ShouldAutoInstall(scene.name))
        {
            return;
        }

        var dialogueSystem = GameObject.Find("Dialogue System");
        if (dialogueSystem == null)
        {
            var runner = FindFirstObjectByType<DialogueRunner>();
            dialogueSystem = runner == null ? null : runner.gameObject;
        }

        if (dialogueSystem == null)
        {
            return;
        }

        var controller = dialogueSystem.GetComponent<DialogueTtsController>();
        if (controller == null)
        {
            controller = dialogueSystem.AddComponent<DialogueTtsController>();
        }

        if (controller.voiceAudioSource == null)
        {
            controller.typingSfx = dialogueSystem.GetComponent<DialogueTypingSfx>();
            controller.voiceAudioSource = controller.FindVoiceAudioSource();
            if (controller.voiceAudioSource == null)
            {
                controller.voiceAudioSource = dialogueSystem.AddComponent<AudioSource>();
            }
        }

        controller.voiceAudioSource.playOnAwake = false;
        controller.voiceAudioSource.loop = false;
        controller.voiceAudioSource.spatialBlend = 0f;
        controller.ApplySavedAudioSettings();
        controller.RegisterWithDialogueRunner();
        controller.InstallPreloadLineProvider();
    }

    private static bool ShouldAutoInstall(string sceneName)
    {
        foreach (string targetSceneName in AutoInstallSceneNames)
        {
            if (string.Equals(sceneName, targetSceneName, StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }
        }

        return false;
    }

    public static bool PreloadYarnLine(DialogueRunner runner, string lineId, params object[] substitutions)
    {
        DialogueTtsController controller = ResolveForRunner(runner);
        if (controller == null) return false;
        var line = YarnTtsText.ResolveLocalized(runner.YarnProject, controller.GetCurrentLocaleCode(), lineId, substitutions);
        return line != null && controller.QueueResolvedPreload(line.Speaker, line.Text, lineId);
    }

    internal int PreloadGeneration { get; private set; }

    internal bool PreloadYarnTemplate(YarnProject project, string lineId, params object[] substitutions)
    {
        var line = YarnTtsText.ResolveLocalized(project, GetCurrentLocaleCode(), lineId, substitutions);
        return line != null && QueueResolvedPreload(line.Speaker, line.Text, lineId);
    }

    internal bool HasPreparedSpeech(string key)
        => clipCache.ContainsKey(key) || inFlightRequests.ContainsKey(key) || queuedPreloadKeys.Contains(key);

    public static bool PreloadYarnVariables(DialogueRunner runner, string lineId, params string[] variableNames)
    {
        if (runner?.VariableStorage == null) return false;
        object[] values = new object[variableNames.Length];
        for (int i = 0; i < values.Length; i++)
        {
            if (!runner.VariableStorage.TryGetValue<object>(variableNames[i], out values[i]))
            {
                Debug.LogWarning($"Yarn TTS: Variable '{variableNames[i]}' is unavailable; '{lineId}' preload skipped.");
                return false;
            }
        }
        return PreloadYarnLine(runner, lineId, values);
    }

    internal static DialogueTtsController ResolveForRunner(DialogueRunner runner)
    {
        if (runner == null)
        {
            return null;
        }

        DialogueTtsController controller = runner.GetComponent<DialogueTtsController>();
        if (controller != null)
        {
            return controller;
        }

        foreach (DialogueTtsController candidate in UnityEngine.Object.FindObjectsByType<DialogueTtsController>(
                     FindObjectsInactive.Include,
                     FindObjectsSortMode.None))
        {
            if (candidate.dialogueRunner == runner)
            {
                return candidate;
            }
        }

        return null;
    }

    private void Awake()
    {
        typingSfx = GetComponent<DialogueTypingSfx>();

        if (voiceAudioSource == null)
        {
            voiceAudioSource = FindVoiceAudioSource();
        }

        if (voiceAudioSource == null)
        {
            voiceAudioSource = gameObject.AddComponent<AudioSource>();
        }

        voiceAudioSource.playOnAwake = false;
        voiceAudioSource.loop = false;
        voiceAudioSource.spatialBlend = 0f;
        ApplySavedAudioSettings();

        if (PreloadOnly) return;
        dialogueRunner = GetComponent<DialogueRunner>();
        if (dialogueRunner == null)
        {
            dialogueRunner = FindFirstObjectByType<DialogueRunner>();
        }

        RegisterWithDialogueRunner();
        InstallPreloadLineProvider();
    }

    private void ApplySavedAudioSettings()
    {
        enableTts = GameAudioSettingsPanel.SavedTtsEnabled;
        volume = GameAudioSettingsPanel.SavedTtsVolume;
        if (voiceAudioSource != null)
        {
            voiceAudioSource.volume = volume;
        }
    }

    public void SetTtsEnabled(bool enabled)
    {
        enableTts = enabled;
        if (enabled)
        {
            if (TtsModeSettings.EffectiveBackend == TtsBackend.Kokoro) KokoroSpeechService.WarmUp();
            InstallPreloadLineProvider();
            EnsurePreloadWorker();
            return;
        }

        StopCurrentSpeech();
        StopPreloadWorker(clearQueue: true);
        CancelAllInFlightRequests();
    }

    private AudioSource FindVoiceAudioSource()
    {
        AudioSource typingAudioSource = typingSfx == null ? null : typingSfx.audioSource;
        foreach (AudioSource candidate in GetComponents<AudioSource>())
        {
            if (candidate != typingAudioSource)
            {
                return candidate;
            }
        }

        return null;
    }

    private void OnDisable()
    {
        TtsModeSettings.Changed -= OnTtsModeChanged;
        TtsModeSettings.CloudAvailabilityChanged -= OnCloudAvailabilityChanged;
        StopCurrentSpeech();
        StopPreloadWorker(clearQueue: true);
        CancelAllInFlightRequests();
    }

    private void OnDestroy()
    {
        ClearCachedClips();
        if (loadingIndicator != null)
            Destroy(loadingIndicator.gameObject);
    }

    private void OnEnable()
    {
        TtsModeSettings.Changed += OnTtsModeChanged;
        TtsModeSettings.CloudAvailabilityChanged += OnCloudAvailabilityChanged;
        if (enableTts && TtsModeSettings.EffectiveBackend == TtsBackend.Kokoro) KokoroSpeechService.WarmUp();
    }

    private void OnTtsModeChanged()
    {
        StopCurrentSpeech();
        StopPreloadWorker(clearQueue: true);
        CancelAllInFlightRequests();
        ClearCachedClips();
        if (enableTts && TtsModeSettings.EffectiveBackend == TtsBackend.Kokoro) KokoroSpeechService.WarmUp();
    }

    private void OnCloudAvailabilityChanged()
    {
        if (TtsModeSettings.CanUseCloud || TtsModeSettings.OfflineModePreference
            || (TtsModeSettings.PreferredBackend != TtsBackend.Cloud && TtsModeSettings.CloudFailure == CloudVoiceFailure.None)) return;
        // Keep current line waiters alive so they can receive the local fallback.
        StopPreloadWorker(clearQueue: true);
        foreach (var pending in inFlightRequests.Values)
            if (pending.LineData.Backend == TtsBackend.Cloud) pending.WebRequest?.Abort();
        if (enableTts) TtsModeSettings.TryWarmUp();
    }

    private void ClearCachedClips()
    {
        foreach (AudioClip clip in clipCache.Values)
            if (clip != null) Destroy(clip);
        clipCache.Clear();
        clipCacheOrder.Clear();
    }

    internal IDisposable BeginLoadingWait(Func<bool> isPending)
    {
        if (loadingIndicator == null && !loadingIndicatorUnavailable)
        {
            DialogueLoadingIndicator prefab = Resources.Load<DialogueLoadingIndicator>(DialogueLoadingIndicator.ResourcePath);
            if (prefab == null)
            {
                loadingIndicatorUnavailable = true;
                Debug.LogWarning("DialogueTtsController: Loading indicator prefab is missing.");
                return null;
            }

            loadingIndicator = Instantiate(prefab);
            loadingIndicator.name = "Dialogue Loading Indicator";
            UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(loadingIndicator.gameObject, gameObject.scene);
        }

        return loadingIndicator != null
            ? loadingIndicator.BeginWait(() => this != null && isActiveAndEnabled && enableTts && isPending())
            : null;
    }

    public override YarnTask RunLineAsync(LocalizedLine line, LineCancellationToken token)
    {
        if (!enableTts || !BackendConfigured)
        {
            if (stopPreviousLine)
            {
                StopCurrentSpeech();
            }

            return YarnTask.CompletedTask;
        }

        string lineText = line.TextWithoutCharacterName.Text;
        if (string.IsNullOrWhiteSpace(lineText))
        {
            return YarnTask.CompletedTask;
        }

        if (!TryCreateTtsLineData(line.CharacterName ?? string.Empty, lineText, line.TextID, out TtsLineData lineData))
        {
            return YarnTask.CompletedTask;
        }

        if (stopPreviousLine)
        {
            StopCurrentSpeech();
        }

        bool firstLineFailed = string.Equals(failedFirstLineCacheKey, lineData.CacheKey, StringComparison.Ordinal);
        failedFirstLineCacheKey = null;
        if (firstLineFailed)
        {
            return YarnTask.CompletedTask;
        }

        DemotePreviousSpeechRequest();
        int version = ++requestVersion;
        if (clipCache.TryGetValue(lineData.CacheKey, out AudioClip cachedClip) && cachedClip != null)
        {
            runtimeCacheHitCount++;
            RemoveQueuedPreload(lineData.CacheKey);
            if (logRequests)
            {
                Debug.Log($"DialogueTtsController: Runtime cache hit for '{lineData.LineId}'.");
            }

            PlayClip(cachedClip, token, version);
            return YarnTask.CompletedTask;
        }

        bool joinedExistingRequest = inFlightRequests.ContainsKey(lineData.CacheKey);
        if (joinedExistingRequest)
        {
            runtimeJoinedRequestCount++;
        }
        else
        {
            runtimeMissCount++;
        }

        RemoveQueuedPreload(lineData.CacheKey);
        InFlightSpeechRequest request = GetOrStartSpeechRequest(lineData, "runtime");
        currentSpeechRequest = request;
        activeRequest = StartCoroutine(WaitForSpeechAndPlay(request, token, version));
        return YarnTask.CompletedTask;
    }

    public override YarnTask<DialogueOption> RunOptionsAsync(DialogueOption[] dialogueOptions, LineCancellationToken cancellationToken)
    {
        if (!enableTts || !preloadPossibleNextLines || dialogueRunner == null || !dialogueRunner.runSelectedOptionAsLine)
        {
            return YarnTask<DialogueOption>.FromResult(null);
        }

        // The Yarn VM normally announces possible next lines via PrepareForLines.
        // This fallback warms visible option lines when options themselves are later
        // presented as dialogue content by a runner configuration.
        foreach (DialogueOption option in dialogueOptions)
        {
            if (option == null || !option.IsAvailable || option.Line == null || option.Line == LocalizedLine.InvalidLine)
            {
                continue;
            }

            TryQueuePreload(option.Line.CharacterName ?? string.Empty, option.Line.TextWithoutCharacterName.Text, option.TextID);
        }

        return YarnTask<DialogueOption>.FromResult(null);
    }

    public override async YarnTask OnDialogueStartedAsync()
    {
        firstLineNeedsSpeech = ShouldWaitForFirstLineSpeech();
        failedFirstLineCacheKey = null;
        if (!isActiveAndEnabled) return;
        int version = ++dialogueLifecycleVersion;
        InstallPreloadLineProvider();
        await RoomTtsPreloader.WaitForOpeningAsync(dialogueRunner, this,
            () => this != null && isActiveAndEnabled && version == dialogueLifecycleVersion);
        // Do not allow Yarn's pending StartDialogue to resume after stop, unload or a newer start.
        if (this == null || dialogueRunner == null || version != dialogueLifecycleVersion)
            throw new OperationCanceledException();
    }

    private bool ShouldWaitForFirstLineSpeech()
    {
        // Ambient nodes can show text immediately and use RunLineAsync's cancellable speech
        // request, including on the first line. Story nodes keep the existing opening wait.
        string node = dialogueRunner == null ? null : dialogueRunner.Dialogue.CurrentNode;
        if (!string.IsNullOrEmpty(node))
            foreach (var header in dialogueRunner.Dialogue.GetHeaders(node))
                if (header.Key == "wait_for_first_line_speech" && bool.TryParse(header.Value, out bool wait))
                    return wait;
        return true;
    }

    public override YarnTask OnDialogueCompleteAsync()
    {
        dialogueLifecycleVersion++;
        firstLineNeedsSpeech = false;
        failedFirstLineCacheKey = null;
        LogPreloadSummary();
        ResetPreloadStats();
        StopCurrentSpeech();
        StopPreloadWorker(clearQueue: true);
        CancelAllInFlightRequests();
        return YarnTask.CompletedTask;
    }

    private bool IsSpokenLineRequest(CancellationToken cancellationToken)
    {
        // Yarn uses the dialogue token for spoken lines and a different, linked token for option labels.
        var source = dialogueRunner == null ? null
            : DialogueRunnerCancellationSourceField?.GetValue(dialogueRunner) as CancellationTokenSource;
        try { return source != null && source.Token == cancellationToken; }
        catch (ObjectDisposedException) { return false; }
    }

    private async YarnTask PrepareFirstLineSpeechAsync(LocalizedLine line, CancellationToken cancellationToken)
    {
        firstLineNeedsSpeech = false;
        if (!isActiveAndEnabled || !enableTts || !BackendConfigured || line == LocalizedLine.InvalidLine
            || !TryCreateTtsLineData(line.CharacterName ?? string.Empty, line.TextWithoutCharacterName.Text,
                line.TextID, out TtsLineData lineData)) return;

        int version = dialogueLifecycleVersion;
        RemoveQueuedPreload(lineData.CacheKey);
        InFlightSpeechRequest request = GetOrStartSpeechRequest(lineData, "dynamic-priority");
        float deadline = Time.realtimeSinceStartup + Mathf.Max(0.1f, firstLineSpeechTimeoutSeconds);
        bool localFallbackWindow = false;
        using (BeginLoadingWait(() => !request.IsComplete && !cancellationToken.IsCancellationRequested
                   && version == dialogueLifecycleVersion && Time.realtimeSinceStartup < deadline))
        {
            while (!request.IsComplete && !cancellationToken.IsCancellationRequested && this != null
                   && isActiveAndEnabled && enableTts && version == dialogueLifecycleVersion)
            {
                if (!localFallbackWindow && lineData.Backend == TtsBackend.Cloud
                    && (!TtsModeSettings.CanUseCloud || Time.realtimeSinceStartup >= deadline))
                {
                    if (TtsModeSettings.CanUseCloud) TtsModeSettings.ReportCloudFailure(CloudVoiceFailure.Timeout);
                    localFallbackWindow = true;
                    deadline = Time.realtimeSinceStartup + Mathf.Max(0.1f, firstLineSpeechTimeoutSeconds);
                }
                if (Time.realtimeSinceStartup >= deadline) break;
                await YarnTask.Yield();
            }
        }

        cancellationToken.ThrowIfCancellationRequested();
        if (this == null || dialogueRunner == null || version != dialogueLifecycleVersion)
            throw new OperationCanceledException();
        if (!isActiveAndEnabled || !enableTts
            || (request.Cancellation.IsCancellationRequested && TtsModeSettings.EffectiveBackend != lineData.Backend)) return;
        if (!request.IsComplete || request.Clip == null)
        {
            // Release text with fallback, without immediately retrying the same failed first line.
            failedFirstLineCacheKey = request.ResultLineData.CacheKey;
            if (!request.IsComplete) CancelSpeechRequest(request);
            Debug.LogWarning($"DialogueTtsController: First-line voice unavailable or timed out for '{line.TextID}'; continuing with text fallback.");
        }
    }

    private IEnumerator WaitForSpeechAndPlay(InFlightSpeechRequest request, LineCancellationToken token, int version)
    {
        IDisposable loadingWait = BeginLoadingWait(() => !request.IsComplete
            && version == requestVersion && !token.IsNextContentRequested);
        activeLoadingWait = loadingWait;
        try
        {
            while (!request.IsComplete && version == requestVersion && !token.IsNextContentRequested)
            {
                yield return null;
            }
        }
        finally
        {
            loadingWait?.Dispose();
            if (ReferenceEquals(activeLoadingWait, loadingWait))
                activeLoadingWait = null;
        }

        if (version != requestVersion || token.IsNextContentRequested)
        {
            if (version == requestVersion)
            {
                activeRequest = null;
            }

            yield break;
        }

        AudioClip clip = request.Clip;
        if (clip == null)
        {
            activeRequest = null;
            yield break;
        }

        PlayClip(clip, token, version);
        activeRequest = null;
    }

    private IEnumerator RequestSpeechClip(InFlightSpeechRequest pending, Action<AudioClip> onComplete)
    {
        TtsLineData lineData = pending.LineData;
        var shared = PreloadOnly ? null : RoomEntryTtsPreloader.FindPreparedController(lineData.CacheKey);
        if (shared != null)
        {
            shared.RemoveQueuedPreload(lineData.CacheKey);
            var prepared = shared.GetOrStartSpeechRequest(lineData, pending.Foreground ? "dynamic-priority" : "room-entry");
            pending.SharedEntryRequest = prepared;
            while (!prepared.IsComplete && !pending.Cancellation.IsCancellationRequested) yield return null;
            pending.SharedEntryRequest = null;
            if (pending.Cancellation.IsCancellationRequested) yield break;
            if (prepared.Clip != null)
            {
                pending.ResultLineData = prepared.ResultLineData;
                // Each scene owns its copy; clearing the ahead-of-room cache must not destroy playing audio.
                AudioClip copy = CopyPreparedClip(prepared.Clip);
                if (copy != null)
                {
                    onComplete?.Invoke(copy);
                    yield break;
                }
            }
        }
        if (lineData.Backend == TtsBackend.Kokoro)
        {
            yield return RequestOfflineSpeechClip(pending, onComplete);
            yield break;
        }
        AudioClip cloudClip = null;
        if (TtsModeSettings.CanUseCloud)
            yield return RequestCloudSpeechClip(pending, clip => cloudClip = clip);
        if (pending.Cancellation.IsCancellationRequested)
        {
            if (cloudClip != null) Destroy(cloudClip);
            yield break;
        }
        if (cloudClip != null && TtsModeSettings.CanUseCloud)
        {
            onComplete?.Invoke(cloudClip);
            yield break;
        }
        if (cloudClip != null) Destroy(cloudClip);
        // A speculative line is not evidence that the whole cloud service is unavailable.
        // Do not generate unused local audio; an actual consumer can promote/retry this line.
        if (!pending.Foreground) yield break;
        if (TtsModeSettings.CanUseCloud) TtsModeSettings.ReportCloudFailure(pending.LastCloudFailure);
        if (!TtsModeSettings.NetworkAvailable) TtsModeSettings.ReportCloudFailure(CloudVoiceFailure.NoConnection);

        // Register under the local key, never cache Kokoro audio as an OpenAI response.
        pending.ResultLineData = CreateOfflineLineData(lineData);
        RemoveQueuedPreload(pending.ResultLineData.CacheKey);
        var local = GetOrStartSpeechRequest(pending.ResultLineData, pending.Foreground ? "dynamic-priority" : "cloud-fallback");
        pending.SharedEntryRequest = local;
        while (!local.IsComplete && !pending.Cancellation.IsCancellationRequested) yield return null;
        pending.SharedEntryRequest = null;
        if (!pending.Cancellation.IsCancellationRequested && local.Clip != null)
            onComplete?.Invoke(CopyPreparedClip(local.Clip));
    }

    private IEnumerator RequestCloudSpeechClip(InFlightSpeechRequest pending, Action<AudioClip> onComplete)
    {
        for (int attempt = 1; attempt <= TtsCloudRetryPolicy.MaxAttempts; attempt++)
        {
            if (!TtsModeSettings.CanUseCloud || pending.Cancellation.IsCancellationRequested) yield break;
            pending.CloudAttempts = attempt;
            pending.CloudRetryDelay = -1f;
            pending.LastCloudFailure = CloudVoiceFailure.Service;
            AudioClip clip = null;
            yield return RequestCloudSpeechAttempt(pending, result => clip = result);
            if (clip != null)
            {
                onComplete?.Invoke(clip);
                yield break;
            }
            if (pending.CloudRetryDelay < 0f || !TtsModeSettings.CanUseCloud || pending.Cancellation.IsCancellationRequested)
                yield break;
            float retryAt = Time.realtimeSinceStartup + pending.CloudRetryDelay + UnityEngine.Random.Range(0f, 0.2f);
            if (logRequests) Debug.Log($"DialogueTtsController: Retrying cloud line '{pending.LineData.LineId}' after attempt {attempt}.");
            while (Time.realtimeSinceStartup < retryAt)
            {
                if (!TtsModeSettings.CanUseCloud || pending.Cancellation.IsCancellationRequested) yield break;
                yield return null;
            }
        }
    }

    private IEnumerator RequestCloudSpeechAttempt(InFlightSpeechRequest pending, Action<AudioClip> onComplete)
    {
        TtsLineData lineData = pending.LineData;
        // Enforce offline mode at the network boundary, not just in the settings UI.
        if (!TtsModeSettings.CanUseCloud || pending.Cancellation.IsCancellationRequested) yield break;
        if (!IsHttpUrl(ttsEndpoint)) yield break;
        if (logRequests)
        {
            Debug.Log($"DialogueTtsController: Requesting TTS for speaker '{lineData.RuntimeSpeaker}' line '{lineData.LineId}'.");
        }

        var requestBody = new TtsRequest
        {
            speaker = lineData.RuntimeSpeaker,
            text = lineData.Text,
            language = lineData.Language,
            voice = lineData.Voice,
            lineId = lineData.LineId
        };

        byte[] body = Encoding.UTF8.GetBytes(JsonUtility.ToJson(requestBody));
        using var request = new UnityWebRequest(ttsEndpoint, UnityWebRequest.kHttpVerbPOST)
        {
            uploadHandler = new UploadHandlerRaw(body),
            downloadHandler = new DownloadHandlerBuffer()
        };
        pending.WebRequest = request;
        request.SetRequestHeader("Content-Type", "application/json");
        request.SetRequestHeader("Accept", "audio/wav, application/json");
        request.timeout = Mathf.Max(1, requestTimeoutSeconds);

        CloudRequestsStarted++;
        yield return request.SendWebRequest();
        pending.WebRequest = null;

        if (request.result != UnityWebRequest.Result.Success)
        {
            Debug.LogWarning($"DialogueTtsController: TTS request failed: {request.error}");
            RecordTransportFailure(request, pending);
            yield break;
        }

        if (logRequests)
        {
            string cacheStatus = request.GetResponseHeader("X-TTS-Cache") ?? "UNKNOWN";
            string generationMs = request.GetResponseHeader("X-TTS-Generation-Ms") ?? "0";
            string waitMs = request.GetResponseHeader("X-TTS-Wait-Ms") ?? "0";
            Debug.Log(
                $"DialogueTtsController: TTS response line='{lineData.LineId}', cache={cacheStatus}, "
                + $"generationMs={generationMs}, waitMs={waitMs}.");
        }

        string contentType = request.GetResponseHeader("Content-Type") ?? string.Empty;
        if (contentType.Contains("application/json"))
        {
            TtsUrlResponse response = null;
            try { response = JsonUtility.FromJson<TtsUrlResponse>(request.downloadHandler.text); }
            catch (ArgumentException) { }
            if (response == null || string.IsNullOrWhiteSpace(response.audioUrl))
            {
                Debug.LogWarning("DialogueTtsController: JSON TTS response did not include audioUrl.");
                yield break;
            }

            pending.WebRequest = null;
            yield return DownloadAudioUrl(response.audioUrl, pending, onComplete);
            yield break;
        }

        AudioClip clip = null;
        try { clip = WavUtility.ToAudioClip(request.downloadHandler.data, $"tts_{lineData.LineId}"); }
        catch (ArgumentException exception) { Debug.LogWarning("Invalid cloud audio: " + exception.Message); }
        if (clip == null)
        {
            Debug.LogWarning("DialogueTtsController: Direct TTS responses must be audio/wav, or JSON with audioUrl.");
            yield break;
        }

        onComplete?.Invoke(clip);
    }

    private static AudioClip CopyPreparedClip(AudioClip source)
    {
        if (source == null || source.samples <= 0 || source.channels <= 0) return null;
        var samples = new float[source.samples * source.channels];
        if (!source.GetData(samples, 0)) return null;
        var copy = AudioClip.Create(source.name + "_room", source.samples, source.channels, source.frequency, false);
        if (copy.SetData(samples, 0)) return copy;
        Destroy(copy);
        return null;
    }

    private static void RecordTransportFailure(UnityWebRequest request, InFlightSpeechRequest pending)
    {
        if (pending.Cancellation.IsCancellationRequested || !TtsModeSettings.CanUseCloud) return;
        pending.LastCloudFailure = request.error?.IndexOf("timed out", StringComparison.OrdinalIgnoreCase) >= 0
            || request.error?.IndexOf("timeout", StringComparison.OrdinalIgnoreCase) >= 0
            ? CloudVoiceFailure.Timeout : CloudVoiceFailure.Service;
        if (TtsCloudRetryPolicy.TryGetDelay(request.responseCode, request.result == UnityWebRequest.Result.ConnectionError,
            request.GetResponseHeader("Retry-After"), pending.CloudAttempts, out float delay))
            pending.CloudRetryDelay = delay;
    }

    private static TtsLineData CreateOfflineLineData(TtsLineData source)
    {
        var voice = KokoroVoiceCatalog.Resolve(source.RuntimeSpeaker);
        string key = "kokoro-v1|" + voice.speakerId + "|" + voice.speed.ToString(CultureInfo.InvariantCulture)
            + "|" + BuildCacheKey(source.Language, source.RuntimeSpeaker, voice.voice, source.Text);
        return new TtsLineData(source.Speaker, source.Text, source.LineId, source.Language, source.RuntimeSpeaker,
            voice.voice, key, TtsBackend.Kokoro, voice.speakerId, voice.speed);
    }

    private IEnumerator RequestOfflineSpeechClip(InFlightSpeechRequest pending, Action<AudioClip> onComplete)
    {
        System.Threading.Tasks.Task<KokoroSpeechService.SpeechResult> task;
        try
        {
            pending.OfflineRequest = KokoroSpeechService.RequestSpeech(pending.LineData.Text, pending.LineData.LocalSpeakerId,
                pending.LineData.LocalSpeed, pending.Cancellation.Token, pending.Foreground ? KokoroSpeechPriority.CurrentLine
                    : PreloadOnly ? KokoroSpeechPriority.Room : KokoroSpeechPriority.NextLine);
            task = pending.OfflineRequest.Task;
        }
        catch (Exception exception)
        {
            Debug.LogWarning("DialogueTtsController: Offline voice unavailable: " + exception.Message);
            yield break;
        }
        float deadline = Time.realtimeSinceStartup + 100f;
        while (!task.IsCompleted && !pending.Cancellation.IsCancellationRequested && Time.realtimeSinceStartup < deadline)
            yield return null;
        if (!task.IsCompleted)
        {
            pending.Cancellation.Cancel();
            yield break;
        }
        if (task.IsCanceled || pending.Cancellation.IsCancellationRequested) yield break;
        if (task.IsFaulted)
        {
            Debug.LogWarning("DialogueTtsController: Offline voice failed: " + task.Exception?.GetBaseException().Message);
            yield break;
        }
        KokoroSpeechService.SpeechResult result = task.Result;
        if (logRequests)
            Debug.Log($"DialogueTtsController: Offline TTS line='{pending.LineData.LineId}', source={result.Source}, "
                + $"queueMs={result.QueueMs}, startupMs={result.StartupMs}, generationMs={result.GenerationMs}, totalMs={result.TotalMs}.");
        AudioClip clip = WavUtility.ToAudioClip(result.Audio, "kokoro_" + pending.LineData.LineId);
        if (clip != null) onComplete?.Invoke(clip);
    }

    private IEnumerator DownloadAudioUrl(string audioUrl, InFlightSpeechRequest pending, Action<AudioClip> onComplete)
    {
        if (!TtsModeSettings.CanUseCloud || pending.Cancellation.IsCancellationRequested) yield break;
        if (!IsHttpUrl(audioUrl)) yield break;
        using var request = UnityWebRequestMultimedia.GetAudioClip(audioUrl, AudioType.UNKNOWN);
        pending.WebRequest = request;
        request.timeout = Mathf.Max(1, requestTimeoutSeconds);
        CloudRequestsStarted++;
        yield return request.SendWebRequest();
        pending.WebRequest = null;

        if (request.result != UnityWebRequest.Result.Success)
        {
            Debug.LogWarning($"DialogueTtsController: Audio URL download failed: {request.error}");
            RecordTransportFailure(request, pending);
            yield break;
        }

        onComplete?.Invoke(DownloadHandlerAudioClip.GetContent(request));
    }

    private static bool IsHttpUrl(string url) => Uri.TryCreate(url, UriKind.Absolute, out var uri)
        && (uri.Scheme == Uri.UriSchemeHttp || uri.Scheme == Uri.UriSchemeHttps);

    private static string ResolveRuntimeSpeakerName(string speaker)
    {
        if (string.Equals(speaker?.Trim(), "you", StringComparison.OrdinalIgnoreCase))
        {
            return PlayerAvatarProfile.SelectedAvatarVoiceName;
        }

        return speaker;
    }

    private void PlayClip(AudioClip clip, LineCancellationToken token, int version)
    {
        if (clip == null || version != requestVersion || token.IsNextContentRequested)
        {
            return;
        }

        voiceAudioSource.Stop();
        voiceAudioSource.clip = clip;
        voiceAudioSource.volume = volume;
        voiceAudioSource.Play();

        if (activeCancellationWatch != null)
        {
            StopCoroutine(activeCancellationWatch);
        }

        activeCancellationWatch = StartCoroutine(StopSpeechWhenLineEnds(token, version));
    }

    private IEnumerator StopSpeechWhenLineEnds(LineCancellationToken token, int version)
    {
        while (version == requestVersion && voiceAudioSource != null && voiceAudioSource.isPlaying)
        {
            if (token.IsNextContentRequested)
            {
                StopCurrentSpeech();
                yield break;
            }

            yield return null;
        }

        if (version == requestVersion)
        {
            activeCancellationWatch = null;
        }
    }

    private void StopCurrentSpeech()
    {
        DemotePreviousSpeechRequest();
        requestVersion++;
        activeLoadingWait?.Dispose();
        activeLoadingWait = null;

        if (activeRequest != null)
        {
            StopCoroutine(activeRequest);
            activeRequest = null;
        }

        if (activeCancellationWatch != null)
        {
            StopCoroutine(activeCancellationWatch);
            activeCancellationWatch = null;
        }

        if (voiceAudioSource != null)
        {
            voiceAudioSource.Stop();
            voiceAudioSource.clip = null;
        }

    }

    private void DemotePreviousSpeechRequest()
    {
        if (currentSpeechRequest != null && !currentSpeechRequest.IsComplete)
        {
            currentSpeechRequest.Foreground = false;
            currentSpeechRequest.OfflineRequest?.Demote();
        }
        currentSpeechRequest = null;
    }

    private void PreloadPossibleLineIds(IEnumerable<string> lineIds)
    {
        if (!enableTts || !preloadPossibleNextLines || !BackendConfigured || lineIds == null)
        {
            return;
        }

        foreach (string lineId in lineIds)
        {
            announcedPreloadCount++;
            if (TryCreateTtsLineDataFromLineId(lineId, out TtsLineData lineData))
            {
                QueuePreload(lineData, highPriority: false);
            }
        }

        EnsurePreloadWorker();
    }

    private bool TryQueuePreload(string speaker, string text, string lineId)
    {
        return QueueResolvedPreload(speaker, text, lineId);
    }

    private bool QueueResolvedPreload(string speaker, string text, string lineId)
    {
        if (!enableTts
            || !preloadPossibleNextLines
            || !isActiveAndEnabled
            || !BackendConfigured
            || !TryCreateTtsLineData(speaker, text, lineId, out TtsLineData lineData))
        {
            return false;
        }

        dynamicPreloadCount++;
        bool accepted = QueuePreload(lineData, highPriority: true);
        EnsurePreloadWorker();
        return accepted;
    }

    private bool QueuePreload(TtsLineData lineData, bool highPriority)
    {
        if (clipCache.ContainsKey(lineData.CacheKey) || inFlightRequests.ContainsKey(lineData.CacheKey))
        {
            return true;
        }

        if (queuedPreloadKeys.Contains(lineData.CacheKey))
        {
            if (highPriority)
            {
                PromoteQueuedPreload(lineData.CacheKey);
            }

            return true;
        }

        if (preloadQueue.Count >= maxPreloadQueueSize)
        {
            int replaceIndex = highPriority
                ? preloadQueue.FindLastIndex(item => !item.HighPriority)
                : -1;
            if (replaceIndex < 0)
            {
                droppedPreloadCount++;
                return false;
            }

            queuedPreloadKeys.Remove(preloadQueue[replaceIndex].LineData.CacheKey);
            preloadQueue.RemoveAt(replaceIndex);
            droppedPreloadCount++;
        }

        var item = new PreloadQueueItem(lineData, highPriority);
        if (highPriority)
        {
            int insertionIndex = preloadQueue.FindIndex(queuedItem => !queuedItem.HighPriority);
            preloadQueue.Insert(insertionIndex < 0 ? preloadQueue.Count : insertionIndex, item);
        }
        else
        {
            preloadQueue.Add(item);
        }

        queuedPreloadKeys.Add(lineData.CacheKey);
        return true;
    }

    private void PromoteQueuedPreload(string cacheKey)
    {
        int currentIndex = preloadQueue.FindIndex(item => item.LineData.CacheKey == cacheKey);
        if (currentIndex < 0 || preloadQueue[currentIndex].HighPriority)
        {
            return;
        }

        PreloadQueueItem promoted = new PreloadQueueItem(preloadQueue[currentIndex].LineData, highPriority: true);
        preloadQueue.RemoveAt(currentIndex);
        int insertionIndex = preloadQueue.FindIndex(item => !item.HighPriority);
        preloadQueue.Insert(insertionIndex < 0 ? preloadQueue.Count : insertionIndex, promoted);
    }

    private void RemoveQueuedPreload(string cacheKey)
    {
        if (string.IsNullOrEmpty(cacheKey) || !queuedPreloadKeys.Remove(cacheKey))
        {
            return;
        }

        for (int index = preloadQueue.Count - 1; index >= 0; index--)
        {
            if (preloadQueue[index].LineData.CacheKey == cacheKey)
            {
                preloadQueue.RemoveAt(index);
            }
        }
    }

    private void EnsurePreloadWorker()
    {
        if (preloadWorker == null && preloadQueue.Count > 0 && isActiveAndEnabled)
        {
            preloadWorker = StartCoroutine(PreloadWorker());
        }
    }

    private IEnumerator PreloadWorker()
    {
        while (preloadQueue.Count > 0)
        {
            PreloadQueueItem item = preloadQueue[0];
            preloadQueue.RemoveAt(0);
            TtsLineData lineData = item.LineData;
            queuedPreloadKeys.Remove(lineData.CacheKey);

            if (clipCache.ContainsKey(lineData.CacheKey))
            {
                continue;
            }

            InFlightSpeechRequest request = GetOrStartSpeechRequest(
                lineData,
                item.HighPriority ? "dynamic-preload" : "yarn-preload");
            while (!request.IsComplete && isActiveAndEnabled)
            {
                yield return null;
            }

            yield return null;
        }

        preloadWorker = null;
    }

    private void StopPreloadWorker(bool clearQueue)
    {
        if (preloadWorker != null)
        {
            StopCoroutine(preloadWorker);
            preloadWorker = null;
        }

        if (clearQueue)
        {
            PreloadGeneration++;
            preloadQueue.Clear();
            queuedPreloadKeys.Clear();
        }
    }

    private InFlightSpeechRequest GetOrStartSpeechRequest(TtsLineData lineData, string source)
    {
        if (clipCache.TryGetValue(lineData.CacheKey, out AudioClip cachedClip) && cachedClip != null)
        {
            return new InFlightSpeechRequest(lineData, source)
            {
                Clip = cachedClip,
                IsComplete = true
            };
        }

        if (inFlightRequests.TryGetValue(lineData.CacheKey, out InFlightSpeechRequest existingRequest))
        {
            if (IsForegroundSource(source))
            {
                existingRequest.Foreground = true;
                existingRequest.OfflineRequest?.Promote();
                if (existingRequest.SharedEntryRequest != null)
                {
                    existingRequest.SharedEntryRequest.Foreground = true;
                    existingRequest.SharedEntryRequest.OfflineRequest?.Promote();
                }
            }
            if (logRequests)
            {
                Debug.Log($"DialogueTtsController: Joining in-flight TTS request for '{lineData.LineId}' ({source}).");
            }

            return existingRequest;
        }

        var request = new InFlightSpeechRequest(lineData, source);
        inFlightRequests[lineData.CacheKey] = request;
        request.Coroutine = StartCoroutine(ExecuteSpeechRequest(request));
        return request;
    }

    private static bool IsForegroundSource(string source)
        => source == "runtime" || source == "dynamic-priority";

    private IEnumerator ExecuteSpeechRequest(InFlightSpeechRequest request)
    {
        AudioClip clip = null;
        yield return RequestSpeechClip(request, result => clip = result);
        request.WebRequest = null;
        if (request.Cancellation.IsCancellationRequested)
        {
            if (clip != null) Destroy(clip);
            clip = null;
        }

        if (clip != null)
        {
            clip = CacheClip(request.ResultLineData.CacheKey, clip);
            if (!string.Equals(request.Source, "runtime", StringComparison.Ordinal))
            {
                completedPreloadCount++;
            }
        }

        request.Clip = clip;
        request.IsComplete = true;
        request.Coroutine = null;
        request.Cancellation.Dispose();

        if (inFlightRequests.TryGetValue(request.LineData.CacheKey, out InFlightSpeechRequest current)
            && ReferenceEquals(current, request))
        {
            inFlightRequests.Remove(request.LineData.CacheKey);
        }
    }

    private void CancelAllInFlightRequests()
    {
        if (loadingIndicator != null)
            loadingIndicator.Clear();

        foreach (InFlightSpeechRequest request in new List<InFlightSpeechRequest>(inFlightRequests.Values))
        {
            CancelSpeechRequest(request);
        }

        inFlightRequests.Clear();
    }

    private void CancelSpeechRequest(InFlightSpeechRequest request)
    {
        if (request.IsComplete) return;
        request.Cancellation.Cancel();
        if (request.WebRequest != null)
        {
            request.WebRequest.Abort();
            request.WebRequest.Dispose();
            request.WebRequest = null;
        }
        if (request.Coroutine != null) StopCoroutine(request.Coroutine);
        request.Coroutine = null;
        request.IsComplete = true;
        request.Cancellation.Dispose();
        if (inFlightRequests.TryGetValue(request.LineData.CacheKey, out var current) && ReferenceEquals(current, request))
            inFlightRequests.Remove(request.LineData.CacheKey);
    }

    private AudioClip CacheClip(string cacheKey, AudioClip clip)
    {
        if (string.IsNullOrEmpty(cacheKey) || clip == null)
        {
            return clip;
        }

        if (clipCache.TryGetValue(cacheKey, out AudioClip existingClip))
        {
            if (existingClip != null)
            {
                if (existingClip != clip && (voiceAudioSource == null || voiceAudioSource.clip != clip))
                {
                    Destroy(clip);
                }

                return existingClip;
            }

            clipCache.Remove(cacheKey);
        }

        clipCache[cacheKey] = clip;
        clipCacheOrder.Enqueue(cacheKey);

        while (clipCache.Count > maxCachedClips && clipCacheOrder.Count > 0)
        {
            string oldestKey = clipCacheOrder.Dequeue();
            if (!clipCache.TryGetValue(oldestKey, out AudioClip oldClip))
            {
                continue;
            }

            clipCache.Remove(oldestKey);
            if (oldClip != null && (voiceAudioSource == null || voiceAudioSource.clip != oldClip))
            {
                Destroy(oldClip);
            }
        }

        return clip;
    }

    private bool TryCreateTtsLineDataFromLineId(string lineId, out TtsLineData lineData)
    {
        lineData = default;

        if (dialogueRunner == null || dialogueRunner.YarnProject == null || string.IsNullOrWhiteSpace(lineId))
        {
            return false;
        }

        string sourceLineId = dialogueRunner.YarnProject.lineMetadata?.GetShadowLineSource(lineId) ?? lineId;
        Localization localization = dialogueRunner.YarnProject.GetLocalization(GetCurrentLocaleCode());
        string rawText = localization == null ? null : localization.GetLocalizedString(sourceLineId);
        if (string.IsNullOrWhiteSpace(rawText) || ContainsRuntimeSubstitution(rawText))
        {
            return false;
        }

        var line = YarnTtsText.ResolveLocalized(dialogueRunner.YarnProject, GetCurrentLocaleCode(), lineId);
        return line != null && TryCreateTtsLineData(line.Speaker, line.Text, lineId, out lineData);
    }

    private bool TryCreateTtsLineData(string speaker, string text, string lineId, out TtsLineData lineData)
    {
        lineData = default;

        if (string.IsNullOrWhiteSpace(text))
        {
            return false;
        }

        string normalizedText = text.Trim();
        string language = GetCurrentLocaleCode();
        string runtimeSpeaker = ResolveRuntimeSpeakerName(speaker);
        TtsBackend backend = TtsModeSettings.EffectiveBackend;
        KokoroVoiceCatalog.Voice localVoice = KokoroVoiceCatalog.Resolve(runtimeSpeaker);
        string voice = backend == TtsBackend.Kokoro ? localVoice.voice : ResolveVoiceForSpeaker(runtimeSpeaker);
        string prefix = backend == TtsBackend.Kokoro
            ? "kokoro-v1|" + localVoice.speakerId + "|" + localVoice.speed.ToString(CultureInfo.InvariantCulture)
            : "cloud|" + ttsEndpoint;
        string cacheKey = prefix + "|" + BuildCacheKey(language, runtimeSpeaker, voice, normalizedText);
        lineData = new TtsLineData(
            speaker ?? string.Empty,
            normalizedText,
            lineId ?? string.Empty,
            language,
            runtimeSpeaker ?? string.Empty,
            voice,
            cacheKey,
            backend,
            localVoice.speakerId,
            localVoice.speed);
        return true;
    }

    private string GetCurrentLocaleCode()
    {
        if (dialogueRunner?.LineProvider != null && !string.IsNullOrWhiteSpace(dialogueRunner.LineProvider.LocaleCode))
        {
            return dialogueRunner.LineProvider.LocaleCode;
        }

        return defaultLanguage;
    }

    private static bool ContainsRuntimeSubstitution(string rawText)
    {
        return rawText.Contains("{");
    }

    private static string BuildCacheKey(string language, string runtimeSpeaker, string voice, string text)
    {
        return $"{language?.Trim().ToLowerInvariant()}|{runtimeSpeaker?.Trim().ToLowerInvariant()}|{voice?.Trim().ToLowerInvariant()}|{text}";
    }

    private void ResetPreloadStats()
    {
        announcedPreloadCount = 0;
        dynamicPreloadCount = 0;
        completedPreloadCount = 0;
        runtimeCacheHitCount = 0;
        runtimeJoinedRequestCount = 0;
        runtimeMissCount = 0;
        droppedPreloadCount = 0;
    }

    private void LogPreloadSummary()
    {
        if (!logRequests)
        {
            return;
        }

        Debug.Log(
            "DialogueTtsController: TTS summary "
            + $"announced={announcedPreloadCount}, dynamic={dynamicPreloadCount}, "
            + $"preloaded={completedPreloadCount}, cacheHits={runtimeCacheHitCount}, "
            + $"joined={runtimeJoinedRequestCount}, runtimeMisses={runtimeMissCount}, "
            + $"dropped={droppedPreloadCount}.");
    }

    private string ResolveVoiceForSpeaker(string speaker)
    {
        if (string.IsNullOrWhiteSpace(speaker))
        {
            return defaultVoice;
        }

        string normalized = speaker.Trim().ToLowerInvariant();
        return normalized switch
        {
            "mike" => "verse",
            "nick" => "echo",
            "chris" => "ash",
            "jim" => "ballad",
            "emily" => "marin",
            "marry" => "sage",
            "mentor" => "alloy",
            "maya" => "sage",
            "elena" => "marin",
            "jonas" => "echo",
            "ravi" => "ash",
            "martin" => "ballad",
            "omar" => "verse",
            "engineer" => "verse",
            "alex" => "cedar",
            "ben" => "echo",
            "mia" => "coral",
            "noah" => "ash",
            "emma" => "shimmer",
            "sofia" => "marin",
            "evan" => "ash",
            "leo" => "echo",
            "owen" => "ballad",
            "zoe" => "shimmer",
            "sam" => "verse",
            "riley" => "coral",
            "theo" => "alloy",
            _ => defaultVoice
        };
    }

    private void RegisterWithDialogueRunner()
    {
        if (dialogueRunner == null)
        {
            return;
        }

        var presenters = new List<DialoguePresenterBase>();
        bool alreadyRegistered = false;
        foreach (var presenter in dialogueRunner.DialoguePresenters)
        {
            if (presenter == null)
            {
                continue;
            }

            if (presenter == this)
            {
                alreadyRegistered = true;
            }

            presenters.Add(presenter);
        }

        if (!alreadyRegistered)
        {
            presenters.Add(this);
            dialogueRunner.DialoguePresenters = presenters;
        }
    }

    private void InstallPreloadLineProvider()
    {
        if (dialogueRunner == null || DialogueRunnerLineProviderField == null)
        {
            return;
        }

        LineProviderBehaviour currentProvider = DialogueRunnerLineProviderField.GetValue(dialogueRunner) as LineProviderBehaviour;
        if (currentProvider == null)
        {
            _ = dialogueRunner.LineProvider;
            currentProvider = DialogueRunnerLineProviderField.GetValue(dialogueRunner) as LineProviderBehaviour;
        }

        if (currentProvider == null)
        {
            return;
        }

        if (currentProvider is TtsPreloadLineProvider existingWrapper)
        {
            existingWrapper.Bind(this, existingWrapper.InnerProvider);
            return;
        }

        TtsPreloadLineProvider wrapper = GetComponent<TtsPreloadLineProvider>();
        if (wrapper == null)
        {
            wrapper = gameObject.AddComponent<TtsPreloadLineProvider>();
        }

        wrapper.Bind(this, currentProvider);
        wrapper.YarnProject = dialogueRunner.YarnProject;
        DialogueRunnerLineProviderField.SetValue(dialogueRunner, wrapper);
    }

    private sealed class TtsPreloadLineProvider : LineProviderBehaviour
    {
        private DialogueTtsController controller;
        private LineProviderBehaviour innerProvider;

        public LineProviderBehaviour InnerProvider => innerProvider;

        public override string LocaleCode
        {
            get => innerProvider == null ? string.Empty : innerProvider.LocaleCode;
            set
            {
                if (innerProvider != null)
                {
                    innerProvider.LocaleCode = value;
                }
            }
        }

        public void Bind(DialogueTtsController owner, LineProviderBehaviour inner)
        {
            controller = owner;
            innerProvider = inner;
        }

        public override async YarnTask<LocalizedLine> GetLocalizedLineAsync(Yarn.Line line, CancellationToken cancellationToken)
        {
            if (innerProvider == null)
            {
                return LocalizedLine.InvalidLine;
            }

            innerProvider.YarnProject = YarnProject;
            LocalizedLine resolved = await innerProvider.GetLocalizedLineAsync(line, cancellationToken);
            cancellationToken.ThrowIfCancellationRequested();
            if (controller != null && controller.firstLineNeedsSpeech && controller.IsSpokenLineRequest(cancellationToken))
                await controller.PrepareFirstLineSpeechAsync(resolved, cancellationToken);
            cancellationToken.ThrowIfCancellationRequested();
            return resolved;
        }

        public override YarnTask PrepareForLinesAsync(IEnumerable<string> lineIDs, CancellationToken cancellationToken)
        {
            var ids = new List<string>(lineIDs ?? Array.Empty<string>());
            controller?.PreloadPossibleLineIds(ids);

            if (innerProvider == null)
            {
                return YarnTask.CompletedTask;
            }

            innerProvider.YarnProject = YarnProject;
            return innerProvider.PrepareForLinesAsync(ids, cancellationToken);
        }

        public override void RegisterMarkerProcessor(string attributeName, Yarn.Markup.IAttributeMarkerProcessor markerProcessor)
        {
            innerProvider?.RegisterMarkerProcessor(attributeName, markerProcessor);
        }

        public override void DeregisterMarkerProcessor(string attributeName)
        {
            innerProvider?.DeregisterMarkerProcessor(attributeName);
        }
    }
}

public static class WavUtility
{
    public static AudioClip ToAudioClip(byte[] wavBytes, string clipName)
    {
        if (wavBytes == null || wavBytes.Length < 44)
        {
            return null;
        }

        if (Encoding.ASCII.GetString(wavBytes, 0, 4) != "RIFF" || Encoding.ASCII.GetString(wavBytes, 8, 4) != "WAVE")
        {
            return null;
        }

        int offset = 12;
        ushort audioFormat = 0;
        ushort channels = 0;
        int sampleRate = 0;
        ushort bitsPerSample = 0;
        int dataOffset = -1;
        int dataSize = 0;

        while (offset + 8 <= wavBytes.Length)
        {
            string chunkId = Encoding.ASCII.GetString(wavBytes, offset, 4);
            uint declaredChunkSize = BitConverter.ToUInt32(wavBytes, offset + 4);
            if (declaredChunkSize > int.MaxValue && declaredChunkSize != uint.MaxValue) return null;
            int chunkDataOffset = offset + 8;
            int remainingBytes = wavBytes.Length - chunkDataOffset;
            int chunkSize = declaredChunkSize == uint.MaxValue
                ? remainingBytes
                : Mathf.Min((int)declaredChunkSize, remainingBytes);

            if (chunkId == "fmt ")
            {
                if (chunkSize < 16)
                {
                    return null;
                }

                audioFormat = BitConverter.ToUInt16(wavBytes, chunkDataOffset);
                channels = BitConverter.ToUInt16(wavBytes, chunkDataOffset + 2);
                sampleRate = BitConverter.ToInt32(wavBytes, chunkDataOffset + 4);
                bitsPerSample = BitConverter.ToUInt16(wavBytes, chunkDataOffset + 14);
            }
            else if (chunkId == "data")
            {
                dataOffset = chunkDataOffset;
                dataSize = chunkSize;
                break;
            }

            offset = chunkDataOffset + chunkSize + (chunkSize % 2);
        }

        if (channels == 0 || sampleRate <= 0 || dataOffset < 0 || dataSize <= 0)
        {
            return null;
        }

        float[] samples = DecodeSamples(wavBytes, dataOffset, dataSize, audioFormat, bitsPerSample);
        if (samples == null || samples.Length == 0)
        {
            return null;
        }

        int sampleFrames = samples.Length / channels;
        if (sampleFrames == 0 || channels > 8 || sampleRate > 192000) return null;
        AudioClip clip = AudioClip.Create(clipName, sampleFrames, channels, sampleRate, false);
        clip.SetData(samples, 0);
        return clip;
    }

    private static float[] DecodeSamples(byte[] bytes, int dataOffset, int dataSize, ushort audioFormat, ushort bitsPerSample)
    {
        if (audioFormat == 1 && bitsPerSample == 16)
        {
            int sampleCount = dataSize / 2;
            float[] samples = new float[sampleCount];
            for (int i = 0; i < sampleCount; i++)
            {
                short sample = BitConverter.ToInt16(bytes, dataOffset + i * 2);
                samples[i] = sample / 32768f;
            }
            return samples;
        }

        if (audioFormat == 3 && bitsPerSample == 32)
        {
            int sampleCount = dataSize / 4;
            float[] samples = new float[sampleCount];
            for (int i = 0; i < sampleCount; i++)
            {
                samples[i] = BitConverter.ToSingle(bytes, dataOffset + i * 4);
            }
            return samples;
        }

        Debug.LogWarning($"WavUtility: Unsupported WAV format {audioFormat} with {bitsPerSample} bits per sample.");
        return null;
    }
}
