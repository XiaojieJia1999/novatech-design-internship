using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Inspector-editable visual state for one row in the concept-room submodule map.</summary>
[DisallowMultipleComponent]
public sealed class ConceptRoomSubmoduleHudRow : MonoBehaviour
{
    public event System.Action<string> Selected;
    [SerializeField] private Button selectionButton;
    [SerializeField] private float reviewRowHeight = 96f;
    private string boundId;
    private LayoutElement rowLayout;
    private float originalHeight;

    private void Awake()
    {
        if (selectionButton == null) selectionButton = GetComponent<Button>();
        rowLayout = GetComponent<LayoutElement>();
        if (rowLayout != null) originalHeight = rowLayout.preferredHeight;
        if (selectionButton != null) selectionButton.onClick.AddListener(SelectBoundItem);
    }

    private void SelectBoundItem()
    {
        if (selectionButton != null && selectionButton.interactable && !ConceptRoomPauseController.IsGameplayInputBlocked)
            Selected?.Invoke(boundId);
    }
    [SerializeField] private Image background;
    [SerializeField] private Image statePill;
    [SerializeField] private TMP_Text stateText;
    [SerializeField] private TMP_Text titleText;

    [Header("Completed")]
    [SerializeField] private Color completedBackground = new Color(0.13f, 0.25f, 0.27f, 0.94f);
    [SerializeField] private Color completedPill = new Color(0.34f, 0.84f, 0.56f, 1f);
    [SerializeField] private Color completedTitle = new Color(0.91f, 1f, 0.95f, 1f);

    [Header("Current")]
    [SerializeField] private Color currentBackground = new Color(0.12f, 0.25f, 0.39f, 0.98f);
    [SerializeField] private Color currentPill = new Color(0.22f, 0.82f, 0.92f, 1f);
    [SerializeField] private Color currentTitle = new Color(0.95f, 0.99f, 1f, 1f);

    [Header("Pending")]
    [SerializeField] private Color pendingBackground = new Color(0.10f, 0.12f, 0.20f, 0.86f);
    [SerializeField] private Color pendingPill = new Color(0.37f, 0.41f, 0.53f, 1f);
    [SerializeField] private Color pendingTitle = new Color(0.62f, 0.67f, 0.77f, 1f);

    [Header("Needs Review")]
    [SerializeField] private Color reviewBackground = new Color(0.28f, 0.16f, 0.07f, 0.96f);
    [SerializeField] private Color reviewPill = new Color(1f, 0.58f, 0.16f, 1f);
    [SerializeField] private Color reviewTitle = new Color(1f, 0.79f, 0.5f, 1f);

    [Header("Review Passed")]
    [Tooltip("Purple distinguishes a weakness passed in review from the green full-learning pass.")]
    [SerializeField] private Color reviewPassedBackground = new Color(237f / 255f, 229f / 255f, 247f / 255f, 0.96f);
    [SerializeField] private Color reviewPassedPill = new Color(116f / 255f, 74f / 255f, 162f / 255f, 1f);
    [SerializeField] private Color reviewPassedTitle = new Color(88f / 255f, 56f / 255f, 118f / 255f, 1f);

    public void Render(ConceptRoomSubmoduleHudItem item)
    {
        if (item == null)
            return;
        boundId = item.objectiveId;
        if (selectionButton != null) selectionButton.interactable = item.selectable;
        if (rowLayout != null) rowLayout.preferredHeight = string.IsNullOrEmpty(item.stateLabel) ? originalHeight : reviewRowHeight;

        string stateLabel;
        Color rowColor;
        Color pillColor;
        Color labelColor;
        FontStyles titleStyle;

        switch (item.state)
        {
            case ConceptRoomSubmoduleHudState.Completed:
                stateLabel = "DONE";
                rowColor = completedBackground;
                pillColor = completedPill;
                labelColor = completedTitle;
                titleStyle = FontStyles.Bold;
                break;
            case ConceptRoomSubmoduleHudState.Current:
                stateLabel = "NOW";
                rowColor = currentBackground;
                pillColor = currentPill;
                labelColor = currentTitle;
                titleStyle = FontStyles.Bold;
                break;
            default:
                stateLabel = "NEXT";
                rowColor = pendingBackground;
                pillColor = pendingPill;
                labelColor = pendingTitle;
                titleStyle = FontStyles.Normal;
                break;
        }

        if (item.needsReview)
        {
            rowColor = reviewBackground;
            pillColor = reviewPill;
            labelColor = reviewTitle;
        }
        else if (item.passedInReview)
        {
            rowColor = reviewPassedBackground;
            pillColor = reviewPassedPill;
            labelColor = reviewPassedTitle;
        }

        if (background != null)
            background.color = rowColor;
        if (statePill != null)
            statePill.color = pillColor;
        if (stateText != null)
            stateText.text = string.IsNullOrWhiteSpace(item.stateLabel) ? stateLabel : item.stateLabel;
        if (titleText != null)
        {
            titleText.text = string.IsNullOrWhiteSpace(item.title) ? "Submodule" : item.title.Trim();
            titleText.color = labelColor;
            titleText.fontStyle = titleStyle;
        }
    }
}
