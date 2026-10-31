// Coplay execute_script, Play Mode only. Uses the selected Alex slot and real scenes.
// Does not submit answers, assign a remote pack, change preferences, or save scenes.
// The caller owns the slot backup/restore because normal room entry writes a checkpoint.
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Threading;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Yarn.Unity;

public static class RunAlexCloudQuizUiProbe
{
    const string Slot = "slot_20261013_192210_476";
    const BindingFlags Fields = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
    static readonly string DirectoryPath = Path.GetFullPath(Path.Combine(Application.dataPath, "../Temp/AlexCloudQuizMcp"));
    static readonly string[] Scenes = { "RoomMechantronics", "RoomIoT", "RoomCPS", "RoomBigData" };
    static readonly string[] Rooms = { "mechatronics", "iot", "cps", "big_data" };
    static RoomSessionCoordinator coordinator;
    static Stack<IEnumerator> displayStack;
    static bool cancelled, running;
    static string runDirectory;
    static Summary summary;

    [Serializable] public class Summary
    {
        public string status, error, slotId, currentSlotId, startedAtUtc, finishedAtUtc, evidenceDirectory;
        public int roomsLoaded, questionsShown, repeatedPresentations, ttsCloudRequestsBefore, ttsCloudRequestsNow, ttsCloudRequestsDelta;
        [NonSerialized] public List<RoomEvidence> rooms = new List<RoomEvidence>();
    }
    [Serializable] public class RoomEvidence
    {
        public string scene, roomId, setId, curriculumVersion, runId, error;
        public int publishSequence, steps;
        public bool assessmentSourceResolved, loaderUsesSessionPack, allStepsResolveToCloud, useYarnForMultipleChoice;
    }
    [Serializable] public class Presentation
    {
        public string roomId, scene, taskId, type, screenshot, error, sourceJsonBefore, sourceJsonAfter;
        public int repetition, screenWidth, screenHeight, attemptsBefore, attemptsAfter;
        public bool visible, sourceUnchanged, usingYarn, sequenceIsCorrectOrder;
        public string instruction, question, correctOptionId;
        public List<string> sourceOrder = new List<string>(), displayOrder = new List<string>(), secondaryOrder = new List<string>();
        public List<string> renderedOptionText = new List<string>(), expectedLabels = new List<string>();
        [NonSerialized] public List<TextEvidence> texts = new List<TextEvidence>();
    }
    [Serializable] public class TextEvidence
    {
        public string path, text, overflowMode, scrollPath;
        public float x, y, width, height, fontSize, alpha, preferredWidth, preferredHeight;
        public bool overflow, withinScreen, insideScrollViewport;
    }

    public static string Execute()
    {
        AssertSlot();
        if (running) return "Already running: " + runDirectory;
        var host = UnityEngine.Object.FindFirstObjectByType<GameSaveRuntime>();
        if (host == null) throw new InvalidOperationException("Load Alex through GameSaveRuntime.BeginLoadSlot first.");
        if (GameSaveService.IsLoadingSavedGame || GameSaveRuntime.IsSceneRestorePending)
            throw new InvalidOperationException("Wait until the normal saved-game restore finishes.");
        runDirectory = Path.Combine(DirectoryPath, "run-" + DateTime.UtcNow.ToString("yyyyMMdd-HHmmss"));
        Directory.CreateDirectory(runDirectory);
        cancelled = false; running = true;
        summary = new Summary { status = "RUNNING", slotId = Slot, startedAtUtc = DateTime.UtcNow.ToString("o"), evidenceDirectory = runDirectory,
            ttsCloudRequestsBefore = DialogueTtsController.CloudRequestsStarted };
        Save();
        host.StartCoroutine(GuardedRun());
        return "Started real Alex cloud/UI test, no answer submissions. " + runDirectory;
    }

    public static string Cancel()
    {
        cancelled = true;
        return "Cancellation requested; the probe will dispose question waiters and stop dialogue safely.";
    }

    static void AssertSlot()
    {
        if (!Application.isPlaying || SaveSlotManager.ActiveSlotId != Slot)
            throw new InvalidOperationException("Probe requires Play Mode and the original Alex slot: " + Slot);
    }

    // Own the complete iterator tree so exceptions and cancellation cannot leave Yarn listeners alive.
    static IEnumerator GuardedRun()
    {
        var stack = new Stack<IEnumerator>();
        stack.Push(Run());
        var deadline = Time.realtimeSinceStartup + 1200f;
        while (stack.Count > 0)
        {
            object yielded = null;
            try
            {
                AssertSlot();
                if (cancelled || Time.realtimeSinceStartup > deadline) throw new OperationCanceledException("Probe cancelled or exceeded twenty minutes.");
                var top = stack.Peek();
                if (!top.MoveNext()) { (stack.Pop() as IDisposable)?.Dispose(); continue; }
                yielded = top.Current;
                if (yielded is IEnumerator child && !(yielded is CustomYieldInstruction)) { stack.Push(child); continue; }
            }
            catch (Exception e) { summary.error = e.ToString(); summary.status = "FAILED"; break; }
            yield return yielded;
        }
        while (stack.Count > 0) (stack.Pop() as IDisposable)?.Dispose();
        DisposeDisplay();
        var clean = Cleanup();
        while (true)
        {
            bool next = false;
            try { next = clean.MoveNext(); }
            catch (Exception e) { summary.error += "\nCleanup: " + e; summary.status = "FAILED"; }
            if (!next) break;
            yield return clean.Current;
        }
        if (summary.status == "RUNNING") summary.status = summary.roomsLoaded == Rooms.Length ? "COMPLETED" : "COMPLETED_WITH_ROOM_FAILURES";
        summary.finishedAtUtc = DateTime.UtcNow.ToString("o");
        running = false; Save();
        Debug.Log("Alex cloud/UI probe " + summary.status + ": " + runDirectory);
    }

    static IEnumerator Run()
    {
        for (int roomIndex = 0; roomIndex < Rooms.Length; roomIndex++)
        {
            yield return Cleanup();
            SceneManager.LoadScene(Scenes[roomIndex], LoadSceneMode.Single);
            yield return null; yield return null;
            var evidence = new RoomEvidence { roomId = Rooms[roomIndex], scene = Scenes[roomIndex] };
            summary.rooms.Add(evidence); Save();
            var deadline = Time.realtimeSinceStartup + 55f;
            ConceptRoomSessionRuntime runtime = null;
            while (Time.realtimeSinceStartup < deadline)
            {
                coordinator = UnityEngine.Object.FindFirstObjectByType<RoomSessionCoordinator>(FindObjectsInactive.Include);
                runtime = coordinator == null ? null : coordinator.GetComponent<ConceptRoomSessionRuntime>();
                if (runtime?.CurrentSession?.assessmentSourceResolved == true) break;
                yield return null;
            }
            evidence.assessmentSourceResolved = runtime?.CurrentSession?.assessmentSourceResolved == true;
            if (!evidence.assessmentSourceResolved)
            {
                evidence.error = "Normal room startup did not resolve an assessment source within 55 seconds; prerequisites, schedule, or startup must be investigated.";
                Save(); continue;
            }
            coordinator.StopAllCoroutines();
            yield return Cleanup();
            var pack = runtime.CurrentSession.questionPack;
            evidence.runId = runtime.CurrentSession.runId;
            evidence.useYarnForMultipleChoice = coordinator.useYarnForMultipleChoice;
            if (pack == null)
            {
                evidence.error = "Normal startup selected the local fallback, not a remote question pack.";
                Save(); continue;
            }
            var loader = TrainingDataLoader.Instance;
            evidence.setId = pack.setId; evidence.curriculumVersion = pack.curriculumVersion;
            evidence.publishSequence = pack.publishSequence; evidence.steps = pack.steps.Count;
            evidence.loaderUsesSessionPack = ReferenceEquals(loader.GetQuestionPack(evidence.roomId), pack);
            TrainingRoomData room;
            if (!loader.TryGetRoom(evidence.roomId, out room)) throw new InvalidOperationException("Missing local room.");
            evidence.allStepsResolveToCloud = room.learningObjectives.Where(o => o != null).SelectMany(o => o.tests)
                .All(s => ReferenceEquals(loader.ResolveAssessmentStep(evidence.roomId, s, 0), pack.steps.Find(p => p.TaskId == s.TaskId)));
            if (!evidence.loaderUsesSessionPack || !evidence.allStepsResolveToCloud)
                throw new InvalidOperationException("Session pack did not propagate into actual task resolution for " + evidence.roomId);
            summary.roomsLoaded++; Save();
            File.WriteAllText(Path.Combine(runDirectory, evidence.roomId + "-actual-session-pack.json"), JsonUtility.ToJson(pack, true));
            var repeatedTypes = new HashSet<string>();
            foreach (var step in pack.steps)
            {
                yield return Present(step, evidence.roomId, 0, true);
                summary.questionsShown++; Save();
                if (repeatedTypes.Add(step.NormalizedType))
                {
                    for (int repetition = 1; repetition <= 8; repetition++)
                    {
                        yield return Present(step, evidence.roomId, repetition, false);
                        summary.repeatedPresentations++; Save();
                    }
                }
            }
        }
    }

    static IEnumerator Present(TrainingMiniGameStepData step, string room, int repetition, bool screenshot)
    {
        yield return Cleanup();
        var record = new Presentation { roomId = room, scene = SceneManager.GetActiveScene().name,
            taskId = step.TaskId, type = step.NormalizedType, repetition = repetition,
            instruction = step.Instruction, sourceJsonBefore = JsonUtility.ToJson(step),
            attemptsBefore = TrainingDataLoader.Instance.GetOrCreateResult(room, step.TaskId).attempts,
            usingYarn = step.NormalizedType == "multiple_choice" && coordinator.useYarnForMultipleChoice };
        FillSource(record, step);
        var routine = (IEnumerator)coordinator.GetType().GetMethod("RunConfiguredMiniGame", Fields).Invoke(coordinator, new object[] { step });
        displayStack = new Stack<IEnumerator>(); displayStack.Push(routine);
        object pending = null;
        float deadline = Time.realtimeSinceStartup + 25f, nextAdvance = Time.realtimeSinceStartup + .7f;
        try
        {
            while (!IsReady(step, record.usingYarn))
            {
                if (Time.realtimeSinceStartup > deadline) throw new TimeoutException("Question did not become visible: " + room + "/" + step.TaskId);
                if (record.usingYarn && Time.realtimeSinceStartup >= nextAdvance)
                {
                    EnterToAdvanceDialogue.AdvanceCurrentDialogueImmediately();
                    nextAdvance = Time.realtimeSinceStartup + .35f;
                }
                if (pending is CustomYieldInstruction custom && custom.keepWaiting) { yield return null; continue; }
                if (pending is AsyncOperation op && !op.isDone) { yield return null; continue; }
                pending = null;
                while (displayStack.Count > 0)
                {
                    var top = displayStack.Peek();
                    if (!top.MoveNext()) { (displayStack.Pop() as IDisposable)?.Dispose(); continue; }
                    pending = top.Current;
                    if (pending is IEnumerator child && !(pending is CustomYieldInstruction)) { displayStack.Push(child); continue; }
                    break;
                }
                if (displayStack.Count == 0 && !IsReady(step, record.usingYarn)) throw new InvalidOperationException("Question coroutine finished without showing UI.");
                yield return null;
            }
            // OptionsPresenter fades in asynchronously. Capturing two frames after
            // activation records a misleading nearly transparent interface.
            yield return new WaitForSecondsRealtime(.55f);
            if (record.usingYarn)
            {
                float fadeDeadline = Time.realtimeSinceStartup + 5f;
                while ((!Options().Any() || !Options().All(o => o.GetComponentsInParent<CanvasGroup>().All(g => g.alpha >= .98f)))
                    && Time.realtimeSinceStartup < fadeDeadline) yield return null;
                if (!Options().Any() || !Options().All(o => o.GetComponentsInParent<CanvasGroup>().All(g => g.alpha >= .98f)))
                    throw new TimeoutException("Yarn option CanvasGroups did not finish fading in.");
            }
            yield return null; yield return null;
            Canvas.ForceUpdateCanvases();
            record.visible = true;
            record.screenWidth = Screen.width; record.screenHeight = Screen.height;
            FillDisplay(record, step);
            if (screenshot)
            {
                foreach (var text in UnityEngine.Object.FindObjectsByType<TMP_Text>(FindObjectsInactive.Exclude, FindObjectsSortMode.None))
                    if (Visible(text)) record.texts.Add(Measure(text));
                record.screenshot = Path.Combine(runDirectory, room + "-" + step.TaskId + ".png");
                yield return new WaitForEndOfFrame();
                var texture = ScreenCapture.CaptureScreenshotAsTexture();
                try { File.WriteAllBytes(record.screenshot, texture.EncodeToPNG()); }
                finally { UnityEngine.Object.Destroy(texture); }
            }
            record.sourceJsonAfter = JsonUtility.ToJson(step);
            record.sourceUnchanged = record.sourceJsonAfter == record.sourceJsonBefore;
            record.attemptsAfter = TrainingDataLoader.Instance.GetOrCreateResult(room, step.TaskId).attempts;
            if (!record.sourceUnchanged || record.attemptsAfter != record.attemptsBefore)
                throw new InvalidOperationException("Display changed source payload or submitted an answer.");
            File.AppendAllText(Path.Combine(runDirectory, "presentations.jsonl"), WithObjects(JsonUtility.ToJson(record), "texts", record.texts) + "\n");
        }
        finally { DisposeDisplay(); }
        yield return Cleanup();
    }

    static void FillSource(Presentation record, TrainingMiniGameStepData step)
    {
        switch (step.NormalizedType)
        {
            case "multiple_choice":
                record.question = step.choiceTask.question; record.correctOptionId = step.choiceTask.correctOptionId;
                record.sourceOrder = step.choiceTask.options.Select(o => o.optionId).ToList();
                record.expectedLabels = step.choiceTask.options.Select(o => o.label).ToList(); break;
            case "sequence":
                record.sourceOrder = step.sequenceTask.cards.Select(o => o.cardId).ToList();
                record.expectedLabels = step.sequenceTask.cards.Select(o => o.label).ToList(); break;
            case "hotspot":
                record.sourceOrder = step.hotspotTask.systemFunctions.Select(o => o.functionId).ToList();
                record.expectedLabels = step.hotspotTask.dataFunctions.Select(o => o.label).Concat(step.hotspotTask.systemFunctions.Select(o => o.prompt)).ToList(); break;
            case "assembly":
                record.sourceOrder = step.assemblyTask.modules.Select(o => o.moduleId).ToList();
                record.expectedLabels = step.assemblyTask.modules.Select(o => o.label).ToList(); break;
        }
    }

    static void FillDisplay(Presentation record, TrainingMiniGameStepData step)
    {
        switch (step.NormalizedType)
        {
            case "multiple_choice":
                record.displayOrder = Get<List<MultipleChoiceOptionData>>(coordinator.choiceController, "displayOptions").Select(o => o.optionId).ToList();
                if (record.usingYarn) record.renderedOptionText = Options().Select(o => o.Option.Line.TextWithoutCharacterName.Text).ToList();
                else record.renderedOptionText = coordinator.choiceController.optionContainer.GetComponentsInChildren<TMP_Text>().Select(t => t.text).ToList();
                break;
            case "sequence":
                var cards = Get<List<SequenceCardView>>(coordinator.sequenceController, "cardViews");
                record.displayOrder = cards.Select(v => v.Data.cardId).ToList();
                record.renderedOptionText = cards.Select(v => Get<TMP_Text>(v, "titleLabel").text).ToList();
                record.sequenceIsCorrectOrder = cards.Select((v, i) => v.Data.correctIndex == i).All(x => x); break;
            case "hotspot":
                var rows = Get<List<HotspotSystemFunctionRowView>>(coordinator.hotspotController, "systemRows");
                record.displayOrder = rows.Select(v => v.SystemFunction.functionId).ToList();
                record.secondaryOrder = Get<List<HotspotObject>>(coordinator.hotspotController, "dataFunctionCards").Select(v => v.FunctionId).ToList();
                record.renderedOptionText = rows.Select(v => v.transform.Find("Prompt").GetComponent<TMP_Text>().text).ToList(); break;
            case "assembly":
                record.displayOrder = coordinator.assemblyController.modulePalette.Cast<Transform>()
                    .Where(t => t.gameObject.activeInHierarchy && t.name.EndsWith("_PaletteButton"))
                    .Select(t => t.name.Substring(0, t.name.Length - "_PaletteButton".Length)).ToList();
                record.renderedOptionText = coordinator.assemblyController.modulePalette.GetComponentsInChildren<TMP_Text>().Select(t => t.text).ToList(); break;
        }
    }

    static bool IsReady(TrainingMiniGameStepData step, bool yarn)
    {
        if (coordinator == null) return false;
        switch (step.NormalizedType)
        {
            case "multiple_choice": return yarn ? Options().Length == step.choiceTask.options.Count : coordinator.choicePanel.activeInHierarchy && Get<List<MultipleChoiceOptionData>>(coordinator.choiceController, "displayOptions").Count == step.choiceTask.options.Count;
            case "sequence": return coordinator.sequencePanel.activeInHierarchy && Get<List<SequenceCardView>>(coordinator.sequenceController, "cardViews").Count == step.sequenceTask.cards.Count;
            case "hotspot": return coordinator.hotspotPanel.activeInHierarchy && Get<List<HotspotObject>>(coordinator.hotspotController, "dataFunctionCards").Count == step.hotspotTask.dataFunctions.Count;
            case "assembly": return coordinator.assemblyPanel.activeInHierarchy && coordinator.assemblyController.modulePalette.childCount >= step.assemblyTask.modules.Count;
            default: return false;
        }
    }

    static OptionItem[] Options() => UnityEngine.Object.FindObjectsByType<OptionItem>(FindObjectsInactive.Exclude, FindObjectsSortMode.None)
        .Where(o => o.IsActive() && o.interactable && o.GetComponentsInChildren<TMP_Text>().Any(Visible))
        .OrderBy(o => o.transform.GetSiblingIndex()).ToArray();

    static T Get<T>(object obj, string field) => (T)obj.GetType().GetField(field, Fields).GetValue(obj);
    static bool Visible(TMP_Text text)
    {
        if (!text.enabled || !text.gameObject.activeInHierarchy || string.IsNullOrWhiteSpace(text.text) || text.color.a < .02f) return false;
        foreach (var group in text.GetComponentsInParent<CanvasGroup>()) if (group.alpha < .05f) return false;
        return true;
    }
    static TextEvidence Measure(TMP_Text text)
    {
        text.ForceMeshUpdate();
        var corners = new Vector3[4]; text.rectTransform.GetWorldCorners(corners);
        var canvas = text.GetComponentInParent<Canvas>();
        var camera = canvas != null && canvas.renderMode != RenderMode.ScreenSpaceOverlay ? canvas.worldCamera : null;
        var min = RectTransformUtility.WorldToScreenPoint(camera, corners[0]);
        var max = RectTransformUtility.WorldToScreenPoint(camera, corners[2]);
        float alpha = text.color.a;
        foreach (var group in text.GetComponentsInParent<CanvasGroup>()) alpha *= group.alpha;
        var scroll = text.GetComponentInParent<ScrollRect>();
        bool insideViewport = true;
        if (scroll != null && scroll.viewport != null)
        {
            var local = scroll.viewport.InverseTransformPoint(text.rectTransform.TransformPoint(text.rectTransform.rect.center));
            insideViewport = scroll.viewport.rect.Contains(local);
        }
        return new TextEvidence { path = HierarchyPath(text.transform), text = text.text, overflowMode = text.overflowMode.ToString(),
            x = min.x, y = min.y, width = max.x - min.x, height = max.y - min.y, fontSize = text.fontSize,
            alpha = alpha, preferredWidth = text.preferredWidth, preferredHeight = text.preferredHeight,
            overflow = text.isTextOverflowing, withinScreen = min.x >= -1 && min.y >= -1 && max.x <= Screen.width + 1 && max.y <= Screen.height + 1,
            scrollPath = scroll == null ? "" : HierarchyPath(scroll.transform), insideScrollViewport = insideViewport };
    }
    static string HierarchyPath(Transform t)
    {
        var path = t.name; while (t.parent != null) { t = t.parent; path = t.name + "/" + path; } return path;
    }

    static void DisposeDisplay()
    {
        if (displayStack == null) return;
        while (displayStack.Count > 0) (displayStack.Pop() as IDisposable)?.Dispose();
        displayStack = null;
    }

    static IEnumerator Cleanup()
    {
        DisposeDisplay();
        if (coordinator == null) yield break;
        coordinator.StopAllCoroutines();
        var runner = coordinator.dialogueRunner;
        if (runner != null)
        {
            var completion = runner.DialogueTask;
            if (runner.IsDialogueRunning)
            {
                // Probe-only workaround for the installed Yarn package's cancellation
                // ordering. Stop() can clear dialogueCancellationSource before the
                // pending options callback returns, letting its fallthrough path call
                // SetSelectedOption on an already stopped dialogue. Cancel presenters
                // first while the cancellation source remains available, then Stop().
                var source = Get<CancellationTokenSource>(runner, "dialogueCancellationSource");
                if (source != null)
                {
                    source.Cancel();
                    float optionsDeadline = Time.realtimeSinceStartup + 10f;
                    while (UnityEngine.Object.FindObjectsByType<OptionItem>(FindObjectsInactive.Exclude, FindObjectsSortMode.None)
                        .Any(o => o.isActiveAndEnabled) && Time.realtimeSinceStartup < optionsDeadline) yield return null;
                    for (int settle = 0; settle < 5; settle++) yield return null;
                }
                var stop = runner.Stop();
                float deadline = Time.realtimeSinceStartup + 10f;
                while ((!stop.IsCompleted() || !completion.IsCompleted()) && Time.realtimeSinceStartup < deadline) yield return null;
                if (!stop.IsCompleted() || !completion.IsCompleted()) throw new TimeoutException("Yarn cancellation did not settle.");
            }
            else
            {
                float deadline = Time.realtimeSinceStartup + 10f;
                while (!completion.IsCompleted() && Time.realtimeSinceStartup < deadline) yield return null;
                if (!completion.IsCompleted()) throw new TimeoutException("Yarn presenter completion did not settle.");
            }
        }
        coordinator.GetType().GetMethod("EndOpeningTeaching", Fields)?.Invoke(coordinator, null);
        coordinator.GetType().GetMethod("HideAllGameplayPanels", Fields)?.Invoke(coordinator, null);
        if (coordinator.transitionPanel != null) coordinator.transitionPanel.SetActive(false);
        yield return null;
    }
    static void Save()
    {
        summary.currentSlotId = SaveSlotManager.ActiveSlotId;
        summary.ttsCloudRequestsNow = DialogueTtsController.CloudRequestsStarted;
        summary.ttsCloudRequestsDelta = summary.ttsCloudRequestsNow - summary.ttsCloudRequestsBefore;
        var json = WithObjects(JsonUtility.ToJson(summary, true), "rooms", summary.rooms);
        File.WriteAllText(Path.Combine(runDirectory, "summary.json"), json);
        File.WriteAllText(Path.Combine(DirectoryPath, "latest-summary.json"), json);
    }

    // Coplay's dynamically compiled types are not registered as nested Unity
    // serializable types. Individual records serialize correctly, but lists of
    // those records are silently dropped. Serialize each item as a root object.
    static string WithObjects<T>(string rootJson, string field, IEnumerable<T> records)
    {
        int close = rootJson.LastIndexOf('}');
        if (close < 0) throw new InvalidOperationException("Invalid root JSON serialization.");
        return rootJson.Substring(0, close) + ",\"" + field + "\":["
            + string.Join(",", records.Select(item => JsonUtility.ToJson(item))) + "]}";
    }
}
