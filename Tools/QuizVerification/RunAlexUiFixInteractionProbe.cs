// Coplay execute_script, Play Mode only. Back up Alex before running; this probe
// submits five real answers and must be followed by restoring the original slot.
// No result/score, Yarn answer variable, cloud payload, scene or preference writes.
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Threading;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Yarn.Unity;

public static class RunAlexUiFixInteractionProbe
{
    const string Slot = "slot_20261013_192210_476";
    const BindingFlags Fields = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
    static readonly string Root = Path.GetFullPath(Path.Combine(Application.dataPath, "../Temp/AlexUiFixes"));
    static RoomSessionCoordinator coordinator;
    static Stack<IEnumerator> display;
    static object pending;
    static string directory;
    static Summary summary;
    static Evidence currentEvidence;
    static bool running, cancelled;

    [Serializable] public class Summary
    {
        public string status, error, startedAtUtc, finishedAtUtc, slotId, evidenceDirectory, currentTask;
        public int submitted, passed, cloudRequestsBefore, cloudRequestsAfter;
    }
    [Serializable] public class Evidence
    {
        public string roomId, scene, taskId, type, setId, sourceBefore, sourceAfter, resultState, selectedOptionId, interaction;
        public int attemptsBefore, attemptsAfter;
        public float score;
        public float leftWidthBefore, rightWidthBefore, leftWidthNarrow, rightWidthNarrow, leftWidthRestored, rightWidthRestored;
        public float leftSizeDeltaXBefore, rightSizeDeltaXBefore, leftSizeDeltaXRestored, rightSizeDeltaXRestored;
        public float leftParentWidthBefore, rightParentWidthBefore, leftParentWidthRestored, rightParentWidthRestored;
        public bool horizontalSizeRestored, parentWidthChangedAfterRestore;
        public bool sourceUnchanged, optionTextsMatch, actualTmpTextsMatch, finishedFeedback;
        public List<string> displayIds = new List<string>(), expectedTexts = new List<string>(), renderedTexts = new List<string>(), actualTmpTexts = new List<string>();
        public List<string> screenshots = new List<string>(), drops = new List<string>();
        [NonSerialized] public List<TextEvidence> texts = new List<TextEvidence>();
        [NonSerialized] public List<ScrollEvidence> scrolls = new List<ScrollEvidence>();
    }
    [Serializable] public class TextEvidence
    {
        public string phase, path, text;
        public float width, height, preferredHeight, parentHeight;
        public bool overflow;
    }
    [Serializable] public class ScrollEvidence
    {
        public string path, lastChild;
        public float viewportHeight, contentHeight, lastChildTop, lastChildBottom;
        public bool bottomVisible;
    }

    public static string Execute()
    {
        AssertSlot();
        if (running) return "Already running: " + directory;
        var host = UnityEngine.Object.FindFirstObjectByType<GameSaveRuntime>();
        if (host == null || GameSaveService.IsLoadingSavedGame || GameSaveRuntime.IsSceneRestorePending)
            throw new InvalidOperationException("Wait for Alex to finish restoring first.");
        directory = Path.Combine(Root, "interaction-" + DateTime.UtcNow.ToString("yyyyMMdd-HHmmss"));
        Directory.CreateDirectory(directory);
        summary = new Summary { status = "RUNNING", slotId = Slot, startedAtUtc = DateTime.UtcNow.ToString("o"),
            evidenceDirectory = directory, cloudRequestsBefore = DialogueTtsController.CloudRequestsStarted };
        running = true; cancelled = false; Save();
        host.StartCoroutine(GuardedRun());
        return "Started five real answer submissions in Alex; restore the original slot after testing. " + directory;
    }
    public static string Cancel() { cancelled = true; return "Cancellation requested."; }
    static void AssertSlot()
    {
        if (!Application.isPlaying || SaveSlotManager.ActiveSlotId != Slot)
            throw new InvalidOperationException("Requires Play Mode with original Alex slot " + Slot);
    }
    static IEnumerator GuardedRun()
    {
        var stack = new Stack<IEnumerator>(); stack.Push(Run());
        float deadline = Time.realtimeSinceStartup + 480f;
        while (stack.Count > 0)
        {
            object yielded = null;
            try
            {
                AssertSlot();
                if (cancelled || Time.realtimeSinceStartup > deadline) throw new OperationCanceledException("Probe cancelled or exceeded eight minutes.");
                var top = stack.Peek();
                if (!top.MoveNext()) { (stack.Pop() as IDisposable)?.Dispose(); continue; }
                yielded = top.Current;
                if (yielded is IEnumerator child && !(yielded is CustomYieldInstruction)) { stack.Push(child); continue; }
            }
            catch (Exception e)
            {
                summary.error = e.ToString(); summary.status = "FAILED";
                if (currentEvidence != null)
                    File.WriteAllText(Path.Combine(directory, "failed-current.json"), EvidenceJson(currentEvidence));
                break;
            }
            yield return yielded;
        }
        while (stack.Count > 0) (stack.Pop() as IDisposable)?.Dispose();
        DisposeDisplay();
        var cleanup = Cleanup();
        while (true)
        {
            bool next = false;
            try { next = cleanup.MoveNext(); }
            catch (Exception e) { summary.error += "\nCleanup: " + e; summary.status = "FAILED"; }
            if (!next) break;
            yield return cleanup.Current;
        }
        if (summary.status == "RUNNING") summary.status = summary.passed == 5 ? "COMPLETED" : "FAILED";
        summary.finishedAtUtc = DateTime.UtcNow.ToString("o"); running = false; Save();
        Debug.Log("Alex UI fix interaction probe " + summary.status + ": " + directory);
    }
    static IEnumerator Run()
    {
        string[][] cases = {
            new[] { "RoomIoT", "iot", "hotspot_iot_connectivity_requirements" },
            new[] { "RoomCPS", "cps", "hotspot_cps_system_scope", "hotspot_cps_reliability", "choice_cps_hil_safest_test" },
            new[] { "RoomBigData", "big_data", "choice_bigdata_classification_metrics" }
        };
        foreach (var room in cases)
        {
            yield return Cleanup();
            SceneManager.LoadScene(room[0], LoadSceneMode.Single);
            yield return null; yield return null;
            ConceptRoomSessionRuntime runtime = null;
            float deadline = Time.realtimeSinceStartup + 55f;
            while (Time.realtimeSinceStartup < deadline)
            {
                coordinator = UnityEngine.Object.FindFirstObjectByType<RoomSessionCoordinator>(FindObjectsInactive.Include);
                runtime = coordinator == null ? null : coordinator.GetComponent<ConceptRoomSessionRuntime>();
                if (runtime?.CurrentSession?.assessmentSourceResolved == true) break;
                yield return null;
            }
            if (runtime?.CurrentSession?.assessmentSourceResolved != true || runtime.CurrentSession.questionPack == null)
                throw new InvalidOperationException("Normal startup did not provide a remote pack for " + room[1]);
            coordinator.StopAllCoroutines();
            yield return Cleanup();
            var pack = runtime.CurrentSession.questionPack;
            if (!ReferenceEquals(TrainingDataLoader.Instance.GetQuestionPack(room[1]), pack))
                throw new InvalidOperationException("Room is not resolving the session's remote pack.");
            for (int i = 2; i < room.Length; i++)
            {
                var step = pack.steps.Single(s => s.TaskId == room[i]);
                yield return PresentAndSubmit(room[1], pack.setId, step);
            }
        }
    }
    static IEnumerator PresentAndSubmit(string room, string setId, TrainingMiniGameStepData step)
    {
        yield return Cleanup();
        summary.currentTask = room + "/" + step.TaskId; Save();
        var before = TrainingDataLoader.Instance.GetOrCreateResult(room, step.TaskId);
        if (!before.CanAttempt()) throw new InvalidOperationException("Restore an unsubmitted Alex backup before rerunning task " + step.TaskId);
        var evidence = new Evidence { roomId = room, scene = SceneManager.GetActiveScene().name, taskId = step.TaskId,
            type = step.NormalizedType, setId = setId, sourceBefore = JsonUtility.ToJson(step), attemptsBefore = before.attempts };
        currentEvidence = evidence;
        display = new Stack<IEnumerator>();
        display.Push((IEnumerator)coordinator.GetType().GetMethod("RunConfiguredMiniGame", Fields).Invoke(coordinator, new object[] { step }));
        pending = null;
        bool choice = step.NormalizedType == "multiple_choice";
        float deadline = Time.realtimeSinceStartup + 25f, advance = Time.realtimeSinceStartup + .7f;
        while (!(choice ? Options().Length == step.choiceTask.options.Count : coordinator.hotspotPanel.activeInHierarchy && Get<List<HotspotObject>>(coordinator.hotspotController, "dataFunctionCards").Count == step.hotspotTask.dataFunctions.Count))
        {
            if (Time.realtimeSinceStartup > deadline) throw new TimeoutException("No question UI for " + step.TaskId);
            if (choice && Time.realtimeSinceStartup >= advance) { EnterToAdvanceDialogue.AdvanceCurrentDialogueImmediately(); advance = Time.realtimeSinceStartup + .35f; }
            TickDisplay(); yield return null;
        }
        yield return new WaitForSecondsRealtime(.65f); yield return null;
        Canvas.ForceUpdateCanvases();
        if (choice) yield return SubmitChoice(step, evidence);
        else yield return SubmitHotspot(step, evidence);
        var result = TrainingDataLoader.Instance.GetOrCreateResult(room, step.TaskId);
        evidence.attemptsAfter = result.attempts; evidence.resultState = result.state.ToString();
        evidence.score = result.state == MiniGameState.Passed ? result.ScoreForCurrentPass() : 0f;
        evidence.sourceAfter = JsonUtility.ToJson(step); evidence.sourceUnchanged = evidence.sourceBefore == evidence.sourceAfter;
        File.AppendAllText(Path.Combine(directory, "interactions.jsonl"), EvidenceJson(evidence) + "\n");
        if (result.attempts != evidence.attemptsBefore + 1 || result.state != MiniGameState.Passed || !evidence.sourceUnchanged)
            throw new InvalidOperationException("Expected one real passed submission without source mutation for " + step.TaskId);
        summary.submitted++; summary.passed++; currentEvidence = null; Save();
        yield return Cleanup();
    }
    static IEnumerator SubmitChoice(TrainingMiniGameStepData step, Evidence evidence)
    {
        if (!coordinator.useYarnForMultipleChoice) throw new InvalidOperationException("Expected the actual Yarn choice path.");
        var ordered = Get<List<MultipleChoiceOptionData>>(coordinator.choiceController, "displayOptions");
        var options = Options();
        var displayLabel = typeof(MultipleChoiceMinigameController).GetMethod("GetOptionDisplayLabel", BindingFlags.Static | BindingFlags.NonPublic);
        evidence.displayIds = ordered.Select(o => o.optionId).ToList();
        evidence.expectedTexts = ordered.Select(o => (string)displayLabel.Invoke(null, new object[] { o })).ToList();
        evidence.renderedTexts = options.Select(o => o.Option.Line.TextWithoutCharacterName.Text).ToList();
        evidence.actualTmpTexts = options.Select(o => o.GetComponentsInChildren<TMP_Text>().First(t => !string.IsNullOrWhiteSpace(t.text)).text).ToList();
        evidence.optionTextsMatch = evidence.expectedTexts.SequenceEqual(evidence.renderedTexts);
        evidence.actualTmpTextsMatch = evidence.expectedTexts.SequenceEqual(evidence.actualTmpTexts);
        yield return Capture(evidence, "options");
        if (!evidence.optionTextsMatch || !evidence.actualTmpTextsMatch)
            throw new InvalidOperationException("Visible options differ from complete cloud labels: " + step.TaskId);
        int correct = ordered.FindIndex(o => o.optionId == step.choiceTask.correctOptionId);
        evidence.selectedOptionId = ordered[correct].optionId;
        evidence.interaction = "OptionItem.InvokeOptionSelected; actual Yarn question, You answer, feedback and RecordSubmission";
        options[correct].InvokeOptionSelected();
        float deadline = Time.realtimeSinceStartup + 35f, advance = Time.realtimeSinceStartup + .5f;
        while (!coordinator.choiceController.IsFinished)
        {
            if (Time.realtimeSinceStartup > deadline) throw new TimeoutException("Yarn answer/feedback failed to finish for " + step.TaskId);
            if (Time.realtimeSinceStartup >= advance) { EnterToAdvanceDialogue.AdvanceCurrentDialogueImmediately(); advance = Time.realtimeSinceStartup + .4f; }
            TickDisplay(); yield return null;
        }
        evidence.finishedFeedback = true;
    }
    static IEnumerator SubmitHotspot(TrainingMiniGameStepData step, Evidence evidence)
    {
        var controller = coordinator.hotspotController;
        var cards = Get<List<HotspotObject>>(controller, "dataFunctionCards");
        var rows = Get<List<HotspotSystemFunctionRowView>>(controller, "systemRows");
        var answers = Get<Dictionary<string, string>>(controller, "selectedDataFunctionBySystemFunction");
        evidence.displayIds = rows.Select(row => row.SystemFunction.functionId).ToList();
        yield return WaitMatchingLayout(controller);
        AddTexts(evidence, controller, "before-drops");
        yield return Capture(evidence, "before-drops");
        foreach (var row in rows)
        {
            var card = cards.Single(c => c.FunctionId == row.SystemFunction.correctDataFunctionId);
            Reveal(card.transform as RectTransform); Reveal(row.transform as RectTransform);
            yield return null; Canvas.ForceUpdateCanvases();
            var data = new PointerEventData(EventSystem.current) { button = PointerEventData.InputButton.Left, position = VisibleCenter(card.transform as RectTransform) };
            card.OnBeginDrag(data);
            data.position = VisibleCenter(row.transform as RectTransform); data.dragging = true;
            card.OnDrag(data); card.OnEndDrag(data);
            yield return null; Canvas.ForceUpdateCanvases();
            if (!answers.TryGetValue(row.SystemFunction.functionId, out string selected) || selected != card.FunctionId)
                throw new InvalidOperationException("Actual pointer raycast/drop did not bind " + row.SystemFunction.functionId + " to " + card.FunctionId);
            evidence.drops.Add(row.SystemFunction.functionId + "=" + selected);
        }
        yield return WaitMatchingLayout(controller);
        AddTexts(evidence, controller, "after-drops");
        // Test width-sensitive card heights without changing the Game View,
        // serialized scene layout, viewport or HUD. This is not a full-screen
        // resolution claim. Restore only the horizontal dimension this probe
        // changes; the production layout owns dynamically computed height.
        RectTransform leftContent = controller.scrollContent, rightContent = controller.systemFunctionContainer;
        float leftSizeX = leftContent.sizeDelta.x, rightSizeX = rightContent.sizeDelta.x;
        evidence.leftSizeDeltaXBefore = leftSizeX; evidence.rightSizeDeltaXBefore = rightSizeX;
        evidence.leftParentWidthBefore = ((RectTransform)leftContent.parent).rect.width;
        evidence.rightParentWidthBefore = ((RectTransform)rightContent.parent).rect.width;
        evidence.leftWidthBefore = leftContent.rect.width;
        evidence.rightWidthBefore = rightContent.rect.width;
        try
        {
            leftContent.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, evidence.leftWidthBefore * .8f);
            rightContent.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, evidence.rightWidthBefore * .8f);
            yield return WaitMatchingLayout(controller);
            evidence.leftWidthNarrow = leftContent.rect.width;
            evidence.rightWidthNarrow = rightContent.rect.width;
            AddTexts(evidence, controller, "narrow-after-drops");
            yield return Capture(evidence, "narrow-after-drops");
        }
        finally
        {
            if (leftContent != null) leftContent.sizeDelta = new Vector2(leftSizeX, leftContent.sizeDelta.y);
            if (rightContent != null) rightContent.sizeDelta = new Vector2(rightSizeX, rightContent.sizeDelta.y);
        }
        yield return WaitMatchingLayout(controller);
        evidence.leftWidthRestored = leftContent.rect.width;
        evidence.rightWidthRestored = rightContent.rect.width;
        evidence.leftSizeDeltaXRestored = leftContent.sizeDelta.x;
        evidence.rightSizeDeltaXRestored = rightContent.sizeDelta.x;
        evidence.leftParentWidthRestored = ((RectTransform)leftContent.parent).rect.width;
        evidence.rightParentWidthRestored = ((RectTransform)rightContent.parent).rect.width;
        evidence.horizontalSizeRestored = Mathf.Abs(evidence.leftSizeDeltaXRestored - leftSizeX) < .01f
            && Mathf.Abs(evidence.rightSizeDeltaXRestored - rightSizeX) < .01f;
        evidence.parentWidthChangedAfterRestore = Mathf.Abs(evidence.leftParentWidthRestored - evidence.leftParentWidthBefore) > .01f
            || Mathf.Abs(evidence.rightParentWidthRestored - evidence.rightParentWidthBefore) > .01f;
        AddTexts(evidence, controller, "restored-after-drops");
        yield return Capture(evidence, "restored-after-drops");
        // AutoHideAndExpandViewport legitimately changes the parent width by the
        // scrollbar width. Compare our authored delta, not that derived width.
        if (!evidence.horizontalSizeRestored)
            throw new InvalidOperationException("The transient matching content width test did not restore its original horizontal sizeDelta.");
        var matchingScrolls = new[] { controller.scrollContent.GetComponentInParent<ScrollRect>(),
            controller.systemFunctionContainer.GetComponentInParent<ScrollRect>() }.Where(s => s != null).Distinct();
        foreach (var scroll in matchingScrolls)
        {
            if (scroll.content == null || scroll.content.childCount == 0 || scroll.viewport == null) continue;
            scroll.StopMovement(); scroll.verticalNormalizedPosition = 0f;
            yield return null; Canvas.ForceUpdateCanvases();
            var child = scroll.content.GetChild(scroll.content.childCount - 1) as RectTransform;
            var corners = new Vector3[4]; child.GetWorldCorners(corners);
            float bottom = scroll.viewport.InverseTransformPoint(corners[0]).y, top = scroll.viewport.InverseTransformPoint(corners[1]).y;
            var record = new ScrollEvidence { path = PathOf(scroll.transform), lastChild = child.name,
                viewportHeight = scroll.viewport.rect.height, contentHeight = scroll.content.rect.height,
                lastChildTop = top, lastChildBottom = bottom,
                bottomVisible = bottom >= scroll.viewport.rect.yMin - 2f && bottom <= scroll.viewport.rect.yMax + 2f };
            evidence.scrolls.Add(record);
            if (!record.bottomVisible) throw new InvalidOperationException("Bottom card cannot be scrolled into view: " + record.path);
        }
        yield return Capture(evidence, "after-drops-bottom");
        if (evidence.texts.Any(t => t.overflow)) throw new InvalidOperationException("A matching prompt/answer still overflows after height adaptation: " + step.TaskId);
        evidence.interaction = "HotspotObject.OnBeginDrag/OnDrag/OnEndDrag with real EventSystem raycast, then Submit Button.onClick";
        if (controller.submitButton == null || !controller.submitButton.interactable || !controller.submitButton.gameObject.activeInHierarchy)
            throw new InvalidOperationException("Actual Submit button unavailable.");
        controller.submitButton.onClick.Invoke();
        yield return null;
        yield return Capture(evidence, "submitted");
        controller.StopAllCoroutines();
    }
    static IEnumerator WaitMatchingLayout(HotspotMinigameController controller)
    {
        int stableFrames = 0;
        var previousSizes = new Vector4(float.NaN, 0f, 0f, 0f);
        var previousParents = new Vector2(float.NaN, 0f);
        float deadline = Time.realtimeSinceStartup + 3f;
        while (stableFrames < 3)
        {
            yield return null; Canvas.ForceUpdateCanvases();
            var left = controller.scrollContent; var right = controller.systemFunctionContainer;
            var sizes = new Vector4(left.rect.width, left.rect.height, right.rect.width, right.rect.height);
            var parents = new Vector2(((RectTransform)left.parent).rect.width, ((RectTransform)right.parent).rect.width);
            stableFrames = (sizes - previousSizes).sqrMagnitude < .0001f && (parents - previousParents).sqrMagnitude < .0001f
                ? stableFrames + 1 : 0;
            previousSizes = sizes; previousParents = parents;
            if (Time.realtimeSinceStartup > deadline)
                throw new TimeoutException("Matching content and automatic scrollbar layout did not settle for three consecutive frames.");
        }
    }
    static void Reveal(RectTransform target)
    {
        var scroll = target.GetComponentInParent<ScrollRect>();
        if (scroll == null || scroll.content == null || scroll.viewport == null) return;
        Canvas.ForceUpdateCanvases(); scroll.StopMovement();
        float range = scroll.content.rect.height - scroll.viewport.rect.height;
        if (range <= 0f) return;
        float fromTop = -target.anchoredPosition.y + target.rect.height * .5f;
        scroll.verticalNormalizedPosition = 1f - Mathf.Clamp01((fromTop - scroll.viewport.rect.height * .5f) / range);
        Canvas.ForceUpdateCanvases();
    }
    static Vector2 VisibleCenter(RectTransform target)
    {
        var canvas = target.GetComponentInParent<Canvas>();
        Camera camera = canvas != null && canvas.renderMode != RenderMode.ScreenSpaceOverlay ? canvas.worldCamera : null;
        var corners = new Vector3[4]; target.GetWorldCorners(corners);
        Vector2 min = RectTransformUtility.WorldToScreenPoint(camera, corners[0]), max = RectTransformUtility.WorldToScreenPoint(camera, corners[2]);
        var scroll = target.GetComponentInParent<ScrollRect>();
        if (scroll != null && scroll.viewport != null)
        {
            scroll.viewport.GetWorldCorners(corners);
            min = Vector2.Max(min, RectTransformUtility.WorldToScreenPoint(camera, corners[0]));
            max = Vector2.Min(max, RectTransformUtility.WorldToScreenPoint(camera, corners[2]));
        }
        return (min + max) * .5f;
    }
    static void AddTexts(Evidence evidence, HotspotMinigameController controller, string phase)
    {
        foreach (var row in Get<List<HotspotSystemFunctionRowView>>(controller, "systemRows"))
            foreach (var text in row.GetComponentsInChildren<TMP_Text>()) AddText(evidence, text, row.transform as RectTransform, phase);
        foreach (var card in Get<List<HotspotObject>>(controller, "dataFunctionCards"))
            foreach (var text in card.GetComponentsInChildren<TMP_Text>()) AddText(evidence, text, card.transform as RectTransform, phase);
    }
    static void AddText(Evidence evidence, TMP_Text text, RectTransform parent, string phase)
    {
        text.ForceMeshUpdate();
        evidence.texts.Add(new TextEvidence { phase = phase, path = PathOf(text.transform), text = text.text,
            width = text.rectTransform.rect.width, height = text.rectTransform.rect.height,
            preferredHeight = text.preferredHeight, parentHeight = parent.rect.height, overflow = text.isTextOverflowing });
    }
    static IEnumerator Capture(Evidence evidence, string phase)
    {
        yield return new WaitForEndOfFrame();
        string path = Path.Combine(directory, evidence.roomId + "-" + evidence.taskId + "-" + phase + ".png");
        var texture = ScreenCapture.CaptureScreenshotAsTexture();
        try { File.WriteAllBytes(path, texture.EncodeToPNG()); }
        finally { UnityEngine.Object.Destroy(texture); }
        evidence.screenshots.Add(path);
    }
    static void TickDisplay()
    {
        if (pending is CustomYieldInstruction custom && custom.keepWaiting) return;
        if (pending is AsyncOperation operation && !operation.isDone) return;
        pending = null;
        while (display != null && display.Count > 0)
        {
            var top = display.Peek();
            if (!top.MoveNext()) { (display.Pop() as IDisposable)?.Dispose(); continue; }
            pending = top.Current;
            if (pending is IEnumerator child && !(pending is CustomYieldInstruction)) { display.Push(child); continue; }
            break;
        }
    }
    static OptionItem[] Options() => UnityEngine.Object.FindObjectsByType<OptionItem>(FindObjectsInactive.Exclude, FindObjectsSortMode.None)
        .Where(o => o.IsActive() && o.interactable && o.GetComponentsInChildren<TMP_Text>().Any(t => t.enabled && !string.IsNullOrWhiteSpace(t.text)))
        .OrderBy(o => o.transform.GetSiblingIndex()).ToArray();
    static T Get<T>(object obj, string name) => (T)obj.GetType().GetField(name, Fields).GetValue(obj);
    static string PathOf(Transform t) { string s = t.name; while (t.parent != null) { t = t.parent; s = t.name + "/" + s; } return s; }
    static void DisposeDisplay() { if (display != null) while (display.Count > 0) (display.Pop() as IDisposable)?.Dispose(); display = null; pending = null; }
    static IEnumerator Cleanup()
    {
        DisposeDisplay();
        if (coordinator == null) yield break;
        coordinator.StopAllCoroutines();
        if (coordinator.hotspotController != null) coordinator.hotspotController.StopAllCoroutines();
        var runner = coordinator.dialogueRunner;
        if (runner != null)
        {
            var completion = runner.DialogueTask;
            if (runner.IsDialogueRunning)
            {
                // Preserve the installed Yarn cancellation ordering used by the UI probe.
                var source = Get<CancellationTokenSource>(runner, "dialogueCancellationSource");
                if (source != null)
                {
                    source.Cancel();
                    float deadline = Time.realtimeSinceStartup + 10f;
                    while (UnityEngine.Object.FindObjectsByType<OptionItem>(FindObjectsInactive.Exclude, FindObjectsSortMode.None).Any(o => o.isActiveAndEnabled)
                        && Time.realtimeSinceStartup < deadline) yield return null;
                    for (int i = 0; i < 5; i++) yield return null;
                }
                var stop = runner.Stop();
                float stopDeadline = Time.realtimeSinceStartup + 10f;
                while ((!stop.IsCompleted() || !completion.IsCompleted()) && Time.realtimeSinceStartup < stopDeadline) yield return null;
                if (!stop.IsCompleted() || !completion.IsCompleted()) throw new TimeoutException("Yarn cancellation did not finish.");
            }
            else
            {
                float deadline = Time.realtimeSinceStartup + 10f;
                while (!completion.IsCompleted() && Time.realtimeSinceStartup < deadline) yield return null;
                if (!completion.IsCompleted()) throw new TimeoutException("Yarn presentation did not finish.");
            }
        }
        coordinator.GetType().GetMethod("EndOpeningTeaching", Fields)?.Invoke(coordinator, null);
        coordinator.GetType().GetMethod("HideAllGameplayPanels", Fields)?.Invoke(coordinator, null);
        if (coordinator.transitionPanel != null) coordinator.transitionPanel.SetActive(false);
        yield return null;
    }
    static void Save()
    {
        summary.cloudRequestsAfter = DialogueTtsController.CloudRequestsStarted;
        string json = JsonUtility.ToJson(summary, true);
        File.WriteAllText(Path.Combine(directory, "summary.json"), json);
        File.WriteAllText(Path.Combine(Root, "latest-interaction-summary.json"), json);
    }
    static string WithObjects<T>(string root, string field, IEnumerable<T> records)
    {
        int close = root.LastIndexOf('}');
        return root.Substring(0, close) + ",\"" + field + "\":[" + string.Join(",", records.Select(o => JsonUtility.ToJson(o))) + "]}";
    }
    static string EvidenceJson(Evidence evidence) => WithObjects(WithObjects(JsonUtility.ToJson(evidence), "texts", evidence.texts), "scrolls", evidence.scrolls);
}
