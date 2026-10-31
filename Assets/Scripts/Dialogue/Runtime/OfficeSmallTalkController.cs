using System;
using System.Collections.Generic;
using UnityEngine;
using Yarn.Unity;

/// <summary>Starts and cancels ambient nodes on the scene's existing Yarn runner.</summary>
public sealed class OfficeSmallTalkController : MonoBehaviour
{
    [SerializeField] private PlayerController2D player;
    [SerializeField] private DialogueRunner mainDialogueRunner;
    [SerializeField] private OfficeSmallTalkSpeaker[] speakers;
    [SerializeField] private ChangeDialoguePosition dialoguePosition;

    private readonly HashSet<OfficeSmallTalkSpeaker> greetedThisVisit = new HashSet<OfficeSmallTalkSpeaker>();
    private readonly Dictionary<OfficeSmallTalkSpeaker, float> readyAt = new Dictionary<OfficeSmallTalkSpeaker, float>();
    private static OfficeSmallTalkController activeConversation;
    private OfficeSmallTalkSpeaker currentSpeaker;
    private string activeNode;
    private bool stopping;
    private int sessionVersion;
    private Transform previousSpeaker;
    private Vector3 previousWindowPosition;

    public bool IsTalking => activeNode != null;
    public OfficeSmallTalkSpeaker CurrentSpeaker => currentSpeaker;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetActiveConversation() => activeConversation = null;

    // Only the exact node started by this proximity interaction bypasses the normal movement lock.
    public static bool AllowsMovement(DialogueRunner runner) => activeConversation != null &&
        activeConversation.isActiveAndEnabled && activeConversation.OwnsDialogue(runner);

    private bool OwnsDialogue(DialogueRunner runner) => activeNode != null && runner != null &&
        runner == mainDialogueRunner && runner.Dialogue.CurrentNode == activeNode;

    private void Awake()
    {
        if (player == null) player = FindFirstObjectByType<PlayerController2D>();
        if (mainDialogueRunner == null && player != null) mainDialogueRunner = player.dialogueRunner;
        if (mainDialogueRunner == null) mainDialogueRunner = FindFirstObjectByType<DialogueRunner>();
        if (dialoguePosition == null) dialoguePosition = FindFirstObjectByType<ChangeDialoguePosition>();
        if (player == null || mainDialogueRunner == null)
        {
            Debug.LogError("OfficeSmallTalkController: Assign the existing player and Yarn runner.", this);
            enabled = false;
        }
    }

    private void Update()
    {
        if (player == null || mainDialogueRunner == null || speakers == null) { EndConversation(); return; }
        // Keep an existing conversation intact while reading its history, and don't
        // start or consume another proximity greeting until the modal closes.
        if (DialogueHistoryManager.BlocksGameplayInput) return;
        Vector2 position = player.transform.position;
        foreach (var speaker in speakers)
            if (speaker != null && DistanceSquared(speaker, position) > speaker.LeaveRadius * speaker.LeaveRadius)
                greetedThisVisit.Remove(speaker);

        if (!player.isActiveAndEnabled || ConceptRoomPauseController.IsGameplayInputBlocked || Time.timeScale <= 0f ||
            GameSaveService.IsLoadingSavedGame || GameBasedLearning.Avatar.AvatarSelectionBootstrap.IsSelectionOpen)
        {
            EndConversation();
            return;
        }

        if (IsTalking)
        {
            // Another system may have replaced the node. Never stop or unlock that conversation.
            if (mainDialogueRunner.IsDialogueRunning && !OwnsDialogue(mainDialogueRunner))
                ReleaseConversation(restorePosition: false);
            else if (currentSpeaker == null || !currentSpeaker.isActiveAndEnabled ||
                !currentSpeaker.Anchor.gameObject.activeInHierarchy ||
                DistanceSquared(currentSpeaker, position) > currentSpeaker.LeaveRadius * currentSpeaker.LeaveRadius)
                EndConversation();
            return;
        }

        if (mainDialogueRunner.IsDialogueRunning || !mainDialogueRunner.DialogueTask.IsCompleted() ||
            (player.dialogueRunner != null && player.dialogueRunner.IsDialogueRunning)) return;

        // Resolve the nearest colleague first: standing still must not chain overlapping greetings.
        OfficeSmallTalkSpeaker nearest = null;
        float nearestDistance = float.PositiveInfinity;
        foreach (var speaker in speakers)
        {
            if (speaker == null || !speaker.isActiveAndEnabled || !speaker.Anchor.gameObject.activeInHierarchy ||
                string.IsNullOrWhiteSpace(speaker.StartNode)) continue;
            float distance = DistanceSquared(speaker, position);
            if (distance <= speaker.GreetingRadius * speaker.GreetingRadius && distance < nearestDistance)
            { nearest = speaker; nearestDistance = distance; }
        }
        if (nearest == null || greetedThisVisit.Contains(nearest) ||
            (readyAt.TryGetValue(nearest, out float nextGreeting) && Time.unscaledTime < nextGreeting)) return;

        greetedThisVisit.Add(nearest);
        readyAt[nearest] = Time.unscaledTime + nearest.RepeatCooldown;
        if (!mainDialogueRunner.Dialogue.NodeExists(nearest.StartNode))
        {
            Debug.LogWarning("Office small-talk Yarn node not found: " + nearest.StartNode, nearest);
            return;
        }
        RunConversation(nearest).Forget();
    }

    private async YarnTask RunConversation(OfficeSmallTalkSpeaker speaker)
    {
        int version = ++sessionVersion;
        currentSpeaker = speaker;
        activeNode = speaker.StartNode;
        stopping = false;
        activeConversation = this;
        if (dialoguePosition != null)
        {
            previousSpeaker = dialoguePosition.CurrentSpeaker;
            if (dialoguePosition.linePresenterRect != null)
                previousWindowPosition = dialoguePosition.linePresenterRect.localPosition;
        }
        try
        {
            await mainDialogueRunner.StartDialogue(activeNode);
            await mainDialogueRunner.DialogueTask;
        }
        catch (OperationCanceledException) { } // Leaving while TTS prepares a line is expected.
        catch (Exception exception) { Debug.LogException(exception, this); }
        finally
        {
            if (this != null && version == sessionVersion)
                ReleaseConversation(restorePosition: mainDialogueRunner == null || !mainDialogueRunner.IsDialogueRunning);
        }
    }

    private void EndConversation()
    {
        if (!IsTalking || stopping) return;
        if (OwnsDialogue(mainDialogueRunner) && mainDialogueRunner.IsDialogueRunning)
        {
            stopping = true;
            // Yarn cancels its line provider, presenters, history and existing TTS playback together.
            mainDialogueRunner.Stop().Forget();
        }
        else ReleaseConversation(restorePosition: mainDialogueRunner == null || !mainDialogueRunner.IsDialogueRunning);
    }

    private void ReleaseConversation(bool restorePosition)
    {
        sessionVersion++;
        currentSpeaker = null;
        activeNode = null;
        stopping = false;
        if (activeConversation == this) activeConversation = null;
        if (restorePosition && dialoguePosition != null)
        {
            dialoguePosition.SetDialogueSpeaker(previousSpeaker);
            if (dialoguePosition.linePresenterRect != null)
                dialoguePosition.linePresenterRect.localPosition = previousWindowPosition;
        }
    }

    private void OnDisable() => EndConversation();
    private static float DistanceSquared(OfficeSmallTalkSpeaker speaker, Vector2 position)
        => ((Vector2)speaker.Anchor.position - position).sqrMagnitude;
}

