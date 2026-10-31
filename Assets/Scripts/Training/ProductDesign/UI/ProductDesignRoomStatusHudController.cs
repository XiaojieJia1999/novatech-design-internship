using UnityEngine;

/// <summary>Connects the shared curtain HUD presentation to a Level 6-10 session runtime.</summary>
[DisallowMultipleComponent]
[RequireComponent(typeof(ConceptRoomStatusHudView))]
public sealed class ProductDesignRoomStatusHudController : MonoBehaviour
{
    [SerializeField] private ConceptRoomStatusHudView view;
    [SerializeField] private ProductDesignRoomSessionRuntime runtime;
    [SerializeField, Min(0.25f)] private float refreshInterval = 1f;

    private float nextRefreshTime;

    private void Awake()
    {
        if (view == null)
            view = GetComponent<ConceptRoomStatusHudView>();
        ResolveRuntime();
    }

    private void OnEnable()
    {
        ResolveRuntime();
        if (runtime != null)
            runtime.StatusChanged += Refresh;
        Refresh();
    }

    private void Update()
    {
        if (Time.unscaledTime < nextRefreshTime)
            return;
        nextRefreshTime = Time.unscaledTime + Mathf.Max(0.25f, refreshInterval);
        if (runtime == null)
            ResolveRuntime();
        Refresh();
    }

    private void OnDisable()
    {
        if (runtime != null)
            runtime.StatusChanged -= Refresh;
    }

    public void BindRuntime(ProductDesignRoomSessionRuntime value)
    {
        if (runtime != null)
            runtime.StatusChanged -= Refresh;
        runtime = value;
        if (isActiveAndEnabled && runtime != null)
            runtime.StatusChanged += Refresh;
        Refresh();
    }

    private void ResolveRuntime()
    {
        if (runtime == null)
            runtime = FindFirstObjectByType<ProductDesignRoomSessionRuntime>(FindObjectsInactive.Include);
    }

    private void Refresh()
    {
        TrainingReviewFlow review = GetComponent<TrainingReviewFlow>();
        if (review != null && review.OwnsHud) return;
        if (view == null)
            return;
        if (runtime != null && runtime.TryBuildViewModel(out ConceptRoomStatusHudViewModel model))
        {
            view.Render(model);
            return;
        }

        view.Render(new ConceptRoomStatusHudViewModel
        {
            roomName = "Product design room",
            status = "Preparing session",
            hasExplicitBadgeRule = true,
            badgeRequirementRule = "≥ 5",
            noTopicProgressText = "No step progress for this visit",
            allTopicsCompleteText = "All steps complete",
            readyForNextTopicText = "Ready for the next step"
        });
    }
}
