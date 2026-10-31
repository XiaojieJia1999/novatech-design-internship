using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Yarn.Markup;
using Yarn.Unity;

// Coplay Edit Mode validation: manual gates resume real Yarn async methods
// without requiring Play Mode, a game clock, or access to any save slot.
public static class ValidateDialogueTeardown
{
    private static Scene preview;
    private static int checks;
    private static readonly StringBuilder report = new StringBuilder();
    private static readonly List<string> unexpectedLogs = new List<string>();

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
            FadeCases();
            PresenterCases();
            TypewriterCases();
            Require(unexpectedLogs.Count == 0, "No Unity warnings, errors or assertions");
            report.AppendLine("PASS: " + checks + " deterministic lifecycle checks. No game scenes or saves changed.");
            report.AppendLine("Runtime-only follow-up: fade/typing across actual frames, hall-to-hall scene switch and room RESET.");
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
            Application.logMessageReceived -= CaptureLog;
            EditorSceneManager.ClosePreviewScene(preview);
            Directory.CreateDirectory("Temp");
            File.WriteAllText("Temp/DialogueTeardownValidation.txt", report.ToString());
        }
    }

    private static void FadeCases()
    {
        using (var cancel = new CancellationTokenSource())
        {
            cancel.Cancel();
            CanvasGroup canvas = NewRoot("Fade").AddComponent<CanvasGroup>();
            Completed(Consume(Effects.FadeAlphaAsync(canvas, 0f, 0.7f, 0f, CancellationToken.None)), "Zero-duration fade completes");
            Require(Mathf.Approximately(canvas.alpha, 0.7f), "Zero-duration fade sets target alpha");
            Completed(Consume(Effects.FadeAlphaAsync(canvas, 0f, 1f, 10f, cancel.Token)), "HurryUp finishes a live fade");
            Require(canvas.alpha == 1f, "Live cancelled fade still snaps to target, even on inactive UI");
            UnityEngine.Object.DestroyImmediate(canvas.gameObject);
            Completed(Consume(Effects.FadeAlphaAsync(canvas, 0f, 1f, 0f, cancel.Token)), "Destroyed canvas: zero-duration safe");
            Completed(Consume(Effects.FadeAlphaAsync(canvas, 0f, 1f, 1f, cancel.Token)), "Destroyed canvas: cancelled fade safe");
            Completed(Consume(Effects.FadeAlphaAsync(canvas, 0f, 1f, 1f, CancellationToken.None)), "Destroyed canvas: uncancelled fade safe");
            Completed(Consume(Effects.FadeAlphaAsync(null, 0f, 1f, 0f, CancellationToken.None)), "Null canvas safe");
        }
    }

    private static void PresenterCases()
    {
        foreach (bool destroy in new[] { false, true })
        {
            using (var next = new CancellationTokenSource())
            using (var hurry = CancellationTokenSource.CreateLinkedTokenSource(next.Token))
            {
                GameObject root = NewRoot("Presenter");
                var presenter = root.AddComponent<LinePresenter>();
                presenter.canvasGroup = root.AddComponent<CanvasGroup>();
                presenter.lineText = NewText(root);
                presenter.useFadeEffect = false;
                var writer = new GateTypewriter();
                presenter.Typewriter = writer;
                var tokens = new LineCancellationToken { NextContentToken = next.Token, HurryUpToken = hurry.Token };
                Task running = Consume(presenter.RunLineAsync(Line(), tokens));
                Require(!running.IsCompleted && writer.Runs == 1, "Presenter actually suspends in a typewriter await");
                hurry.Cancel();
                Require(!running.IsCompleted && !next.IsCancellationRequested, "HurryUp is not a Next request");
                if (destroy) UnityEngine.Object.DestroyImmediate(root);
                next.Cancel();
                writer.Gate.TrySetResult();
                Completed(running, "Presenter resumes safely; destroyed=" + destroy);
                Require(writer.Dismisses == (destroy ? 0 : 1), "Dismissal only runs for a surviving presenter");
                if (!destroy) Require(presenter.canvasGroup.alpha == 0f, "Normal Next still hides the dialogue");
            }
        }
    }

    private static void TypewriterCases()
    {
        foreach (string kind in new[] { "letter", "word", "instant" })
        {
            foreach (bool destroy in new[] { false, true })
            {
                using (var cancel = new CancellationTokenSource())
                {
                    GameObject root = NewRoot(kind);
                    root.AddComponent<Canvas>();
                    root.SetActive(true); // TMP needs initialization to compute glyph counts.
                    TMP_Text text = NewText(root);
                    var handler = new GateMarkup();
                    IAsyncTypewriter writer = Writer(kind, text, handler);
                    writer.PrepareForContent(Line().Text);
                    Task running = Consume(writer.RunTypewriter(Line().Text, cancel.Token));
                    Require(!running.IsCompleted && handler.Characters == 1, kind + ": suspends in a markup await");
                    if (destroy) UnityEngine.Object.DestroyImmediate(text.gameObject);
                    cancel.Cancel();
                    handler.Gate.TrySetResult();
                    Completed(running, kind + ": resumes safely; destroyed=" + destroy);
                    Require(handler.Completes == (destroy ? 0 : 1), kind + ": display-complete callback only runs on surviving UI");
                    if (!destroy)
                    {
                        int visible = text.GetTextInfo(Line().Text.Text).characterCount;
                        Require(text.maxVisibleCharacters == visible && handler.Characters == visible,
                            kind + ": HurryUp reveals all characters and preserves markup callbacks");
                        writer.ContentWillDismiss();
                        Require(handler.Dismisses == 1, kind + ": normal dismissal callback unchanged");
                    }
                }
            }
        }
    }

    private static IAsyncTypewriter Writer(string kind, TMP_Text text, GateMarkup handler)
    {
        var handlers = new List<IActionMarkupHandler> { handler };
        // Zero speed means instantaneous reveal; the markup gate is the only
        // await. This deliberately avoids Edit Mode's frozen game clock.
        if (kind == "letter") return new LetterTypewriter { Text = text, CharactersPerSecond = 0, ActionMarkupHandlers = handlers };
        if (kind == "word") return new WordTypewriter { Text = text, WordsPerSecond = 0, ActionMarkupHandlers = handlers };
        return new InstantTypewriter { Text = text, ActionMarkupHandlers = handlers };
    }
    private static GameObject NewRoot(string name)
    {
        var root = new GameObject("TeardownValidation_" + name);
        root.SetActive(false);
        SceneManager.MoveGameObjectToScene(root, preview);
        return root;
    }
    private static TMP_Text NewText(GameObject root)
    {
        var child = new GameObject("Text", typeof(RectTransform));
        child.transform.SetParent(root.transform, false);
        var text = child.AddComponent<TextMeshProUGUI>();
        text.font = TMP_Settings.defaultFontAsset;
        return text;
    }
    private static LocalizedLine Line() => new LocalizedLine
    {
        TextID = "line:teardown_validation", RawText = "Hello world again.",
        Text = new MarkupParseResult("Hello world again.", new List<MarkupAttribute>())
    };
    private static async Task Consume(YarnTask work) { await work; }
    private static void Completed(Task task, string message)
    {
        if (!task.IsCompleted) throw new InvalidOperationException("Expected gate completion: " + message);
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
    private sealed class GateTypewriter : IAsyncTypewriter
    {
        public List<IActionMarkupHandler> ActionMarkupHandlers { get; } = new List<IActionMarkupHandler>();
        public readonly YarnTaskCompletionSource Gate = new YarnTaskCompletionSource();
        public int Runs, Dismisses;
        public void PrepareForContent(MarkupParseResult line) { }
        public async YarnTask RunTypewriter(MarkupParseResult line, CancellationToken token) { Runs++; await Gate.Task; }
        public void ContentWillDismiss() { Dismisses++; }
    }
    private sealed class GateMarkup : IActionMarkupHandler
    {
        public readonly YarnTaskCompletionSource Gate = new YarnTaskCompletionSource();
        public int Characters, Completes, Dismisses;
        public void OnPrepareForLine(MarkupParseResult line, TMP_Text text) { }
        public void OnLineDisplayBegin(MarkupParseResult line, TMP_Text text) { }
        public async YarnTask OnCharacterWillAppear(int index, MarkupParseResult line, CancellationToken token)
        {
            Characters++;
            if (Characters == 1) await Gate.Task;
        }
        public void OnLineDisplayComplete() { Completes++; }
        public void OnLineWillDismiss() { Dismisses++; }
    }
}
