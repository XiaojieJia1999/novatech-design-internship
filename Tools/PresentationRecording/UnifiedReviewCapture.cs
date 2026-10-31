// External capture helper. No Assets, authored content, grades or review results
// are overwritten. Stages clone genuine progress into newly-created slots.
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Security.Cryptography;
using System.Text.RegularExpressions;
using GameBasedLearning.Avatar;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Yarn.Unity;

public static class UnifiedReviewCapture
{
    const string Key = "NovaTech.PresentationRecording.Unified.";
    const BindingFlags Flags = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance;
    static string Root => Path.GetFullPath(Path.Combine(Application.dataPath, "..", "output", "recordings", "presentation-20261027-unified"));
    static readonly string[] PrefKeys = { "GameSave.ActiveSlotId", "PlayerAvatar.SelectedAvatarId", "PlayerAvatar.SelectedAvatarName", "PlayerAvatar.PlayerDisplayName", "PlayerAvatar.SelectedAvatarGender" };
    static readonly string[] StageNames = { "intro", "concept", "mid", "final" };
    static readonly string[] Sources = { "slot_20261026_214807_054", "slot_20261019_171915_290", "slot_20261018_202202_710", "slot_20261012_121657_468" };

    public static string PrepareProfiles()
    {
        Require(!EditorApplication.isPlaying, "Create recording profiles in Edit Mode.");
        Directory.CreateDirectory(Root);
        string prefs = Path.Combine(Root, "original-preferences.txt");
        if (!File.Exists(prefs)) File.WriteAllLines(prefs, PrefKeys.Select(k => k + "\t" + (PlayerPrefs.HasKey(k) ? "1" : "0") + "\t" + PlayerPrefs.GetString(k, "")));
        string registry = Path.Combine(Root, "profile-stages.tsv");
        if (File.Exists(registry)) return "Existing dedicated profiles retained:\n" + File.ReadAllText(registry);
        var lines = new List<string> { "stage\tslot\tsource\tidentity\tprogress" };
        var hashes = new List<string> { "source\tfile\tsha256" };
        for (int i = 0; i < StageNames.Length; i++)
        {
            string source = Sources[i], sourcePath = SaveSlotManager.GetSlotPath(source);
            Require(Directory.Exists(sourcePath), "Missing original stage: " + source);
            string id = SaveSlotManager.CreateNewSlot("Presentation Alex - " + StageNames[i]);
            string destination = SaveSlotManager.GetSlotPath(id);
            foreach (string path in Directory.GetFiles(sourcePath))
            {
                string name = Path.GetFileName(path);
                using (var sha = SHA256.Create()) hashes.Add(source + "\t" + name + "\t" + BitConverter.ToString(sha.ComputeHash(File.ReadAllBytes(path))).Replace("-", ""));
                if (name == SaveSlotManager.MetaFileName) continue;
                if (name.EndsWith(".json", StringComparison.OrdinalIgnoreCase) || name.EndsWith(".json.bak", StringComparison.OrdinalIgnoreCase))
                    File.WriteAllText(Path.Combine(destination, name), File.ReadAllText(path).Replace(source, id));
                else File.Copy(path, Path.Combine(destination, name));
            }
            string gamePath = SaveSlotManager.GetSlotFilePath(id, SaveSlotManager.GameSaveFileName);
            var game = JsonUtility.FromJson<GameSaveData>(File.ReadAllText(gamePath));
            game.avatarId = "InternEngineer_01"; game.avatarPresetName = "Alex"; game.playerDisplayName = "Alex";
            File.WriteAllText(gamePath, JsonUtility.ToJson(game, true));
            var meta = JsonUtility.FromJson<SaveSlotMeta>(File.ReadAllText(SaveSlotManager.GetSlotFilePath(id, SaveSlotManager.MetaFileName)));
            meta.avatarId = game.avatarId; meta.avatarPresetName = game.avatarPresetName; meta.playerDisplayName = game.playerDisplayName;
            meta.sceneName = game.sceneName; meta.currentTask = game.currentModuleName; meta.nextInstruction = game.nextInstruction;
            File.WriteAllText(SaveSlotManager.GetSlotFilePath(id, SaveSlotManager.MetaFileName), JsonUtility.ToJson(meta, true));
            lines.Add(StageNames[i] + "\t" + id + "\t" + source + "\tAlex / InternEngineer_01\tgenuine source progress; identity only changed");
        }
        File.WriteAllLines(registry, lines);
        File.WriteAllLines(Path.Combine(Root, "original-save-hashes.tsv"), hashes);
        File.WriteAllText(Path.Combine(Root, "stage-provenance.txt"),
            "These are recording stages with one presentation persona, Alex. Intro, concept, mid and final begin from separately documented genuine saved progress; the film is a feature montage, not a continuous playthrough.\nThe concept stage alone owns the complete lab / first transcript / targeted review / second transcript sequence. No formal score, attempt, mastery, sign-off, badge or review result is manufactured or erased.\n");
        RestorePreferences();
        return File.ReadAllText(registry);
    }
    public static string RestorePreferences()
    {
        Require(!EditorApplication.isPlaying, "Restore original preferences in Edit Mode.");
        foreach (string line in File.ReadAllLines(Path.Combine(Root, "original-preferences.txt")))
        {
            var parts = line.Split('\t');
            if (parts[1] == "1") PlayerPrefs.SetString(parts[0], parts[2]); else PlayerPrefs.DeleteKey(parts[0]);
            if (parts[0] == "GameSave.ActiveSlotId") SaveSlotManager.SetActiveSlot(parts[2]);
        }
        PlayerPrefs.Save(); return "Original preferences restored; dedicated recording stages retained.";
    }
    static string StageSlot(string stage) => File.ReadAllLines(Path.Combine(Root, "profile-stages.tsv")).Skip(1).Select(l => l.Split('\t')).Single(p => p[0] == stage)[1];
    public static string LoadIntro() => LoadStage("intro");
    public static string LoadConcept() => LoadStage("concept");
    public static string LoadMid() => LoadStage("mid");
    public static string LoadFinal() => LoadStage("final");
    public static string LoadBeforeRetake() => LoadStage("before_retake");
    public static string PrepareBeforeRetakeProfile()
    {
        Require(!EditorApplication.isPlaying, "Restore the archived before-review recording stage in Edit Mode.");
        string registry = Path.Combine(Root, "profile-stages.tsv");
        string existing = File.ReadAllLines(registry).Skip(1).Select(line => line.Split('\t')).Where(p => p[0] == "before_retake").Select(p => p[1]).FirstOrDefault();
        if (!string.IsNullOrEmpty(existing)) return "Existing before-review retake profile retained: " + existing;
        string archive = Path.Combine(Root, "review-evidence", "before-review");
        Require(File.Exists(Path.Combine(archive, SaveSlotManager.GameSaveFileName)), "Original before-review evidence is missing.");
        Require(!File.Exists(Path.Combine(archive, TrainingReviewPersistence.FileName)), "Expected an archived baseline with no review file; do not erase any review results.");
        var game = JsonUtility.FromJson<GameSaveData>(File.ReadAllText(Path.Combine(archive, SaveSlotManager.GameSaveFileName)));
        var results = JsonUtility.FromJson<ConceptRoomResultsSnapshot>(File.ReadAllText(Path.Combine(archive, ConceptRoomResultsPersistence.DefaultFileName)));
        var formal = results.rooms.Single(r => r.roomId == "mechatronics");
        var signals = ConceptRoomResultsPersistence.GetTargetedReviewObjectives(formal).Single(r => r.objectiveId == "mech_signals");
        Require(ConceptRoomResultsPersistence.IsCurrentAttemptBadgeUnlocked(formal) && !ConceptRoomResultsPersistence.IsSubmoduleMastered(signals.hasAssessment, signals.score, signals.maxScore), "Archived baseline must contain a passed lab and genuine unmastered Signals.");
        string prior = SaveSlotManager.ActiveSlotId, originalId = game.slotId, id;
        try
        {
            id = SaveSlotManager.CreateNewSlot("Presentation Alex - before review retake");
            var evidenceHashes = new List<string> { "archive\tfile\tsha256" };
            foreach (string name in new[] { SaveSlotManager.GameSaveFileName, ConceptRoomResultsPersistence.DefaultFileName, ConceptRoomSessionPersistence.DefaultFileName })
            {
                string path = Path.Combine(archive, name); Require(File.Exists(path), "Incomplete archived before-review evidence: " + name);
                using (var sha = SHA256.Create()) evidenceHashes.Add(archive + "\t" + name + "\t" + BitConverter.ToString(sha.ComputeHash(File.ReadAllBytes(path))).Replace("-", ""));
                File.WriteAllText(SaveSlotManager.GetSlotFilePath(id, name), File.ReadAllText(path).Replace(originalId, id));
            }
            var meta = JsonUtility.FromJson<SaveSlotMeta>(File.ReadAllText(SaveSlotManager.GetSlotFilePath(id, SaveSlotManager.MetaFileName)));
            meta.playerDisplayName = game.playerDisplayName; meta.avatarId = game.avatarId; meta.avatarPresetName = game.avatarPresetName;
            meta.sceneName = game.sceneName; meta.currentTask = game.currentModuleName; meta.nextInstruction = game.nextInstruction;
            meta.totalScore = game.allScore; meta.signedOffBadgeCount = game.signedOffBadges.Count(b => b); meta.internshipDay = Math.Min(game.totalSteps, game.currentStep + 1);
            File.WriteAllText(SaveSlotManager.GetSlotFilePath(id, SaveSlotManager.MetaFileName), JsonUtility.ToJson(meta, true));
            File.AppendAllText(registry, "before_retake\t" + id + "\tarchived before-review of " + originalId + "\tAlex / InternEngineer_01\texact preserved pre-review progress; no review file existed\n");
            File.WriteAllLines(Path.Combine(Root, "before-retake-source-hashes.tsv"), evidenceHashes);
            File.AppendAllText(Path.Combine(Root, "stage-provenance.txt"), "Before-transcript retake " + id + " restores the genuine saved evidence from before-review of " + originalId + ". Only the slot identifier changes; this archive contains no review file. The existing concept slot, its completed Signals review, and original evidence are preserved.\n");
        }
        finally { SaveSlotManager.SetActiveSlot(prior); }
        return "Created archived before-review retake slot " + id + ". Existing concept stage and completed review retained.";
    }
    static string LoadStage(string stage)
    {
        Require(Application.isPlaying, "Enter Play Mode first.");
        string id = StageSlot(stage);
        Require(GameSaveRuntime.BeginLoadSlot(id), "The native save loader is busy.");
        SessionState.SetString(Key + "slot", id);
        SessionState.SetString("NovaTech.PresentationRecording.Final.armedSlot", id);
        SessionState.SetString("NovaTech.PresentationRecording.Learning.slot", id);
        return "Loading dedicated Alex " + stage + " stage: " + id;
    }
    public static string ArmCurrentSlot()
    {
        Require(File.ReadAllLines(Path.Combine(Root, "profile-stages.tsv")).Skip(1).Select(l => l.Split('\t')[1]).Contains(SaveSlotManager.ActiveSlotId), "Only this revision's registered recording stages may be armed.");
        SessionState.SetString(Key + "slot", SaveSlotManager.ActiveSlotId);
        SessionState.SetString("NovaTech.PresentationRecording.Final.armedSlot", SaveSlotManager.ActiveSlotId);
        SessionState.SetString("NovaTech.PresentationRecording.Learning.slot", SaveSlotManager.ActiveSlotId);
        return Note("Armed unified Alex profile: " + SaveSlotManager.ActiveSlotId);
    }

    static bool IsConceptStage()
    {
        string active = SaveSlotManager.ActiveSlotId;
        return File.ReadAllLines(Path.Combine(Root, "profile-stages.tsv")).Skip(1)
            .Select(line => line.Split('\t')).Any(parts => parts.Length > 1 && parts[1] == active && (parts[0] == "concept" || parts[0] == "speech_concept"));
    }

    public static string PrepareWeakSignalsFinale()
    {
        Guard();
        Require(IsConceptStage(), "Use this revision's concept profile for the authentic before/after sequence.");
        Require(TrainingReviewPersistence.Load("concept:mechatronics").results.Count == 0, "This stage already contains review results; keep them and use the existing sequence.");
        Require(AppDomain.CurrentDomain.GetData("NovaTech.PresentationRecording.Learning.scope") == null, "Clean up staged practice and reload the real room first.");
        SessionState.SetBool(Key + "stop", false);
        return Begin(Find<RoomSessionCoordinator>(), VisitRoutine(true, true, .3f));
    }
    public static string CompleteActualReview()
    {
        Guard(); Require(Find<TrainingReviewFlow>().IsPractice, "Select and start the actual Signals review first.");
        SessionState.SetBool(Key + "stop", false);
        return Begin(Find<RoomSessionCoordinator>(), VisitRoutine(false, false, .4f));
    }
    public static string PrepareSignalsQuestions()
    {
        Guard(); Require(Find<TrainingReviewFlow>().IsUnitRunning, "Start the authentic Signals review before preparing its question shot.");
        return Begin(Find<RoomSessionCoordinator>(), SignalsQuestionPreparation());
    }
    static IEnumerator SignalsQuestionPreparation()
    {
        var coordinator = Find<RoomSessionCoordinator>(); float deadline = Time.realtimeSinceStartup + 90;
        while (Options().Length == 0)
        {
            Guard(); Require(Time.realtimeSinceStartup < deadline, "Signals question preparation timed out.");
            Require(Find<TrainingReviewFlow>().IsUnitRunning, "The actual review stopped before reaching its questions.");
            if (coordinator.dialogueRunner.IsDialogueRunning) { SpeechBefore("Next:SignalsPreparation"); EnterToAdvanceDialogue.AdvanceCurrentDialogueImmediately(); }
            yield return Wait(.4f);
        }
        var task = Read<MultipleChoiceTaskData>(coordinator.choiceController, "taskData");
        Require(task != null && task.taskId == "choice_mech_adc", "Expected the first Signals assessment, before any practice submissions.");
        Note("Ready: first genuine Signals review question; no review answer submitted yet. Record 28 seconds and call DemonstrateSignalsReview.");
    }
    public static string DemonstrateSignalsReview() => StartSpeechTake(Find<RoomSessionCoordinator>(), SignalsReviewTake());
    static IEnumerator SignalsReviewTake()
    {
        Require(Find<TrainingReviewFlow>().IsUnitRunning && Options().Length > 0, "Prepare the actual Signals question first.");
        SessionState.SetBool(Key + "stop", false); yield return Wait(2);
        yield return VisitRoutine(false, false, 1.7f);
    }
    public static string Stop() { SessionState.SetBool(Key + "stop", true); return Note("Requested stopping this helper's interactions."); }

    static IEnumerator VisitRoutine(bool makeSignalsWeak, bool stopAtFinal, float delay)
    {
        var coordinator = Find<RoomSessionCoordinator>();
        Require(coordinator.roomId == "mechatronics", "This sequence is authored for Mechatronics.");
        float deadline = Time.realtimeSinceStartup + 900;
        while (!SessionState.GetBool(Key + "stop", false))
        {
            Guard(); Require(Time.realtimeSinceStartup < deadline, "Visit timed out; inspect live controls.");
            var flow = FindOptional<TrainingReviewFlow>();
            if (flow != null && Visible(Read<GameObject>(flow, "resultPanel"))) { Note("Authentic targeted review result saved. Ready to record result and reprint transcript."); yield break; }
            if (flow != null && Visible(Read<GameObject>(flow, "modePanel"))) { Note("Stopped at native full-learning / review choice; choose explicitly."); yield break; }
            if (stopAtFinal && Visible(coordinator.assemblyPanel) && CanAttempt(coordinator.assemblyController))
            {
                var task = Read<AssemblyTaskData>(coordinator.assemblyController, "taskData");
                if (task.taskId == "assembly_mech_control_loop")
                {
                    Click(coordinator.assemblyController.clearConnectionsButton);
                    FillAssembly(coordinator.assemblyController, false);
                    Note("Ready: actual final challenge. Signals was graded through wrong answers; final edge and final Submit remain for capture."); yield break;
                }
            }
            if (SolveActive(coordinator, makeSignalsWeak)) { yield return Wait(delay); continue; }
            Require(Options().Length == 0, "Unexpected non-assessment Yarn choice; choose it explicitly.");
            if (coordinator.continueButton != null && Visible(coordinator.continueButton.gameObject) && coordinator.continueButton.IsInteractable()) Click(coordinator.continueButton);
            else if (coordinator.dialogueRunner != null && coordinator.dialogueRunner.IsDialogueRunning) { SpeechBefore("Next:AuthenticVisit"); EnterToAdvanceDialogue.AdvanceCurrentDialogueImmediately(); }
            else if ((flow == null || !flow.IsPractice) && (ConceptRoomSessionRuntime.Active?.CurrentSession?.status == ConceptRoomSessionStatus.AwaitingReview || ConceptRoomSessionRuntime.Active?.CurrentSession?.status == ConceptRoomSessionStatus.Completed))
            { Note("Formal lab result saved by the real closing workflow. Print the first transcript before targeted review."); yield break; }
            yield return Wait(delay);
        }
    }
    public static string DemonstrateLabCompletion() => StartSpeechTake(Find<RoomSessionCoordinator>(), CompletionRoutine());
    static IEnumerator CompletionRoutine()
    {
        var coordinator = Find<RoomSessionCoordinator>(); var assembly = coordinator.assemblyController;
        Require(Visible(coordinator.assemblyPanel) && CanAttempt(assembly), "The real unfinished final assembly must be visible.");
        var edge = Read<AssemblyTaskData>(assembly, "taskData").requiredEdges.Last();
        var ports = assembly.workspace.GetComponentsInChildren<AssemblyPortView>();
        yield return Wait(2);
        Click(ports.Single(p => p.IsOutput && p.ModuleId == edge.fromModuleId && p.PortId == edge.fromPortId).GetComponent<Button>());
        yield return Wait(1);
        Click(ports.Single(p => !p.IsOutput && p.ModuleId == edge.toModuleId && p.PortId == edge.toPortId).GetComponent<Button>());
        yield return Wait(2); Click(assembly.submitButton); yield return Wait(3);
        yield return VisitRoutine(false, false, 1.2f);
    }
    static bool SolveActive(RoomSessionCoordinator c, bool makeSignalsWeak)
    {
        if (Options().Length > 0 && c.choiceController != null && !c.choiceController.IsFinished && Read<MultipleChoiceTaskData>(c.choiceController, "taskData") != null)
        {
            var task = Read<MultipleChoiceTaskData>(c.choiceController, "taskData");
            bool weak = makeSignalsWeak && (task.taskId == "choice_mech_adc" || task.taskId == "choice_mech_signals_sampling_rate");
            bool correct = !weak || Read<MiniGameResult>(c.choiceController, "result").attempts >= 2;
            AnswerChoice(c, correct); return true;
        }
        if (Visible(c.hotspotPanel) && CanAttempt(c.hotspotController))
        {
            var cards = Read<List<HotspotObject>>(c.hotspotController, "dataFunctionCards");
            foreach (var row in Read<List<HotspotSystemFunctionRowView>>(c.hotspotController, "systemRows")) Call(c.hotspotController, "OnDataFunctionDropped", cards.Single(v => v.FunctionId == row.SystemFunction.correctDataFunctionId), row);
            Click(c.hotspotController.submitButton); return true;
        }
        if (Visible(c.sequencePanel) && CanAttempt(c.sequenceController))
        {
            var cards = Read<List<SequenceCardView>>(c.sequenceController, "cardViews");
            for (int i = 0; i < cards.Count; i++) { var card = cards.Single(v => v.Data.correctIndex == i); c.sequenceController.MoveCard(card, i - cards.IndexOf(card)); }
            Click(c.sequenceController.submitButton); return true;
        }
        if (Visible(c.assemblyPanel) && CanAttempt(c.assemblyController)) { Click(c.assemblyController.clearConnectionsButton); FillAssembly(c.assemblyController, true); Click(c.assemblyController.submitButton); return true; }
        return false;
    }
    static void AnswerChoice(RoomSessionCoordinator c, bool correct)
    {
        var task = Read<MultipleChoiceTaskData>(c.choiceController, "taskData");
        var answer = task.options.First(o => (o.optionId == task.correctOptionId) == correct);
        string letter = new[] { "A", "B", "C", "D" }.Single(v => c.dialogueRunner.VariableStorage.TryGetValue<string>("$conceptChoiceOption" + v + "Id", out var id) && id == answer.optionId);
        Require(c.dialogueRunner.VariableStorage.TryGetValue<string>("$conceptChoiceOption" + letter, out var label), "Yarn answer text is not ready.");
        SpeechBefore("Action:ChooseOption");
        Options().Single(o => Clean(o.Option.Line.TextWithoutCharacterName.Text) == Clean(label)).InvokeOptionSelected();
    }
    static void FillAssembly(AssemblyMinigameController c, bool complete)
    {
        var task = Read<AssemblyTaskData>(c, "taskData"); var placed = Read<Dictionary<string, AssemblyModuleView>>(c, "placedModules");
        foreach (var module in task.modules.Where(m => m.isRequired)) if (!placed.ContainsKey(module.moduleId)) Click(c.modulePalette.Find(module.moduleId + "_PaletteButton").GetComponent<Button>());
        Canvas.ForceUpdateCanvases(); var ports = c.workspace.GetComponentsInChildren<AssemblyPortView>();
        foreach (var edge in complete ? task.requiredEdges : task.requiredEdges.Take(Math.Max(0, task.requiredEdges.Count - 1)))
        {
            Click(ports.Single(p => p.IsOutput && p.ModuleId == edge.fromModuleId && p.PortId == edge.fromPortId).GetComponent<Button>());
            Click(ports.Single(p => !p.IsOutput && p.ModuleId == edge.toModuleId && p.PortId == edge.toPortId).GetComponent<Button>());
        }
    }
    public static string OpenTargetedReview() { Guard(); Click(Read<Button>(Find<TrainingReviewFlow>(), "practiceButton")); return Note("Selected native Targeted review mode."); }
    public static string SelectSignalsReview()
    {
        Guard(); var flow = Find<TrainingReviewFlow>(); Require(flow.IsPractice, "Select Targeted review first.");
        var unit = Read<List<TrainingReviewUnit>>(flow, "units").Single(u => u.id == "mech_signals");
        Require((bool)Call(flow, "NeedsReview", unit), "Signals is not currently unmastered; preserve actual results.");
        Call(flow, "SelectUnit", unit.id); return Note("Selected actual unmastered Signals & interfacing.");
    }
    public static string ConfirmSignalsReview()
    {
        Guard(); var flow = Find<TrainingReviewFlow>();
        if (flow.IsUnitRunning) return Note("Signals review has already begun through the native default weak-unit selection.");
        Click(Read<Button>(flow, "startUnitButton")); return Note("Started actual Signals review through native Start button.");
    }
    public static string ShowTranscriptBefore()
    {
        Guard(); Require(IsConceptStage() || IsBeforeRetake(), "Use the unified concept sequence or its preserved before-review retake slot.");
        Require(TrainingReviewPersistence.Load("concept:mechatronics").results.Count == 0, "Before transcript must have no review results.");
        Require(ConceptRoomResultsPersistence.TryLoad(ConceptRoomResultsPersistence.DefaultFileName, out var snapshot), "The completed formal lab result is not saved yet.");
        var formal = snapshot.rooms.Single(r => r.roomId == "mechatronics");
        var weak = ConceptRoomResultsPersistence.GetTargetedReviewObjectives(formal).Single(o => o.objectiveId == "mech_signals");
        Require(!ConceptRoomResultsPersistence.IsSubmoduleMastered(weak.hasAssessment, weak.score, weak.maxScore), "Signals must have an authentic below-mastery full-learning result.");
        Require(ConceptRoomResultsPersistence.IsCurrentAttemptBadgeUnlocked(formal), "The full lab must have passed before this presentation's report shot.");
        Find<ConceptTranscriptPrinterController>().PrintTranscript("mechatronics"); Audit(IsBeforeRetake() ? "before-review-retake" : "before-review"); return Inspect();
    }
    public static string ShowTranscriptAfter()
    {
        Guard(); var result = TrainingReviewPersistence.Load("concept:mechatronics").results.SingleOrDefault(r => r.unitId == "mech_signals");
        Require(result != null && result.mastered, "Real Signals review has not passed yet."); Find<ConceptTranscriptPrinterController>().PrintTranscript("mechatronics"); Audit("after-review"); return Inspect();
    }
    static bool IsBeforeRetake() => File.ReadAllLines(Path.Combine(Root, "profile-stages.tsv")).Skip(1).Select(l => l.Split('\t')).Any(p => p[0] == "before_retake" && p[1] == SaveSlotManager.ActiveSlotId);
    public static string DemonstrateTranscriptBefore() => StartSpeechTake(Find<ConceptTranscriptPrinterController>(), TranscriptTake(false, 18f));
    public static string DemonstrateTranscriptAfter() => StartSpeechTake(Find<ConceptTranscriptPrinterController>(), TranscriptTake(true, 16f));
    static IEnumerator TranscriptTake(bool after, float seconds)
    {
        float started = Time.realtimeSinceStartup;
        if (after) ShowTranscriptAfter(); else ShowTranscriptBefore();
        yield return Wait(4f);
        FocusSignalsTranscript();
        yield return null;
        Canvas.ForceUpdateCanvases();
        FocusSignalsTranscript();
        float end = started + seconds - .3f;
        while (Time.realtimeSinceStartup < end) { Guard(); yield return null; }
        Note("Timed " + (after ? "after-review" : "before-review") + " transcript take complete: summary first, genuine Signals entry visible from 4 seconds onward.");
    }
    static void Audit(string phase)
    {
        bool speechStage = File.ReadAllLines(Path.Combine(Root, "profile-stages.tsv")).Skip(1)
            .Select(line => line.Split('\t')).Any(parts => parts.Length > 1 && parts[0] == "speech_concept" && parts[1] == SaveSlotManager.ActiveSlotId);
        string auditRoot = speechStage ? Path.GetFullPath(Path.Combine(Root, "..", "presentation-20261027-speech")) : Root;
        string directory = Path.Combine(auditRoot, "review-evidence", phase); Directory.CreateDirectory(directory);
        foreach (string name in new[] { SaveSlotManager.GameSaveFileName, ConceptRoomResultsPersistence.DefaultFileName, ConceptRoomSessionPersistence.DefaultFileName, TrainingReviewPersistence.FileName })
        { string path = SaveSlotManager.GetActiveSlotFilePath(name); if (File.Exists(path)) File.Copy(path, Path.Combine(directory, name), true); }
        File.WriteAllText(Path.Combine(directory, "runtime-inspection.txt"), Inspect());
    }
    public static string VerifyOriginalSaves()
    {
        var lines = File.ReadAllLines(Path.Combine(Root, "original-save-hashes.tsv")).Skip(1).ToArray();
        foreach (string line in lines)
        {
            var values = line.Split('\t'); string file = SaveSlotManager.GetSlotFilePath(values[0], values[1]);
            using (var sha = SHA256.Create()) Require(File.Exists(file) && BitConverter.ToString(sha.ComputeHash(File.ReadAllBytes(file))).Replace("-", "") == values[2], "Original save changed: " + file);
        }
        return "Verified all " + lines.Length + " original save files unchanged by SHA256.";
    }
    public static string CloseTranscript() { Guard(); Find<ConceptTranscriptPrinterController>().ClosePanel(); return Note("Closed transcript."); }
    public static string FocusSignalsTranscript()
    {
        Guard(); var printer = Find<ConceptTranscriptPrinterController>(); Canvas.ForceUpdateCanvases(); printer.detailText.ForceMeshUpdate();
        string text = printer.detailText.text; int index = text.IndexOf("5. Signals", StringComparison.Ordinal); Require(index >= 0, "Signals text was not found.");
        var info = printer.detailText.textInfo; int character = Array.FindIndex(info.characterInfo, c => c.index >= index); Require(character >= 0 && character < info.characterCount, "Signals line was not laid out.");
        int line = info.characterInfo[character].lineNumber; float first = info.lineInfo[0].ascender, target = info.lineInfo[line].ascender;
        var scroll = printer.detailScrollRect; float range = scroll.content.rect.height - scroll.viewport.rect.height;
        scroll.verticalNormalizedPosition = range <= 0 ? 1 : 1 - Mathf.Clamp01((first - target - 12f) / range); scroll.StopMovement(); Canvas.ForceUpdateCanvases();
        return Note("Focused actual Signals entry at " + scroll.verticalNormalizedPosition.ToString("0.###") + ".");
    }
    public static string Inspect()
    {
        var coordinator = FindOptional<RoomSessionCoordinator>(); var printer = FindOptional<ConceptTranscriptPrinterController>();
        var review = Application.isPlaying ? TrainingReviewPersistence.Load("concept:mechatronics") : null;
        return "Scene=" + SceneManager.GetActiveScene().name + "; slot=" + SaveSlotManager.ActiveSlotId + "; player=" + PlayerAvatarProfile.PlayerDisplayName
            + "; status=" + SessionState.GetString(Key + "status", "Idle") + "; session=" + ConceptRoomSessionRuntime.Active?.CurrentSession?.status
            + "; objective=" + ConceptRoomSessionRuntime.Active?.CurrentSession?.currentObjectiveId + "; score=" + (coordinator == null ? "n/a" : TrainingDataLoader.Instance?.GetConceptScore(coordinator.roomId).ToString())
            + "\nReviews: " + string.Join(" | ", (review?.results ?? new List<TrainingReviewResult>()).Select(r => r.unitId + ":" + r.score + "/" + r.maxScore + ", mastered=" + r.mastered))
            + "\nTranscript=" + printer?.scoreText?.text + "\n" + printer?.summaryText?.text + "\n" + printer?.detailText?.text;
    }
    static bool CanAttempt(MonoBehaviour owner) => owner != null && Read<MiniGameResult>(owner, "result")?.CanAttempt() == true;
    static OptionItem[] Options() => UnityEngine.Object.FindObjectsByType<OptionItem>(FindObjectsInactive.Exclude, FindObjectsSortMode.None).Where(o => o.isActiveAndEnabled && Visible(o.gameObject) && o.IsInteractable() && o.OnOptionSelected != null && !o.completionToken.IsCancellationRequested).ToArray();
    static string Clean(string text) => Regex.Replace(Regex.Replace(text ?? "", "<[^>]+>", ""), "\\s+", " ").Trim();
    static T FindOptional<T>() where T : Component
    {
        var all = UnityEngine.Object.FindObjectsByType<T>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        var local = all.FirstOrDefault(v => v.gameObject.scene == SceneManager.GetActiveScene());
        if (local != null) return local;
        // This production controller is owned by the persistent GameManager;
        // its editable panel references are rebound when GameScene is loaded.
        // Keep every gameplay coordinator lookup restricted to the active scene.
        if (typeof(T) == typeof(ConceptTranscriptPrinterController) && GameManager.Instance != null)
            return GameManager.Instance.GetComponent<ConceptTranscriptPrinterController>() as T;
        return null;
    }
    static T Find<T>() where T : Component => FindOptional<T>() ?? throw new InvalidOperationException(typeof(T).Name + " is absent.");
    static T Read<T>(object owner, string field) => (T)owner.GetType().GetField(field, Flags).GetValue(owner);
    static object Call(object owner, string method, params object[] args) => owner.GetType().GetMethods(Flags).Single(m => m.Name == method && m.GetParameters().Length == args.Length).Invoke(owner, args);
    static bool Visible(GameObject value) { if (value == null || !value.activeInHierarchy) return false; foreach (var group in value.GetComponentsInParent<CanvasGroup>()) { if (group.alpha < .5f) return false; if (group.ignoreParentGroups) break; } return true; }
    static void Click(Button button) { Guard(); Require(button != null && Visible(button.gameObject) && button.IsInteractable(), "Native button is not ready."); if (button.name.IndexOf("submit", StringComparison.OrdinalIgnoreCase) >= 0 || button.name.IndexOf("continue", StringComparison.OrdinalIgnoreCase) >= 0 || button.name.IndexOf("next", StringComparison.OrdinalIgnoreCase) >= 0) SpeechBefore("Action:Button:" + button.name); button.onClick.Invoke(); }
    static IEnumerator Wait(float seconds) { float end = Time.realtimeSinceStartup + seconds; while (Time.realtimeSinceStartup < end) { Guard(); yield return null; } }
    static string Begin(MonoBehaviour owner, IEnumerator routine) { Guard(); owner.StartCoroutine(Observe(SpeechSafe(routine))); return Note("Running authentic recording interactions; inspect status before changing scene."); }
    static IEnumerator Observe(IEnumerator routine) { while (true) { object current; bool moved; try { moved = routine.MoveNext(); current = moved ? routine.Current : null; } catch (Exception ex) { Note("FAILED: " + ex.Message); throw; } if (!moved) yield break; yield return current; } }
    static void Guard() { Require(Application.isPlaying, "Play Mode required."); Require(!string.IsNullOrEmpty(SessionState.GetString(Key + "slot", "")) && SaveSlotManager.ActiveSlotId == SessionState.GetString(Key + "slot", ""), "Arm the dedicated unified recording profile first."); Require(!ConceptRoomPauseController.IsGameplayInputBlocked, "Resume gameplay first."); }
    static string Note(string message) { SessionState.SetString(Key + "status", message); return message; }
    static void Require(bool value, string message) { if (!value) throw new InvalidOperationException(message); }

    // Optional capture-only speech gate, shared across external Coplay assemblies.
    // A missing/broken armed gate fails closed; off-camera behavior is unchanged.
    const string SpeechKey = "NovaTech.PresentationRecording.Speech.";
    static bool SpeechArmed => SessionState.GetBool(SpeechKey + "armed", false);
    static string SpeechDecision(string context)
    {
        if (!SpeechArmed) return "";
        try {
            var callback = AppDomain.CurrentDomain.GetData(SpeechKey + "Gate") as Func<string, string>;
            if (callback == null) throw new InvalidOperationException("Speech take is armed but its shared gate is unavailable.");
            string result = callback(context) ?? "";
            if (result.StartsWith("ERROR", StringComparison.Ordinal)) throw new InvalidOperationException(result);
            if (result != "" && result != "WAIT") throw new InvalidOperationException("Unexpected speech gate response: " + result);
            return result;
        } catch (Exception error) { SpeechFailure(error); throw; }
    }
    static void SpeechFailure(Exception error)
    {
        SessionState.SetString(Key, "FAILED: " + error.Message);
        SessionState.SetString(Key + "status", "FAILED: " + error.Message);
        SessionState.SetString(SpeechKey + "failure", error.ToString());
    }
    static void SpeechBefore(string context)
    {
        if (SpeechDecision(context) == "WAIT") throw new InvalidOperationException("Speech-safe asynchronous wait is required before " + context);
    }
    static IEnumerator SpeechAction(Action action)
    {
        while (SpeechDecision("poll") == "WAIT") yield return null;
        action();
        yield return null; // Let a newly requested Yarn/TTS line enter the gate.
        while (SpeechDecision("poll") == "WAIT") yield return null;
    }
    static IEnumerator SpeechSafe(IEnumerator root)
    {
        var stack = new System.Collections.Generic.Stack<IEnumerator>();
        stack.Push(root);
        try {
            while (stack.Count > 0) {
                while (SpeechDecision("poll") == "WAIT") yield return null;
                var iterator = stack.Peek(); bool moved; object current;
                try { moved = iterator.MoveNext(); current = moved ? iterator.Current : null; }
                catch (Exception error) { SpeechFailure(error); throw; }
                if (!moved) { stack.Pop(); (iterator as IDisposable)?.Dispose(); continue; }
                if (current is IEnumerator nested && !(current is CustomYieldInstruction)) stack.Push(nested);
                else yield return current;
            }
            // A final Submit/Next can launch speech on the following frame.
            if (SpeechArmed) yield return null;
            while (SpeechDecision("poll") == "WAIT") yield return null;
        } finally { while (stack.Count > 0) (stack.Pop() as IDisposable)?.Dispose(); }
    }

    // Only full Demonstrate* actions finish an armed take. Small controls and
    // preparation helpers never stop the Recorder as a side effect.
    static string StartSpeechTake(MonoBehaviour owner, IEnumerator routine)
        => Begin(owner, FinishSpeechTakeAfter(routine));
    static IEnumerator FinishSpeechTakeAfter(IEnumerator routine)
    {
        yield return routine;
        if (!SpeechArmed) yield break;
        yield return null;
        while (SpeechDecision("poll") == "WAIT") yield return null;
        var finish = AppDomain.CurrentDomain.GetData(SpeechKey + "finish") as Func<IEnumerator>;
        if (finish == null) throw new InvalidOperationException("Armed take has no safe Recorder completion hook.");
        yield return finish();
    }
}
