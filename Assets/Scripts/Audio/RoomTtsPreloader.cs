using System;
using System.Collections;
using System.Collections.Generic;
using System.Threading;
using GameBasedLearning.Avatar;
using UnityEngine;
using UnityEngine.SceneManagement;
using Yarn.Unity;

// Scene-owned disk warming plus tagged name previews through the selected speech backend.
public sealed class RoomTtsPreloader : MonoBehaviour
{
    public RoomTtsPreloadProfile profile;
    public RoomTtsPreloadSettings settings;
    public int CompletedCount { get; private set; }
    public int PendingCount => lines.Count;
    public bool IsBufferingOpening { get; private set; }
    public int OpeningReadyCount { get; private set; }
    public int OpeningTargetCount { get; private set; }

    private readonly Queue<RoomTtsPreloadPlan.Line> lines = new Queue<RoomTtsPreloadPlan.Line>();
    private readonly HashSet<string> keys = new HashSet<string>(StringComparer.Ordinal);
    private DialogueRunner runner;
    private DialogueTtsController controller;
    private readonly List<RoomTtsPreloadPlan.Line> knownLines = new List<RoomTtsPreloadPlan.Line>();
    private CancellationTokenSource cancellation;
    private Coroutine warming;
    private string avatar;
    private bool planBuilt;
    private bool choicesAdded;
    private bool failed;
    private float nextPoll;
    private bool openingHandled;
    private CancellationTokenSource openingCancellation;
    private string preloadedPlayerName;
    private int namePreloadIndex;
    private int namePreloadGeneration = -1;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void Reset() => SceneManager.sceneLoaded -= OnSceneLoaded;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Install()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
        SceneManager.sceneLoaded += OnSceneLoaded;
        for (int i = 0; i < SceneManager.sceneCount; i++) OnSceneLoaded(SceneManager.GetSceneAt(i), LoadSceneMode.Additive);
    }

    private static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        if (!KokoroSpeechService.IsSupported || !scene.isLoaded) return;
        var config = RoomTtsPreloadSettings.Load();
        if (!config.enabled) return;
        foreach (var root in scene.GetRootGameObjects())
            if (root.GetComponentInChildren<RoomTtsPreloader>(true) != null) return;
        foreach (var room in config.rooms)
        {
            if (room.scene != scene.name) continue;
            var root = new GameObject("Room Speech Preloader");
            SceneManager.MoveGameObjectToScene(root, scene);
            var preloader = root.AddComponent<RoomTtsPreloader>();
            preloader.profile = room;
            preloader.settings = config;
            break;
        }
    }

    public static void PrepareKnownLines(Scene scene, IEnumerable<RoomTtsPreloadPlan.Line> candidates)
    {
        foreach (var root in scene.GetRootGameObjects())
        {
            var preloader = root.GetComponentInChildren<RoomTtsPreloader>(true);
            if (preloader == null) continue;
            preloader.knownLines.AddRange(candidates);
            preloader.choicesAdded = false;
            break;
        }
    }

    public static YarnTask WaitForOpeningAsync(DialogueRunner target, DialogueTtsController speech, Func<bool> isCurrentDialogue)
    {
        if (target == null) return YarnTask.CompletedTask;
        foreach (var root in target.gameObject.scene.GetRootGameObjects())
        {
            var preload = root.GetComponentInChildren<RoomTtsPreloader>(true);
            if (preload != null && preload.isActiveAndEnabled)
                return preload.BufferOpeningAsync(target, speech, isCurrentDialogue);
        }
        return YarnTask.CompletedTask;
    }

    private async YarnTask BufferOpeningAsync(DialogueRunner target, DialogueTtsController speech, Func<bool> isCurrentDialogue)
    {
        if (settings == null || profile == null) return;
        runner = target;
        controller = speech;
        RefreshAvatar();
        PreloadPlayerNameLines();
        if (openingHandled || IsBufferingOpening) return;
        string node = runner.Dialogue.CurrentNode;
        if (!CanWarm || !profile.Includes(node) || settings.openingLineCount <= 0) return;

        var opening = new List<RoomTtsPreloadPlan.Line>(RoomTtsPreloadPlan.OpeningLines(
            runner.YarnProject, node, Mathf.Clamp(settings.openingLineCount, 0, 12)));
        if (opening.Count == 0) return;
        openingHandled = true;
        IsBufferingOpening = true;
        OpeningReadyCount = 0;
        OpeningTargetCount = opening.Count;
        var lifetime = new CancellationTokenSource();
        openingCancellation = lifetime;
        var requests = new List<KokoroSpeechService.SpeechRequest>();
        float deadline = Time.realtimeSinceStartup + Mathf.Max(0.1f, settings.openingTimeoutSeconds);
        IDisposable loading = null;
        try
        {
            loading = speech.BeginLoadingWait(() => this != null && IsBufferingOpening && CanWarm && isCurrentDialogue());
            // Submit the whole opening batch together so background work cannot start between its lines.
            foreach (var line in opening)
            {
                var voice = RoomTtsPreloadPlan.VoiceFor(line.Speaker);
                requests.Add(KokoroSpeechService.RequestSpeech(line.Text, voice.speakerId, voice.speed,
                    lifetime.Token, KokoroSpeechPriority.CurrentLine));
            }
            while (!lifetime.IsCancellationRequested && this != null && isActiveAndEnabled && CanWarm && isCurrentDialogue())
            {
                int ready = 0;
                foreach (var request in requests)
                {
                    if (request.Task.IsFaulted) throw request.Task.Exception.GetBaseException();
                    if (request.Task.IsCanceled) return;
                    if (request.Task.IsCompleted) ready++;
                }
                OpeningReadyCount = ready;
                if (ready == requests.Count) break;
                if (Time.realtimeSinceStartup >= deadline)
                {
                    Debug.LogWarning($"Room TTS opening buffer timed out: {node}, {ready}/{requests.Count} ready. Continuing dialogue.");
                    break;
                }
                await YarnTask.Yield();
            }
        }
        catch (Exception exception)
        {
            Debug.LogWarning("Room TTS opening buffer failed; continuing dialogue: " + exception.Message);
        }
        finally
        {
            lifetime.Cancel();
            lifetime.Dispose();
            if (openingCancellation == lifetime) openingCancellation = null;
            IsBufferingOpening = false;
            loading?.Dispose();
        }
    }

    private bool CanWarm => settings != null && settings.enabled && controller != null
        && controller.isActiveAndEnabled && controller.enableTts && runner != null && runner.isActiveAndEnabled
        && TtsModeSettings.EffectiveBackend == TtsBackend.Kokoro && !GameSaveService.IsLoadingSavedGame;

    private void OnEnable() => TtsModeSettings.Changed += OnModeChanged;
    private void OnDisable()
    {
        TtsModeSettings.Changed -= OnModeChanged;
        openingCancellation?.Cancel();
        StopWarming();
    }
    private void OnModeChanged()
    {
        if (!CanWarm)
        {
            openingCancellation?.Cancel();
            StopWarming();
        }
        failed = false;
    }

    private void Update()
    {
        if (warming != null && !CanWarm) StopWarming();
        if (Time.unscaledTime < nextPoll || profile == null || settings == null) return;
        nextPoll = Time.unscaledTime + 0.25f;
        if (runner == null) FindRunner();
        if (runner != null && controller == null) controller = DialogueTtsController.ResolveForRunner(runner);
        RefreshAvatar();
        PreloadPlayerNameLines();
        if (!CanWarm) { failed = false; return; }
        if (!planBuilt)
        {
            AddLines(RoomTtsPreloadPlan.FixedLines(runner.YarnProject, profile, true));
            AddLines(RoomTtsPreloadPlan.FixedLines(runner.YarnProject, profile, false));
            AddChoices();
            planBuilt = true;
            if (settings.logProgress) Debug.Log($"Room TTS: {profile.scene}, {lines.Count} unique lines, Avatar {avatar}.");
        }
        AddChoices();
        if (warming == null && !IsBufferingOpening && !failed && lines.Count > 0)
        {
            cancellation = new CancellationTokenSource();
            warming = StartCoroutine(Warm(cancellation.Token));
        }
    }

    private void RefreshAvatar()
    {
        string currentAvatar = PlayerAvatarProfile.SelectedAvatarVoiceName;
        if (avatar != currentAvatar)
        {
            openingCancellation?.Cancel();
            openingHandled = false;
            StopWarming();
            lines.Clear();
            keys.Clear();
            planBuilt = choicesAdded = failed = false;
            CompletedCount = 0;
            avatar = currentAvatar;
            preloadedPlayerName = null;
        }
    }

    private void PreloadPlayerNameLines()
    {
        if (profile?.playerNameLineIds == null || profile.playerNameLineIds.Length == 0) return;
        if (settings == null || !settings.enabled || controller == null || !controller.isActiveAndEnabled
            || !controller.enableTts || !controller.preloadPossibleNextLines || runner == null
            || !runner.isActiveAndEnabled || GameSaveService.IsLoadingSavedGame)
        {
            preloadedPlayerName = null;
            return;
        }
        if (runner.VariableStorage == null
            || !runner.VariableStorage.TryGetValue<string>(DialoguePlayerNameVariableBinder.PlayerDisplayNameVariable, out var name)
            || string.IsNullOrWhiteSpace(name)) return;

        if (preloadedPlayerName != name || namePreloadGeneration != controller.PreloadGeneration)
        {
            preloadedPlayerName = name;
            namePreloadGeneration = controller.PreloadGeneration;
            namePreloadIndex = 0;
        }
        // Use the same Yarn template and bound value as playback; never duplicate greeting text here.
        while (namePreloadIndex < profile.playerNameLineIds.Length)
        {
            if (!DialogueTtsController.PreloadYarnVariables(runner, profile.playerNameLineIds[namePreloadIndex],
                    DialoguePlayerNameVariableBinder.PlayerDisplayNameVariable)) break;
            namePreloadIndex++;
        }
    }

    private void FindRunner()
    {
        foreach (var candidate in FindObjectsByType<DialogueRunner>(FindObjectsSortMode.None))
        {
            if (candidate.gameObject.scene != gameObject.scene || candidate.YarnProject == null) continue;
            foreach (string node in candidate.YarnProject.NodeNames)
                if (profile.Includes(node)) { runner = candidate; return; }
        }
    }

    private void AddChoices()
    {
        if (choicesAdded || knownLines.Count == 0) return;
        AddLines(knownLines);
        choicesAdded = true;
    }

    private void AddLines(IEnumerable<RoomTtsPreloadPlan.Line> candidates)
    {
        foreach (var line in candidates)
        {
            if (line == null || string.IsNullOrWhiteSpace(line.Text)) continue;
            var voice = RoomTtsPreloadPlan.VoiceFor(line.Speaker);
            if (keys.Add(KokoroCacheKey.Compute(line.Text.Trim(), voice.speakerId, voice.speed))) lines.Enqueue(line);
        }
    }

    private IEnumerator Warm(CancellationToken token)
    {
        yield return new WaitForSecondsRealtime(Mathf.Max(0, settings.initialDelaySeconds));
        while (lines.Count > 0 && CanWarm && !token.IsCancellationRequested)
        {
            while (IsBufferingOpening && CanWarm && !token.IsCancellationRequested) yield return null;
            if (!CanWarm || token.IsCancellationRequested) break;
            var line = lines.Peek();
            var voice = RoomTtsPreloadPlan.VoiceFor(line.Speaker);
            var request = KokoroSpeechService.RequestSpeech(line.Text.Trim(), voice.speakerId, voice.speed, token, KokoroSpeechPriority.Room);
            while (!request.Task.IsCompleted) yield return null;
            if (token.IsCancellationRequested) break;
            if (request.Task.IsFaulted || request.Task.IsCanceled)
            {
                failed = true;
                Debug.LogWarning("Room TTS warming stopped: " + (request.Task.Exception?.GetBaseException().Message ?? "cancelled"));
                break;
            }
            lines.Dequeue();
            CompletedCount++;
            // Only one room request is in flight. Cache files outlive this scene.
            yield return new WaitForSecondsRealtime(Mathf.Max(0, settings.betweenRequestsSeconds));
        }
        warming = null;
        cancellation?.Dispose();
        cancellation = null;
        if (settings.logProgress) Debug.Log($"Room TTS: {profile.scene}, completed {CompletedCount}, pending {lines.Count}.");
    }

    private void StopWarming()
    {
        cancellation?.Cancel();
        if (warming != null) StopCoroutine(warming);
        warming = null;
        cancellation?.Dispose();
        cancellation = null;
    }
}
