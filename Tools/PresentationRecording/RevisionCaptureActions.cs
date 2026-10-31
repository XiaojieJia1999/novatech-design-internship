// External Coplay capture helper. Keep outside Assets; no scene or prefab edits.
// Uses authored dialogue, teaching prefabs, transcript data and native UI events.
using System;
using System.Collections;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Yarn.Unity;

public static class RevisionCaptureActions
{
    const string Key = "NovaTech.PresentationRecording.Revision.";
    static readonly string[] RecordingSlots = {
        "slot_20261026_222908_468", "slot_20261026_222908_584",
        "slot_20261026_222908_686", "slot_20261026_222908_719"
    };

    public static string ConfigureTemperatureTeaching()
    {
        Guard();
        SessionState.SetString("NovaTech.PresentationRecording.Learning.teachingNode",
            "Room_Mechatronics_Topic_2_Sensors_Temperature");
        return Note("Selected authored temperature-sensor teaching node. Next run LearningCaptureActions.PrepareTeaching.");
    }

    public static string ClearTeachingSelection()
    {
        SessionState.EraseString("NovaTech.PresentationRecording.Learning.teachingNode");
        return Note("Cleared the capture-only teaching-node selection.");
    }

    // Use after PrepareTeaching. Advances only the short introductory line until
    // the production TeachFullScreenStep command creates the real prefab page.
    public static string AdvanceToLargeScreen()
        => Begin(Find<RoomSessionCoordinator>(), AdvanceToLargeScreenRoutine());
    static IEnumerator AdvanceToLargeScreenRoutine()
    {
        float deadline = Time.realtimeSinceStartup + 12f;
        while (Time.realtimeSinceStartup < deadline)
        {
            Guard();
            if (VisibleTemperaturePage() != null)
            {
                Note("Actual sensor_temperature prefab is visible; ready to record.");
                yield break;
            }
            EnterToAdvanceDialogue.AdvanceCurrentDialogueImmediately();
            yield return new WaitForSecondsRealtime(.8f);
        }
        throw new InvalidOperationException("The authored full-screen temperature page did not become visible.");
    }

    // Start while the actual sensor_temperature page is visible. Native Next
    // events advance authored speech and its column-highlight bindings.
    public static string DemonstrateLargeScreenTeaching()
        => Begin(Find<RoomSessionCoordinator>(), LargeScreenRoutine());
    static IEnumerator LargeScreenRoutine()
    {
        Require(VisibleTemperaturePage() != null, "Open the actual temperature teaching page first.");
        foreach (float delay in new[] { 3f, 3.5f, 4.5f, 4.5f })
        {
            yield return new WaitForSecondsRealtime(delay);
            Guard();
            var shell = Find<ConceptTeachingPlayer>().sceneFullScreenPanel;
            Require(shell != null && shell.nextButton != null && shell.nextButton.IsInteractable(), "Native full-screen Next button unavailable.");
            shell.nextButton.onClick.Invoke();
        }
        Note("Advanced native full-screen teaching through authored sensor comparisons.");
    }

    // Preparation starts exactly the library printer's authored Yarn node.
    // Capture begins once choices are visible, so the request and printed panel
    // can both be seen without recording the entire library conversation.
    public static string PreparePrinterOptions()
    {
        Guard();
        Require(SceneManager.GetActiveScene().name == "GameScene", "Load GameScene on a recording clone first.");
        var printer = Find<ConceptTranscriptPrinterController>();
        var runner = Find<DialogueRunner>();
        Require(!runner.IsDialogueRunning, "Finish or stop the previous take's dialogue first.");
        Require(printer.PrepareForDialogueRunner(runner), "Printer commands failed to register.");
        printer.ClosePanel();
        runner.StartDialogue("ConceptTranscript_Printer");
        return Begin(printer, PrinterOptionsRoutine(runner));
    }
    static IEnumerator PrinterOptionsRoutine(DialogueRunner runner)
    {
        float deadline = Time.realtimeSinceStartup + 12f;
        while (Time.realtimeSinceStartup < deadline)
        {
            yield return new WaitForSecondsRealtime(.8f);
            Guard();
            if (TranscriptOption() != null)
            {
                Note("Native Mechatronics transcript choice is visible; ready to record.");
                yield break;
            }
            Require(runner.IsDialogueRunning, "Printer dialogue ended without transcript options.");
            EnterToAdvanceDialogue.AdvanceCurrentDialogueImmediately();
        }
        throw new InvalidOperationException("Printer options did not become visible.");
    }

    public static string DemonstrateTranscript()
        => Begin(Find<ConceptTranscriptPrinterController>(), TranscriptRoutine());
    static IEnumerator TranscriptRoutine()
    {
        var printer = Find<ConceptTranscriptPrinterController>();
        var option = TranscriptOption();
        Require(option != null, "Prepare the real printer choices before this take.");
        yield return new WaitForSecondsRealtime(1.5f);
        Guard();
        option.InvokeOptionSelected();
        yield return new WaitForSecondsRealtime(1f);
        EnterToAdvanceDialogue.AdvanceCurrentDialogueImmediately();
        float deadline = Time.realtimeSinceStartup + 4f;
        while (!PanelVisible(printer) && Time.realtimeSinceStartup < deadline) yield return null;
        Require(PanelVisible(printer), "The real transcript did not open.");
        Note("Native transcript opened from authored print choice; showing saved results.");
        yield return new WaitForSecondsRealtime(5f);
        yield return ScrollTo(printer.detailScrollRect, .57f, 3f);
        yield return new WaitForSecondsRealtime(3f);
        yield return ScrollTo(printer.detailScrollRect, .12f, 3f);
        Note("Recorded transcript summary and existing submodule results.");
    }

    // Useful for inspecting the actual layout before preparing the natural flow.
    public static string ShowMechatronicsTranscript()
    {
        Guard();
        Require(SceneManager.GetActiveScene().name == "GameScene", "Transcript is authored in GameScene.");
        Find<ConceptTranscriptPrinterController>().PrintTranscript("mechatronics");
        return Inspect();
    }
    public static string CloseTranscript()
    {
        Guard(); Find<ConceptTranscriptPrinterController>().ClosePanel();
        return Note("Closed the native transcript panel.");
    }
    public static string ScrollTranscript()
        => Begin(Find<ConceptTranscriptPrinterController>(), ScrollTo(Find<ConceptTranscriptPrinterController>().detailScrollRect, 0f, 8f));

    public static string Inspect()
    {
        var page = UnityEngine.Object.FindObjectsByType<TeachingFullScreenPage>(FindObjectsInactive.Exclude, FindObjectsSortMode.None)
            .FirstOrDefault(x => Visible(x.gameObject));
        var player = UnityEngine.Object.FindFirstObjectByType<ConceptTeachingPlayer>(FindObjectsInactive.Include);
        var printer = UnityEngine.Object.FindFirstObjectByType<ConceptTranscriptPrinterController>(FindObjectsInactive.Include);
        var shell = player == null ? null : player.sceneFullScreenPanel;
        return "Scene=" + SceneManager.GetActiveScene().name + "; slot=" + SaveSlotManager.ActiveSlotId
            + "; status=" + SessionState.GetString(Key + "status", "Idle")
            + "\nTeaching page=" + (page == null ? "none" : page.stepId + " / " + Hierarchy(page.transform))
            + "\nAuthored shell=" + (shell == null ? "none" : Hierarchy(shell.transform) + "; preserveSceneLayout=" + shell.preserveSceneLayout)
            + "\nTeaching speaker=" + (shell?.speakerNameText == null ? "" : shell.speakerNameText.text)
            + "\nTeaching line=" + (shell?.dialogueText == null ? "" : shell.dialogueText.text)
            + "\nTranscript visible=" + (printer != null && PanelVisible(printer))
            + "\nTranscript score=" + (printer?.scoreText == null ? "" : printer.scoreText.text)
            + "\nTranscript summary=" + (printer?.summaryText == null ? "" : printer.summaryText.text)
            + "\nTranscript detail=" + (printer?.detailText == null ? "" : printer.detailText.text)
            + "\nTranscript scroll=" + (printer?.detailScrollRect == null ? "none" : printer.detailScrollRect.verticalNormalizedPosition.ToString("F3"));
    }

    static IEnumerator ScrollTo(ScrollRect scroll, float target, float seconds)
    {
        Require(scroll != null && scroll.gameObject.activeInHierarchy, "Visible native transcript ScrollRect missing.");
        float from = scroll.verticalNormalizedPosition, start = Time.realtimeSinceStartup;
        while (Time.realtimeSinceStartup - start < seconds)
        {
            Guard();
            float t = Mathf.Clamp01((Time.realtimeSinceStartup - start) / seconds);
            scroll.verticalNormalizedPosition = Mathf.Lerp(from, target, t * t * (3f - 2f * t));
            yield return null;
        }
        scroll.verticalNormalizedPosition = target;
    }
    static OptionItem TranscriptOption() => UnityEngine.Object.FindObjectsByType<OptionItem>(FindObjectsSortMode.None)
        .FirstOrDefault(x => x.isActiveAndEnabled && x.IsInteractable() && x.OnOptionSelected != null
            && !x.completionToken.IsCancellationRequested
            && string.Join(" ", x.GetComponentsInChildren<TMP_Text>().Select(t => t.text)).Contains("Print Mechatronics transcript"));
    static TeachingFullScreenPage VisibleTemperaturePage() => UnityEngine.Object.FindObjectsByType<TeachingFullScreenPage>(FindObjectsInactive.Exclude, FindObjectsSortMode.None)
        .FirstOrDefault(x => x.stepId == "sensor_temperature" && Visible(x.gameObject));
    static bool PanelVisible(ConceptTranscriptPrinterController p) => p.panelRoot != null && Visible(p.panelRoot);
    static bool Visible(GameObject obj)
    {
        if (!obj.activeInHierarchy) return false;
        foreach (var c in obj.GetComponentsInParent<CanvasGroup>())
        { if (c.alpha < .05f) return false; if (c.ignoreParentGroups) break; }
        return true;
    }
    static string Hierarchy(Transform t) => t.parent == null ? t.name : Hierarchy(t.parent) + "/" + t.name;
    static T Find<T>() where T : UnityEngine.Object => UnityEngine.Object.FindFirstObjectByType<T>(FindObjectsInactive.Include)
        ?? throw new InvalidOperationException(typeof(T).Name + " not found in the current runtime.");
    static string Begin(MonoBehaviour owner, IEnumerator routine)
    {
        Guard(); owner.StartCoroutine(routine); return Note("Native recording action started.");
    }
    static string Note(string message) { SessionState.SetString(Key + "status", message); return message; }
    static void Guard()
    {
        Require(Application.isPlaying, "Capture actions require Play Mode.");
        Require((RecordingSlots.Contains(SaveSlotManager.ActiveSlotId) || SessionState.GetString("NovaTech.PresentationRecording.Final.armedSlot", "") == SaveSlotManager.ActiveSlotId), "Only existing dedicated recording clone slots may be used.");
        Require(!ConceptRoomPauseController.IsGameplayInputBlocked, "Resume gameplay before capture actions.");
    }
    static void Require(bool condition, string message) { if (!condition) throw new InvalidOperationException(message); }
}

