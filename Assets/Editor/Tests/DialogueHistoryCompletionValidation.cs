using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Yarn.Unity;
using Object = UnityEngine.Object;

/// <summary>Save-free Edit Mode regression for history cleanup after owner teardown.</summary>
public static class DialogueHistoryCompletionValidation
{
    private const BindingFlags Private = BindingFlags.Instance | BindingFlags.NonPublic;
    private static readonly FieldInfo Context = typeof(DialogueHistoryPresenter).GetField("sessionContext", Private);
    private static readonly FieldInfo Instance = typeof(DialogueHistoryManager).GetField("<Instance>k__BackingField", BindingFlags.Static | BindingFlags.NonPublic);
    private static int checks;

    [MenuItem("Tools/Dialogue/Validate History Completion Cleanup")]
    private static void RunFromMenu() => Debug.Log(Execute());

    public static string Execute()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling)
            throw new InvalidOperationException("Run in Edit Mode after compilation.");
        if (Context == null || Instance == null)
            throw new InvalidOperationException("History validation reflection seams changed.");

        checks = 0;
        DialogueHistoryManager originalInstance = DialogueHistoryManager.Instance;
        var originalManagers = Managers().Select(m => m.GetInstanceID()).ToHashSet();
        var unexpectedLogs = new List<string>();
        Scene preview = EditorSceneManager.NewPreviewScene();
        Application.LogCallback capture = (message, stack, type) =>
        {
            if (type == LogType.Error || type == LogType.Exception || type == LogType.Assert || type == LogType.Warning)
                unexpectedLogs.Add(type + ": " + message);
        };
        Application.logMessageReceived += capture;
        try
        {
            // Inactive preview components do not run Awake or create runtime UI.
            // Existing MainMenu objects remain loaded and untouched. Missing cleanup
            // references must not be opportunistically rebound to those objects either.
            DialogueHistoryPresenter missing = NewRoot(preview, "MissingOwner").AddComponent<DialogueHistoryPresenter>();
            Require(ReferenceEquals(missing.historyManager, null), "Missing-owner fixture starts without a bound manager.");
            CheckCompletion(missing, "Missing owner");

            DialogueHistoryPresenter destroyed = NewRoot(preview, "DestroyedOwner").AddComponent<DialogueHistoryPresenter>();
            DialogueHistoryManager expired = NewRoot(preview, "ExpiredManager").AddComponent<DialogueHistoryManager>();
            destroyed.historyManager = expired;
            Object.DestroyImmediate(expired.gameObject);
            Require(expired == null && !ReferenceEquals(expired, null), "Destroyed-owner fixture retains Unity's expired managed reference.");
            CheckCompletion(destroyed, "Destroyed owner");

            DialogueHistoryPresenter live = NewRoot(preview, "LiveOwner").AddComponent<DialogueHistoryPresenter>();
            live.historyManager = NewRoot(preview, "LiveManager").AddComponent<DialogueHistoryManager>();
            CheckCompletion(live, "Live assigned owner");
            Require(unexpectedLogs.Count == 0, "Completion produced no warnings or errors: " + string.Join("\n", unexpectedLogs));
            return "PASS: " + checks + " history completion cleanup checks. No save calls can write in Edit Mode; no scene assets or user save slots changed. "
                + "Missing and destroyed assigned owners were not rebound or recreated; the live-owner path completed safely. Runtime disk flushing is outside this save-free regression.";
        }
        finally
        {
            Application.logMessageReceived -= capture;
            EditorSceneManager.ClosePreviewScene(preview);
            // If this regression runs against the old buggy code, remove only newly
            // created validation managers. Never remove any originally loaded owner.
            foreach (DialogueHistoryManager manager in Managers())
                if (!originalManagers.Contains(manager.GetInstanceID())) Object.DestroyImmediate(manager.gameObject);
            Instance.SetValue(null, originalInstance);
        }
    }

    private static void CheckCompletion(DialogueHistoryPresenter presenter, string label)
    {
        DialogueHistoryManager assigned = presenter.historyManager;
        DialogueHistoryManager global = DialogueHistoryManager.Instance;
        var before = Managers().Select(m => m.GetInstanceID()).OrderBy(id => id).ToArray();
        Context.SetValue(presenter, new DialogueHistoryContext { sessionId = "cleanup-regression" });
        YarnTask completion = presenter.OnDialogueCompleteAsync();
        Require(completion.IsCompleted(), label + ": completion finishes synchronously.");
        completion.GetAwaiter().GetResult();
        Require(ReferenceEquals(assigned, presenter.historyManager), label + ": completion does not initialize or rebind history ownership.");
        Require(ReferenceEquals(global, DialogueHistoryManager.Instance), label + ": singleton ownership remains unchanged.");
        Require(before.SequenceEqual(Managers().Select(m => m.GetInstanceID()).OrderBy(id => id)), label + ": completion creates no history-manager objects.");
        Require(Context.GetValue(presenter) == null, label + ": completed session context is released.");
    }
    private static DialogueHistoryManager[] Managers() => Object.FindObjectsByType<DialogueHistoryManager>(FindObjectsInactive.Include, FindObjectsSortMode.None);
    private static GameObject NewRoot(Scene scene, string name)
    {
        var root = new GameObject("HistoryCompletionValidation_" + name);
        root.SetActive(false);
        SceneManager.MoveGameObjectToScene(root, scene);
        return root;
    }
    private static void Require(bool condition, string message)
    {
        if (!condition) throw new InvalidOperationException(message);
        checks++;
    }
}
