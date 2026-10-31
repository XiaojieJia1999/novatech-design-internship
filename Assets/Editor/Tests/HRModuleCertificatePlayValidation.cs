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
public static class HRModuleCertificatePlayValidation
{
    private const string Key = "HRModuleCertificatePlayValidation.State";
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
        public bool armed, stopping, originalDirty, previousPlayOptionsEnabled, allowServices, checkedUnauthorizedServices;
        public string root, slot, previousSlot, originalScene, recoveryCopy, previousStartScene;
        public int previousPlayOptions, checks, moduleIndex, sceneHandle;
        public string stage, afterLoad, error, runtimeError, result, reportPath, savesHashBefore, savesHashAfter;
        public string officeNextSlot, officeNextCase, officeAction;
        public string finalTitle, finalBody, finalRecognition, claimHash, signedClaimHash, baseline;
        public double deadline, waitUntil, nextLineAt;
        public int advancedLines, selectedOptions;
        public List<Preference> preferences = new List<Preference>();
    }

    static HRModuleCertificatePlayValidation()
    {
        Load();
        EditorApplication.update -= Tick;
        EditorApplication.update += Tick;
        EditorApplication.playModeStateChanged -= PlayChanged;
        EditorApplication.playModeStateChanged += PlayChanged;
        Application.logMessageReceived -= RuntimeLogReceived;
        Application.logMessageReceived += RuntimeLogReceived;
    }

    public static string Begin()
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
            armed = true, root = root, slot = Path.Combine(root, "locked"), previousSlot = SaveSlotManager.ActiveSlotId,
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
                string copy = "Temp/HRModuleCertificatePlay/MainMenu-recovery-" + Guid.NewGuid().ToString("N") + ".unity";
                if (!EditorSceneManager.SaveScene(original, copy, true))
                    throw new IOException("Could not create a recovery copy of the unsaved MainMenu.");
                state.recoveryCopy = Path.GetFullPath(copy);
                if (!original.isDirty) EditorSceneManager.MarkSceneDirty(original);
                Require(original.path == state.originalScene && original.isDirty, "The recovery copy must preserve the original unsaved scene.");
            }
            Seed("locked", 0);
            Seed("pending", 1);
            Seed("signed", 2);
            Seed("final", 3);
            SaveSlotManager.SetActiveSlot(state.slot);
            PlayerPrefs.SetInt(GameAudioSettingsPanel.TtsEnabledKey, 0);
            PlayerPrefs.SetInt(TtsModeSettings.OfflineModeKey, 1);
            PlayerPrefs.SetInt(TtsModeSettings.BackendKey, 0);
            PlayerPrefs.Save();
            EditorSceneManager.playModeStartScene = AssetDatabase.LoadAssetAtPath<SceneAsset>(state.originalScene);
            EditorSettings.enterPlayModeOptionsEnabled = false;
            Persist();
            EditorApplication.EnterPlaymode();
            return "HR Play Mode validation started in four isolated Temp slots. Poll Status(); Stop() safely restores editor settings and preferences. Real Yarn dialogue is advanced through its public line API.";
        }
        catch
        {
            Restore();
            throw;
        }
    }

    public static string Status()
    {
        Load();
        if (state == null) return "No HR module certificate Play Mode validation has run.";
        return JsonUtility.ToJson(new StatusReport
        {
            active = state.armed, playing = EditorApplication.isPlaying, stage = state.stage, checks = state.checks,
            result = state.result, error = state.error, runtimeError = state.runtimeError,
            report = state.reportPath, advancedLines = state.advancedLines,
            selectedOptions = state.selectedOptions,
            realSavesUnchanged = !string.IsNullOrEmpty(state.savesHashAfter) && state.savesHashBefore == state.savesHashAfter
        }, true);
    }
    [Serializable] private sealed class StatusReport
    {
        public bool active, playing, realSavesUnchanged;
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
            HREndingCertificateController hr = FindHR();
            if (hr != null && !GameSaveService.IsLoadingSavedGame && !state.allowServices)
                Require(hr.servicesPanel == null || !hr.servicesPanel.activeInHierarchy,
                    "The certificate picker appeared before an explicit eligible menu choice in " + state.stage + ".", false);
            if (hr != null && !GameSaveService.IsLoadingSavedGame) AdvanceDialogue(hr);
            switch (state.stage)
            {
                case "boot": LoadSlot("locked", "locked"); break;
                case "loading":
                    if (!RuntimeReady(hr)) return;
                    ValidateBindings(hr);
                    state.baseline = Progress();
                    Move("reception", .25);
                    break;
                case "reception":
                    if (VisibleOptions().Length == 0) return;
                    Require(hr.dialogueRunner.IsDialogueRunning && !hr.servicesPanel.activeInHierarchy && !hr.IsCertificateVisible,
                        "Reception must wait for a real Yarn choice without showing the picker.");
                    if (state.afterLoad == "locked" || state.afterLoad == "locked-final" || state.afterLoad == "pending" || state.afterLoad == "isolated")
                    {
                        ValidateLocked(hr);
                        if (!state.checkedUnauthorizedServices)
                        {
                            state.checkedUnauthorizedServices = true;
                            hr.ShowServices();
                            Require(!hr.servicesPanel.activeInHierarchy, "An explicit ShowServices call without eligibility must return to reception instead of showing an empty picker.");
                            Move("unauthorized-services", .5);
                            break;
                        }
                        RequireOptionSet("How do I get a certificate for a module?", "When can I collect my internship certificate?", "I'll head back to the main office.");
                        if (state.afterLoad == "locked")
                        {
                            SelectOption("How do I get a certificate for a module?");
                            AwaitOffice("locked", "locked-final", "Asking about module requirements");
                        }
                        else if (state.afterLoad == "locked-final")
                        {
                            SelectOption("When can I collect my internship certificate?");
                            Move("unsigned-final-explanation", .3);
                        }
                        else
                        {
                            Require(ConceptRoomResultsPersistence.TryGetLatestResult(out ConceptRoomResultEntry pending)
                                && pending.score >= 5 && !pending.marryReviewed && !pending.signedOffEver,
                                "The pending fixture must contain a passing result that Marry has not signed off.");
                            SelectOption("I'll head back to the main office.");
                            AwaitOffice("signed", state.afterLoad == "isolated" ? "restored" : "skip", "Leaving unsigned HR reception");
                        }
                    }
                    else
                    {
                        RequireOptionSet("Let's take a look.", "I'll come back later.");
                        Require(ConceptRoomResultsPersistence.TryLoad(ConceptRoomResultsPersistence.DefaultFileName, out ConceptRoomResultsSnapshot signedResults)
                            && signedResults.rooms.Count == 4 && signedResults.rooms.All(r => r.signedOffEver && !r.marryReviewed
                                && r.hasLatestAttempt && r.latestAttemptScore < 5),
                            "The eligible reception must use historical sign-off despite the latest low-score revision.");
                        if (state.afterLoad == "skip")
                        {
                            Require(!File.Exists(ClaimsPath()), "The historical save must start without a claim file.");
                            SelectOption("I'll come back later.");
                            AwaitOffice("signed", "collect", "Deferring eligible certificates");
                        }
                        else
                        {
                            state.allowServices = true;
                            SelectOption("Let's take a look.");
                            Move("menu-opened", .25);
                        }
                    }
                    break;
                case "unauthorized-services":
                    if (VisibleOptions().Length == 0) return;
                    Require(hr.dialogueRunner.IsDialogueRunning && !hr.servicesPanel.activeInHierarchy,
                        "Unauthorized ShowServices must keep the user in a valid reception dialogue.");
                    Move("reception");
                    break;
                case "unsigned-final-explanation":
                    if (VisibleOptions().Length == 0) return;
                    VerifyDirectFinalExplanation();
                    RequireOptionSet("I'll head back to the main office.");
                    Require(!hr.servicesPanel.activeInHierarchy && !hr.IsCertificateVisible,
                        "Final requirements must not show a picker when no certificate is eligible.");
                    SelectOption("I'll head back to the main office.");
                    AwaitOffice("pending", "pending", "Asking about final requirements without a sign-off");
                    break;
                case "menu-opened":
                    Require(!hr.servicesPanel.activeInHierarchy || !hr.dialogueRunner.IsDialogueRunning,
                        "The menu choice must finish its farewell line before the certificate picker opens.", false);
                    if (!ServicesReady(hr)) return;
                    Require(hr.moduleCertificates.All(m => m.button.interactable), "Explicitly opening certificates must offer all signed modules.");
                    Require(!hr.IsCertificateVisible, "Opening the list must not issue a certificate.");
                    VerifyProgress("Explicitly opening the picker");
                    Move(state.afterLoad, .2);
                    break;
                case "office":
                    if (SceneManager.GetActiveScene().name != "GameScene" || GameSaveRuntime.IsSceneRestorePending) return;
                    Require(!File.Exists(ClaimsPath()), "Leaving HR without collecting must not create claims.");
                    VerifyProgress(state.officeAction);
                    LoadSlot(state.officeNextSlot, state.officeNextCase);
                    break;
                case "collect":
                    hr.servicesReturnButton.onClick.Invoke();
                    state.allowServices = false;
                    AwaitOffice("signed", "collect-final", "Leaving the explicitly opened certificate list");
                    break;
                case "collect-final":
                    Require(!GameManager.Instance.HasBadge(10), "The module-only fixture must not have final sign-off.");
                    state.allowServices = false;
                    hr.finalCertificateButton.onClick.Invoke();
                    Move("locked-final-explanation", .3);
                    break;
                case "locked-final-explanation":
                    if (VisibleOptions().Length == 0) return;
                    VerifyDirectFinalExplanation();
                    RequireOptionSet("I'll look at my module certificates.", "I'll head back to the main office.");
                    Require(!hr.servicesPanel.activeInHierarchy && !hr.IsCertificateVisible,
                        "Clicking the locked final certificate must directly explain its condition without opening another picker.");
                    VerifyProgress("Reading the locked final certificate requirements");
                    state.allowServices = true;
                    SelectOption("I'll look at my module certificates.");
                    Move("collect-after-explanation", .25);
                    break;
                case "collect-after-explanation":
                    Require(!hr.servicesPanel.activeInHierarchy || !hr.dialogueRunner.IsDialogueRunning,
                        "The final-requirements return choice must finish dialogue before reopening the picker.", false);
                    if (!ServicesReady(hr)) return;
                    state.moduleIndex = 0;
                    StartModule(hr, Modules[0], "module");
                    break;
                case "module":
                    if (!CertificateReady(hr)) return;
                    VerifyModule(hr, Modules[state.moduleIndex]);
                    VerifyProgress("Module collection");
                    state.claimHash = HashFile(ClaimsPath());
                    hr.ShowServices();
                    StartModule(hr, Modules[state.moduleIndex], "repeat");
                    break;
                case "repeat":
                    if (!CertificateReady(hr)) return;
                    VerifyModule(hr, Modules[state.moduleIndex]);
                    Require(HashFile(ClaimsPath()) == state.claimHash, "Viewing an already collected certificate must not rewrite its record.");
                    VerifyProgress("Repeat viewing");
                    hr.ShowServices();
                    state.moduleIndex++;
                    if (state.moduleIndex < Modules.Length) StartModule(hr, Modules[state.moduleIndex], "module");
                    else
                    {
                        Require(GameSaveService.SaveCurrentGame(), "The signed fixture must support a normal save.");
                        state.signedClaimHash = HashFile(ClaimsPath());
                        LoadSlot("pending", "isolated");
                    }
                    break;
                case "restored":
                    Require(HashFile(ClaimsPath()) == state.signedClaimHash, "The four collected certificates must survive save/load.");
                    foreach (string id in Modules)
                        Require(ModuleCertificateClaimsPersistence.TryGetClaimed(id, out bool claimed, out _) && claimed,
                            "Reload must restore the independent claim for " + id + ".");
                    Require(hr.moduleCertificates.All(m => m.button.interactable && m.actionText.text == "View"),
                        "The reloaded service list must offer View for each collected module.");
                    LoadSlot("final", "final-first");
                    break;
                case "final-first":
                    Require(Enumerable.Range(1, 10).All(GameManager.Instance.HasBadge), "The final fixture must restore ten signed-off badges.");
                    Require(!File.Exists(ClaimsPath()), "Final certification must be tested before any module certificate collection.");
                    state.finalTitle = hr.certificateTitleText.text;
                    state.finalBody = hr.certificateBodyText.text;
                    state.finalRecognition = hr.recognitionText.text;
                    hr.SelectFinalCertificate();
                    Move("final-visible");
                    break;
                case "final-visible":
                    if (!CertificateReady(hr)) return;
                    VerifyFinal(hr);
                    Require(!File.Exists(ClaimsPath()), "Final certification must not collect module certificates implicitly.");
                    // The existing final Yarn intentionally changes its completion guidance; module actions must preserve that result.
                    state.baseline = Progress();
                    hr.ShowServices();
                    StartModule(hr, "mechatronics", "after-final-module");
                    break;
                case "after-final-module":
                    if (!CertificateReady(hr)) return;
                    VerifyModule(hr, "mechatronics");
                    VerifyProgress("Collecting after internship completion");
                    hr.ShowServices();
                    hr.SelectFinalCertificate();
                    Move("final-restored");
                    break;
                case "final-restored":
                    if (!CertificateReady(hr)) return;
                    VerifyFinal(hr);
                    VerifyProgress("Returning to the final certificate");
                    hr.ShowServices();
                    StartModule(hr, "iot", "module-restored");
                    break;
                case "module-restored":
                    if (!CertificateReady(hr)) return;
                    VerifyModule(hr, "iot");
                    VerifyProgress("Returning from final to another module");
                    Require(state.advancedLines > 0 && state.selectedOptions >= 10, "Actual Yarn lines and reception choices must have been exercised.");
                    state.result = "PASS: consent-based HR reception, direct final requirements, actual Yarn options, four independent module claims, optional exit, save/load isolation and final/module switching; " + state.checks + " checks.";
                    Stop();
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

    private static void AwaitOffice(string nextSlot, string nextCase, string action)
    {
        VerifyProgress(action);
        state.officeNextSlot = nextSlot;
        state.officeNextCase = nextCase;
        state.officeAction = action;
        Move("office", .3);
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

    private static void ValidateLocked(HREndingCertificateController hr)
    {
        Require(hr != null && !hr.servicesPanel.activeInHierarchy && !hr.IsCertificateVisible,
            "Unsigned users must remain in reception without a certificate picker.");
        hr.RefreshServices();
        Require(hr.moduleCertificates.All(m => !m.button.interactable && m.actionText.text == "Locked"), "Unsigned module certificate buttons must remain locked.");
        foreach (string id in Modules) hr.SelectModuleCertificate(id);
        hr.ShowCertificate();
        Require(!hr.IsCertificateVisible && string.IsNullOrEmpty(hr.SelectedModuleId), "Direct calls must not bypass the sign-off requirement.");
        Require(!File.Exists(ClaimsPath()), "Locked selections must not create collection records.");
        VerifyProgress("Unsigned selection");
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

    private static void VerifyFinal(HREndingCertificateController hr)
    {
        Require(string.IsNullOrEmpty(hr.SelectedModuleId) && hr.certificateTitleText.text == state.finalTitle
            && hr.certificateBodyText.text == state.finalBody && hr.recognitionText.text == state.finalRecognition,
            "The final certificate must restore its original title, body and recognition wording.");
        Require(!hr.moduleBadgeImage.gameObject.activeSelf && hr.GetCertificatePdfFileName().Contains("_Internship_Certificate.pdf"),
            "Final certification must restore its own artwork visibility and PDF name.");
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

    private static void Seed(string name, int kind)
    {
        string directory = Path.Combine(state.root, name);
        Directory.CreateDirectory(directory);
        string now = DateTime.UtcNow.ToString("o");
        bool signed = kind >= 2;
        bool final = kind == 3;
        var badges = new bool[10];
        if (signed) for (int i = 0; i < (final ? 10 : 5); i++) badges[i] = true;
        var game = new GameSaveData
        {
            slotId = directory, sceneName = "HRDepartment", savedAtUtc = now, hasPlayedIntroDialogue = true,
            avatarId = "InternEngineer_01", avatarPresetName = "Alex", playerDisplayName = "Certificate Probe",
            signedOffBadges = badges, completedTasks = (bool[])badges.Clone(), score1 = signed ? 8 : 0,
            conceptScores = Enumerable.Repeat(signed ? 8f : 0f, 4).ToList(), currentStep = final ? 10 : signed ? 5 : 0,
            projectIntroductionScore = final ? 8 : 0, requirementGenerationScore = final ? 8 : 0,
            functionModelingScore = final ? 8 : 0, conceptDevelopmentScore = final ? 8 : 0, conceptTestScore = final ? 8 : 0,
            currentModuleName = "Isolated HR certificate validation",
            nextInstruction = final ? "Enter the HR Department for final internship certification"
                : signed ? "Go to the project area, then enter the Project Introduction room"
                : "Continue the existing assignment."
        };
        Write(directory, SaveSlotManager.GameSaveFileName, game);
        Write(directory, SaveSlotManager.MetaFileName, new SaveSlotMeta
        { slotId = directory, displayName = "Temporary HR certificate validation", sceneName = "HRDepartment", createdAtUtc = now, savedAtUtc = now });
        var concepts = new ConceptRoomResultsSnapshot { latestRoomId = "big_data" };
        if (kind > 0)
        {
            foreach (string id in Modules)
                concepts.rooms.Add(new ConceptRoomResultEntry
                {
                    roomId = id, conceptName = id, score = 8, maxScore = 10, badgeUnlocked = true,
                    marryReviewed = false, signedOffEver = signed, previouslySignedOff = signed,
                    completedAtUtc = "2026-01-01T00:00:00Z", completionCount = signed ? 2 : 1,
                    hasLatestAttempt = true, latestAttemptScore = signed ? 2 : 8, latestAttemptMaxScore = 10,
                    latestAttemptBadgeUnlocked = !signed, latestAttemptCompletedAtUtc = "2026-01-02T00:00:00Z"
                });
        }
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
    private static string TempRoot() => Path.GetFullPath(Path.Combine(Application.dataPath, "../Temp/HRModuleCertificatePlay"));
    private static string ClaimsPath() => Path.Combine(state.slot, ModuleCertificateClaimsPersistence.FileName);
    private static void Write<T>(string directory, string file, T value) => File.WriteAllText(Path.Combine(directory, file), JsonUtility.ToJson(value, true));
    private static void Move(string stage, double delay = 0)
    {
        state.stage = stage; state.deadline = EditorApplication.timeSinceStartup + 90;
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
