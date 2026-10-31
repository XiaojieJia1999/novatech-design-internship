using System.Collections;
using UnityEngine;
using Yarn.Unity;

public enum MarryProgressionStage
{
    Onboarding,
    ConceptTraining,
    ProductDesign
}

public readonly struct MarryProgressionSnapshot
{
    public MarryProgressionSnapshot(MarryProgressionStage stage, bool hasMandatoryPendingReview)
    {
        Stage = stage;
        HasMandatoryPendingReview = hasMandatoryPendingReview;
    }

    public MarryProgressionStage Stage { get; }
    public bool HasMandatoryPendingReview { get; }
}

/// <summary>
/// Resolves the one hub in which Marry should currently be available.
/// A never-signed pending result keeps its current review desk available even
/// if game_save.json and the result JSON temporarily disagree.
/// </summary>
public static class MarryProgressionStageResolver
{
    public static MarryProgressionSnapshot ResolveCurrent()
    {
        bool onboardingSignedOff = HasSignedOffBadge(1);
        bool allConceptRoomsSignedOff = HasSignedOffBadge(2)
            && HasSignedOffBadge(3)
            && HasSignedOffBadge(4)
            && HasSignedOffBadge(5);

        bool onboardingReviewPending = HasMandatoryOnboardingReview();
        bool conceptReviewPending = HasMandatoryConceptReview();
        MarryProgressionStage stage = Resolve(
            onboardingSignedOff,
            allConceptRoomsSignedOff,
            onboardingReviewPending,
            conceptReviewPending);

        bool hasMandatoryPendingReview = stage == MarryProgressionStage.Onboarding
            ? onboardingReviewPending
            : stage == MarryProgressionStage.ConceptTraining && conceptReviewPending;

        return new MarryProgressionSnapshot(stage, hasMandatoryPendingReview);
    }

    public static MarryProgressionStage ResolveFromRuntimeBadges()
    {
        GameManager manager = GameManager.Instance;
        if (manager == null)
            return ResolveCurrent().Stage;

        return Resolve(
            manager.HasBadge(1),
            manager.HasBadge(2)
                && manager.HasBadge(3)
                && manager.HasBadge(4)
                && manager.HasBadge(5),
            false,
            false);
    }

    public static MarryProgressionStage Resolve(
        bool onboardingSignedOff,
        bool allConceptRoomsSignedOff,
        bool onboardingReviewPending,
        bool conceptReviewPending)
    {
        if (onboardingReviewPending || !onboardingSignedOff)
            return MarryProgressionStage.Onboarding;

        if (conceptReviewPending || !allConceptRoomsSignedOff)
            return MarryProgressionStage.ConceptTraining;

        return MarryProgressionStage.ProductDesign;
    }

    private static bool HasSignedOffBadge(int badgeNumber)
    {
        if (GameManager.Instance != null && GameManager.Instance.HasBadge(badgeNumber))
            return true;

        return SaveSlotManager.HasActiveSlot
            && LearningPrerequisiteGuard.HasBadgeOrLocalResult(badgeNumber);
    }

    private static bool HasMandatoryOnboardingReview()
    {
        if (!SaveSlotManager.HasActiveSlot
            || !ConceptStatsPersistentLoader.TryLoadSnapshot("concept_stats.json", out ConceptStatsSnapshot snapshot))
        {
            return false;
        }

        return snapshot != null && !snapshot.marryReviewed && !snapshot.signedOffEver;
    }

    private static bool HasMandatoryConceptReview()
    {
        if (!SaveSlotManager.HasActiveSlot
            || !ConceptRoomResultsPersistence.TryGetLatestResult(out ConceptRoomResultEntry result))
        {
            return false;
        }

        return result != null && !result.marryReviewed && !result.signedOffEver;
    }
}

/// <summary>
/// Scene-authored host that activates exactly one complete Marry ResultTrigger.
/// This component must live outside the visibility root so it can re-enable a
/// hidden ResultTrigger after loading another save or starting a new game.
/// </summary>
[DisallowMultipleComponent]
public sealed class MarryProgressionVisibility : MonoBehaviour
{
    [SerializeField] private MarryProgressionStage visibleStage = MarryProgressionStage.Onboarding;
    [SerializeField] private GameObject visibilityRoot;
    [SerializeField] private DialogueRunner dialogueRunner;

    private bool restoreWindowComplete;
    private bool hasMandatoryPendingReview;
    private bool wasDialogueRunning;
    private bool hasRefreshedHiddenGuidance;
    private MarryProgressionStage lastGuidanceStage;

    public MarryProgressionStage VisibleStage => visibleStage;
    public GameObject VisibilityRoot => visibilityRoot;
    public DialogueRunner DialogueRunner => dialogueRunner;

    private void Awake()
    {
        EnsureDialogueRunner();
        RefreshFromPersistentState(false);
        wasDialogueRunning = IsDialogueRunning();
    }

    private IEnumerator Start()
    {
        yield return GameSaveService.WaitForStartupRestoreWindow();
        restoreWindowComplete = true;
        RefreshFromPersistentState(true);
        wasDialogueRunning = IsDialogueRunning();
    }

    private void Update()
    {
        if (!restoreWindowComplete)
            return;

        bool dialogueRunning = IsDialogueRunning();
        if (wasDialogueRunning && !dialogueRunning)
        {
            // Sign-off is written near the start of the Yarn review. Wait for
            // the conversation to finish before moving Marry to the next hub.
            RefreshFromPersistentState(true);
        }
        else if (!dialogueRunning && !hasMandatoryPendingReview)
        {
            ApplyStage(MarryProgressionStageResolver.ResolveFromRuntimeBadges(), true);
        }

        wasDialogueRunning = dialogueRunning;
    }

    [ContextMenu("Refresh Marry Progression Visibility")]
    public void RefreshNow()
    {
        RefreshFromPersistentState(true);
    }

    public void Configure(
        MarryProgressionStage stage,
        GameObject targetRoot,
        DialogueRunner runner)
    {
        visibleStage = stage;
        visibilityRoot = targetRoot;
        dialogueRunner = runner;
    }

    private void RefreshFromPersistentState(bool refreshHiddenGuidance)
    {
        MarryProgressionSnapshot snapshot = MarryProgressionStageResolver.ResolveCurrent();
        hasMandatoryPendingReview = snapshot.HasMandatoryPendingReview;
        ApplyStage(snapshot.Stage, refreshHiddenGuidance);
    }

    private void ApplyStage(MarryProgressionStage currentStage, bool refreshHiddenGuidance)
    {
        if (visibilityRoot == null)
            return;

        bool shouldBeVisible = currentStage == visibleStage;
        if (visibilityRoot.activeSelf != shouldBeVisible)
            visibilityRoot.SetActive(shouldBeVisible);

        if (shouldBeVisible)
        {
            hasRefreshedHiddenGuidance = false;
            return;
        }

        // A request may have been queued before this save advanced to a later
        // hub. Do not leave it waiting to blink the old desk after a slot reset.
        BlinkRequestRegistry.DiscardRequest(gameObject.scene.name, visibilityRoot.name);

        // Loading a non-current hub must not replace a mandatory "return to
        // Marry for review" instruction with generic badge-count guidance.
        // The result save already wrote the precise pending-review next step.
        if (hasMandatoryPendingReview)
            return;

        if (!refreshHiddenGuidance || GameManager.Instance == null)
            return;

        if (hasRefreshedHiddenGuidance && lastGuidanceStage == currentStage)
            return;

        GameManager.Instance.RefreshInternshipGuidance();
        hasRefreshedHiddenGuidance = true;
        lastGuidanceStage = currentStage;
    }

    private bool IsDialogueRunning()
    {
        return dialogueRunner != null && dialogueRunner.IsDialogueRunning;
    }

    private void EnsureDialogueRunner()
    {
        if (dialogueRunner == null)
            dialogueRunner = FindFirstObjectByType<DialogueRunner>(FindObjectsInactive.Include);
    }
}
