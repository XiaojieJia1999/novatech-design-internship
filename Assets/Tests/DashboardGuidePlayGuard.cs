#if UNITY_EDITOR
using System;
using System.IO;
using System.Reflection;
using GameBasedLearning.Avatar;
using UnityEditor;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Yarn.Unity;

/// <summary>Isolates the real GameScene introduction probe from user saves and speech services.</summary>
[DefaultExecutionOrder(-32000)]
public sealed class DashboardGuidePlayGuard : MonoBehaviour
{
    public const string ArmedKey = "DashboardGuidePlayValidation.Armed";
    public const string SlotKey = "DashboardGuidePlayValidation.Slot";
    public const string FailureKey = "DashboardGuidePlayValidation.GuardFailure";
    public static bool Ready { get; private set; }
    public static bool FreshIntroduction { get; private set; }
    public static int InitialCloudRequests { get; private set; }
    public static int CloseFramesObserved { get; private set; }
    public static bool MovementSampling { get; private set; }
    public static Vector2 ObservedMoveAction { get; private set; }
    public static int MovementSamples { get; private set; }
    public static bool PauseSampleComplete { get; private set; }
    public static int PauseResumeFramesObserved { get; private set; }
    public static int PauseReleasedFramesObserved { get; private set; }
    private static Button sampledResumeButton;
    private static LineAdvancer sampledAdvancer;
    private static bool sampleResumePending, sampleReleasePending, expectedHistoryBlock, expectedAudioPause;
    private static int sampledResumeFrame;
    private static float expectedTimeScale;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Install()
    {
        Ready = false;
        FreshIntroduction = false;
        CloseFramesObserved = 0;
        MovementSampling = false;
        ObservedMoveAction = Vector2.zero;
        MovementSamples = 0;
        PauseSampleComplete = false;
        PauseResumeFramesObserved = 0;
        PauseReleasedFramesObserved = 0;
        sampleResumePending = sampleReleasePending = false;
        sampledResumeButton = null;
        sampledAdvancer = null;
        if (!SessionState.GetBool(ArmedKey, false)) return;
        string slot = Path.GetFullPath(SessionState.GetString(SlotKey, ""));
        string allowed = Path.GetFullPath(Path.Combine(Application.dataPath, "../Temp/GuideHistoryFix/PlayModeSave")) + Path.DirectorySeparatorChar;
        string panelsAllowed = Path.GetFullPath(Path.Combine(Application.dataPath, "../Temp/PanelInputFix/PlayModeSave")) + Path.DirectorySeparatorChar;
        if (!slot.StartsWith(allowed, StringComparison.OrdinalIgnoreCase) && !slot.StartsWith(panelsAllowed, StringComparison.OrdinalIgnoreCase))
            throw new InvalidOperationException("Guide probe slot escaped its Temp directory.");
        Directory.CreateDirectory(slot);
        string now = DateTime.UtcNow.ToString("o");
        File.WriteAllText(Path.Combine(slot, SaveSlotManager.MetaFileName), JsonUtility.ToJson(new SaveSlotMeta {
            slotId = slot, displayName = "Temporary guide regression", sceneName = "GameScene", createdAtUtc = now, savedAtUtc = now
        }, true));
        File.WriteAllText(Path.Combine(slot, SaveSlotManager.GameSaveFileName), JsonUtility.ToJson(new GameSaveData {
            slotId = slot, sceneName = "GameScene", savedAtUtc = now, hasPlayedIntroDialogue = false
        }, true));
        // An absolute temporary slot is resolved by Path.Combine without touching the real Saves folder.
        // Do not call SetActiveSlot: that API writes the user's selected-slot PlayerPrefs key.
        typeof(SaveSlotManager).GetField("activeSlotId", BindingFlags.Static | BindingFlags.NonPublic).SetValue(null, slot);
        typeof(TtsModeSettings).GetField("NetworkProbe", BindingFlags.Static | BindingFlags.NonPublic)
            .SetValue(null, (Func<bool>)(() => false));
        typeof(TtsModeSettings).GetMethod("StopNetworkMonitoring", BindingFlags.Static | BindingFlags.NonPublic)?.Invoke(null, null);
        InitialCloudRequests = DialogueTtsController.CloudRequestsStarted;
        SceneManager.sceneLoaded += BeforeSceneStart;
        var host = new GameObject("Temporary dashboard guide validation guard");
        DontDestroyOnLoad(host);
        host.AddComponent<DashboardGuidePlayGuard>();
    }

    private static void BeforeSceneStart(Scene scene, LoadSceneMode mode)
    {
        QuietSideEffects();
        if (scene.name == "GameScene")
            FreshIntroduction = GameManager.Instance != null && !GameManager.Instance.hasPlayedIntroDialogue
                && !GameSaveService.ShouldSuppressStartupTutorials;
    }

    private void Start()
    {
        QuietSideEffects();
        AssertIsolated();
        Ready = true;
    }

    private void Update()
    {
        try { QuietSideEffects(); AssertIsolated(); }
        catch (Exception error) { SessionState.SetString(FailureKey, error.ToString()); }
    }

    private void LateUpdate()
    {
        try
        {
            SamplePauseFrames();
            if (MovementSampling)
            {
                var player = FindFirstObjectByType<PlayerController2D>();
                if (player != null && player.moveAction?.action != null)
                {
                    Vector2 value = player.moveAction.action.ReadValue<Vector2>();
                    if (value.sqrMagnitude > ObservedMoveAction.sqrMagnitude) ObservedMoveAction = value;
                    MovementSamples++;
                }
            }
            // EditorApplication.update may miss the exact close frame; observe it in the player's frame loop.
            int closedFrame = (int)typeof(DialogueHistoryManager).GetField("closedFrame", BindingFlags.Static | BindingFlags.NonPublic).GetValue(null);
            if (closedFrame != Time.frameCount) return;
            var advancer = Array.Find(FindObjectsByType<LineAdvancer>(FindObjectsInactive.Exclude, FindObjectsSortMode.None),
                candidate => candidate.isActiveAndEnabled);
            if (advancer == null || !advancer.isActiveAndEnabled || !advancer.IsInputBlocked)
                throw new InvalidOperationException("History close frame did not retain the enabled presenter and blocked input.");
            CloseFramesObserved++;
        }
        catch (Exception error) { SessionState.SetString(FailureKey, error.ToString()); }
    }

    private void OnDestroy() => SceneManager.sceneLoaded -= BeforeSceneStart;

    public static void SampleResume(Button button, LineAdvancer advancer, bool historyStillOpen, float timeScale, bool audioPause)
    {
        if (sampleResumePending || sampleReleasePending) throw new InvalidOperationException("Previous pause frame sample is still running.");
        sampledResumeButton = button;
        sampledAdvancer = advancer;
        expectedHistoryBlock = historyStillOpen;
        expectedTimeScale = timeScale;
        expectedAudioPause = audioPause;
        PauseSampleComplete = false;
        sampleResumePending = true;
    }

    private static void SamplePauseFrames()
    {
        if (sampleResumePending)
        {
            if (sampledResumeButton == null || !sampledResumeButton.isActiveAndEnabled || !sampledResumeButton.IsInteractable()
                || EventSystem.current == null || sampledAdvancer == null)
                throw new InvalidOperationException("Resume/cancel sample is missing its actual interactive button or advancer.");
            var pointer = new PointerEventData(EventSystem.current) { button = PointerEventData.InputButton.Left };
            ExecuteEvents.Execute(sampledResumeButton.gameObject, pointer, ExecuteEvents.pointerDownHandler);
            ExecuteEvents.Execute(sampledResumeButton.gameObject, pointer, ExecuteEvents.pointerUpHandler);
            ExecuteEvents.Execute(sampledResumeButton.gameObject, pointer, ExecuteEvents.pointerClickHandler);
            if (ConceptRoomPauseController.IsPauseActive || !ConceptRoomPauseController.IsGameplayInputBlocked
                || !sampledAdvancer.isActiveAndEnabled || !sampledAdvancer.IsInputBlocked
                || !Mathf.Approximately(Time.timeScale, expectedTimeScale) || AudioListener.pause != expectedAudioPause)
                throw new InvalidOperationException("Actual resume/cancel frame did not restore time/audio while retaining enabled presentation and blocked input.");
            object status = typeof(LineAdvancer).GetField("status", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(sampledAdvancer);
            EnterToAdvanceDialogue.AdvanceCurrentDialogue();
            if (!Equals(status, typeof(LineAdvancer).GetField("status", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(sampledAdvancer)))
                throw new InvalidOperationException("Resume-frame normal dialogue input escaped the close-frame guard.");
            sampledResumeFrame = Time.frameCount;
            PauseResumeFramesObserved++;
            sampleResumePending = false;
            sampleReleasePending = true;
            return;
        }
        if (!sampleReleasePending || Time.frameCount <= sampledResumeFrame) return;
        if (ConceptRoomPauseController.IsGameplayInputBlocked || !sampledAdvancer.isActiveAndEnabled
            || sampledAdvancer.IsInputBlocked != expectedHistoryBlock
            || !Mathf.Approximately(Time.timeScale, expectedTimeScale) || AudioListener.pause != expectedAudioPause)
            throw new InvalidOperationException("Following runtime frame did not release exactly the pause input guard while preserving history/time/audio state.");
        PauseReleasedFramesObserved++;
        sampleReleasePending = false;
        PauseSampleComplete = true;
    }

    public static void BeginMovementSampling()
    {
        ObservedMoveAction = Vector2.zero;
        MovementSamples = 0;
        MovementSampling = true;
    }

    public static void EndMovementSampling() => MovementSampling = false;

    private static void QuietSideEffects()
    {
        foreach (var runtime in FindObjectsByType<GameSaveRuntime>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            runtime.StopAllCoroutines();
            runtime.enabled = false;
        }
        // Unity can stop an IEnumerator without running its finally block. This test intentionally
        // suppresses all startup restoration, so also release that runtime's pending-scene gate.
        ((System.Collections.IDictionary)typeof(GameSaveRuntime)
            .GetField("pendingSceneRestores", BindingFlags.Static | BindingFlags.NonPublic).GetValue(null)).Clear();
        foreach (var speech in FindObjectsByType<DialogueTtsController>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            speech.SetTtsEnabled(false);
            speech.enabled = false;
        }
        foreach (var preload in FindObjectsByType<RoomTtsPreloader>(FindObjectsInactive.Include, FindObjectsSortMode.None)) preload.enabled = false;
        foreach (var preload in FindObjectsByType<RoomEntryTtsPreloader>(FindObjectsInactive.Include, FindObjectsSortMode.None)) preload.enabled = false;
        // Avatar selection is outside this regression. Prevent its delayed chooser from writing preferences.
        foreach (var avatar in FindObjectsByType<AvatarSelectionBootstrap>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            avatar.StopAllCoroutines();
            avatar.enabled = false;
        }
    }

    public static void AssertIsolated()
    {
        if (!SessionState.GetBool(ArmedKey, false) || SaveSlotManager.ActiveSlotId != SessionState.GetString(SlotKey, ""))
            throw new InvalidOperationException("Guide probe lost its temporary save slot.");
        if (DialogueTtsController.CloudRequestsStarted != InitialCloudRequests)
            throw new InvalidOperationException("Guide probe unexpectedly requested cloud speech.");
    }
}
#endif
