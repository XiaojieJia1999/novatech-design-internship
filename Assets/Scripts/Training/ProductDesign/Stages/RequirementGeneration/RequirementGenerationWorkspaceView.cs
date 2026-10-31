using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Presentation only. All learning state remains in the requirement controller.</summary>
public sealed class RequirementGenerationWorkspaceView : MonoBehaviour
{
    public ScrollRect bodyScroll;
    public RectTransform bodyContent;
    public GameObject evidenceRegion;
    public GameObject illustrationRegion;
    public GameObject choiceRegion;
    public GameObject feedbackRegion;
    public TMP_Text stakeholderNameText;
    public TMP_Text metadataText;
    public TMP_Text actionHintText;
    public ProductDesignIllustrationView illustrationView;
    [Min(0f)] public float illustratedEvidenceHeight = 300f;

    public string CurrentStatementId { get; private set; }
    private bool moveToFeedback;

    public void Initialize()
    {
        illustrationView?.Close();
        if (actionHintText != null)
            actionHintText.text = "Choose one item in each column.";
    }

    public void ShowBrief()
    {
        CurrentStatementId = null;
        illustrationView?.Clear();
        if (illustrationRegion != null) illustrationRegion.SetActive(false);
        if (metadataText != null) metadataText.gameObject.SetActive(false);
        if (choiceRegion != null) choiceRegion.SetActive(false);
        if (feedbackRegion != null) feedbackRegion.SetActive(false);
        SetEvidenceHeight(false);
        ResetScroll();
    }

    public void ShowStatement(StakeholderStatementData statement)
    {
        CurrentStatementId = statement.statementId;
        if (stakeholderNameText != null)
            stakeholderNameText.text = $"<b>{statement.stakeholderName}</b> · {statement.role}";
        if (metadataText != null)
        {
            string tags = statement.industry40Tags == null ? string.Empty : string.Join(" · ", statement.industry40Tags);
            metadataText.text = statement.priority + (string.IsNullOrEmpty(tags) ? string.Empty : "\n" + tags);
            metadataText.gameObject.SetActive(true);
        }
        bool hasImage = illustrationView != null && illustrationView.Show(statement.imageResourcePath,
            string.IsNullOrWhiteSpace(statement.imageTitle) ? statement.stakeholderName : statement.imageTitle);
        if (illustrationRegion != null) illustrationRegion.SetActive(hasImage);
        SetEvidenceHeight(hasImage);
        if (feedbackRegion != null) feedbackRegion.SetActive(false);
        ResetScroll();
    }

    public void RefreshPhase(bool showChoices, bool resolved, bool finished)
    {
        if (choiceRegion != null) choiceRegion.SetActive(showChoices && !finished);
        if (actionHintText != null)
            actionHintText.text = finished ? "All statements complete."
                : resolved ? "Review the highlighted choices, then continue."
                : showChoices ? "Choose one item in each column." : "Read the statement, then continue.";
        if (bodyContent != null) LayoutRebuilder.MarkLayoutForRebuild(bodyContent);
    }

    public void RefreshFeedback(bool visible)
    {
        if (feedbackRegion != null) feedbackRegion.SetActive(visible);
        moveToFeedback = visible;
        if (bodyContent != null) LayoutRebuilder.MarkLayoutForRebuild(bodyContent);
    }

    private void ResetScroll()
    {
        moveToFeedback = false;
        if (bodyScroll != null)
        {
            bodyScroll.StopMovement();
            bodyScroll.verticalNormalizedPosition = 1f;
        }
        if (bodyContent != null) LayoutRebuilder.MarkLayoutForRebuild(bodyContent);
    }

    private void SetEvidenceHeight(bool illustrated)
    {
        var layout = evidenceRegion == null ? null : evidenceRegion.GetComponent<LayoutElement>();
        if (layout == null) return;
        layout.minHeight = illustrated ? illustratedEvidenceHeight : 0f;
        layout.preferredHeight = illustrated ? illustratedEvidenceHeight : -1f;
    }

    private void LateUpdate()
    {
        if (!moveToFeedback || bodyScroll == null || bodyContent == null) return;
        Canvas.ForceUpdateCanvases();
        LayoutRebuilder.ForceRebuildLayoutImmediate(bodyContent);
        bodyScroll.StopMovement();
        bodyScroll.verticalNormalizedPosition = 0f;
        moveToFeedback = false;
    }

    private void OnDisable()
    {
        moveToFeedback = false;
        illustrationView?.Close();
    }
}
