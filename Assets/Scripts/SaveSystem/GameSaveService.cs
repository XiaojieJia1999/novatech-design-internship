using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using GameBasedLearning.Avatar;
using UnityEngine;
using UnityEngine.SceneManagement;

public enum GameSaveRestoreState
{
    Idle,
    Loading,
    Restored,
    Failed
}

public static class GameSaveService
{
    private const string BootstrapSceneName = "GameScene";
    private const string MainMenuSceneName = "MainMenu";
    private const string EditorSceneName = "EditScene";
    private const int LearningModuleCount = 10;
    private const float ProgressScoreEpsilon = 0.01f;

    public static bool IsLoadingSavedGame { get; private set; }
    public static GameSaveRestoreState RestoreState { get; private set; } = GameSaveRestoreState.Idle;
    public static string LastRestoreFailure { get; private set; } = string.Empty;
    private static bool suppressStartupTutorialsForCurrentSlot;

    public static bool ShouldSuppressStartupTutorials => IsLoadingSavedGame || suppressStartupTutorialsForCurrentSlot;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStaticState()
    {
        IsLoadingSavedGame = false;
        RestoreState = GameSaveRestoreState.Idle;
        LastRestoreFailure = string.Empty;
        suppressStartupTutorialsForCurrentSlot = false;
    }

    public static bool HasAnySaveSlots()
    {
        return SaveSlotManager.TryGetLatestSlot(out _);
    }

    public static bool TryGetLatestSlotId(out string slotId)
    {
        if (SaveSlotManager.TryGetLatestSlot(out SaveSlotMeta meta))
        {
            slotId = meta.slotId;
            return !string.IsNullOrWhiteSpace(slotId);
        }

        slotId = string.Empty;
        return false;
    }

    public static bool SaveCurrentGame()
    {
        if (TrainingRoomVisitReset.IsRestoring)
            return false;
        Scene activeScene = SceneManager.GetActiveScene();
        GameManager manager = GameManager.Instance;

        if (manager == null && IsNonGameplayScene(activeScene.name))
            return false;

        string slotId = SaveSlotManager.EnsureActiveSlot();
        if (manager != null)
        {
            // Dialogue completion can save from OnDisable during scene unload.
            // Synchronize all result data without looking up or updating old UI.
            using (manager.SuppressUIRefresh())
                ApplyPersistentResultSnapshots();
        }

        GameSaveData previous = null;
        TryLoadGameSave(slotId, out previous);

        GameSaveData data = CaptureCurrentGame(slotId, activeScene.name, previous);
        if (data == null)
            return false;

        string slotPath = SaveSlotManager.GetSlotPath(slotId);
        Directory.CreateDirectory(slotPath);
        File.WriteAllText(
            Path.Combine(slotPath, SaveSlotManager.GameSaveFileName),
            JsonUtility.ToJson(data, true));

        SaveSlotManager.WriteSlotMeta(BuildMeta(data, previous));
        return true;
    }

    /// <summary>Capture live progress without changing the slot or saving a checkpoint.</summary>
    public static GameSaveData CaptureRoomEntryProgressSnapshot()
    {
        string slotId = SaveSlotManager.EnsureActiveSlot();
        TryLoadGameSave(slotId, out GameSaveData previous);
        GameSaveData data = CaptureCurrentGame(slotId, SceneManager.GetActiveScene().name, previous);
        return data == null ? null : JsonUtility.FromJson<GameSaveData>(JsonUtility.ToJson(data));
    }

    /// <summary>Prepare the restored progress while keeping the player's current profile preferences.</summary>
    public static GameSaveData PrepareRoomEntryProgressRestore(GameSaveData snapshot)
    {
        if (snapshot == null || snapshot.slotId != SaveSlotManager.ActiveSlotId)
            throw new InvalidOperationException("The room entry belongs to another save slot.");
        GameSaveData data = JsonUtility.FromJson<GameSaveData>(JsonUtility.ToJson(snapshot));
        data.savedAtUtc = DateTime.UtcNow.ToString("o", CultureInfo.InvariantCulture);
        if (PlayerAvatarProfile.HasSelection)
        {
            data.avatarId = PlayerAvatarProfile.SelectedAvatarId;
            data.avatarPresetName = PlayerAvatarProfile.SelectedAvatarName;
            data.playerDisplayName = PlayerAvatarProfile.PlayerDisplayName;
        }
        return data;
    }

    public static string BuildRoomEntryMetaJson(GameSaveData data) => JsonUtility.ToJson(BuildMeta(data, data), true);

    /// <summary>Exact progress rollback; does not load avatar preferences or dialogue history.</summary>
    public static void RestoreRoomEntryProgressSnapshot(GameSaveData snapshot, bool restorePlayerPosition = false)
    {
        if (snapshot == null || snapshot.slotId != SaveSlotManager.ActiveSlotId)
            return;
        RestoreGameManager(snapshot);
        if (restorePlayerPosition) RestorePlayerPosition(snapshot);
    }

    public static IEnumerator StartNewGameRoutine(string displayName = null)
    {
        IsLoadingSavedGame = false;
        RestoreState = GameSaveRestoreState.Restored;
        LastRestoreFailure = string.Empty;
        suppressStartupTutorialsForCurrentSlot = false;
        DialogueHistoryManager.Instance?.FlushPendingHistorySave();
        string newSlotId = SaveSlotManager.CreateNewSlot(displayName);
        DialogueHistoryPersistence.SaveEntriesForSlot(newSlotId, new List<DialogueHistoryEntry>());
        DialogueHistoryManager historyManager = DialogueHistoryManager.Instance ?? DialogueHistoryManager.EnsureInstance();
        historyManager?.LoadHistoryForSlot(newSlotId, forceReload: true);
        PlayerAvatarProfile.ClearSelection();
        AvatarSelectionBootstrap.RequestSelectionOnNextGameScene();
        ResetRuntimeSingletonsForNewGame();

        yield return null;
        yield return SceneManager.LoadSceneAsync(BootstrapSceneName);
    }

    public static IEnumerator LoadSlotRoutine(string slotId)
    {
        if (string.IsNullOrWhiteSpace(slotId) || !TryLoadGameSave(slotId, out GameSaveData data))
        {
            if (!TryBuildGameSaveFromMeta(slotId, out data))
            {
                MarkRestoreFailed($"Cannot load save slot '{slotId}'.");
                yield break;
            }
        }

        suppressStartupTutorialsForCurrentSlot = ShouldTreatIntroAsPlayed(data);
        IsLoadingSavedGame = true;
        RestoreState = GameSaveRestoreState.Loading;
        LastRestoreFailure = string.Empty;
        BlinkRequestRegistry.ClearAll();
        Debug.Log($"GameSaveService: Started loading save slot '{slotId}'.");
        bool completed = false;

        try
        {
            SaveSlotManager.SetActiveSlot(slotId);
            RestoreDialogueHistory(data);
            ApplyAvatarSelection(data);

            string targetScene = ResolveLoadSceneName(data.sceneName);
            yield return SceneManager.LoadSceneAsync(BootstrapSceneName);

            if (!string.Equals(targetScene, BootstrapSceneName, StringComparison.Ordinal))
                yield return SceneManager.LoadSceneAsync(targetScene);

            yield return WaitForGameManagerReady();
            if (GameManager.Instance == null)
            {
                LastRestoreFailure = "GameManager did not become ready while loading the saved game.";
                yield break;
            }

            RestoreActiveSlotRuntimeState(true);

            if (GameManager.Instance != null)
            {
                GameManager.Instance.PrimeBadgeNotificationsFromCurrentState();
                GameManager.Instance.RefreshUI();
            }

            yield return null;
            RestoreActiveSlotRuntimeState(false);
            completed = true;
        }
        finally
        {
            IsLoadingSavedGame = false;
            RestoreState = completed
                ? GameSaveRestoreState.Restored
                : GameSaveRestoreState.Failed;
            if (!completed && string.IsNullOrWhiteSpace(LastRestoreFailure))
                LastRestoreFailure = $"Loading save slot '{slotId}' was interrupted before restore completed.";
            if (completed)
                Debug.Log($"GameSaveService: Finished loading save slot '{slotId}'.");
            else
                Debug.LogWarning($"GameSaveService: {LastRestoreFailure}");
        }
    }

    public static void RestoreActiveSlotRuntimeState(bool restorePlayerPosition = false)
    {
        if (!SaveSlotManager.HasActiveSlot)
        {
            if (!SaveSlotManager.HasLegacyProgressFiles())
                return;

            SaveSlotManager.EnsureActiveSlot();
        }

        GameSaveData data = null;
        TryLoadGameSave(SaveSlotManager.ActiveSlotId, out data);
        if (data != null)
            suppressStartupTutorialsForCurrentSlot = ShouldTreatIntroAsPlayed(data);

        bool wasLoadingSavedGame = IsLoadingSavedGame;
        IsLoadingSavedGame = true;

        try
        {
            if (data != null)
            {
                ApplyAvatarSelection(data);
                RestoreGameManager(data);
            }

            // Startup restores also need history before a newly recorded line can save this slot.
            // Repeated scene restores must retain any unsaved in-memory records.
            DialogueHistoryManager historyManager = DialogueHistoryManager.Instance ?? DialogueHistoryManager.EnsureInstance();
            historyManager?.LoadHistoryForSlot(SaveSlotManager.ActiveSlotId, forceReload: false);

            ApplyPersistentResultSnapshots();

            if (restorePlayerPosition && data != null)
                RestorePlayerPosition(data);

            if (data != null)
            {
                ApplyAvatarSelection(data);
                PlayerAvatarApplier.EnsureOnPlayer()?.ApplySelectedAvatar();
            }
        }
        finally
        {
            IsLoadingSavedGame = wasLoadingSavedGame;
        }
    }

    public static IEnumerator WaitForStartupRestoreWindow()
    {
        // sceneLoaded subscribers can call this before the save runtime has registered its
        // restore. Always yield once before testing the gate, then wait for actual completion.
        do
        {
            yield return null;
        }
        while (IsLoadingSavedGame || RestoreState == GameSaveRestoreState.Loading
            || GameSaveRuntime.IsSceneRestorePending);
    }

    private static void MarkRestoreFailed(string message)
    {
        IsLoadingSavedGame = false;
        RestoreState = GameSaveRestoreState.Failed;
        LastRestoreFailure = string.IsNullOrWhiteSpace(message)
            ? "The saved game could not be restored."
            : message.Trim();
        Debug.LogWarning($"GameSaveService: {LastRestoreFailure}");
    }

    public static bool ShouldAutoRestoreInScene(string sceneName)
    {
        return !IsNonGameplayScene(sceneName);
    }

    public static bool TryLoadGameSave(string slotId, out GameSaveData data)
    {
        data = null;
        string path = SaveSlotManager.GetSlotFilePath(slotId, SaveSlotManager.GameSaveFileName);
        if (!File.Exists(path))
            return false;

        try
        {
            data = JsonUtility.FromJson<GameSaveData>(File.ReadAllText(path));
            return data != null;
        }
        catch (Exception ex)
        {
            Debug.LogWarning($"GameSaveService: Failed to load save data at {path}: {ex.Message}");
            return false;
        }
    }

    private static bool TryBuildGameSaveFromMeta(string slotId, out GameSaveData data)
    {
        data = null;
        if (!SaveSlotManager.TryReadSlotMeta(slotId, out SaveSlotMeta meta))
            return false;

        data = new GameSaveData
        {
            slotId = slotId,
            savedAtUtc = meta.savedAtUtc,
            sceneName = string.IsNullOrWhiteSpace(meta.sceneName) ? BootstrapSceneName : meta.sceneName,
            avatarId = meta.avatarId,
            avatarPresetName = meta.avatarPresetName,
            playerDisplayName = meta.playerDisplayName,
            currentModuleName = meta.currentTask,
            nextInstruction = meta.nextInstruction,
            allScore = meta.totalScore,
            currentStep = Mathf.Clamp(meta.signedOffBadgeCount, 0, LearningModuleCount),
            hasPlayedIntroDialogue = meta.signedOffBadgeCount > 0 || meta.totalScore > ProgressScoreEpsilon
        };

        return true;
    }

    private static IEnumerator WaitForGameManagerReady()
    {
        int frameCount = 0;
        while (GameManager.Instance == null && frameCount < 120)
        {
            frameCount++;
            yield return null;
        }

        yield return null;
        yield return null;
    }

    public static void ApplyPersistentResultSnapshots()
    {
        GameManager manager = GameManager.Instance;
        if (manager == null)
            return;

        bool previousSuppressState = manager.suppressBadgeNotifications;
        manager.suppressBadgeNotifications = true;

        try
        {
            if (ConceptStatsPersistentLoader.TryLoadSnapshot("concept_stats.json", out ConceptStatsSnapshot statsSnapshot))
                ConceptStatsPersistentLoader.ApplySnapshotScoreToGameManager(statsSnapshot);

            if (ConceptRoomResultsPersistence.TryLoad(ConceptRoomResultsPersistence.DefaultFileName, out ConceptRoomResultsSnapshot conceptSnapshot))
                manager.ApplyConceptRoomResults(conceptSnapshot);

            if (ProductDesignResultsPersistence.TryLoad(ProductDesignResultsPersistence.DefaultFileName, out ProductDesignResultsSnapshot productSnapshot))
                ProductDesignResultsPersistence.ApplySnapshotToGameManager(productSnapshot);
        }
        finally
        {
            manager.suppressBadgeNotifications = previousSuppressState;
        }

        manager.PrimeBadgeNotificationsFromCurrentState();
        manager.RefreshUI();
    }

    private static GameSaveData CaptureCurrentGame(string slotId, string activeSceneName, GameSaveData previous)
    {
        GameManager manager = GameManager.Instance;
        if (manager == null && previous == null)
            return null;

        string sceneName = activeSceneName;
        if (IsNonGameplayScene(sceneName) && previous != null && !IsNonGameplayScene(previous.sceneName))
            sceneName = previous.sceneName;

        string now = DateTime.UtcNow.ToString("o", CultureInfo.InvariantCulture);
        var data = previous ?? new GameSaveData();
        data.version = 1;
        data.slotId = slotId;
        data.savedAtUtc = now;
        data.sceneName = ResolveLoadSceneName(sceneName);
        if (PlayerAvatarProfile.HasSelection)
        {
            data.avatarId = PlayerAvatarProfile.SelectedAvatarId;
            data.avatarPresetName = PlayerAvatarProfile.SelectedAvatarName;
            data.playerDisplayName = PlayerAvatarProfile.PlayerDisplayName;
        }

        CapturePlayerPosition(data);

        if (manager == null)
            return data;

        manager.RecalculateAllScore();
        data.currentStep = manager.currentStep;
        data.totalSteps = manager.totalSteps;
        data.allScore = manager.AllScore;
        data.score1 = manager.Score1;
        data.score2 = manager.Score2;
        data.projectIntroductionScore = manager.ProjectIntroductionScore;
        data.requirementGenerationScore = manager.RequirementGenerationScore;
        data.functionModelingScore = manager.FunctionModelingScore;
        data.conceptDevelopmentScore = manager.ConceptDevelopmentScore;
        data.conceptTestScore = manager.ConceptTestScore;
        data.conceptScores = manager.conceptScores == null
            ? new List<float>()
            : new List<float>(manager.conceptScores);
        data.signedOffBadges = CaptureBadgeStates(manager);
        data.completedTasks = CaptureCompletedTasks(manager);
        data.overallGoal = manager.overallGoal;
        data.currentModuleName = manager.currentModuleName;
        data.currentModuleGoal = manager.currentModuleGoal;
        data.currentModuleWhy = manager.currentModuleWhy;
        data.nextInstruction = manager.nextInstruction;
        data.hasPlayedIntroDialogue = manager.hasPlayedIntroDialogue;
        return data;
    }

    private static void RestoreGameManager(GameSaveData data)
    {
        GameManager manager = GameManager.Instance;
        if (manager == null || data == null)
            return;

        manager.suppressBadgeNotifications = true;
        manager.currentStep = data.currentStep;
        manager.totalSteps = data.totalSteps > 0 ? data.totalSteps : LearningModuleCount;
        manager.Score1 = data.score1;
        manager.Score2 = data.score2;
        manager.ProjectIntroductionScore = data.projectIntroductionScore;
        manager.RequirementGenerationScore = data.requirementGenerationScore;
        manager.FunctionModelingScore = data.functionModelingScore;
        manager.ConceptDevelopmentScore = data.conceptDevelopmentScore;
        manager.ConceptTestScore = data.conceptTestScore;
        manager.conceptScores = data.conceptScores == null
            ? new List<float>()
            : new List<float>(data.conceptScores);

        manager.SetBadgeSignedOffOverrides(data.signedOffBadges);
        RestoreCompletedTasks(manager, data.completedTasks);

        if (!string.IsNullOrWhiteSpace(data.overallGoal))
            manager.overallGoal = data.overallGoal;
        if (!string.IsNullOrWhiteSpace(data.currentModuleName))
            manager.currentModuleName = data.currentModuleName;
        if (!string.IsNullOrWhiteSpace(data.currentModuleGoal))
            manager.currentModuleGoal = data.currentModuleGoal;
        if (!string.IsNullOrWhiteSpace(data.currentModuleWhy))
            manager.currentModuleWhy = data.currentModuleWhy;

        manager.nextInstruction = data.nextInstruction;
        manager.hasPlayedIntroDialogue = manager.hasPlayedIntroDialogue || ShouldTreatIntroAsPlayed(data);
        manager.RecalculateAllScore();
        manager.suppressBadgeNotifications = false;
        manager.PrimeBadgeNotificationsFromCurrentState();
        manager.RefreshUI();

        // Leaving a training room can overlap with one or more automatic restores.
        // Until the destination scene commits its exit guidance, that guidance must
        // remain authoritative over the room-only instruction stored on disk.
        TrainingRoomExitGuidance.ReapplyPendingAfterSaveRestore();
    }

    private static SaveSlotMeta BuildMeta(GameSaveData data, GameSaveData previous)
    {
        string displayName = null;
        SaveSlotMeta existingMeta;
        if (SaveSlotManager.TryReadSlotMeta(data.slotId, out existingMeta))
            displayName = existingMeta.displayName;

        string createdAtUtc = existingMeta?.createdAtUtc;
        int signedOffCount = CountTrue(data.signedOffBadges);

        return new SaveSlotMeta
        {
            slotId = data.slotId,
            displayName = string.IsNullOrWhiteSpace(displayName) ? BuildDisplayName(data) : displayName,
            playerDisplayName = data.playerDisplayName,
            avatarId = data.avatarId,
            avatarPresetName = data.avatarPresetName,
            createdAtUtc = string.IsNullOrWhiteSpace(createdAtUtc)
                ? (previous?.savedAtUtc ?? data.savedAtUtc)
                : createdAtUtc,
            savedAtUtc = data.savedAtUtc,
            sceneName = data.sceneName,
            currentTask = data.currentModuleName,
            nextInstruction = data.nextInstruction,
            signedOffBadgeCount = signedOffCount,
            internshipDay = GetInternshipDayForSignedOffCount(signedOffCount),
            totalScore = data.allScore
        };
    }

    private static void CapturePlayerPosition(GameSaveData data)
    {
        GameObject player = GameObject.FindGameObjectWithTag("Player");
        if (player == null)
            return;

        Vector3 position = player.transform.position;
        data.hasPlayerPosition = true;
        data.playerX = position.x;
        data.playerY = position.y;
        data.playerZ = position.z;
    }

    private static void RestorePlayerPosition(GameSaveData data)
    {
        if (data == null || !data.hasPlayerPosition)
            return;

        GameObject player = GameObject.FindGameObjectWithTag("Player");
        if (player != null)
            player.transform.position = new Vector3(data.playerX, data.playerY, data.playerZ);
    }

    private static void ApplyAvatarSelection(GameSaveData data)
    {
        if (data == null || string.IsNullOrWhiteSpace(data.avatarId))
            return;

        AvatarOption option = PlayerAvatarProfile.FindOption(data.avatarId) ?? PlayerAvatarProfile.Options[0];
        PlayerAvatarProfile.SaveSelection(option, data.playerDisplayName);
    }

    private static void ResetRuntimeSingletonsForNewGame()
    {
        BlinkRequestRegistry.ClearAll();

        if (GameManager.Instance != null)
            UnityEngine.Object.Destroy(GameManager.Instance.gameObject);

        if (TrainingDataLoader.Instance != null)
            TrainingDataLoader.Instance.LoadFromJson();
    }

    private static void RestoreDialogueHistory(GameSaveData data)
    {
        if (data == null)
            return;

        DialogueHistoryManager manager = DialogueHistoryManager.Instance ?? DialogueHistoryManager.EnsureInstance();
        if (manager == null)
            return;

        string slotId = string.IsNullOrWhiteSpace(data.slotId) ? SaveSlotManager.ActiveSlotId : data.slotId;
        manager.LoadHistoryForSlot(slotId, forceReload: true);
    }

    private static bool[] CaptureBadgeStates(GameManager manager)
    {
        var states = new bool[LearningModuleCount];
        for (int i = 0; i < LearningModuleCount; i++)
            states[i] = manager.HasBadge(i + 1);

        return states;
    }

    private static bool[] CaptureCompletedTasks(GameManager manager)
    {
        return new[]
        {
            manager.onboardingCompleted,
            manager.mechatronicsCompleted,
            manager.iotCompleted,
            manager.cpsCompleted,
            manager.bigDataCompleted,
            manager.projectIntroductionCompleted,
            manager.requirementGenerationCompleted,
            manager.functionModelingCompleted,
            manager.conceptDevelopmentCompleted,
            manager.conceptTestCompleted
        };
    }

    private static void RestoreCompletedTasks(GameManager manager, bool[] completedTasks)
    {
        completedTasks ??= Array.Empty<bool>();
        manager.onboardingCompleted = IsCompleted(completedTasks, 0);
        manager.mechatronicsCompleted = IsCompleted(completedTasks, 1);
        manager.iotCompleted = IsCompleted(completedTasks, 2);
        manager.cpsCompleted = IsCompleted(completedTasks, 3);
        manager.bigDataCompleted = IsCompleted(completedTasks, 4);
        manager.projectIntroductionCompleted = IsCompleted(completedTasks, 5);
        manager.requirementGenerationCompleted = IsCompleted(completedTasks, 6);
        manager.functionModelingCompleted = IsCompleted(completedTasks, 7);
        manager.conceptDevelopmentCompleted = IsCompleted(completedTasks, 8);
        manager.conceptTestCompleted = IsCompleted(completedTasks, 9);
    }

    private static bool IsCompleted(bool[] completedTasks, int index)
    {
        return index >= 0 && index < completedTasks.Length && completedTasks[index];
    }

    private static bool ShouldTreatIntroAsPlayed(GameSaveData data)
    {
        return data != null && (data.hasPlayedIntroDialogue || HasRecordedProgress(data));
    }

    private static bool HasRecordedProgress(GameSaveData data)
    {
        if (data == null)
            return false;

        if (data.currentStep > 0 || data.allScore > ProgressScoreEpsilon)
            return true;

        if (data.score1 > ProgressScoreEpsilon
            || data.score2 > ProgressScoreEpsilon
            || data.projectIntroductionScore > ProgressScoreEpsilon
            || data.requirementGenerationScore > ProgressScoreEpsilon
            || data.functionModelingScore > ProgressScoreEpsilon
            || data.conceptDevelopmentScore > ProgressScoreEpsilon
            || data.conceptTestScore > ProgressScoreEpsilon)
            return true;

        if (AnyPositiveScore(data.conceptScores))
            return true;

        return AnyTrue(data.signedOffBadges) || AnyTrue(data.completedTasks);
    }

    private static bool AnyPositiveScore(List<float> values)
    {
        if (values == null)
            return false;

        foreach (float value in values)
        {
            if (value > ProgressScoreEpsilon)
                return true;
        }

        return false;
    }

    private static bool AnyTrue(bool[] values)
    {
        if (values == null)
            return false;

        foreach (bool value in values)
        {
            if (value)
                return true;
        }

        return false;
    }

    private static string ResolveLoadSceneName(string sceneName)
    {
        if (string.IsNullOrWhiteSpace(sceneName) || IsNonGameplayScene(sceneName))
            return BootstrapSceneName;

        return sceneName;
    }

    private static bool IsNonGameplayScene(string sceneName)
    {
        return string.Equals(sceneName, MainMenuSceneName, StringComparison.Ordinal)
            || string.Equals(sceneName, EditorSceneName, StringComparison.Ordinal);
    }

    private static string BuildDisplayName(GameSaveData data)
    {
        string name = string.IsNullOrWhiteSpace(data.playerDisplayName) ? "Intern" : data.playerDisplayName.Trim();
        return $"{name} - {DateTime.Now:yyyy-MM-dd HH:mm}";
    }

    private static int CountTrue(bool[] values)
    {
        if (values == null)
            return 0;

        int count = 0;
        foreach (bool value in values)
        {
            if (value)
                count++;
        }

        return count;
    }

    private static int GetInternshipDayForSignedOffCount(int signedOffCount)
    {
        if (signedOffCount >= LearningModuleCount)
            return LearningModuleCount;

        return Mathf.Clamp(signedOffCount + 1, 1, LearningModuleCount);
    }
}
