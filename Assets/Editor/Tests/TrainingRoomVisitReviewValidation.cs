using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>Save-free checks for review reset directory entry and cancellation cleanup.</summary>
public static class TrainingRoomVisitReviewValidation
{
    [MenuItem("Tools/Training/Validate Visit Reset Review Hooks")]
    private static void FromMenu() => Debug.Log(Execute());

    public static string Execute()
    {
        if (EditorApplication.isPlaying)
            throw new InvalidOperationException("Run visit reset review validation in Edit Mode.");

        Scene original = SceneManager.GetActiveScene();
        Scene preview = EditorSceneManager.NewPreviewScene();
        GameObject root = null;
        int checks = 0;
        try
        {
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefab/UI/ConceptRoomStatusHUD.prefab");
            root = (GameObject)PrefabUtility.InstantiatePrefab(prefab, preview);
            TrainingReviewFlow flow = root.GetComponent<TrainingReviewFlow>();
            Require(flow != null, "Shared HUD contains the review flow.", ref checks);
            Invoke(root.GetComponent<ConceptRoomStatusHudView>(), "Awake");
            Invoke(flow, "Awake");

            var unit = new TrainingReviewUnit
            {
                id = "weak", title = "Weak item", hasOriginalResult = true,
                hasAssessment = true, needsReview = true, score = 0f, maxScore = 1f
            };
            var record = new TrainingReviewRoomRecord { key = "concept:validation" };
            string unchangedRecord = JsonUtility.ToJson(record);
            Set(flow, "units", new List<TrainingReviewUnit> { unit });
            Set(flow, "record", record);
            Set(flow, "displayName", "Reset validation");
            Set(flow, "slotId", SaveSlotManager.ActiveSlotId);
            Set(flow, "<IsPractice>k__BackingField", true);
            Set(flow, "<OwnsHud>k__BackingField", true);
            Set(flow, "returnToDirectoryAfterReset", true);

            int starts = 0;
            IEnumerator directory = flow.RunPractice(_ => CountStart(() => starts++));
            Require(directory.MoveNext(), "Reset review opens a waiting directory.", ref checks);
            Require(Get(flow, "selected") == null && starts == 0 && !flow.IsUnitRunning,
                "A weak item does not auto-start after reset.", ref checks);
            Require(JsonUtility.ToJson(record) == unchangedRecord,
                "Opening the reset directory does not change its entry records.", ref checks);
            Require(!(bool)Get(flow, "returnToDirectoryAfterReset"),
                "Directory-only entry is consumed by this practice loop.", ref checks);

            int cleanups = 0;
            var active = new TrainingReviewUnitRoutine(WaitWithCleanup(() => cleanups++));
            Require(active.MoveNext(), "A cancellable practice unit reaches its wait.", ref checks);
            Set(flow, "activeUnitRoutine", active);
            Set(flow, "selected", unit);
            Set(flow, "pendingUnit", unit);
            Set(flow, "<IsUnitRunning>k__BackingField", true);
            flow.StopForVisitReset();
            Require(active.IsCancelled && !active.Succeeded && cleanups == 1,
                "Reset disposes the active unit and its cleanup exactly once.", ref checks);
            Require(!flow.IsPractice && !flow.IsUnitRunning && !flow.OwnsHud
                && Get(flow, "selected") == null && !flow.IsUnitSwitchRequested,
                "Cancelled review releases HUD ownership and clears queued work.", ref checks);
            flow.SetUnitResult(1f, 1f, true);
            Require(Get(flow, "outcome") == null,
                "A stale completion callback cannot add an outcome after reset.", ref checks);
            flow.StopForVisitReset();
            Require(cleanups == 1 && JsonUtility.ToJson(record) == unchangedRecord,
                "Repeated reset cleanup is idempotent and does not rewrite records.", ref checks);
            (directory as IDisposable)?.Dispose();

            var conceptRuntime = root.AddComponent<ConceptRoomSessionRuntime>();
            var conceptSession = new ConceptRoomSessionEntry
            {
                assessmentVariantIndex = 2, status = ConceptRoomSessionStatus.InProgress
            };
            Set(conceptRuntime, "session", conceptSession);
            conceptRuntime.StopForVisitReset();
            Require(!TrainingRoomVisitReset.IsRestoring && conceptRuntime.BeginOrResume(0) == 2,
                "An abandoned concept runtime stays stopped after the global restore window ends.", ref checks);
            Require(!conceptRuntime.PrepareQuestionPack().MoveNext(),
                "An abandoned concept runtime cannot restart a question request.", ref checks);

            var productRuntime = root.AddComponent<ProductDesignRoomSessionRuntime>();
            var productSession = new ProductDesignRoomSessionEntry
            {
                status = ProductDesignSessionStatus.InProgress
            };
            Set(productRuntime, "session", productSession);
            string unchangedSession = JsonUtility.ToJson(productSession);
            productRuntime.StopForVisitReset();
            productRuntime.MarkOpeningCompleted();
            productRuntime.MarkClosingCompleted();
            productRuntime.MarkFinishing();
            productRuntime.MarkAwaitingReview();
            Require(!productRuntime.BeginOrResume(null)
                && JsonUtility.ToJson(productSession) == unchangedSession,
                "Late product callbacks cannot restart, advance or save an abandoned attempt.", ref checks);
        }
        finally
        {
            if (root != null) UnityEngine.Object.DestroyImmediate(root);
            EditorSceneManager.ClosePreviewScene(preview);
            if (original.IsValid()) SceneManager.SetActiveScene(original);
        }
        return $"Visit reset review hooks: {checks} checks passed in a disposable preview scene; no save files changed.";
    }

    private static IEnumerator CountStart(Action start) { start(); yield return null; }
    private static IEnumerator WaitWithCleanup(Action cleanup)
    {
        try { while (true) yield return null; }
        finally { cleanup(); }
    }
    private static void Require(bool value, string message, ref int checks)
    {
        if (!value) throw new InvalidOperationException(message);
        checks++;
    }
    private static object Get(object target, string name) => target.GetType()
        .GetField(name, BindingFlags.Instance | BindingFlags.NonPublic).GetValue(target);
    private static void Set(object target, string name, object value) => target.GetType()
        .GetField(name, BindingFlags.Instance | BindingFlags.NonPublic).SetValue(target, value);
    private static void Invoke(object target, string name) => target.GetType()
        .GetMethod(name, BindingFlags.Instance | BindingFlags.NonPublic).Invoke(target, null);
}
