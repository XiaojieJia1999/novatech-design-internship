using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Security.Cryptography;
using System.Text;
using GameBasedLearning.Avatar;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>Actual authored-room reset smoke tests in a temporary slot; never opens a real player slot.</summary>
[InitializeOnLoad]
public static class TrainingRoomVisitResetPlayValidation
{
    private const string Key = "TrainingRoomVisitResetPlayValidation.State";
    private const BindingFlags Fields = BindingFlags.Instance | BindingFlags.NonPublic;
    private static readonly string[] Cases = { "concept fresh", "concept resumed", "concept review", "product fresh", "product resumed", "product review" };
    private static State state;
    private static bool inTick;

    [Serializable] private sealed class Preference
    {
        public string key;
        public bool exists;
        public bool integer;
        public string text;
        public int number;
    }
    [Serializable] private sealed class State
    {
        public bool armed;
        public bool stopping;
        public string slot;
        public string previousSlot;
        public string originalScene;
        public bool originalSceneDirty;
        public string unsavedSceneBackup;
        public string previousStartScene;
        public bool previousPlayOptionsEnabled;
        public int previousPlayOptions;
        public List<Preference> preferences = new List<Preference>();
        public string savesHashBefore;
        public string savesHashAfter;
        public string stage;
        public int caseIndex;
        public int resetCount;
        public int checks;
        public int oldSceneHandle;
        public double deadline;
        public double waitUntil;
        public string expectedRun;
        public float expectedScore;
        public float expectedElapsed;
        public int expectedCorrect;
        public int expectedTotal;
        public string expectedObjectives;
        public string expectedOfficial;
        public string expectedReview;
        public string expectedCheckpoint;
        public float expectedAllScore;
        public string productSeed;
        public string result;
        public string error;
        public string reportPath;
    }

    static TrainingRoomVisitResetPlayValidation()
    {
        Load();
        EditorApplication.update -= Tick;
        EditorApplication.update += Tick;
        EditorApplication.playModeStateChanged -= OnPlayModeChanged;
        EditorApplication.playModeStateChanged += OnPlayModeChanged;
    }

    /// <summary>Call explicitly after coordinating editor ownership. Does not save or modify scene assets.</summary>
    public static string Begin()
    {
        Load();
        if (EditorApplication.isPlayingOrWillChangePlaymode || state?.armed == true)
            throw new InvalidOperationException("A play session or reset validation is already active.");
        if (SessionState.GetBool("ConceptFeedbackProbe.Armed", false))
            throw new InvalidOperationException("Stop the existing feedback probe first.");
        if (SceneManager.sceneCount != 1)
            throw new InvalidOperationException("This validation preserves one MainMenu editor scene; close other scenes before beginning.");
        string original = SceneManager.GetActiveScene().path;
        if (original != "Assets/Scenes/MainMenu.unity")
            throw new InvalidOperationException("Open the MainMenu scene before beginning this probe.");
        string root = TempRoot();
        Directory.CreateDirectory(root);
        state = new State
        {
            armed = true, slot = Path.Combine(root, "slot_probe_" + Guid.NewGuid().ToString("N")),
            previousSlot = SaveSlotManager.ActiveSlotId, originalScene = original,
            originalSceneDirty = SceneManager.GetActiveScene().isDirty,
            previousStartScene = AssetDatabase.GetAssetPath(EditorSceneManager.playModeStartScene),
            previousPlayOptionsEnabled = EditorSettings.enterPlayModeOptionsEnabled,
            previousPlayOptions = (int)EditorSettings.enterPlayModeOptions,
            savesHashBefore = HashRealSaves(), stage = "boot", deadline = EditorApplication.timeSinceStartup + 90,
            reportPath = Path.Combine(root, "last-report.json")
        };
        BackupString("GameSave.ActiveSlotId");
        foreach (string key in new[] { PlayerAvatarProfile.SelectedAvatarIdKey, PlayerAvatarProfile.SelectedAvatarNameKey,
                     PlayerAvatarProfile.PlayerDisplayNameKey, PlayerAvatarProfile.SelectedAvatarGenderKey }) BackupString(key);
        foreach (string key in new[] { GameAudioSettingsPanel.TtsEnabledKey, TtsModeSettings.OfflineModeKey,
                     TtsModeSettings.BackendKey, TtsModeSettings.CloudFailureKey }) BackupInteger(key);
        Persist();
        try
        {
            if (state.originalSceneDirty)
            {
                // Save a recovery COPY only. Unity retains the original unsaved editor scene
                // across normal Enter/Exit Play Mode; never save or reload that original here.
                string backup = "Temp/TrainingRoomVisitResetPlay/MainMenu-unsaved-backup-" + Guid.NewGuid().ToString("N") + ".unity";
                Scene originalScene = SceneManager.GetActiveScene();
                if (!EditorSceneManager.SaveScene(originalScene, backup, true))
                    throw new IOException("Could not write the optional recovery scene copy; the original remains open.");
                state.unsavedSceneBackup = Path.GetFullPath(backup);
                if (!originalScene.isDirty) EditorSceneManager.MarkSceneDirty(originalScene);
                Require(originalScene.path == state.originalScene && originalScene.isDirty,
                    "The recovery copy must preserve the original scene path and unsaved state.");
                Persist();
            }
            Directory.CreateDirectory(state.slot);
            SeedCase();
            // An absolute isolated slot follows the existing ConceptFeedbackPlayModeGuard convention.
            // Path.Combine(SavesRootPath, absoluteSlot) resolves to this project Temp directory.
            SaveSlotManager.SetActiveSlot(state.slot);
            PlayerPrefs.SetInt(GameAudioSettingsPanel.TtsEnabledKey, 0);
            PlayerPrefs.SetInt(TtsModeSettings.OfflineModeKey, 1);
            PlayerPrefs.SetInt(TtsModeSettings.BackendKey, 0);
            PlayerPrefs.Save();
            EditorSceneManager.playModeStartScene = AssetDatabase.LoadAssetAtPath<SceneAsset>(original);
            EditorSettings.enterPlayModeOptionsEnabled = false;
            EditorApplication.EnterPlaymode();
            return "Entering isolated Play Mode. Poll Status(); Stop() safely aborts. Six room/mode cases each exercise two actual confirmed resets.";
        }
        catch
        {
            RestoreEditorState();
            throw;
        }
    }

    public static string Status()
    {
        Load();
        if (state == null) return "No room reset play validation has run.";
        return JsonUtility.ToJson(new StatusReport
        {
            active = state.armed, playing = EditorApplication.isPlaying, stage = state.stage,
            testCase = state.caseIndex < Cases.Length ? Cases[state.caseIndex] : "complete", reset = state.resetCount,
            checks = state.checks, result = state.result, error = state.error, report = state.reportPath,
            realSavesUnchanged = !string.IsNullOrEmpty(state.savesHashAfter) && state.savesHashBefore == state.savesHashAfter
        }, true);
    }
    [Serializable] private sealed class StatusReport
    {
        public bool active, playing, realSavesUnchanged;
        public string stage, testCase, result, error, report;
        public int reset, checks;
    }

    public static string Stop()
    {
        if (state == null) Load();
        if (state?.armed != true) return Status();
        if (string.IsNullOrEmpty(state.result)) state.result = "Stopped by caller.";
        state.stopping = true;
        Persist();
        if (EditorApplication.isPlayingOrWillChangePlaymode) EditorApplication.ExitPlaymode();
        else RestoreEditorState();
        return "Stopping; the temporary slot stays selected through runtime teardown, then preferences and MainMenu are restored.";
    }

    private static void Tick()
    {
        if (inTick || state?.armed != true || state.stopping || !EditorApplication.isPlaying || EditorApplication.isCompiling) return;
        inTick = true;
        try
        {
            Require(SaveSlotManager.ActiveSlotId == state.slot, "Runtime escaped the isolated slot.", false);
            if (EditorApplication.timeSinceStartup > state.deadline)
                throw new TimeoutException("Timed out at " + state.stage + " / " + Cases[state.caseIndex]);
            if (EditorApplication.timeSinceStartup < state.waitUntil) return;
            switch (state.stage)
            {
                case "boot":
                    Require(GameSaveRuntime.BeginLoadSlot(state.slot), "Could not start the isolated save load.");
                    Move("room");
                    break;
                case "room":
                    if (GameSaveService.IsLoadingSavedGame || SceneManager.GetActiveScene().name != SceneName()) return;
                    ChooseMode();
                    if (!TrainingRoomVisitReset.CanReset) return;
                    if (Review() && Find<TrainingReviewFlow>()?.IsPractice != true) return;
                    CaptureExpected();
                    var controller = Find<TrainingRoomResetController>();
                    Require(controller != null && controller.TryShow(), "The authored reset button must open its confirmation.");
                    Require(controller.IsOpen && Time.timeScale == 0, "Confirmation must pause the actual room.");
                    string beforeCancel = HashDirectory(state.slot);
                    controller.CancelButton.onClick.Invoke();
                    Require(!controller.IsOpen && Time.timeScale > 0 && HashDirectory(state.slot) == beforeCancel,
                        "Cancel must resume the room without changing saved progress.");
                    Move("mutate", .1);
                    break;
                case "mutate":
                    if (ConceptRoomPauseController.IsGameplayInputBlocked) return;
                    SimulateDiscardedProgress();
                    var reset = Find<TrainingRoomResetController>();
                    Require(reset != null && reset.TryShow(), "The actual confirmation must reopen before reset.");
                    state.oldSceneHandle = SceneManager.GetActiveScene().handle;
                    Move("reloaded", .15);
                    reset.ConfirmButton.onClick.Invoke();
                    break;
                case "reloaded":
                    if (SceneManager.GetActiveScene().handle == state.oldSceneHandle || !TrainingRoomVisitReset.CanReset) return;
                    VerifyRestored();
                    state.resetCount++;
                    if (state.resetCount < 2) Move("mutate", .1);
                    else
                    {
                        state.caseIndex++;
                        if (state.caseIndex == Cases.Length)
                        {
                            state.result = "PASS: six authored-room cases and twelve confirmed reloads; " + state.checks + " checks.";
                            Stop();
                        }
                        else
                        {
                            SceneManager.LoadScene("MainMenu");
                            Move("between", .3);
                        }
                    }
                    break;
                case "between":
                    if (SceneManager.GetActiveScene().name != "MainMenu") return;
                    SeedCase();
                    state.resetCount = 0;
                    Require(GameSaveRuntime.BeginLoadSlot(state.slot), "Could not load the next isolated room case.");
                    Move("room");
                    break;
            }
        }
        catch (Exception ex)
        {
            state.error = ex.ToString();
            state.result = "FAIL: " + Cases[Math.Min(state.caseIndex, Cases.Length - 1)] + " / " + state.stage;
            Debug.LogError(state.result + "\n" + ex);
            Stop();
        }
        finally { Persist(); inTick = false; }
    }

    private static void ChooseMode()
    {
        TrainingReviewFlow flow = Find<TrainingReviewFlow>();
        if (flow == null) return;
        GameObject panel = Field<GameObject>(flow, "modePanel");
        if (panel == null || !panel.activeInHierarchy) return;
        Button button = Field<Button>(flow, Review() ? "practiceButton" : "fullRunButton");
        Require(button != null && button.interactable, "The authored mode button must be available.");
        button.onClick.Invoke();
    }

    private static void CaptureExpected()
    {
        state.expectedAllScore = GameManager.Instance.AllScore;
        state.expectedOfficial = OfficialJson();
        if (!Review()) state.expectedReview = ReviewJson();
        if (Review()) return;
        if (Concept())
        {
            ConceptRoomSessionEntry s = Find<ConceptRoomSessionRuntime>().CurrentSession;
            state.expectedRun = s.runId; state.expectedScore = s.currentScore;
            state.expectedElapsed = Resumed() ? 41 : 0;
            state.expectedCorrect = s.correctSubmissions; state.expectedTotal = s.totalSubmissions;
            state.expectedObjectives = string.Join("|", s.completedObjectiveIds);
            Require(s.assessmentSourceResolved, "Concept entry must freeze its local assessment source before reset is enabled.");
            Require(!Resumed() || s.runId == "probe-concept-resumed", "The resumed concept case must restore its preseeded run.");
        }
        else
        {
            ProductDesignRoomSessionEntry s = Find<ProductDesignRoomSessionRuntime>().CurrentSession;
            state.expectedRun = s.runId; state.expectedScore = s.score;
            state.expectedElapsed = Resumed() ? 42 : 0;
            state.expectedCorrect = s.correctSubmissions; state.expectedTotal = s.totalSubmissions;
            state.expectedCheckpoint = s.checkpointStateJson;
            if (!Resumed()) state.productSeed = JsonUtility.ToJson(s);
            Require(!Resumed() || s.runId == "probe-product-resumed", "The resumed product case must restore its preseeded run.");
        }
    }

    private static void SimulateDiscardedProgress()
    {
        if (!Review() && Concept())
        {
            ConceptRoomSessionEntry s = Find<ConceptRoomSessionRuntime>().CurrentSession;
            TrainingDataLoader.Instance.RestoreRoomRuntimeState("mechatronics", null, 9, 8, 9, s.assessmentVariantIndex);
            s.currentScore = 9; s.elapsedSeconds = 500; s.correctSubmissions = 8; s.totalSubmissions = 9;
            s.completedObjectiveIds.Add("probe-abandoned-objective");
            ConceptRoomSessionPersistence.SaveRoomSession(s);
        }
        else if (!Review())
        {
            ProductDesignRoomSessionEntry s = Find<ProductDesignRoomSessionRuntime>().CurrentSession;
            s.score = 9; s.elapsedSeconds = 500; s.correctSubmissions = 8; s.totalSubmissions = 9;
            s.checkpointStateJson = "{\"discarded\":true}"; s.checkpointStepId = "discarded-step";
            ProductDesignRoomSessionPersistence.Save(s);
        }
        TrainingReviewRoomRecord review = TrainingReviewPersistence.Load(RoomKey(), state.slot);
        review.results.Add(new TrainingReviewResult { unitId = "probe-discarded-unit", score = 1, maxScore = 1, mastered = true, attempts = 7 });
        review.activeUnitId = "probe-discarded-unit";
        Require(TrainingReviewPersistence.Save(review, state.slot), "Fixture practice change must save before reset.");
        if (Concept())
        {
            var result = Read<ConceptRoomResultsSnapshot>(ConceptRoomResultsPersistence.DefaultFileName);
            ConceptRoomResultEntry own = result.rooms.Find(r => r.roomId == "mechatronics");
            own.score = 10; own.latestAttemptScore = 10; own.completionCount += 1; own.marryReviewed = false;
            result.latestRoomId = "mechatronics";
            Write(ConceptRoomResultsPersistence.DefaultFileName, result);
        }
        else
        {
            var result = Read<ProductDesignResultsSnapshot>(ProductDesignResultsPersistence.DefaultFileName);
            ProductDesignLevelResultEntry own = result.levels.Find(r => r.levelId == "project_intro");
            own.score = 10; own.latestAttemptScore = 10; own.marryReviewed = false;
            result.latestLevelId = "project_intro";
            Write(ProductDesignResultsPersistence.DefaultFileName, result);
        }
        GameSaveService.ApplyPersistentResultSnapshots();
        GameManager.Instance.SetNextInstruction("Discard this visit's instruction.");
        GameSaveService.SaveCurrentGame();
    }

    private static void VerifyRestored()
    {
        Require(SceneManager.GetActiveScene().name == SceneName(), "Reset must reload the same authored room.");
        Require(!TrainingRoomVisitReset.IsRestoring && !ConceptRoomPauseController.IsPauseActive && Time.timeScale > 0,
            "Reset must release its save/input/time guards.");
        Require(OfficialJson() == state.expectedOfficial, "Reset must restore the previous signed formal result exactly.");
        Require(ReviewJson() == state.expectedReview, "Reset must restore pre-entry review records exactly.");
        Require(Mathf.Abs(GameManager.Instance.AllScore - state.expectedAllScore) < .01f, "The official Dashboard total must return to its entry value.");
        Require(GameManager.Instance.nextInstruction != "Discard this visit's instruction.", "The discarded instruction must not survive scene restore.");
        if (Review())
        {
            TrainingReviewFlow flow = Find<TrainingReviewFlow>();
            Require(flow != null && flow.IsPractice && !flow.IsUnitRunning, "Review reset must return to its directory without starting a unit.");
            Require(Field<object>(flow, "selected") == null, "No review unit may auto-select after reset.");
            return;
        }
        if (Concept())
        {
            ConceptRoomSessionEntry s = Find<ConceptRoomSessionRuntime>().CurrentSession;
            Require(s.runId == state.expectedRun && s.currentScore == state.expectedScore, "Concept reset must retain its entry run and score.");
            Require(s.correctSubmissions == state.expectedCorrect && s.totalSubmissions == state.expectedTotal
                && string.Join("|", s.completedObjectiveIds) == state.expectedObjectives, "Concept submissions and checkpoint objectives must return to entry.");
            Require(s.elapsedSeconds >= state.expectedElapsed && s.elapsedSeconds < state.expectedElapsed + 8,
                "Concept reset must discard the simulated 500 seconds.");
        }
        else
        {
            ProductDesignRoomSessionEntry s = Find<ProductDesignRoomSessionRuntime>().CurrentSession;
            Require(s.runId == state.expectedRun && s.score == state.expectedScore, "Product reset must retain its entry run and score.");
            Require(s.correctSubmissions == state.expectedCorrect && s.totalSubmissions == state.expectedTotal
                && s.checkpointStateJson == state.expectedCheckpoint, "Product reset must restore its initial participant checkpoint.");
            Require(s.elapsedSeconds >= state.expectedElapsed && s.elapsedSeconds < state.expectedElapsed + 8,
                "Product reset must discard the simulated 500 seconds.");
        }
    }

    private static void SeedCase()
    {
        string now = DateTime.UtcNow.ToString("o");
        var game = new GameSaveData
        {
            slotId = state.slot, sceneName = SceneName(), savedAtUtc = now, hasPlayedIntroDialogue = true,
            avatarId = "InternEngineer_01", avatarPresetName = "Alex", playerDisplayName = "Reset Probe",
            signedOffBadges = Enumerable.Repeat(true, 10).ToArray(), completedTasks = Enumerable.Repeat(true, 10).ToArray(),
            score1 = 8, conceptScores = new List<float> { 7, 7, 7, 7 }, projectIntroductionScore = 7,
            requirementGenerationScore = 7, functionModelingScore = 7, conceptDevelopmentScore = 7, conceptTestScore = 7,
            currentStep = 10, currentModuleName = "Isolated reset validation", nextInstruction = "Probe entry instruction"
        };
        Write(SaveSlotManager.GameSaveFileName, game);
        Write(SaveSlotManager.MetaFileName, new SaveSlotMeta { slotId = state.slot, displayName = "Temporary reset validation", sceneName = game.sceneName, createdAtUtc = now, savedAtUtc = now });
        var concepts = new ConceptRoomResultsSnapshot { latestRoomId = "big_data" };
        foreach (string id in new[] { "mechatronics", "iot", "cps", "big_data" })
            concepts.rooms.Add(new ConceptRoomResultEntry
            {
                roomId = id, score = 7, maxScore = 10, badgeUnlocked = true, signedOffEver = true, marryReviewed = true,
                completionCount = 2, completedAtUtc = "2026-01-01T00:00:00Z", hasLatestAttempt = true,
                latestAttemptScore = 7, latestAttemptMaxScore = 10, latestAttemptCompletedAtUtc = "2026-01-01T00:00:00Z",
                latestAttemptObjectiveMastery = new List<ConceptObjectiveMasteryEntry>(), latestAttemptFinalAssessments = new List<ConceptObjectiveMasteryEntry>()
            });
        Write(ConceptRoomResultsPersistence.DefaultFileName, concepts);
        var products = new ProductDesignResultsSnapshot { latestLevelId = "concept_test" };
        foreach (string id in new[] { "project_intro", "requirement_generation", "function_modeling", "concept_development", "concept_test" })
            products.levels.Add(new ProductDesignLevelResultEntry
            {
                levelId = id, score = 7, maxScore = 10, badgeUnlocked = true, signedOffEver = true, marryReviewed = true,
                completedAtUtc = "2026-01-01T00:00:00Z", hasLatestAttempt = true, latestAttemptScore = 7, latestAttemptMaxScore = 10,
                latestAttemptCompletedAtUtc = "2026-01-01T00:00:00Z"
            });
        Write(ProductDesignResultsPersistence.DefaultFileName, products);
        var conceptSessions = new ConceptRoomSessionsSnapshot();
        if (Concept() && Resumed()) conceptSessions.rooms.Add(new ConceptRoomSessionEntry
        {
            roomId = "mechatronics", runId = "probe-concept-resumed", runKind = ConceptRoomRunKind.Revision,
            status = ConceptRoomSessionStatus.InProgress, assessmentSourceResolved = true, scoringExplanationCompleted = true,
            currentScore = 3, maxScore = 10, elapsedSeconds = 41, correctSubmissions = 1, totalSubmissions = 2,
            completedObjectiveIds = new List<string> { "mech_overview" }, currentObjectiveId = "mech_sensors",
            createdAtUtc = now, updatedAtUtc = now
        });
        Write(ConceptRoomSessionPersistence.DefaultFileName, conceptSessions);
        var productSessions = new ProductDesignRoomSessionsSnapshot();
        if (!Concept() && Resumed())
        {
            if (string.IsNullOrEmpty(state.productSeed)) throw new InvalidOperationException("The fresh product case must supply a valid participant checkpoint first.");
            var session = JsonUtility.FromJson<ProductDesignRoomSessionEntry>(state.productSeed);
            session.runId = "probe-product-resumed"; session.openingCompleted = true; session.elapsedSeconds = 42;
            productSessions.levels.Add(session);
        }
        Write(ProductDesignRoomSessionPersistence.DefaultFileName, productSessions);
        Write(TrainingReviewPersistence.FileName, new TrainingReviewSnapshot
        {
            rooms = new List<TrainingReviewRoomRecord>
            {
                new TrainingReviewRoomRecord { key = "concept:mechatronics", activeUnitId = "", results = new List<TrainingReviewResult> { new TrainingReviewResult { unitId = "probe-prior-concept", score = 1, maxScore = 1, mastered = true, attempts = 2 } } },
                new TrainingReviewRoomRecord { key = "product:project_intro", activeUnitId = "", results = new List<TrainingReviewResult> { new TrainingReviewResult { unitId = "probe-prior-product", score = 1, maxScore = 1, mastered = true, attempts = 2 } } }
            }
        });
        // A review mode can auto-select a weak item immediately. The reset contract is
        // the pre-entry record, before that first activeUnitId write occurs.
        state.expectedReview = JsonUtility.ToJson(Read<TrainingReviewSnapshot>(TrainingReviewPersistence.FileName)
            .rooms.Find(r => r.key == RoomKey()));
    }

    private static void OnPlayModeChanged(PlayModeStateChange change)
    {
        Load();
        if (state?.armed == true && change == PlayModeStateChange.EnteredEditMode) RestoreEditorState();
    }

    private static void RestoreEditorState()
    {
        if (state?.armed != true) return;
        try
        {
            // Teardown has completed; no OnApplicationQuit/OnDestroy can now write into the original slot.
            SaveSlotManager.SetActiveSlot(state.previousSlot);
            foreach (Preference p in state.preferences)
            {
                if (!p.exists) PlayerPrefs.DeleteKey(p.key);
                else if (p.integer) PlayerPrefs.SetInt(p.key, p.number);
                else PlayerPrefs.SetString(p.key, p.text);
            }
            PlayerPrefs.Save();
            EditorSceneManager.playModeStartScene = string.IsNullOrEmpty(state.previousStartScene)
                ? null : AssetDatabase.LoadAssetAtPath<SceneAsset>(state.previousStartScene);
            EditorSettings.enterPlayModeOptions = (EnterPlayModeOptions)state.previousPlayOptions;
            EditorSettings.enterPlayModeOptionsEnabled = state.previousPlayOptionsEnabled;
            if (SceneManager.GetActiveScene().path != state.originalScene)
            {
                if (state.originalSceneDirty || SceneManager.GetActiveScene().isDirty)
                    throw new InvalidOperationException("The editor did not return to its unsaved MainMenu. It was not reopened or overwritten; recovery copy: " + state.unsavedSceneBackup);
                EditorSceneManager.OpenScene(state.originalScene);
            }
            if (state.originalSceneDirty && !SceneManager.GetActiveScene().isDirty)
                EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
            state.savesHashAfter = HashRealSaves();
            if (state.savesHashBefore != state.savesHashAfter)
            {
                state.error += "\nReal save files changed during validation.";
                state.result = "FAIL: real save isolation";
            }
            string full = Path.GetFullPath(state.slot);
            string allowed = TempRoot().TrimEnd(Path.DirectorySeparatorChar) + Path.DirectorySeparatorChar;
            if (!full.StartsWith(allowed, StringComparison.OrdinalIgnoreCase)
                || !Path.GetFileName(full).StartsWith("slot_probe_", StringComparison.Ordinal))
                throw new InvalidOperationException("Refusing to clean a path outside the exact probe slot prefix.");
            if (Directory.Exists(full)) Directory.Delete(full, true);
        }
        catch (Exception ex) { state.error += "\nCleanup: " + ex; state.result = "FAIL: cleanup requires attention"; }
        finally
        {
            state.armed = false; state.stopping = false; state.stage = "finished";
            Persist();
            File.WriteAllText(state.reportPath, Status());
            Debug.Log("Room reset Play Mode validation: " + state.result + " Report: " + state.reportPath);
        }
    }

    private static T Find<T>() where T : Component => UnityEngine.Object.FindObjectsByType<T>(FindObjectsInactive.Include, FindObjectsSortMode.None)
        .FirstOrDefault(v => v.gameObject.scene == SceneManager.GetActiveScene());
    private static T Field<T>(object owner, string name) => (T)owner.GetType().GetField(name, Fields).GetValue(owner);
    private static bool Concept() => state.caseIndex < 3;
    private static bool Resumed() => state.caseIndex % 3 == 1;
    private static bool Review() => state.caseIndex % 3 == 2;
    private static string SceneName() => Concept() ? "RoomMechantronics" : "ProjectIntroductionRoom";
    private static string RoomKey() => Concept() ? "concept:mechatronics" : "product:project_intro";
    private static string TempRoot() => Path.GetFullPath(Path.Combine(Application.dataPath, "../Temp/TrainingRoomVisitResetPlay"));
    private static void Write<T>(string file, T data) => File.WriteAllText(Path.Combine(state.slot, file), JsonUtility.ToJson(data, true));
    private static T Read<T>(string file) => JsonUtility.FromJson<T>(File.ReadAllText(Path.Combine(state.slot, file)));
    private static string OfficialJson() => Concept()
        ? JsonUtility.ToJson(Read<ConceptRoomResultsSnapshot>(ConceptRoomResultsPersistence.DefaultFileName).rooms.Find(r => r.roomId == "mechatronics"))
        : JsonUtility.ToJson(Read<ProductDesignResultsSnapshot>(ProductDesignResultsPersistence.DefaultFileName).levels.Find(r => r.levelId == "project_intro"));
    private static string ReviewJson() => JsonUtility.ToJson(TrainingReviewPersistence.Load(RoomKey(), state.slot));
    private static void Move(string stage, double delay = 0)
    {
        state.stage = stage; state.deadline = EditorApplication.timeSinceStartup + 60;
        state.waitUntil = EditorApplication.timeSinceStartup + delay; Persist();
    }
    private static void Require(bool value, string message, bool count = true)
    {
        if (!value) throw new InvalidOperationException(message);
        if (count) state.checks++;
    }
    private static void BackupString(string key) => state.preferences.Add(new Preference { key = key, exists = PlayerPrefs.HasKey(key), text = PlayerPrefs.GetString(key, "") });
    private static void BackupInteger(string key) => state.preferences.Add(new Preference { key = key, exists = PlayerPrefs.HasKey(key), integer = true, number = PlayerPrefs.GetInt(key, 0) });
    private static void Load()
    {
        string json = SessionState.GetString(Key, "");
        state = string.IsNullOrEmpty(json) ? null : JsonUtility.FromJson<State>(json);
    }
    private static void Persist() { if (state != null) SessionState.SetString(Key, JsonUtility.ToJson(state)); }
    private static string HashRealSaves() => HashDirectory(SaveSlotManager.SavesRootPath);
    private static string HashDirectory(string directory)
    {
        if (!Directory.Exists(directory)) return "absent";
        using (SHA256 hash = SHA256.Create())
        {
            var text = new StringBuilder();
            foreach (string file in Directory.GetFiles(directory, "*", SearchOption.AllDirectories).OrderBy(p => p, StringComparer.Ordinal))
                text.Append(file.Substring(directory.Length)).Append(':').Append(Convert.ToBase64String(hash.ComputeHash(File.ReadAllBytes(file)))).Append('\n');
            return Convert.ToBase64String(hash.ComputeHash(Encoding.UTF8.GetBytes(text.ToString())));
        }
    }
}
