using System;
using System.Collections.Generic;
using System.Reflection;
using System.Threading;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using Yarn.Unity;

/// <summary>Save-free Edit Mode regression for history input guards and Yarn line lifecycle.</summary>
public static class DialogueHistoryInputGateValidation
{
    private const BindingFlags Private = BindingFlags.Instance | BindingFlags.NonPublic;
    private const BindingFlags StaticPrivate = BindingFlags.Static | BindingFlags.NonPublic;
    private static int checks;

    [MenuItem("Tools/Dialogue/Validate History Input Gate")]
    private static void RunFromMenu() => Debug.Log(Execute());

    public static string Execute()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling)
            throw new InvalidOperationException("Run in Edit Mode after compilation.");

        checks = 0;
        var messages = new List<string>();
        var logs = new List<string>();
        var originalScene = SceneManager.GetActiveScene();
        var originalScenes = new List<Scene>();
        var originalDirty = new List<bool>();
        for (int i = 0; i < SceneManager.sceneCount; i++)
        {
            originalScenes.Add(SceneManager.GetSceneAt(i));
            originalDirty.Add(SceneManager.GetSceneAt(i).isDirty);
        }

        FieldInfo singleton = Field(typeof(DialogueHistoryManager), "<Instance>k__BackingField", true);
        FieldInfo closedFrame = Field(typeof(DialogueHistoryManager), "closedFrame", true);
        FieldInfo pauseOwner = Field(typeof(ConceptRoomPauseController), "pauseOwner", true);
        FieldInfo pauseFrame = Field(typeof(ConceptRoomPauseController), "suppressGameplayInputThroughFrame", true);
        FieldInfo eventSystems = Field(typeof(EventSystem), "m_EventSystems", true);
        object originalManager = singleton.GetValue(null);
        object originalClosedFrame = closedFrame.GetValue(null);
        object originalPauseOwner = pauseOwner.GetValue(null);
        object originalPauseFrame = pauseFrame.GetValue(null);
        object originalEventSystems = eventSystems.GetValue(null);
        var preview = EditorSceneManager.NewPreviewScene();
        DialogueHistoryInputGateWaitingPresenter waiting = null;
        Application.LogCallback capture = (message, stack, type) =>
        {
            if (type == LogType.Error || type == LogType.Exception || type == LogType.Assert || type == LogType.Warning)
                logs.Add(type + ": " + message);
        };
        Application.logMessageReceived += capture;
        try
        {
            // The original EventSystem and its selection must receive no callbacks
            // from the fixture's CloseHistory. Restore the exact list afterwards.
            eventSystems.SetValue(null, new List<EventSystem>());
            pauseOwner.SetValue(null, null);
            pauseFrame.SetValue(null, -1);

            var root = NewRoot(preview, "HistoryInputGateValidation");
            var runner = root.AddComponent<DialogueRunner>();
            var advancer = root.AddComponent<LineAdvancer>();
            waiting = root.AddComponent<DialogueHistoryInputGateWaitingPresenter>();
            var observer = root.AddComponent<DialogueHistoryPresenter>();
            var manager = root.AddComponent<DialogueHistoryManager>();
            var panel = NewRoot(preview, "HistoryInputGatePanel");
            manager.historyPanel = panel;
            observer.historyManager = manager;
            singleton.SetValue(null, manager);
            Field(typeof(DialogueHistoryPresenter), "runner").SetValue(observer, runner);
            Field(typeof(LineAdvancer), "runner").SetValue(advancer, runner);
            Field(typeof(LineAdvancer), "inputMode").SetValue(advancer, LineAdvancer.InputMode.None);
            runner.DialoguePresenters = new DialoguePresenterBase[] { advancer, waiting };

            Require(advancer.isActiveAndEnabled, "Preview fixture is active; input guards cannot pass merely because it is inactive.");
            observer.BindInputGuards();
            observer.BindInputGuards();
            Require(DialogueHistoryManager.IsHistoryOpen && advancer.enabled && advancer.IsInputBlocked,
                "History blocks input while keeping LineAdvancer enabled, including repeated binding.");

            CheckBlockedRequests(runner, advancer, "history open", messages);
            CheckLineWhileHistoryOpen(runner, advancer, waiting, manager, panel, messages);

            bool independentlyBlocked = true;
            Func<bool> independentGuard = () => independentlyBlocked;
            advancer.AddInputBlocker(independentGuard);
            Require(advancer.IsInputBlocked, "Independent input guard blocks when history is closed.");
            CheckBlockedRequests(runner, advancer, "independent guard", messages);
            panel.SetActive(true);
            independentlyBlocked = false;
            Require(advancer.IsInputBlocked, "History remains blocked after an independent guard releases.");
            independentlyBlocked = true;
            manager.CloseHistory();
            Require(advancer.IsInputBlocked, "Closing history preserves an independent guard.");
            independentlyBlocked = false;
            Require(!advancer.IsInputBlocked, "Guard predicates are read live without an Update or rebind.");

            pauseFrame.SetValue(null, Time.frameCount);
            Require(advancer.IsInputBlocked, "History's guard also respects the room resume-frame input block.");
            pauseFrame.SetValue(null, -1);
            Require(!advancer.IsInputBlocked, "Room input release is observed immediately.");

            advancer.enabled = false;
            panel.SetActive(true);
            observer.BindInputGuards();
            manager.CloseHistory();
            Method(typeof(DialogueHistoryPresenter), "Update").Invoke(observer, null);
            Require(!advancer.enabled && advancer.IsInputBlocked, "History close and Update preserve a manually disabled LineAdvancer.");
            CheckBlockedRequests(runner, advancer, "disabled component", messages);
            advancer.enabled = true;

            panel.SetActive(true);
            independentlyBlocked = true;
            Method(typeof(DialogueHistoryPresenter), "OnDisable").Invoke(observer, null);
            Require(advancer.enabled && advancer.IsInputBlocked, "Presenter disable preserves enabled state and another owner's guard.");
            independentlyBlocked = false;
            Require(!advancer.IsInputBlocked, "Presenter disable removes its own history guard even while history is open.");
            advancer.RemoveInputBlocker(independentGuard);
            observer.BindInputGuards();
            Require(advancer.IsInputBlocked, "Presenter can bind again after releasing its guard.");

            var replacement = root.AddComponent<LineAdvancer>();
            Field(typeof(LineAdvancer), "runner").SetValue(replacement, runner);
            Field(typeof(LineAdvancer), "inputMode").SetValue(replacement, LineAdvancer.InputMode.None);
            runner.DialoguePresenters = new DialoguePresenterBase[] { replacement, waiting };
            observer.BindInputGuards();
            Require(!advancer.IsInputBlocked && replacement.IsInputBlocked,
                "Rebinding removes the guard from a removed presenter and protects its replacement.");
            replacement.enabled = false;
            Method(typeof(DialogueHistoryPresenter), "OnDisable").Invoke(observer, null);
            Require(!replacement.enabled, "Guard cleanup never re-enables an already disabled replacement.");
            replacement.enabled = true;
            Require(!replacement.IsInputBlocked, "Guard cleanup releases the replacement without leaving a stale predicate.");
            messages.Add("PASS: Independent guards, pause-frame suppression, disabled states, rebinding, and owned cleanup.");
        }
        finally
        {
            if (waiting != null) waiting.Finish();
            EditorSceneManager.ClosePreviewScene(preview);
            singleton.SetValue(null, originalManager);
            closedFrame.SetValue(null, originalClosedFrame);
            pauseOwner.SetValue(null, originalPauseOwner);
            pauseFrame.SetValue(null, originalPauseFrame);
            eventSystems.SetValue(null, originalEventSystems);
            Application.logMessageReceived -= capture;
        }

        Require(logs.Count == 0, "No unexpected warnings or errors: " + string.Join("\n", logs));
        Require(SceneManager.GetActiveScene() == originalScene && SceneManager.sceneCount == originalScenes.Count,
            "Original loaded and active scenes are preserved.");
        for (int i = 0; i < originalScenes.Count; i++)
            Require(originalScenes[i].isLoaded && originalScenes[i].isDirty == originalDirty[i], "Original scene dirty state is preserved.");
        messages.Add("PASS: Original scenes, dirty flags, history/pause static state and EventSystem are preserved; no scene or save files written.");
        return "PASS: " + checks + " history input-gate checks.\n" + string.Join("\n", messages)
            + "\nEdit Mode omits the production history-close one-frame guard; verify that frame and player movement in the Play Mode guide check.";
    }

    private static void CheckLineWhileHistoryOpen(DialogueRunner runner, LineAdvancer advancer,
        DialogueHistoryInputGateWaitingPresenter waiting, DialogueHistoryManager manager, GameObject panel, List<string> messages)
    {
        advancer.OnDialogueStartedAsync().Forget();
        Require(Status(advancer) == "Unknown" && advancer.IsInputBlocked, "Dialogue start resets tracking without removing the input block.");
        waiting.Begin();
        YarnTask firstLine = (YarnTask)Method(typeof(DialogueRunner), "RunLocalisedLine").Invoke(runner, new object[] { null });
        Require(!firstLine.IsCompleted() && Status(advancer) == "LineBegan", "Real runner dispatch reaches the enabled advancer while history is open.");
        advancer.OnLineDisplayComplete();
        EarlierFrame(advancer);
        Method(typeof(LineAdvancer), "RequestLineHurryUpInternal").Invoke(advancer, null);
        Require(Status(advancer) == "LineWaiting" && !waiting.Token.IsNextContentRequested,
            "Typewriter completion is received while history input remains blocked.");
        runner.RequestNextLine();
        waiting.Finish();
        firstLine.Forget();

        // Model the guide's Done order: close history and immediately start Nick's
        // next line before the history presenter has any opportunity to Update.
        manager.CloseHistory();
        Require(!panel.activeSelf && advancer.enabled, "Done-style CloseHistory immediately keeps the advancer available for the next line.");
        waiting.Begin();
        YarnTask nextLine = (YarnTask)Method(typeof(DialogueRunner), "RunLocalisedLine").Invoke(runner, new object[] { null });
        Require(!nextLine.IsCompleted() && Status(advancer) == "LineBegan", "The line following Done initializes correctly instead of remaining Unknown.");
        advancer.OnLineDisplayComplete();
        EarlierFrame(advancer);
        Method(typeof(LineAdvancer), "RequestLineHurryUpInternal").Invoke(advancer, null);
        Require(waiting.Token.IsNextContentRequested, "Normal internal/key advance requests the next line after Done without requiring presenter Update.");
        waiting.Finish();
        nextLine.Forget();

        panel.SetActive(true);
        advancer.RunOptionsAsync(Array.Empty<DialogueOption>(), default(LineCancellationToken)).Forget();
        Require(Status(advancer) == "OptionsBegan", "Options lifecycle is also received while history is open.");
        advancer.OnLineDisplayComplete();
        Require(Status(advancer) == "OptionsWaiting", "Options typewriter completion is received while history is open.");
        advancer.OnDialogueCompleteAsync().Forget();
        Require(Status(advancer) == "Unknown" && advancer.IsInputBlocked, "Dialogue completion cleans lifecycle state without removing the input block.");
        manager.CloseHistory();
        messages.Add("PASS: Real runner line dispatch, blocked typewriter completion, and immediate post-Done line advance; options/start/completion lifecycle retained.");
    }

    private static void CheckBlockedRequests(DialogueRunner runner, LineAdvancer advancer, string label, List<string> messages)
    {
        var methods = new List<string> {
            "RequestLineHurryUpInternal", "RequestLineHurryUp", "RequestOptionHurryUp", "RequestNextLine", "RequestDialogueCancellation"
        };
        foreach (string callback in new[] { "OnHurryUpLinePerformed", "OnHurryUpOptionsPerformed", "OnNextLinePerformed", "OnCancelDialoguePerformed" })
            if (typeof(LineAdvancer).GetMethod(callback, Private) != null) methods.Add(callback);

        foreach (string methodName in methods)
        {
            bool options = methodName == "RequestOptionHurryUp" || methodName == "OnHurryUpOptionsPerformed";
            if (options) advancer.RunOptionsAsync(Array.Empty<DialogueOption>(), default(LineCancellationToken)).Forget();
            else advancer.RunLineAsync(null, default(LineCancellationToken)).Forget();
            EarlierFrame(advancer);
            string status = Status(advancer);
            var lineCancellation = new CancellationTokenSource();
            var lineHurry = new CancellationTokenSource();
            var optionsCancellation = new CancellationTokenSource();
            var optionsHurry = new CancellationTokenSource();
            SetSource(runner, "currentLineCancellationSource", lineCancellation);
            SetSource(runner, "currentLineHurryUpSource", lineHurry);
            SetSource(runner, "currentOptionsCancellationSource", optionsCancellation);
            SetSource(runner, "currentOptionsHurryUpSource", optionsHurry);
            try
            {
                MethodInfo method = typeof(LineAdvancer).GetMethod(methodName, Private | BindingFlags.Public);
                var parameters = method.GetParameters();
                object[] arguments = parameters.Length == 0 ? null : new[] { Activator.CreateInstance(parameters[0].ParameterType) };
                method.Invoke(advancer, arguments);
                Require(advancer.IsInputBlocked && Status(advancer) == status && Advances(advancer) == 0
                    && !lineCancellation.IsCancellationRequested && !lineHurry.IsCancellationRequested
                    && !optionsCancellation.IsCancellationRequested && !optionsHurry.IsCancellationRequested
                    && Field(typeof(DialogueRunner), "dialogueCancellationCompletion").GetValue(runner) == null,
                    label + ": " + methodName + " leaves lifecycle, counters and all runner cancellation sources untouched.");
            }
            finally
            {
                SetSource(runner, "currentLineCancellationSource", null);
                SetSource(runner, "currentLineHurryUpSource", null);
                SetSource(runner, "currentOptionsCancellationSource", null);
                SetSource(runner, "currentOptionsHurryUpSource", null);
                lineCancellation.Dispose();
                lineHurry.Dispose();
                optionsCancellation.Dispose();
                optionsHurry.Dispose();
            }
        }
        messages.Add("PASS: " + label + " blocks all five request methods and " + (methods.Count - 5) + " compiled Input System callbacks.");
    }

    private static GameObject NewRoot(Scene scene, string name)
    {
        var root = new GameObject(name);
        SceneManager.MoveGameObjectToScene(root, scene);
        // No runtime Awake/Start is invoked in Edit Mode. Keeping this active is
        // essential: an inactive fixture would trivially satisfy every blocker.
        return root;
    }
    private static FieldInfo Field(Type type, string name, bool isStatic = false) =>
        type.GetField(name, isStatic ? StaticPrivate : Private)
        ?? throw new InvalidOperationException("Validation reflection seam changed: " + type.Name + "." + name);
    private static MethodInfo Method(Type type, string name) => type.GetMethod(name, Private)
        ?? throw new InvalidOperationException("Validation reflection seam changed: " + type.Name + "." + name);
    private static string Status(LineAdvancer advancer) => Field(typeof(LineAdvancer), "status").GetValue(advancer).ToString();
    private static int Advances(LineAdvancer advancer) => (int)Field(typeof(LineAdvancer), "numberOfAdvancesThisLine").GetValue(advancer);
    private static void EarlierFrame(LineAdvancer advancer) => Field(typeof(LineAdvancer), "frameContentReceived").SetValue(advancer, Time.frameCount - 1);
    private static void SetSource(DialogueRunner runner, string name, CancellationTokenSource source) => Field(typeof(DialogueRunner), name).SetValue(runner, source);
    private static void Require(bool condition, string message)
    {
        if (!condition) throw new InvalidOperationException("FAILED: " + message);
        checks++;
    }
}

/// <summary>Keeps the real runner's line open until the validation explicitly finishes it.</summary>
public sealed class DialogueHistoryInputGateWaitingPresenter : DialoguePresenterBase
{
    private YarnTaskCompletionSource source;
    public LineCancellationToken Token { get; private set; }
    public void Begin() => source = new YarnTaskCompletionSource();
    public void Finish() => source?.TrySetResult();
    public override YarnTask OnDialogueStartedAsync() => YarnTask.CompletedTask;
    public override YarnTask OnDialogueCompleteAsync() => YarnTask.CompletedTask;
    public override YarnTask RunLineAsync(LocalizedLine line, LineCancellationToken token)
    {
        Token = token;
        return source.Task;
    }
    public override YarnTask<DialogueOption> RunOptionsAsync(DialogueOption[] options, LineCancellationToken token) => DialogueRunner.NoOptionSelected;
}
