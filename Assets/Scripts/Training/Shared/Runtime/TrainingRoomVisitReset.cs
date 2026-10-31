using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.SceneManagement;
using Yarn.Unity;

/// <summary>
/// One immutable baseline per room visit. A reset reload carries it forward; a normal scene exit
/// discards it. The baseline is deliberately separate from the room's advancing save checkpoints.
/// </summary>
public static class TrainingRoomVisitReset
{
    private static TrainingRoomVisitDataSnapshot records;
    private static GameSaveData entryProgress;
    private static string[] entryBlinkRequests;
    private static string slotId;
    private static string roomKey;
    private static string scenePath;
    private static int sceneHandle;
    private static bool baselineReady;
    private static bool baselineStartedFresh;
    private static bool ready;
    private static bool reviewVisit;
    private static bool replay;
    private static bool subscribed;

    public static bool IsRestoring { get; private set; }
    public static bool IsReviewVisit => reviewVisit;
    public static bool CanReset => ready && !IsRestoring && records != null && entryProgress != null
        && SaveSlotManager.ActiveSlotId == slotId && SceneManager.GetActiveScene().handle == sceneHandle
        && !GameSaveService.IsLoadingSavedGame;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
        SceneManager.sceneUnloaded -= OnSceneUnloaded;
        subscribed = false;
        ClearVisit();
    }

    public static void BeginVisit(Component context, string key, string sessionFileName, string resultFileName)
    {
        if (!Application.isPlaying || context == null || !context.gameObject.scene.IsValid()
            || context.gameObject.scene != SceneManager.GetActiveScene()) return;
        if (IsRestoring) return;
        if (Matches(context) && string.Equals(roomKey, key, StringComparison.Ordinal)) return;
        ClearVisit();
        if (!subscribed)
        {
            SceneManager.sceneLoaded += OnSceneLoaded;
            SceneManager.sceneUnloaded += OnSceneUnloaded;
            subscribed = true;
        }
        try
        {
            slotId = SaveSlotManager.EnsureActiveSlot();
            roomKey = key;
            scenePath = context.gameObject.scene.path;
            sceneHandle = context.gameObject.scene.handle;
            records = TrainingRoomVisitDataSnapshot.Capture(SaveSlotManager.GetSlotPath(slotId),
                key, sessionFileName, resultFileName);
            entryProgress = GameSaveService.CaptureRoomEntryProgressSnapshot();
            entryBlinkRequests = BlinkRequestRegistry.CaptureRequests();
        }
        catch (Exception ex)
        {
            ClearVisit();
            Debug.LogError("Room reset is unavailable because its entry snapshot could not be captured: " + ex.Message);
        }
    }

    public static void MarkReady(Component context, string sessionFileName, bool startedFresh = false)
    {
        if (!Matches(context) || records == null || IsRestoring) return;
        try
        {
            if (!baselineReady)
            {
                records.RefreshSessionBaseline();
                baselineStartedFresh = startedFresh;
                baselineReady = true;
            }
            ready = entryProgress != null;
        }
        catch (Exception ex)
        {
            ready = false;
            Debug.LogError("Room reset could not freeze the initial checkpoint: " + ex.Message);
        }
    }

    public static void MarkReviewReady(Component context)
    {
        if (!Matches(context) || records == null || IsRestoring) return;
        reviewVisit = true;
        baselineReady = true; // Practice must keep the pre-entry formal session untouched.
        ready = entryProgress != null;
    }

    public static bool IsVisitReplay(Component context) => replay && Matches(context);
    public static bool IsFreshVisitReplay(Component context) => baselineStartedFresh && IsVisitReplay(context);
    public static bool IsReviewReplay(Component context) => reviewVisit && IsVisitReplay(context);

    public static bool TryReset(out string error)
    {
        error = null;
        if (!CanReset)
        {
            error = "The room entry is not ready, or the save slot has changed.";
            return false;
        }
        if (string.IsNullOrWhiteSpace(scenePath) || !Application.CanStreamedLevelBeLoaded(scenePath))
        {
            error = "The current room cannot be reloaded. Its progress has been kept.";
            return false;
        }

        // Validate and stage all records before cancelling gameplay. A failed write leaves the
        // running room available, rather than stranding it with stopped coordinators.
        GameSaveData restoredProgress;
        try
        {
            Dictionary<string, string> replacements = records.BuildRestoreFiles();
            restoredProgress = GameSaveService.PrepareRoomEntryProgressRestore(entryProgress);
            replacements.Add(SaveSlotManager.GetSlotFilePath(slotId, SaveSlotManager.GameSaveFileName),
                JsonUtility.ToJson(restoredProgress, true));
            replacements.Add(SaveSlotManager.GetSlotFilePath(slotId, SaveSlotManager.MetaFileName),
                GameSaveService.BuildRoomEntryMetaJson(restoredProgress));
            IsRestoring = true;
            TrainingRoomVisitDataSnapshot.WriteTransaction(replacements);
        }
        catch (Exception ex)
        {
            IsRestoring = false;
            error = "The room could not be reset. Please check save access and try again.";
            Debug.LogError("Room reset failed before reload: " + ex);
            return false;
        }

        ready = false;
        Scene scene = SceneManager.GetActiveScene();
        StopOldRoom(scene);
        TrainingRoomExitGuidance.ResetForRoomRestart();
        BlinkRequestRegistry.RestoreRequests(entryBlinkRequests);
        GameSaveService.RestoreRoomEntryProgressSnapshot(restoredProgress);
        replay = true;
        try
        {
            SceneManager.LoadScene(scenePath);
            return true;
        }
        catch (Exception ex)
        {
            // Saves already contain the restored entry. Keep obsolete objects write-blocked.
            error = "Progress was restored, but the room could not reload. Reopen this save to continue.";
            Debug.LogError("Room reset reload failed: " + ex);
            return false;
        }
    }

    private static void StopOldRoom(Scene scene)
    {
        // Dispose practice scopes before resetting the loader or tearing down participants.
        foreach (TrainingReviewFlow flow in FindInScene<TrainingReviewFlow>(scene))
            SafeStop(flow.StopForVisitReset);
        foreach (RoomSessionCoordinator coordinator in FindInScene<RoomSessionCoordinator>(scene))
            SafeStop(coordinator.StopForVisitReset);
        foreach (ConceptRoomSessionRuntime runtime in FindInScene<ConceptRoomSessionRuntime>(scene))
            SafeStop(runtime.StopForVisitReset);
        foreach (ProductDesignRoomSessionRuntime runtime in FindInScene<ProductDesignRoomSessionRuntime>(scene))
            SafeStop(runtime.StopForVisitReset);
        foreach (MonoBehaviour component in FindInScene<MonoBehaviour>(scene))
            if (component != null && component.GetType().Name.EndsWith("SessionCoordinator", StringComparison.Ordinal))
                component.StopAllCoroutines();
        foreach (DialogueRunner runner in FindInScene<DialogueRunner>(scene))
            if (runner.IsDialogueRunning) SafeStop(() => { runner.Stop(); });
        foreach (DialogueTtsController tts in FindInScene<DialogueTtsController>(scene)) tts.enabled = false;
        foreach (AudioSource audio in FindInScene<AudioSource>(scene)) audio.Stop();
    }

    private static void SafeStop(Action action)
    {
        try { action(); }
        catch (Exception ex) { Debug.LogWarning("Room reset cleanup: " + ex.Message); }
    }

    private static IEnumerable<T> FindInScene<T>(Scene scene) where T : Component
    {
        foreach (GameObject root in scene.GetRootGameObjects())
            foreach (T component in root.GetComponentsInChildren<T>(true)) yield return component;
    }

    private static bool Matches(Component context) => context != null && records != null
        && context.gameObject.scene.handle == sceneHandle && SaveSlotManager.ActiveSlotId == slotId;

    private static void OnSceneUnloaded(Scene scene)
    {
        if (scene.handle == sceneHandle && !IsRestoring) ClearVisit();
    }

    private static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        if (!IsRestoring) return;
        if (scene.path != scenePath || SaveSlotManager.ActiveSlotId != slotId)
        {
            ClearVisit();
            return;
        }
        sceneHandle = scene.handle;
        // Old OnDisable/OnDestroy have finished. New coordinators may now initialize normally.
        IsRestoring = false;
        TrainingRoomExitGuidance.ResetForRoomRestart();
        GameSaveService.RestoreRoomEntryProgressSnapshot(entryProgress, true);
    }

    private static void ClearVisit()
    {
        records = null; entryProgress = null; entryBlinkRequests = null;
        slotId = null; roomKey = null; scenePath = null; sceneHandle = 0;
        baselineReady = false; baselineStartedFresh = false;
        ready = false; reviewVisit = false; replay = false; IsRestoring = false;
    }
}
