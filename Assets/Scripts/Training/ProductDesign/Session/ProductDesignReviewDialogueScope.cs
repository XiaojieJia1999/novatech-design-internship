using System;
using System.Collections;
using System.Threading.Tasks;
using UnityEngine;
using Yarn.Unity;

/// <summary>Owns Yarn playback and presenter cleanup for one targeted-review loop.</summary>
public class ProductDesignReviewDialogueScope
{
    private readonly DialogueRunner runner;
    private Task starting = Task.CompletedTask;
    private Task completion = Task.CompletedTask;
    private Task stopping = Task.CompletedTask;
    private bool ownsDialogue;
    private bool stopRequested;

    public ProductDesignReviewDialogueScope(DialogueRunner dialogueRunner) => runner = dialogueRunner;

    // Virtual so editor validation can drive the real unit flows with a controlled presenter.
    public virtual IEnumerator Play(string nodeName)
    {
        if (string.IsNullOrWhiteSpace(nodeName)) yield break;
        if (runner == null || runner.YarnProject == null || runner.YarnProject.Program == null
            || Array.IndexOf(runner.YarnProject.NodeNames, nodeName) < 0)
            throw new InvalidOperationException("Targeted-review Yarn node is unavailable: " + nodeName);

        yield return WaitForCleanup();
        if (runner.IsDialogueRunning)
            throw new InvalidOperationException("Another dialogue is still running before targeted review: " + nodeName);

        ownsDialogue = true;
        stopRequested = false;
        starting = Observe(runner.StartDialogue(nodeName));
        completion = Observe(runner.DialogueTask);
        while (!starting.IsCompleted) yield return null;
        starting.GetAwaiter().GetResult();
        // DialogueTask includes presenter/TTS teardown without leaving event listeners on cancellation.
        while (!completion.IsCompleted) yield return null;
        completion.GetAwaiter().GetResult();
        ownsDialogue = false;
    }

    public void Stop()
    {
        if (!ownsDialogue || stopRequested) return;
        stopRequested = true;
        stopping = StopAfterStartup();
    }

    private async Task StopAfterStartup()
    {
        try
        {
            // A presenter may still be starting even when the VM reports active.
            // Let startup settle before Stop so its delayed Continue cannot revive a cancelled node.
            bool failedToStart = false;
            try { await starting; }
            catch { failedToStart = true; }
            if (runner != null && runner.IsDialogueRunning) await runner.Stop();
            else if (failedToStart)
                // A failed, inactive start can leave Yarn's completion source unresolved.
                completion = Task.CompletedTask;
        }
        finally { ownsDialogue = false; }
    }

    public IEnumerator WaitForCleanup()
    {
        while (runner != null && (!starting.IsCompleted || !stopping.IsCompleted || !completion.IsCompleted))
            yield return null;
        if (runner != null)
        {
            try
            {
                starting.GetAwaiter().GetResult();
                stopping.GetAwaiter().GetResult();
                completion.GetAwaiter().GetResult();
            }
            catch (OperationCanceledException) { }
            catch (Exception error) { Debug.LogWarning("Targeted-review dialogue cleanup: " + error.Message); }
        }
        // This Yarn version can finish Stop before a cancelled line's async tail resumes.
        // Give that tail a player-loop turn with the old dialogue cancelled, before a new
        // StartDialogue replaces its cancellation source and could receive an old Continue.
        if (stopRequested) yield return null;
        starting = stopping = completion = Task.CompletedTask;
        stopRequested = false;
    }

    // Unity's YarnTask may wrap a pooled Awaitable, which must only be consumed once.
    // These reusable Tasks can safely be inspected by both playback and cancellation cleanup.
    private static async Task Observe(YarnTask task) => await task;
}
