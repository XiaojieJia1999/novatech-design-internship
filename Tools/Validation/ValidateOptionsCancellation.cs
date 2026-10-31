using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Yarn.Compiler;
using Yarn.Markup;
using Yarn.Unity;

// Coplay Edit Mode validation. Real Yarn VM/options methods are resumed through
// manually controlled completion sources, not Unity's frame queue or real saves.
public static class ValidateOptionsCancellation
{
    private const BindingFlags Private = BindingFlags.Instance | BindingFlags.NonPublic;
    private static readonly StringBuilder report = new StringBuilder();
    private static readonly List<string> unexpectedLogs = new List<string>();
    private static Scene preview;
    private static YarnProject project;
    private static Localization localization;
    private static int checks;

    public static string Execute()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling)
            throw new InvalidOperationException("Run in Edit Mode after compilation.");
        checks = 0;
        report.Clear();
        unexpectedLogs.Clear();
        preview = EditorSceneManager.NewPreviewScene();
        Application.logMessageReceived += CaptureLog;
        try
        {
            BuildMemoryProject();
            OptionsPresenterCases();
            ReusedOptionsPresenterCases();
            StoppedRunnerCases();
            ReplacementSessionCases();
            NormalSelectionCases();
            FallthroughCase();
            SelectedLineCancellationCase();
            Require(unexpectedLogs.Count == 0, "No Unity warnings, errors, exceptions or assertions");
            report.AppendLine("PASS: " + checks + " deterministic options cancellation checks; no game scene, PlayerPrefs or save slot accessed.");
            report.AppendLine("Runtime follow-up: real choice UI -> leave lab / RESET, then answer normally and inspect history.");
            return report.ToString();
        }
        catch (Exception exception)
        {
            report.AppendLine("FAIL: " + exception);
            report.AppendLine(string.Join("\n", unexpectedLogs));
            throw;
        }
        finally
        {
            EditorSceneManager.ClosePreviewScene(preview);
            if (project != null) UnityEngine.Object.DestroyImmediate(project);
            if (localization != null) UnityEngine.Object.DestroyImmediate(localization);
            Application.logMessageReceived -= CaptureLog;
            Directory.CreateDirectory("Temp");
            File.WriteAllText("Temp/OptionsCancellationValidation.txt", report.ToString());
        }
    }

    private static void BuildMemoryProject()
    {
        const string source = "title: OptionsProbe\n---\n<<declare $chosen = 0>>\n<<declare $continued = 0>>\n-> First #line:probe_first\n    <<set $chosen = 1>>\n-> Second #line:probe_second\n    <<set $chosen = 2>>\n<<set $continued = $continued + 1>>\n===\n";
        var compilation = Compiler.Compile(CompilationJob.CreateFromString("OptionsProbe.yarn", source));
        Require(compilation.Program != null, "Isolated Yarn test program compiles in memory");
        project = ScriptableObject.CreateInstance<YarnProject>();
        localization = ScriptableObject.CreateInstance<Localization>();
        project.baseLocalization = localization;
        Set(project, "cachedProgram", compilation.Program);
        foreach (var entry in compilation.StringTable)
            localization.AddLocalizedString(entry.Key, entry.Value.text);
    }

    private static void OptionsPresenterCases()
    {
        foreach (bool fades in new[] { false, true })
        foreach (string destroyed in new[] { "none", "item", "canvas", "root" })
        {
            using (var next = new CancellationTokenSource())
            using (var hurry = CancellationTokenSource.CreateLinkedTokenSource(next.Token))
            {
                GameObject root = NewRoot("Options_" + destroyed);
                var presenter = root.AddComponent<OptionsPresenter>();
                var canvas = root.AddComponent<CanvasGroup>();
                presenter.useFadeEffect = fades;
                presenter.fadeUpDuration = 0f;
                presenter.fadeDownDuration = 0f;
                Set(presenter, "canvasGroup", canvas);
                var itemObject = new GameObject("Item", typeof(RectTransform));
                itemObject.transform.SetParent(root.transform, false);
                var item = itemObject.AddComponent<OptionItem>();
                var text = itemObject.AddComponent<TextMeshProUGUI>();
                text.font = TMP_Settings.defaultFontAsset;
                Set(item, "text", text);
                Set(presenter, "optionViews", new List<OptionItem> { item });
                var token = new LineCancellationToken { NextContentToken = next.Token, HurryUpToken = hurry.Token };
                var result = new OptionResult();
                Task running = Consume(presenter.RunOptionsAsync(new[] { LocalOption(0) }, token), result);
                Require(!running.IsCompleted && item.OnOptionSelected != null, "Real options presenter awaits selection; destroy=" + destroyed + "; fades=" + fades);
                hurry.Cancel();
                Require(!running.IsCompleted && !next.IsCancellationRequested, "HurryUp does not select or cancel an unanswered question");
                if (destroyed == "item") UnityEngine.Object.DestroyImmediate(itemObject);
                if (destroyed == "canvas") UnityEngine.Object.DestroyImmediate(canvas);
                if (destroyed == "root") UnityEngine.Object.DestroyImmediate(root);
                next.Cancel();
                Completed(running, "Cancellation completes without frames or destroyed-object access; destroy=" + destroyed);
                Require(result.Value == null, "Cancelled options never produce an answer; destroy=" + destroyed);
                if (destroyed == "none")
                    Require(!item.gameObject.activeSelf && !canvas.interactable && !canvas.blocksRaycasts, "Live cancelled options are hidden and noninteractive");
            }
        }
    }

    private static void ReusedOptionsPresenterCases()
    {
        foreach (bool fades in new[] { false, true })
        using (var oldCancellation = new CancellationTokenSource())
        using (var newCancellation = new CancellationTokenSource())
        {
            GameObject root = NewRoot("ReusedOptions_" + fades);
            var presenter = root.AddComponent<OptionsPresenter>();
            var canvas = root.AddComponent<CanvasGroup>();
            presenter.useFadeEffect = fades;
            presenter.fadeUpDuration = 0f;
            presenter.fadeDownDuration = 0f;
            Set(presenter, "canvasGroup", canvas);
            var itemObject = new GameObject("Item", typeof(RectTransform));
            itemObject.transform.SetParent(root.transform, false);
            var item = itemObject.AddComponent<OptionItem>();
            var text = itemObject.AddComponent<TextMeshProUGUI>();
            text.font = TMP_Settings.defaultFontAsset;
            Set(item, "text", text);
            Set(presenter, "optionViews", new List<OptionItem> { item });
            var oldToken = new LineCancellationToken { NextContentToken = oldCancellation.Token, HurryUpToken = oldCancellation.Token };
            var newToken = new LineCancellationToken { NextContentToken = newCancellation.Token, HurryUpToken = newCancellation.Token };
            var oldResult = new OptionResult();
            var newResult = new OptionResult();
            Task old = Consume(presenter.RunOptionsAsync(new[] { LocalOption(0) }, oldToken), oldResult);
            Require(!old.IsCompleted, "Reused presenter first question awaits an answer; fades=" + fades);
            Completed(Consume(presenter.OnDialogueCompleteAsync()), "Old dialogue completion hides its option views");
            Require(!item.gameObject.activeSelf && !canvas.interactable, "Completed dialogue is noninteractive before replacement");
            Completed(Consume(presenter.OnDialogueStartedAsync()), "Replacement dialogue starts with the same options presenter");
            Task current = Consume(presenter.RunOptionsAsync(new[] { LocalOption(1) }, newToken), newResult);
            var newSource = item.OnOptionSelected;
            Require(!current.IsCompleted && item.gameObject.activeSelf && canvas.interactable && canvas.blocksRaycasts,
                "Replacement question is waiting with live UI bindings");
            oldCancellation.Cancel();
            Completed(old, "Late cancellation completes old presenter invocation");
            Require(oldResult.Value == null && !current.IsCompleted && !newCancellation.IsCancellationRequested,
                "Old cancellation is not an answer and cannot finish/cancel the replacement question");
            Require(item.gameObject.activeSelf && canvas.interactable && canvas.blocksRaycasts && ReferenceEquals(item.OnOptionSelected, newSource),
                "Old cleanup cannot hide or rebind replacement option UI");
            if (fades) Require(canvas.alpha == 1f, "Old fade cleanup cannot hide replacement canvas");
            newCancellation.Cancel();
            Completed(current, "Replacement invocation still cancels and cleans up normally");
            Require(newResult.Value == null && !item.gameObject.activeSelf && !canvas.interactable, "Replacement cancellation produces no answer and hides UI");
        }
    }

    private static void StoppedRunnerCases()
    {
        foreach (bool staleAnswer in new[] { false, true })
        {
            var fixture = new Fixture("Stopped_" + staleAnswer);
            Task running = fixture.Begin();
            var request = fixture.Probe.Requests[0];
            Completed(Consume(fixture.Runner.Stop()), "Stop completes while old options still await their delayed presenter");
            Require(Get(fixture.Runner, "dialogueCancellationSource") == null, "Stop clears the runner dialogue cancellation source");
            Require(!running.IsCompleted && request.Token.IsNextContentRequested, "Old options task remains pending with its original cancelled token");
            request.Gate.TrySetResult(staleAnswer ? request.Options[1] : null);
            Completed(running, "Late null/answer after Stop is discarded safely; answer=" + staleAnswer);
            Require(fixture.Value("$chosen") == 0 && fixture.Value("$continued") == 0, "Stopped options neither score nor continue the VM");
        }
    }

    private static void ReplacementSessionCases()
    {
        foreach (bool staleAnswer in new[] { false, true })
        {
            var fixture = new Fixture("Restart_" + staleAnswer);
            Task old = fixture.Begin();
            var oldRequest = fixture.Probe.Requests[0];
            Completed(Consume(fixture.Runner.Stop()), "Old session Stop completes before replacement session starts");
            Task current = fixture.Begin();
            var newRequest = fixture.Probe.Requests[1];
            var newSource = Get(fixture.Runner, "currentOptionsCancellationSource");
            oldRequest.Gate.TrySetResult(staleAnswer ? oldRequest.Options[0] : null);
            Completed(old, "Old request finishes after replacement options start; answer=" + staleAnswer);
            Require(!current.IsCompleted && !newRequest.Token.IsNextContentRequested, "Late old request neither cancels nor advances replacement choices");
            Require(ReferenceEquals(newSource, Get(fixture.Runner, "currentOptionsCancellationSource")), "Old cleanup cannot replace/dispose current request ownership");
            newRequest.Gate.TrySetResult(newRequest.Options[1]);
            Completed(current, "Replacement session accepts its own answer");
            Require(fixture.Value("$chosen") == 2 && fixture.Value("$continued") == 1, "Only replacement answer scores and continues exactly once");
        }
    }

    private static void NormalSelectionCases()
    {
        foreach (bool echoSelectedLine in new[] { false, true })
        {
            var fixture = new Fixture("Normal_" + echoSelectedLine);
            fixture.Runner.runSelectedOptionAsLine = echoSelectedLine;
            fixture.Probe.DelaySelectedLine = echoSelectedLine;
            var peer = fixture.Runner.gameObject.AddComponent<OptionsCancellationProbe>();
            fixture.Runner.DialoguePresenters = new DialoguePresenterBase[] { fixture.Probe, peer };
            Task running = fixture.Begin();
            var winner = fixture.Probe.Requests[0];
            var slower = peer.Requests[0];
            winner.Gate.TrySetResult(winner.Options[1]);
            Require(!running.IsCompleted && slower.Token.IsNextContentRequested, "First answer cancels other presenters but waits for their cleanup");
            slower.Gate.TrySetResult(slower.Options[0]);
            if (echoSelectedLine)
            {
                Require(!running.IsCompleted && fixture.Probe.Lines == 1, "Selected answer line waits for its real asynchronous presenter");
                fixture.Probe.LineGate.TrySetResult();
            }
            Completed(running, "Normal answer is not mistaken for cancellation; selected-line=" + echoSelectedLine);
            Require(fixture.Value("$chosen") == 2 && fixture.Value("$continued") == 1, "First chosen answer reaches VM once; late competing answer ignored");
            Require(fixture.Probe.Lines == (echoSelectedLine ? 1 : 0), "runSelectedOptionAsLine behavior is preserved");
        }
    }

    private static void FallthroughCase()
    {
        var fixture = new Fixture("Fallthrough");
        Set(fixture.Runner, "allowOptionFallthrough", true);
        Task running = fixture.Begin();
        fixture.Probe.Requests[0].Gate.TrySetResult(null);
        Completed(running, "Valid uncancelled session still allows no-selection fallthrough");
        Require(fixture.Value("$chosen") == 0 && fixture.Value("$continued") == 1, "Fallthrough skips answer branches but continues once");
    }

    private static void SelectedLineCancellationCase()
    {
        var fixture = new Fixture("CancelSelectedLine");
        fixture.Runner.runSelectedOptionAsLine = true;
        fixture.Probe.DelaySelectedLine = true;
        Task running = fixture.Begin();
        var request = fixture.Probe.Requests[0];
        request.Gate.TrySetResult(request.Options[0]);
        Require(!running.IsCompleted && fixture.Probe.Lines == 1, "Chosen line may asynchronously await display before VM continuation");
        Completed(Consume(fixture.Runner.Stop()), "Stop completes during chosen line display");
        fixture.Probe.LineGate.TrySetResult();
        Completed(running, "Old selected-line completion cannot continue a stopped VM");
        Require(fixture.Value("$chosen") == 0 && fixture.Value("$continued") == 0, "Stopped chosen-line path cannot execute answer/score branch");
    }

    private sealed class Fixture
    {
        public readonly DialogueRunner Runner;
        public readonly OptionsCancellationProbe Probe;
        private Yarn.OptionSet options;
        public Fixture(string name)
        {
            GameObject root = NewRoot(name);
            Runner = root.AddComponent<DialogueRunner>();
            Runner.VariableStorage = root.AddComponent<InMemoryVariableStorage>();
            var provider = root.AddComponent<BuiltinLocalisedLineProvider>();
            provider.YarnProject = project;
            Set(Runner, "lineProvider", provider);
            Runner.SetProject(project);
            Runner.VariableStorage.SetValue("$chosen", 0f);
            Runner.VariableStorage.SetValue("$continued", 0f);
            Probe = root.AddComponent<OptionsCancellationProbe>();
            if (Probe == null) throw new InvalidOperationException("Validation helper must compile outside an Editor folder, with UNITY_EDITOR guarding its contents.");
            Runner.DialoguePresenters = new DialoguePresenterBase[] { Probe };
            // Capture real VM options to retain the private async task for assertion,
            // instead of using the runner's normal fire-and-forget wrapper.
            Runner.Dialogue.OptionsHandler = received => options = received;
        }
        public Task Begin()
        {
            Set(Runner, "dialogueCancellationSource", new CancellationTokenSource());
            Runner.Dialogue.SetNode("OptionsProbe");
            Runner.Dialogue.Continue();
            Require(Runner.IsDialogueRunning, "Real VM pauses awaiting its options");
            var task = (YarnTask)typeof(DialogueRunner).GetMethod("OnOptionsReceivedAsync", Private).Invoke(Runner, new object[] { options });
            Task running = Consume(task);
            if (running.IsFaulted) throw running.Exception.InnerException;
            if (running.IsCompleted) report.AppendLine("TRACE options completed: " + State());
            Require(!running.IsCompleted, "Real runner option method is suspended on a manual presenter gate");
            return running;
        }
        private string State()
        {
            var source = (CancellationTokenSource)Get(Runner, "dialogueCancellationSource");
            int presenters = 0;
            foreach (var presenter in Runner.DialoguePresenters) presenters++;
            return "runnerNull=" + (Runner == null) + ", active=" + Runner.Dialogue.IsActive
                + ", sourceNull=" + (source == null) + ", sourceCancelled=" + (source != null && source.IsCancellationRequested)
                + ", options=" + (options.Options == null ? -1 : options.Options.Length)
                + ", probeNull=" + (Probe == null) + ", requests=" + (Probe == null ? -1 : Probe.Requests.Count)
                + ", presenters=" + presenters + ", optionSourceNull=" + (Get(Runner, "currentOptionsCancellationSource") == null);
        }
        public float Value(string name)
        {
            if (!Runner.VariableStorage.TryGetValue<float>(name, out float value)) throw new InvalidOperationException("Missing test variable " + name);
            return value;
        }
    }

    private static DialogueOption LocalOption(int id) => new DialogueOption
    {
        DialogueOptionID = id, IsAvailable = true, TextID = "line:probe_first",
        Line = new LocalizedLine { TextID = "line:probe_first", RawText = "First", Text = new MarkupParseResult("First", new List<MarkupAttribute>()) }
    };
    private static GameObject NewRoot(string name)
    {
        var root = new GameObject("OptionsCancellationValidation_" + name);
        root.SetActive(false);
        SceneManager.MoveGameObjectToScene(root, preview);
        return root;
    }
    private static object Get(object target, string field) => target.GetType().GetField(field, Private).GetValue(target);
    private static void Set(object target, string field, object value) => target.GetType().GetField(field, Private).SetValue(target, value);
    private static async Task Consume(YarnTask task) { await task; }
    private sealed class OptionResult { public DialogueOption Value; }
    private static async Task Consume(YarnTask<DialogueOption> task, OptionResult result) { result.Value = await task; }
    private static void Completed(Task task, string message)
    {
        if (!task.IsCompleted) throw new InvalidOperationException("Expected synchronous gate completion: " + message);
        if (task.IsFaulted) throw task.Exception.InnerException;
        if (task.IsCanceled) throw new OperationCanceledException(message);
        Require(true, message);
    }
    private static void Require(bool condition, string message)
    {
        if (!condition) throw new InvalidOperationException(message);
        report.AppendLine("OK " + (++checks) + ": " + message);
    }
    private static void CaptureLog(string message, string stack, LogType type)
    {
        if (type == LogType.Error || type == LogType.Exception || type == LogType.Assert || type == LogType.Warning)
            unexpectedLogs.Add(type + ": " + message);
    }
}
