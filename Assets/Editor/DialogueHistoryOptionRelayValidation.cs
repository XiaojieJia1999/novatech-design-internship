using System;
using System.Collections.Generic;
using System.Reflection;
using System.Text;
using System.Threading;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using Yarn.Unity;
using Object = UnityEngine.Object;

/// <summary>
/// On-demand integration checks for history's option relay. All objects live in a preview
/// scene; no DialogueHistoryManager, game progress, scene assets, or save files are used.
/// BeginValidation starts the asynchronous checks; GetResult may be polled on later frames.
/// </summary>
public static class DialogueHistoryOptionRelayValidation
{
    private static readonly StringBuilder results = new StringBuilder();
    private static Scene previewScene;
    private static GameObject previewRoot;
    private static EventSystem previousEventSystem;
    private static EventSystem isolatedEventSystem;
    private static bool registeredEventSystemManually;
    private static CancellationTokenSource currentCancellation;
    private static bool running;
    private static double deadline;
    private static int passedCases;

    public static string BeginValidation()
    {
        if (!Application.isPlaying)
            return ExecuteEditorChecks();
        if (running)
            return GetResult();

        results.Clear();
        passedCases = 0;
        running = true;
        deadline = EditorApplication.timeSinceStartup + 30d;
        results.AppendLine("RUNNING: isolated Yarn option relay validation");
        EditorApplication.update += PumpPlayerLoop;
        RunValidationAsync().Forget();
        return GetResult();
    }

    public static string GetResult() => results.ToString();

    private static void PumpPlayerLoop()
    {
        if (!running)
            return;
        // Yarn's Unity Awaitable implementation uses NextFrameAsync even in non-fading
        // OptionsPresenter cleanup. Request editor player-loop frames for those continuations.
        EditorApplication.QueuePlayerLoopUpdate();
        if (EditorApplication.timeSinceStartup > deadline)
        {
            results.AppendLine("FAILED: timed out waiting for Yarn player-loop continuations.");
            currentCancellation?.Cancel();
            running = false;
            EditorApplication.update -= PumpPlayerLoop;
            CleanupPreview();
        }
    }

    private static async YarnTask RunValidationAsync()
    {
        try
        {
            previewScene = EditorSceneManager.NewPreviewScene();
            previewRoot = new GameObject("HistoryOptionRelayValidation")
            {
                hideFlags = HideFlags.HideAndDontSave
            };
            SceneManager.MoveGameObjectToScene(previewRoot, previewScene);

            RegisterIsolatedEventSystem();
            await RunCaseAsync("accepted and duplicate submission", CaseKind.Accepted);
            await RunCaseAsync("unavailable option", CaseKind.Unavailable);
            await RunCaseAsync("cancelled before submission", CaseKind.Cancelled);
            await RunRejectedCompletionCaseAsync();

            results.AppendLine("PASSED: " + passedCases + "/4 option relay checks.");
            results.AppendLine("The real OptionsPresenter returned before the simulated runner cancelled NextContentToken; the observer completed without a deadlock.");
        }
        catch (Exception exception)
        {
            results.AppendLine("FAILED: " + exception.GetBaseException().Message);
        }
        finally
        {
            running = false;
            EditorApplication.update -= PumpPlayerLoop;
            CleanupPreview();
        }
    }

    private enum CaseKind { Accepted, Unavailable, Cancelled, Rejected }

    /// <summary>
    /// Synchronous Edit Mode checks. Every completion awaiter is registered before
    /// submission and consumed exactly once; there is no await, Yield or editor callback.
    /// Missing native continuations report their exact phase immediately.
    /// </summary>
    public static string ExecuteEditorChecks()
    {
        if (running)
            return "BUSY: another validation is still running.";
        results.Clear();
        passedCases = 0;
        results.AppendLine("SYNCHRONOUS EDIT MODE: real OptionItem and production RelaySelectionAsync.");
        try
        {
            previewScene = EditorSceneManager.NewPreviewScene();
            previewRoot = new GameObject("HistoryOptionRelaySyncValidation") { hideFlags = HideFlags.HideAndDontSave };
            SceneManager.MoveGameObjectToScene(previewRoot, previewScene);
            foreach (CaseKind kind in Enum.GetValues(typeof(CaseKind)))
                RunSynchronousCase(kind);
            results.AppendLine((passedCases == 4 ? "PASSED: " : "FAILED: ") + passedCases + "/4 synchronous relay checks.");
            results.AppendLine("NOT RUN: full OptionsPresenter native NextFrame lifecycle; use BeginValidation in Play Mode for that test.");
        }
        catch (Exception exception)
        {
            results.AppendLine("FAILED during fixture setup: " + exception.GetBaseException().Message);
        }
        finally
        {
            CleanupPreview();
        }
        return GetResult();
    }

    private static void RunSynchronousCase(CaseKind kind)
    {
        string stage = "create inactive option fixture";
        var caseRoot = CreateChild(kind.ToString());
        caseRoot.SetActive(false);
        using (var cancellation = new CancellationTokenSource())
        {
            try
            {
                var textObject = new GameObject("Text", typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
                textObject.transform.SetParent(caseRoot.transform, false);
                var item = caseRoot.AddComponent<OptionItem>();
                SetField(item, "text", textObject.GetComponent<TextMeshProUGUI>());
                var options = new[] { MakeOption(10, "First", true), MakeOption(11, "Second", kind != CaseKind.Unavailable) };
                item.Option = kind == CaseKind.Unavailable || kind == CaseKind.Rejected ? options[1] : options[0];
                item.completionToken = cancellation.Token;

                var original = new YarnTaskCompletionSource<DialogueOption>();
                var proxy = new YarnTaskCompletionSource<DialogueOption>();
                item.OnOptionSelected = proxy;
                object selection = CreateSelectionState();
                int originalCompletions = 0;
                int relayCompletions = 0;
                DialogueOption received = null;
                Exception completionError = null;

                stage = "register original completion before submission";
                var originalAwaiter = original.Task.GetAwaiter();
                originalAwaiter.OnCompleted(() =>
                {
                    try { received = originalAwaiter.GetResult(); originalCompletions++; }
                    catch (Exception exception) { completionError = exception; }
                });

                stage = "start production relay and register its completion";
                YarnTask relayTask = StartProductionRelay(original, proxy, options, cancellation.Token, selection);
                var relayAwaiter = relayTask.GetAwaiter();
                relayAwaiter.OnCompleted(() =>
                {
                    try { relayAwaiter.GetResult(); relayCompletions++; }
                    catch (Exception exception) { completionError = exception; }
                });

                if (kind == CaseKind.Rejected)
                {
                    stage = "complete original owner before a late submission";
                    original.TrySetResult(options[0]);
                    Require(originalCompletions == 1, "original Awaitable callback did not run synchronously");
                }
                else if (kind == CaseKind.Cancelled)
                {
                    stage = "cancel before invoking the real option";
                    cancellation.Cancel();
                    Require(relayCompletions == 1, "relay Awaitable callback did not run after cancellation");
                }

                stage = "InvokeOptionSelected (interactable=" + item.IsInteractable() + ")";
                item.InvokeOptionSelected();
                item.InvokeOptionSelected();
                Require(completionError == null, completionError != null ? completionError.ToString() : string.Empty);

                if (kind == CaseKind.Accepted)
                {
                    stage = "inspect accepted completion callbacks";
                    Require(originalCompletions == 1, "original callback count=" + originalCompletions + "; production relay did not deliver synchronously");
                    Require(relayCompletions == 1, "relay callback count=" + relayCompletions + "; production relay task did not finish synchronously");
                    Require(ReferenceEquals(received, options[0]), "original owner received a different option");
                    Require(ReadAcceptedIndex(selection) == 0, "accepted history index=" + ReadAcceptedIndex(selection));

                    stage = "simulate owner return then runner cancellation";
                    bool ownerReturned = false;
                    bool cancellationObserved = false;
                    using (cancellation.Token.Register(() => cancellationObserved = ownerReturned))
                    {
                        Require(!cancellation.IsCancellationRequested, "selection cancelled the runner before owner return");
                        ownerReturned = true;
                        cancellation.Cancel();
                        Require(cancellationObserved, "observer did not see cancellation after owner return");
                    }
                }
                else if (kind == CaseKind.Rejected)
                {
                    stage = "inspect rejection of already-completed owner";
                    Require(originalCompletions == 1 && ReferenceEquals(received, options[0]), "late submission changed the owner result");
                    Require(relayCompletions == 1, "rejected relay callback did not run synchronously");
                    Require(ReadAcceptedIndex(selection) == -1, "rejected completion was recorded");
                }
                else
                {
                    stage = "inspect unavailable/cancelled submission";
                    Require(originalCompletions == 0, "rejected input completed original owner");
                    Require(ReadAcceptedIndex(selection) == -1, "rejected input was recorded");
                    if (kind == CaseKind.Unavailable)
                        Require(relayCompletions == 0, "unavailable input completed the relay");
                    stage = "cancel pending production relay";
                    cancellation.Cancel();
                    Require(relayCompletions == 1, "relay Awaitable callback did not run after cancellation");
                    original.TrySetResult(null);
                    Require(originalCompletions == 1 && received == null, "owner cancellation cleanup did not return null");
                }
                results.AppendLine("PASS: " + kind);
                passedCases++;
            }
            catch (Exception exception)
            {
                results.AppendLine("FAILED: " + kind + " at " + stage + ": " + exception.GetBaseException().Message);
            }
            finally
            {
                cancellation.Cancel();
            }
        }
        Object.DestroyImmediate(caseRoot);
    }

    private sealed class OwnerResult
    {
        public bool returned;
        public DialogueOption option;
    }

    private static void RegisterIsolatedEventSystem()
    {
        previousEventSystem = EventSystem.current;
        isolatedEventSystem = CreateChild("IsolatedEventSystem").AddComponent<EventSystem>();
        var registry = (List<EventSystem>)typeof(EventSystem).GetField("m_EventSystems", BindingFlags.Static | BindingFlags.NonPublic).GetValue(null);
        if (!registry.Contains(isolatedEventSystem))
        {
            typeof(EventSystem).GetMethod("OnEnable", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(isolatedEventSystem, null);
            registeredEventSystemManually = true;
        }
        EventSystem.current = isolatedEventSystem;
        Require(EventSystem.current == isolatedEventSystem, "isolated EventSystem did not register");
    }

    private static async YarnTask RunCaseAsync(string label, CaseKind kind)
    {
        var caseRoot = CreateChild(label);
        var optionsRoot = new GameObject("Options", typeof(RectTransform), typeof(CanvasGroup));
        optionsRoot.transform.SetParent(caseRoot.transform, false);
        var canvasGroup = optionsRoot.GetComponent<CanvasGroup>();
        var presenter = optionsRoot.AddComponent<OptionsPresenter>();
        presenter.useFadeEffect = false;
        presenter.showUnavailableOptions = true;

        var templateObject = new GameObject("OptionTemplate", typeof(RectTransform));
        templateObject.transform.SetParent(caseRoot.transform, false);
        var labelObject = new GameObject("Text", typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
        labelObject.transform.SetParent(templateObject.transform, false);
        var itemTemplate = templateObject.AddComponent<OptionItem>();
        SetField(itemTemplate, "text", labelObject.GetComponent<TextMeshProUGUI>());
        templateObject.SetActive(false);
        SetField(presenter, "canvasGroup", canvasGroup);
        SetField(presenter, "optionViewPrefab", itemTemplate);

        var options = new[] { MakeOption(10, "Available", true), MakeOption(11, "Unavailable", false) };
        using (var cancellation = new CancellationTokenSource())
        {
            currentCancellation = cancellation;
            var token = new LineCancellationToken
            {
                NextContentToken = cancellation.Token,
                HurryUpToken = cancellation.Token
            };

            // This is the real package presenter, including its own completion source,
            // OptionItem checks, cancellation cleanup, and final return value.
            YarnTask<DialogueOption> presentationTask = presenter.RunOptionsAsync(options, token);
            var items = optionsRoot.GetComponentsInChildren<OptionItem>(true);
            Require(items.Length == 2, label + ": expected two real option items");
            var original = items[0].OnOptionSelected;
            var proxy = new YarnTaskCompletionSource<DialogueOption>();
            object acceptedSelection = CreateSelectionState();
            YarnTask relayTask = StartProductionRelay(original, proxy, options, cancellation.Token, acceptedSelection);
            foreach (var item in items)
                item.OnOptionSelected = proxy;

            var owner = new OwnerResult();
            // Mirrors DialogueRunner.WaitForOptionsView: cancellation happens immediately
            // after this individual presenter returns, before the runner's outer WhenAll.
            YarnTask ownerTask = AcceptPresenterResultAsync(presentationTask, cancellation, owner);
            YarnTask observerTask = ObserveProductionRelayAsync(relayTask, cancellation.Token, owner, kind == CaseKind.Accepted);

            if (kind == CaseKind.Accepted)
            {
                items[0].InvokeOptionSelected();
                items[0].InvokeOptionSelected();
            }
            else if (kind == CaseKind.Unavailable)
            {
                items[1].InvokeOptionSelected();
                Require(ReadAcceptedIndex(acceptedSelection) == -1, label + ": unavailable choice reached history");
                Require(!owner.returned, label + ": unavailable choice completed the presenter");
                cancellation.Cancel();
            }
            else
            {
                cancellation.Cancel();
                items[0].InvokeOptionSelected();
            }

            await observerTask;
            await ownerTask;

            if (kind == CaseKind.Accepted)
            {
                Require(ReferenceEquals(owner.option, options[0]), label + ": Yarn returned a different option");
                Require(ReadAcceptedIndex(acceptedSelection) == 0, label + ": history did not capture the accepted option exactly once");
            }
            else
            {
                Require(owner.option == null, label + ": cancelled presentation returned an option");
                Require(ReadAcceptedIndex(acceptedSelection) == -1, label + ": cancellation recorded a choice");
            }
            results.AppendLine("PASS: " + label);
            passedCases++;
            currentCancellation = null;
        }
        Object.DestroyImmediate(caseRoot);
    }

    private static async YarnTask AcceptPresenterResultAsync(
        YarnTask<DialogueOption> presentationTask, CancellationTokenSource cancellation, OwnerResult owner)
    {
        owner.option = await presentationTask;
        owner.returned = true;
        if (owner.option != null)
            cancellation.Cancel();
    }

    private static async YarnTask ObserveProductionRelayAsync(
        YarnTask relayTask, CancellationToken token, OwnerResult owner, bool expectsAccepted)
    {
        await relayTask;
        while (!token.IsCancellationRequested)
            await YarnTask.Yield();
        await YarnTask.Yield();
        if (expectsAccepted)
            Require(owner.returned, "observer unblocked before the real options presenter returned");
    }

    private static async YarnTask RunRejectedCompletionCaseAsync()
    {
        var options = new[] { MakeOption(20, "Already owned", true), MakeOption(21, "Late submission", true) };
        var original = new YarnTaskCompletionSource<DialogueOption>();
        original.TrySetResult(options[0]);
        var proxy = new YarnTaskCompletionSource<DialogueOption>();
        object selection = CreateSelectionState();
        YarnTask relayTask = StartProductionRelay(original, proxy, options, CancellationToken.None, selection);
        proxy.TrySetResult(options[1]);
        await relayTask;
        Require(ReadAcceptedIndex(selection) == -1, "a rejected completion was recorded");
        Require(ReferenceEquals(await original.Task, options[0]), "relay replaced the original accepted option");
        results.AppendLine("PASS: rejected completion remains unrecorded");
        passedCases++;
    }

    private static DialogueOption MakeOption(int id, string text, bool available) => new DialogueOption
    {
        DialogueOptionID = id,
        IsAvailable = available,
        Line = new LocalizedLine
        {
            Text = new Yarn.Markup.MarkupParseResult(text, new List<Yarn.Markup.MarkupAttribute>())
        }
    };

    private static object CreateSelectionState() => Activator.CreateInstance(
        typeof(DialogueHistoryPresenter).GetNestedType("AcceptedSelection", BindingFlags.NonPublic), true);

    private static int ReadAcceptedIndex(object selection) =>
        (int)selection.GetType().GetField("index", BindingFlags.Instance | BindingFlags.Public).GetValue(selection);

    private static YarnTask StartProductionRelay(
        YarnTaskCompletionSource<DialogueOption> original, YarnTaskCompletionSource<DialogueOption> proxy,
        DialogueOption[] options, CancellationToken token, object selection) =>
        (YarnTask)typeof(DialogueHistoryPresenter).GetMethod("RelaySelectionAsync", BindingFlags.Static | BindingFlags.NonPublic)
            .Invoke(null, new object[] { original, proxy, options, token, selection });

    private static GameObject CreateChild(string name)
    {
        var child = new GameObject(name);
        child.transform.SetParent(previewRoot.transform, false);
        return child;
    }

    private static void SetField(object target, string field, object value) =>
        target.GetType().GetField(field, BindingFlags.Instance | BindingFlags.NonPublic).SetValue(target, value);

    private static void Require(bool condition, string message)
    {
        if (!condition)
            throw new InvalidOperationException(message);
    }

    private static void CleanupPreview()
    {
        if (isolatedEventSystem != null && registeredEventSystemManually)
        {
            typeof(EventSystem).GetMethod("OnDisable", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(isolatedEventSystem, null);
            registeredEventSystemManually = false;
        }
        if (previousEventSystem != null)
            EventSystem.current = previousEventSystem;
        previousEventSystem = null;
        if (previewScene.IsValid())
            EditorSceneManager.ClosePreviewScene(previewScene);
        previewScene = default;
        previewRoot = null;
        isolatedEventSystem = null;
        currentCancellation = null;
    }
}
