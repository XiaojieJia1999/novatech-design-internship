#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using UnityEngine;
using UnityEngine.SceneManagement;
using Yarn.Unity;
using Object = UnityEngine.Object;

/// <summary>Records a runner's lines and accepted choices with a stable story-day session.</summary>
[DefaultExecutionOrder(-10000)]
public class DialogueHistoryPresenter : DialoguePresenterBase
{
    public DialogueHistoryManager historyManager = null!;

    private DialogueRunner? runner;
    private DialogueHistoryContext? sessionContext;
    private int sessionVersion;
    private readonly List<LineAdvancer> guardedAdvancers = new List<LineAdvancer>();

    void Awake()
    {
        runner = GetComponent<DialogueRunner>();
        ResolveHistoryManager();
    }

    void OnEnable() => BindInputGuards();
    void Update() => BindInputGuards();

    public void BindInputGuards()
    {
        if (!isActiveAndEnabled)
            return;
        if (runner == null)
            runner = GetComponent<DialogueRunner>();
        if (runner == null)
            return;

        for (int i = guardedAdvancers.Count - 1; i >= 0; i--)
        {
            var advancer = guardedAdvancers[i];
            if (advancer != null && runner.DialoguePresenters.Contains(advancer))
                continue;
            if (advancer != null)
                advancer.RemoveInputBlocker(BlocksDialogueInput);
            guardedAdvancers.RemoveAt(i);
        }

        // Never disable the presenter: Yarn skips disabled presenters when the
        // guide command completes and dispatches its next line in the same frame.
        foreach (var presenter in runner.DialoguePresenters)
        {
            if (presenter is LineAdvancer advancer && !guardedAdvancers.Contains(advancer))
            {
                advancer.AddInputBlocker(BlocksDialogueInput);
                guardedAdvancers.Add(advancer);
            }
        }
    }

    private bool BlocksDialogueInput() => DialogueHistoryManager.BlocksGameplayInput
        || ConceptRoomPauseController.IsGameplayInputBlocked;

    void OnDisable()
    {
        foreach (var advancer in guardedAdvancers)
            if (advancer != null)
                advancer.RemoveInputBlocker(BlocksDialogueInput);
        guardedAdvancers.Clear();
    }

    public override YarnTask OnDialogueStartedAsync()
    {
        BindInputGuards();
        StartSession();
        return YarnTask.CompletedTask;
    }

    public override YarnTask OnDialogueCompleteAsync()
    {
        sessionVersion++;
        // Yarn completion can run during teardown after the persistent history owner
        // has been destroyed. Cleanup must never recreate or rebind that owner.
        var manager = DialogueHistoryManager.Instance != null
            ? DialogueHistoryManager.Instance : historyManager;
        if (manager != null)
            manager.FlushPendingHistorySave();
        sessionContext = null;
        return YarnTask.CompletedTask;
    }

    private void StartSession()
    {
        sessionVersion++;
        if (runner == null)
            runner = GetComponent<DialogueRunner>();

        string sceneName = runner != null ? runner.gameObject.scene.name : SceneManager.GetActiveScene().name;
        string nodeName = runner != null ? runner.Dialogue.CurrentNode ?? string.Empty : string.Empty;
        sessionContext = DialogueHistoryContext.Capture(sceneName, Guid.NewGuid().ToString("N"), nodeName);

        // Shared-hall result conversations belong to the practice being reviewed.
        // Capture before sign-off advances the calendar or changes progress variables.
        if (sceneName == "GameScene2" && nodeName == "ConceptRoom_Result")
            CaptureResultActivity("$conceptRoomId", "$conceptRoomName");
        else if (sceneName == "GameSceneProject" && nodeName == "ProductDesign_Result")
            CaptureResultActivity("$productDesignLevelId", "$productDesignLevelName");
    }

    private void CaptureResultActivity(string idVariable, string nameVariable)
    {
        if (runner == null || sessionContext == null ||
            !runner.VariableStorage.TryGetValue<string>(idVariable, out var activityId) ||
            string.IsNullOrWhiteSpace(activityId))
            return;

        sessionContext.activityId = activityId;
        sessionContext.activityName = runner.VariableStorage.TryGetValue<string>(nameVariable, out var activityName)
            && !string.IsNullOrWhiteSpace(activityName) ? activityName : activityId;
    }

    private DialogueHistoryContext GetEntryContext()
    {
        if (sessionContext == null)
            StartSession();

        // Each entry keeps its node while the entire conversation retains the original story day.
        return new DialogueHistoryContext
        {
            storyDay = sessionContext!.storyDay,
            sceneName = sessionContext.sceneName,
            activityId = sessionContext.activityId,
            activityName = sessionContext.activityName,
            sessionId = sessionContext.sessionId,
            nodeName = runner != null ? runner.Dialogue.CurrentNode ?? sessionContext.nodeName : sessionContext.nodeName
        };
    }

    public override YarnTask RunLineAsync(LocalizedLine line, LineCancellationToken token)
    {
        ResolveHistoryManager()?.AddLine(line.CharacterName, line.TextWithoutCharacterName.Text, GetEntryContext());
        return YarnTask.CompletedTask;
    }

    public override async YarnTask<DialogueOption?> RunOptionsAsync(
        DialogueOption[] dialogueOptions, LineCancellationToken cancellationToken)
    {
        var manager = ResolveHistoryManager();
        if (manager == null || dialogueOptions.Length == 0)
            return null;

        var context = GetEntryContext();
        int version = sessionVersion;
        var texts = new List<string>(dialogueOptions.Length);
        foreach (var option in dialogueOptions)
            texts.Add(option.Line.TextWithoutCharacterName.Text);

        var selection = new AcceptedSelection();
        var bridges = new Dictionary<YarnTaskCompletionSource<DialogueOption?>, YarnTaskCompletionSource<DialogueOption?>>();
        var relayTasks = new List<YarnTask>();

        // The binder places this presenter after OptionsPresenter. Retry briefly for an
        // explicitly authored presenter ordering, without guessing from option IDs or clicks.
        for (int attempt = 0; attempt < 3 && bridges.Count == 0 && !cancellationToken.IsNextContentRequested; attempt++)
        {
            foreach (var item in Object.FindObjectsByType<OptionItem>(FindObjectsSortMode.None))
            {
                var original = item.OnOptionSelected;
                if (!item.isActiveAndEnabled || original == null || item.completionToken.IsCancellationRequested)
                    continue;

                int index = Array.FindIndex(dialogueOptions, option => ReferenceEquals(option, item.Option));
                if (index < 0 || !ReferenceEquals(item.Option.Line.Source, runner))
                    continue;

                if (!bridges.TryGetValue(original, out var proxy))
                {
                    proxy = new YarnTaskCompletionSource<DialogueOption?>();
                    bridges.Add(original, proxy);
                    relayTasks.Add(RelaySelectionAsync(original, proxy, dialogueOptions, cancellationToken.NextContentToken, selection));
                }
                item.OnOptionSelected = proxy;
            }

            if (bridges.Count == 0)
                await YarnTask.Yield();
        }

        if (bridges.Count == 0)
            return null;

        await YarnTask.WhenAll(relayTasks);

        // Wait until the real OptionsPresenter has returned its accepted selection.
        // Dialogue cancellation also fires this token, so verify the runner/session afterwards.
        while (!cancellationToken.IsNextContentRequested && this != null && runner != null)
            await YarnTask.Yield();

        // Cancellation callbacks may resume synchronously before DialogueRunner.Stop
        // has cleared IsDialogueRunning. Let that cancellation finish before recording.
        await YarnTask.Yield();

        if (this != null && runner != null && runner.IsDialogueRunning &&
            version == sessionVersion && selection.index >= 0)
            manager.AddOptions(texts, selection.index, context);

        // This is an observer; the actual options presenter remains the only selection owner.
        return null;
    }

    private sealed class AcceptedSelection
    {
        public int index = -1;
    }

    private static async YarnTask RelaySelectionAsync(
        YarnTaskCompletionSource<DialogueOption?> original,
        YarnTaskCompletionSource<DialogueOption?> proxy,
        DialogueOption[] options,
        CancellationToken cancellationToken,
        AcceptedSelection selection)
    {
        // Unity Awaitable cannot be awaited twice. Relay through a separate completion
        // source instead of observing the task already awaited by OptionsPresenter.
        using (cancellationToken.Register(() => proxy.TrySetResult(null)))
        {
            DialogueOption? chosen = await proxy.Task;
            if (chosen == null || !chosen.IsAvailable || cancellationToken.IsCancellationRequested)
                return;

            int index = Array.FindIndex(options, option => ReferenceEquals(option, chosen));
            if (index >= 0 && original.TrySetResult(chosen) && selection.index < 0)
                selection.index = index;
        }
    }

    private DialogueHistoryManager? ResolveHistoryManager()
    {
        if (DialogueHistoryManager.Instance != null)
            historyManager = DialogueHistoryManager.Instance;
        if (historyManager == null)
            historyManager = Object.FindFirstObjectByType<DialogueHistoryManager>(FindObjectsInactive.Include);
        if (historyManager == null)
            historyManager = DialogueHistoryManager.EnsureInstance();
        return historyManager;
    }
}
