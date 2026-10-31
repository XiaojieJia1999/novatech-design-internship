using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using GameBasedLearning.Avatar;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Yarn.Unity;

/// <summary>Runs the authored HR scene and real Yarn nodes against disposable project Temp saves.</summary>
[InitializeOnLoad]
public static class HRSingleModuleCertificatePlayValidation
{
    private const string Key = "HRSingleModuleCertificatePlayValidation.State";
    private static readonly string[] Modules = { "mechatronics", "iot", "cps", "big_data" };
    private static State state;
    private static bool inTick;

    [Serializable] private sealed class Preference
    {
        public string key, text;
        public bool exists, integer;
        public int number;
    }
    [Serializable] private sealed class State
    {
        public bool armed, stopping, originalDirty, previousPlayOptionsEnabled, allowServices, pauseForPdf;
        public string root, slot, previousSlot, originalScene, recoveryCopy, previousStartScene;
        public int previousPlayOptions, checks, moduleIndex;
        public string stage, afterLoad, error, runtimeError, result, reportPath, savesHashBefore, savesHashAfter;
        public string claimHash, signedClaimHash, baseline;
        public double deadline, waitUntil, nextLineAt;
        public int advancedLines, selectedOptions;
        public List<Preference> preferences = new List<Preference>();
        public OfflineFlowVoiceEvidence voice = new OfflineFlowVoiceEvidence();
    }

    static HRSingleModuleCertificatePlayValidation()
    {
        Load();
        EditorApplication.update -= Tick;
        EditorApplication.update += Tick;
        EditorApplication.playModeStateChanged -= PlayChanged;
        EditorApplication.playModeStateChanged += PlayChanged;
        Application.logMessageReceived -= RuntimeLogReceived;
        Application.logMessageReceived += RuntimeLogReceived;
    }

    public static string Begin() => BeginInternal(false, false);
    public static string BeginOfflineVoice() => BeginInternal(false, true);
    public static string BeginOnlineVoice() => BeginInternal(false, true, true);

    public static string BeginWithPdfPause() => BeginInternal(true, false);

    private static string BeginInternal(bool pauseForPdf, bool offlineVoice, bool online = false)
    {
        Load();
        if (EditorApplication.isPlayingOrWillChangePlaymode || state?.armed == true)
            throw new InvalidOperationException("Finish the current Play Mode session before HR validation.");
        if (SceneManager.sceneCount != 1 || SceneManager.GetActiveScene().path != "Assets/Scenes/MainMenu.unity")
            throw new InvalidOperationException("Open only MainMenu before beginning HR validation.");
        if (SessionState.GetBool("ConceptFeedbackProbe.Armed", false))
            throw new InvalidOperationException("Stop the existing feedback probe first.");

        string root = Path.Combine(TempRoot(), "run_" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(root);
        Scene original = SceneManager.GetActiveScene();
        state = new State
        {
            voice = new OfflineFlowVoiceEvidence { enabled = offlineVoice, online = online }, armed = true, pauseForPdf = pauseForPdf, root = root, slot = Path.Combine(root, Modules[0]), previousSlot = SaveSlotManager.ActiveSlotId,
            originalScene = original.path, originalDirty = original.isDirty,
            previousStartScene = AssetDatabase.GetAssetPath(EditorSceneManager.playModeStartScene),
            previousPlayOptionsEnabled = EditorSettings.enterPlayModeOptionsEnabled,
            previousPlayOptions = (int)EditorSettings.enterPlayModeOptions,
            savesHashBefore = HashDirectory(SaveSlotManager.SavesRootPath), stage = "boot",
            deadline = EditorApplication.timeSinceStartup + 120,
            reportPath = Path.Combine(TempRoot(), "last-report.json")
        };
        BackupString("GameSave.ActiveSlotId");
        foreach (string key in new[] { PlayerAvatarProfile.SelectedAvatarIdKey, PlayerAvatarProfile.SelectedAvatarNameKey,
            PlayerAvatarProfile.PlayerDisplayNameKey, PlayerAvatarProfile.SelectedAvatarGenderKey }) BackupString(key);
        foreach (string key in new[] { GameAudioSettingsPanel.TtsEnabledKey, TtsModeSettings.OfflineModeKey,
            TtsModeSettings.BackendKey, TtsModeSettings.CloudFailureKey }) BackupInteger(key);
        Persist();
        try
        {
            if (state.originalDirty)
            {
                string copy = "Temp/HRSingleModuleCertificatePlay/MainMenu-recovery-" + Guid.NewGuid().ToString("N") + ".unity";
                if (!EditorSceneManager.SaveScene(original, copy, true))
                    throw new IOException("Could not create a recovery copy of the unsaved MainMenu.");
                state.recoveryCopy = Path.GetFullPath(copy);
                if (!original.isDirty) EditorSceneManager.MarkSceneDirty(original);
                Require(original.path == state.originalScene && original.isDirty, "The recovery copy must preserve the original unsaved scene.");
            }
            for (int i = 0; i < Modules.Length; i++) Seed(Modules[i], i);
            SaveSlotManager.SetActiveSlot(state.slot);
            OfflineFlowVoiceValidation.Configure(state.voice);
            PlayerPrefs.SetInt(GameAudioSettingsPanel.TtsEnabledKey, offlineVoice ? 1 : 0);
            PlayerPrefs.SetInt(TtsModeSettings.OfflineModeKey, online ? 0 : 1);
            PlayerPrefs.SetInt(TtsModeSettings.BackendKey, 0);
            if (online) PlayerPrefs.DeleteKey(TtsModeSettings.CloudFailureKey);
            PlayerPrefs.Save();
            EditorSceneManager.playModeStartScene = AssetDatabase.LoadAssetAtPath<SceneAsset>(state.originalScene);
            EditorSettings.enterPlayModeOptionsEnabled = false;
            Persist();
            EditorApplication.EnterPlaymode();
            return "HR Play Mode validation started in four single-module isolated Temp slots. Poll Status(); Stop() safely restores editor settings and preferences. Real Yarn dialogue is advanced through its public line API.";
        }
        catch
        {
            Restore();
            throw;
        }
    }

    public static string ContinueAfterPdf()
    {
        Load();
        if (state?.armed != true || state.stage != "pdf-inspection" || !EditorApplication.isPlaying)
            throw new InvalidOperationException("The single-module validation is not paused for PDF inspection.");
        Require(state.advancedLines > 0 && state.selectedOptions == 12,
            "Four cases must complete their actual Yarn reception, rejection, issuance and restored reception.");
        state.result = "PASS: each assigned module alone (badges 1 + one of 2-5), three other modules locked, final locked, actual Yarn issuance, idempotent viewing and save/load persistence; " + state.checks + " checks. PDF inspection was a separate manual step.";
        return Stop();
    }

    public static string Status()
    {
        Load();
        if (state == null) return "No HR module certificate Play Mode validation has run.";
        return JsonUtility.ToJson(new StatusReport
        {
            active = state.armed, playing = EditorApplication.isPlaying, stage = state.stage, checks = state.checks,
            voice = state.voice, result = state.result, error = state.error, runtimeError = state.runtimeError,
            report = state.reportPath, advancedLines = state.advancedLines,
            selectedOptions = state.selectedOptions,
            realSavesUnchanged = !string.IsNullOrEmpty(state.savesHashAfter) && state.savesHashBefore == state.savesHashAfter
        }, true);
    }
    [Serializable] private sealed class StatusReport
    {
        public bool active, playing, realSavesUnchanged;
        public OfflineFlowVoiceEvidence voice;
        public int checks, advancedLines, selectedOptions;
        public string stage, result, error, runtimeError, report;
    }

    public static string Stop()
    {
        if (state == null) Load();
        if (state?.armed != true) return Status();
        if (string.IsNullOrEmpty(state.result)) state.result = "Stopped by caller.";
        state.stopping = true;
        Persist();
        if (EditorApplication.isPlayingOrWillChangePlaymode) EditorApplication.ExitPlaymode();
        else Restore();
        return "Stopping; the Temp slot remains selected until runtime teardown completes, then the original editor state is restored.";
    }

    private static void Tick()
    {
        if (inTick || state?.armed != true || state.stopping || !EditorApplication.isPlaying || EditorApplication.isCompiling) return;
        inTick = true;
        try
        {
            if (!string.IsNullOrEmpty(state.runtimeError))
                throw new InvalidOperationException("Runtime logged an error during the HR validation:\n" + state.runtimeError);
            Require(SaveSlotManager.ActiveSlotId == state.slot, "Runtime escaped the isolated slot.", false);
            if (EditorApplication.timeSinceStartup > state.deadline)
                throw new TimeoutException("Timed out in " + state.stage);
            if (EditorApplication.timeSinceStartup < state.waitUntil) return;
            if (!OfflineFlowVoiceValidation.Ready(state.voice)) return;
            OfflineFlowVoiceValidation.Tick(state.voice, VoiceSceneKey());
            HREndingCertificateController hr = FindHR();
            if (hr != null && !GameSaveService.IsLoadingSavedGame && !state.allowServices)
                Require(hr.servicesPanel == null || !hr.servicesPanel.activeInHierarchy,
                    "The certificate picker appeared before an explicit eligible menu choice in " + state.stage + ".", false);
            if (hr != null && !GameSaveService.IsLoadingSavedGame) AdvanceDialogue(hr);
            switch (state.stage)
            {
                case "boot":
                    state.moduleIndex = 0;
                    LoadSlot(Modules[state.moduleIndex], "initial");
                    break;
                case "loading":
                    if (!RuntimeReady(hr)) return;
                    ValidateBindings(hr);
                    state.baseline = Progress();
                    int expectedBadge = state.moduleIndex + 2;
                    Require(Enumerable.Range(1, 10).All(number => GameManager.Instance.HasBadge(number)
                        == (number == 1 || number == expectedBadge)),
                        "Only onboarding and the assigned module may be signed off in " + Modules[state.moduleIndex]);
                    Require(ConceptRoomResultsPersistence.TryLoad(ConceptRoomResultsPersistence.DefaultFileName,
                        out ConceptRoomResultsSnapshot results) && results.rooms.Count == 1
                        && results.rooms[0].roomId == Modules[state.moduleIndex] && results.rooms[0].signedOffEver,
                        "The fixture must contain exactly one signed module result.");
                    Move("reception", .25);
                    break;
                case "reception":
                    if (VisibleOptions().Length == 0) return;
                    Require(hr.dialogueRunner.IsDialogueRunning && !hr.servicesPanel.activeInHierarchy && !hr.IsCertificateVisible,
                        "Single-module reception must wait for explicit consent.");
                    RequireOptionSet("Let's take a look.", "I'll come back later.");
                    state.allowServices = true;
                    SelectOption("Let's take a look.");
                    Move("menu", .25);
                    break;
                case "menu":
                    if (!ServicesReady(hr)) return;
                    VerifySingleModuleMenu(hr, state.afterLoad == "restored");
                    VerifyProgress("Opening single-module list");
                    if (state.afterLoad == "restored")
                    {
                        Require(HashFile(ClaimsPath()) == state.signedClaimHash, "The sole claim survives save/load byte-for-byte.");
                        StartModule(hr, Modules[state.moduleIndex], "restored-view");
                        Require(!hr.dialogueRunner.IsDialogueRunning, "Reloaded View must not replay issuance dialogue.");
                    }
                    else
                    {
                        Require(!File.Exists(ClaimsPath()), "New single-module slot must not inherit previous claims.");
                        state.allowServices = false;
                        hr.finalCertificateButton.onClick.Invoke();
                        Move("final-locked", .25);
                    }
                    break;
                case "final-locked":
                    if (VisibleOptions().Length == 0) return;
                    VerifyDirectFinalExplanation();
                    RequireOptionSet("I'll look at my module certificates.", "I'll head back to the main office.");
                    Require(!hr.IsCertificateVisible && !hr.servicesPanel.activeInHierarchy,
                        "One signed module must not unlock the final internship certificate.");
                    VerifyProgress("Single-module final certificate rejection");
                    state.allowServices = true;
                    SelectOption("I'll look at my module certificates.");
                    Move("collect", .25);
                    break;
                case "collect":
                    if (!ServicesReady(hr)) return;
                    VerifySingleModuleMenu(hr, false);
                    foreach (string id in Modules.Where(id => id != Modules[state.moduleIndex]))
                    {
                        hr.SelectModuleCertificate(id);
                        Require(string.IsNullOrEmpty(hr.SelectedModuleId) && !hr.dialogueRunner.IsDialogueRunning
                            && hr.servicesPanel.activeInHierarchy && !File.Exists(ClaimsPath()),
                            "Direct selection cannot issue another module: " + id);
                    }
                    StartModule(hr, Modules[state.moduleIndex], "issued");
                    Require(hr.dialogueRunner.IsDialogueRunning && !File.Exists(ClaimsPath()),
                        "First collection must run the real Yarn dialogue before claiming.");
                    break;
                case "issued":
                    if (!CertificateReady(hr)) return;
                    VerifyModule(hr, Modules[state.moduleIndex]);
                    VerifyOnlyAssignedClaim();
                    VerifyProgress("Single-module issuance");
                    state.claimHash = HashFile(ClaimsPath());
                    hr.ShowServices();
                    VerifySingleModuleMenu(hr, true);
                    StartModule(hr, Modules[state.moduleIndex], "repeat");
                    Require(!hr.dialogueRunner.IsDialogueRunning, "View must not replay issuance dialogue.");
                    break;
                case "repeat":
                    if (!CertificateReady(hr)) return;
                    VerifyModule(hr, Modules[state.moduleIndex]);
                    VerifyOnlyAssignedClaim();
                    Require(HashFile(ClaimsPath()) == state.claimHash, "Viewing a collected module does not rewrite its claim.");
                    VerifyProgress("Repeat single-module viewing");
                    Require(GameSaveService.SaveCurrentGame(), "Single-module fixture supports ordinary saving.");
                    state.signedClaimHash = HashFile(ClaimsPath());
                    LoadSlot(Modules[state.moduleIndex], "restored");
                    break;
                case "restored-view":
                    if (!CertificateReady(hr)) return;
                    VerifyModule(hr, Modules[state.moduleIndex]);
                    VerifyOnlyAssignedClaim();
                    Require(HashFile(ClaimsPath()) == state.signedClaimHash, "Viewing after reload preserves the original claim.");
                    VerifyProgress("View after single-module save/load");
                    if (state.moduleIndex == Modules.Length - 1 && state.pauseForPdf)
                    {
                        state.stage = "pdf-inspection";
                        state.deadline = double.MaxValue;
                        state.result = "PAUSED: four single-module cases reached their final visible certificate; inspect Big Data PDF, then call ContinueAfterPdf().";
                        Persist();
                        break;
                    }
                    state.moduleIndex++;
                    if (state.moduleIndex < Modules.Length) LoadSlot(Modules[state.moduleIndex], "initial");
                    else
                    {
                        Require(state.advancedLines > 0 && state.selectedOptions == 12,
                            "All four cases must exercise reception, final rejection and restored reception Yarn choices.");
                        OfflineFlowVoiceValidation.Complete(state.voice, Modules.Select(module => "HRDepartment:" + module).ToArray());
                        state.result = "PASS: each assigned module alone (badges 1 + one of 2-5), three other modules locked, final locked, actual Yarn issuance, idempotent viewing and save/load persistence; " + state.checks + " checks.";
                        Stop();
                    }
                    break;
            }
        }

        catch (Exception ex)
        {
            state.error = ex.ToString();
            state.result = "FAIL: " + state.stage;
            Debug.LogError(state.result + "\n" + ex);
            Stop();
        }
        finally { Persist(); inTick = false; }
    }

    private static void AdvanceDialogue(HREndingCertificateController hr)
    {
        if (hr.dialogueRunner == null || !hr.dialogueRunner.IsDialogueRunning
            || EditorApplication.timeSinceStartup < state.nextLineAt) return;
        if (OfflineFlowVoiceValidation.HoldLine(state.voice, VoiceSceneKey())) return;
        // These are Yarn's normal line-input APIs. Completion events and commands run naturally.
        hr.dialogueRunner.RequestHurryUpLine();
        hr.dialogueRunner.RequestNextLine();
        state.advancedLines++;
        state.nextLineAt = EditorApplication.timeSinceStartup + .2;
    }

    private static bool RuntimeReady(HREndingCertificateController hr)
    {
        return !GameSaveService.IsLoadingSavedGame && !GameSaveRuntime.IsSceneRestorePending
            && GameSaveService.RestoreState == GameSaveRestoreState.Restored
            && SceneManager.GetActiveScene().name == "HRDepartment" && hr != null
            && hr.dialogueRunner != null && hr.servicesPanel != null;
    }

    private static bool ServicesReady(HREndingCertificateController hr) => RuntimeReady(hr)
        && !hr.dialogueRunner.IsDialogueRunning && hr.servicesPanel.activeInHierarchy;

    private static OptionItem[] VisibleOptions() => UnityEngine.Object.FindObjectsByType<OptionItem>(FindObjectsInactive.Include, FindObjectsSortMode.None)
        .Where(option => option.isActiveAndEnabled && option.gameObject.activeInHierarchy && option.IsInteractable()
            && option.OnOptionSelected != null && !option.completionToken.IsCancellationRequested).ToArray();

    private static string OptionText(OptionItem option) => option.Option.Line.TextWithoutCharacterName.Text.Trim();

    private static void RequireOptionSet(params string[] expected)
    {
        string[] actual = VisibleOptions().Select(OptionText).OrderBy(s => s, StringComparer.Ordinal).ToArray();
        Require(actual.SequenceEqual(expected.OrderBy(s => s, StringComparer.Ordinal)),
            "Unexpected HR choices: " + string.Join(" | ", actual) + "; expected: " + string.Join(" | ", expected));
    }

    private static void SelectOption(string text)
    {
        OptionItem[] matches = VisibleOptions().Where(option => OptionText(option) == text).ToArray();
        Require(matches.Length == 1, "The actual Yarn UI must offer exactly one option: " + text);
        matches[0].InvokeOptionSelected();
        state.selectedOptions++;
    }

    private static void VerifyDirectFinalExplanation()
    {
        List<DialogueHistoryEntry> entries = DialogueHistoryManager.Instance?.ExportEntries();
        DialogueHistoryEntry firstLine = entries?.FirstOrDefault(entry => entry.nodeName == "HR_AccessDenied"
            && entry.kind == "line" && entry.speaker == "Sofia");
        Require(firstLine != null && firstLine.text.Contains("final product design report") && !firstLine.text.TrimEnd().EndsWith("?", StringComparison.Ordinal),
            "The first final-requirements line must state the approval condition directly, without asking a second general question.");
    }

    private static bool CertificateReady(HREndingCertificateController hr)
    {
        return hr != null && hr.IsCertificateVisible && !hr.dialogueRunner.IsDialogueRunning
            && hr.certificateCanvasGroup != null && hr.certificateCanvasGroup.interactable;
    }

    private static void ValidateBindings(HREndingCertificateController hr)
    {
        Require(hr.moduleCertificates.Length == 4 && Modules.All(id => hr.moduleCertificates.Count(m => m != null && m.moduleId == id) == 1),
            "The authored HR list must contain exactly one entry for each concept module.");
        Require(hr.moduleCertificates.All(m => m.button != null && m.statusText != null && m.actionText != null && m.badgeSprite != null),
            "Module buttons, labels and existing badge art must be Inspector-bound.");
        Require(hr.servicesReturnButton != null && hr.backToCertificatesButton != null && hr.finalCertificateButton != null
            && hr.certificateTitleText != null && hr.certificateBodyText != null && hr.recognitionText != null
            && hr.moduleBadgeImage != null && hr.recipientNameText != null, "HR service/certificate references must be bound.");
        Require(!hr.IsCertificateVisible && !hr.servicesPanel.activeInHierarchy,
            "Entering HR must begin reception without automatically showing services or granting a certificate.");
    }

    private static void StartModule(HREndingCertificateController hr, string id, string next)
    {
        Require(hr != null && !hr.dialogueRunner.IsDialogueRunning, "The HR runner must be ready for a module selection.");
        HRModuleCertificateOption option = hr.moduleCertificates.Single(m => m.moduleId == id);
        Require(option.button.interactable, "The eligible module's authored button must be interactable.");
        option.button.onClick.Invoke();
        Require(hr.SelectedModuleId == id, "The actual button must select its own module.");
        Move(next);
    }

    private static void VerifyModule(HREndingCertificateController hr, string id)
    {
        HRModuleCertificateOption option = hr.moduleCertificates.Single(m => m.moduleId == id);
        Require(hr.SelectedModuleId == id && hr.certificateTitleText.text == option.certificateTitle
            && hr.certificateBodyText.text == option.certificateBody && hr.recognitionText.text == option.recognitionText,
            "The certificate must display the selected module's authored content.");
        Require(hr.moduleBadgeImage.gameObject.activeInHierarchy && hr.moduleBadgeImage.sprite == option.badgeSprite,
            "The certificate must display its own module badge.");
        Require(hr.recipientNameText.text == "Certificate Probe" && hr.GetCertificatePdfFileName().Contains("_" + id + "_Certificate.pdf"),
            "The recipient and PDF filename must describe this player and module.");
        Require(ModuleCertificateClaimsPersistence.TryGetClaimed(id, out bool claimed, out _) && claimed,
            "Showing a first certificate must persist that module's collection.");
    }

    private static void LoadSlot(string name, string after)
    {
        state.slot = Path.Combine(state.root, name);
        state.afterLoad = after;
        state.allowServices = false;
        Require(GameSaveRuntime.BeginLoadSlot(state.slot), "Could not start isolated slot load: " + name);
        Move("loading", .3);
    }

    private static string Progress()
    {
        GameManager manager = GameManager.Instance;
        Require(manager != null, "GameManager must be available.", false);
        return manager.nextInstruction + "|" + manager.currentStep + "|" + manager.StoryDay + "|" + manager.AllScore.ToString("R")
            + "|" + string.Join(",", Enumerable.Range(1, 10).Select(n => manager.HasBadge(n) ? "1" : "0"))
            + "|" + string.Join(",", manager.conceptScores.Select(v => v.ToString("R")));
    }
    private static void VerifyProgress(string action) => Require(Progress() == state.baseline, action + " must preserve Next Step, score, badges, progress and internship day.");

    private static void VerifySingleModuleMenu(HREndingCertificateController hr, bool collected)
    {
        string assigned = Modules[state.moduleIndex];
        Require(hr.servicesPanel.activeInHierarchy && !hr.IsCertificateVisible, "The real certificate picker must be visible.");
        foreach (HRModuleCertificateOption module in hr.moduleCertificates)
        {
            bool eligible = module.moduleId == assigned;
            Require(module.button.interactable == eligible, "Only assigned module can be selected: " + module.moduleId);
            Require(module.actionText.text == (eligible ? collected ? "View" : "Collect" : "Locked"),
                "Action label must match sole-module eligibility: " + module.moduleId);
        }
        Require(!GameManager.Instance.HasBadge(10) && hr.finalCertificateStatusText.text.Contains("Awaiting"),
            "Final certificate must continue to require final sign-off.");
    }

    private static void VerifyOnlyAssignedClaim()
    {
        foreach (string id in Modules)
            Require(ModuleCertificateClaimsPersistence.TryGetClaimed(id, out bool claimed, out string error)
                && claimed == (id == Modules[state.moduleIndex]), "Exactly the assigned module is claimed: " + id);
    }

    private static void Seed(string name, int kind)
    {
        string directory = Path.Combine(state.root, name);
        Directory.CreateDirectory(directory);
        string now = DateTime.UtcNow.ToString("o");
        var badges = new bool[10];
        badges[0] = true;
        badges[kind + 1] = true;
        var scores = new List<float> { 0, 0, 0, 0 };
        scores[kind] = 8;
        Write(directory, SaveSlotManager.GameSaveFileName, new GameSaveData
        {
            slotId = directory, sceneName = "HRDepartment", savedAtUtc = now, hasPlayedIntroDialogue = true,
            avatarId = "InternEngineer_01", avatarPresetName = "Alex", playerDisplayName = "Certificate Probe",
            signedOffBadges = badges, completedTasks = (bool[])badges.Clone(), score1 = 8,
            conceptScores = scores, currentStep = 1,
            currentModuleName = "Assigned module: " + name,
            nextInstruction = "Assigned module completed. Collect its certificate from HR."
        });
        Write(directory, SaveSlotManager.MetaFileName, new SaveSlotMeta
        {
            slotId = directory, displayName = "Temporary single-module HR validation: " + name,
            sceneName = "HRDepartment", createdAtUtc = now, savedAtUtc = now
        });
        var concepts = new ConceptRoomResultsSnapshot { latestRoomId = name };
        concepts.rooms.Add(new ConceptRoomResultEntry
        {
            roomId = name, conceptName = name, score = 8, maxScore = 10, badgeUnlocked = true,
            marryReviewed = true, signedOffEver = true, previouslySignedOff = false,
            completedAtUtc = "2026-01-01T00:00:00Z", completionCount = 1,
            hasLatestAttempt = true, latestAttemptScore = 8, latestAttemptMaxScore = 10,
            latestAttemptBadgeUnlocked = true, latestAttemptCompletedAtUtc = "2026-01-01T00:00:00Z"
        });
        Write(directory, ConceptRoomResultsPersistence.DefaultFileName, concepts);
    }


    private static void PlayChanged(PlayModeStateChange change)
    {
        Load();
        if (state?.armed == true && change == PlayModeStateChange.EnteredEditMode) Restore();
    }

    private static void RuntimeLogReceived(string message, string stackTrace, LogType type)
    {
        if (state?.armed != true || (!Application.isPlaying && !state.stopping) || !string.IsNullOrEmpty(state.runtimeError)
            || !string.IsNullOrEmpty(state.error)) return;

        // This is a narrow, isolated runtime smoke test. Any exception/error/assertion is a failure,
        // including Yarn errors surfaced asynchronously after an option choice has been cancelled.
        // Normal informational output and warnings do not fail the run.
        if (type != LogType.Exception && type != LogType.Error && type != LogType.Assert) return;
        state.runtimeError = "[" + type + "] stage=" + state.stage + "\n" + message + "\n" + stackTrace;
        state.result = "FAIL: runtime error in " + state.stage;
        Persist();
        // Do not stop or log from inside the log callback. Tick performs safe shutdown; if this
        // arrives during teardown, Restore still records a failed result before finalizing.
    }

    private static void Restore()
    {
        if (state?.armed != true) return;
        try
        {
            // Runtime teardown is over: no scene autosave can now write into the restored real slot.
            OfflineFlowVoiceValidation.Restore(state.voice);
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
                if (state.originalDirty || SceneManager.GetActiveScene().isDirty)
                    throw new InvalidOperationException("The editor did not restore its unsaved MainMenu; no scene was overwritten. Recovery copy: " + state.recoveryCopy);
                EditorSceneManager.OpenScene(state.originalScene);
            }
            if (state.originalDirty && !SceneManager.GetActiveScene().isDirty)
                EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
            state.savesHashAfter = HashDirectory(SaveSlotManager.SavesRootPath);
            if (state.savesHashBefore != state.savesHashAfter)
                throw new InvalidOperationException("Real save file hashes changed during validation.");
            string full = Path.GetFullPath(state.root);
            string allowed = TempRoot().TrimEnd(Path.DirectorySeparatorChar) + Path.DirectorySeparatorChar;
            if (!full.StartsWith(allowed, StringComparison.OrdinalIgnoreCase) || !Path.GetFileName(full).StartsWith("run_", StringComparison.Ordinal))
                throw new InvalidOperationException("Refusing to clean a directory outside the unique HR validation run.");
            if (Directory.Exists(full)) Directory.Delete(full, true);
        }
        catch (Exception ex) { state.error += "\nCleanup: " + ex; state.result = "FAIL: cleanup requires attention"; }
        finally
        {
            if (!string.IsNullOrEmpty(state.runtimeError))
            {
                state.result = "FAIL: runtime error";
                if (string.IsNullOrEmpty(state.error)) state.error = state.runtimeError;
            }
            state.armed = false; state.stopping = false; state.stage = "finished";
            Persist();
            File.WriteAllText(state.reportPath, Status());
            Debug.Log("HR certificate Play Mode validation: " + state.result + " Report: " + state.reportPath);
        }
    }

    private static HREndingCertificateController FindHR() => UnityEngine.Object.FindObjectsByType<HREndingCertificateController>(FindObjectsInactive.Include, FindObjectsSortMode.None)
        .FirstOrDefault(hr => hr.gameObject.scene == SceneManager.GetActiveScene());
    private static string TempRoot() => Path.GetFullPath(Path.Combine(Application.dataPath, "../Temp/HRSingleModuleCertificatePlay"));
    private static string ClaimsPath() => Path.Combine(state.slot, ModuleCertificateClaimsPersistence.FileName);
    private static void Write<T>(string directory, string file, T value) => File.WriteAllText(Path.Combine(directory, file), JsonUtility.ToJson(value, true));
    private static void Move(string stage, double delay = 0)
    {
        state.stage = stage; state.deadline = EditorApplication.timeSinceStartup + (state.voice.enabled ? 420 : 90);
        state.waitUntil = EditorApplication.timeSinceStartup + delay; Persist();
    }
    private static string VoiceSceneKey()
        => SceneManager.GetActiveScene().name == "HRDepartment" && state.moduleIndex < Modules.Length
            ? "HRDepartment:" + Modules[state.moduleIndex] : null;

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
    private static string HashFile(string path)
    {
        if (!File.Exists(path)) return "absent";
        using (SHA256 hash = SHA256.Create()) return Convert.ToBase64String(hash.ComputeHash(File.ReadAllBytes(path)));
    }
    private static string HashDirectory(string directory)
    {
        if (!Directory.Exists(directory)) return "absent";
        using (SHA256 hash = SHA256.Create())
        {
            var combined = new StringBuilder();
            foreach (string file in Directory.GetFiles(directory, "*", SearchOption.AllDirectories).OrderBy(p => p, StringComparer.Ordinal))
                combined.Append(file.Substring(directory.Length)).Append(':').Append(HashFile(file)).Append('\n');
            return Convert.ToBase64String(hash.ComputeHash(Encoding.UTF8.GetBytes(combined.ToString())));
        }
    }
}
