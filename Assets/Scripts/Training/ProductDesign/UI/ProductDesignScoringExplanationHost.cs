using System;
using System.Collections.Generic;
using GameBasedLearning.Avatar;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

[Serializable]
public sealed class ProductDesignScoringSpeakerPortrait
{
    public string speakerName;
    public Sprite portrait;
}

/// <summary>
/// Controls one scene-authored Product Design scoring explanation.
/// The complete shell and level-specific content stay in the owning Level 6-10 scene.
/// </summary>
[DisallowMultipleComponent]
public sealed class ProductDesignScoringExplanationHost : MonoBehaviour
{
    [Header("Level")]
    [Tooltip("ProductDesignResultsPersistence level id owned by this scene panel.")]
    public string levelId;

    [Header("Scene Canvas")]
    public Canvas overlayCanvas;
    public int overlayCanvasSortingOrder = 120;

    [Header("Scene-authored Shell")]
    public RectTransform panelRoot;
    public CanvasGroup panelCanvasGroup;
    public RectTransform contentRoot;
    public RectTransform controlsRoot;
    public CanvasGroup controlsCanvasGroup;

    [Header("Dialogue")]
    public TMP_Text speakerNameText;
    public TMP_Text dialogueText;
    public Image speakerImage;
    public Sprite defaultMentorPortrait;
    public List<ProductDesignScoringSpeakerPortrait> speakerPortraits =
        new List<ProductDesignScoringSpeakerPortrait>();

    [Header("Controls")]
    public Button hideShowButton;
    public TMP_Text hideShowButtonText;
    public Button nextButton;
    public TMP_Text nextButtonText;

    private string latestSpeaker = "Mentor";
    private string latestLine = string.Empty;
    private bool buttonsBound;
    private bool isPrepared;
    private bool isPanelVisible;

    public bool IsPrepared => isPrepared;
    public bool IsPanelVisible => isPanelVisible;

    private void Awake()
    {
        ApplyCanvasOrder();
        BindButtons();
        HideAllImmediately();
    }

    private void OnEnable()
    {
        ApplyCanvasOrder();
        BindButtons();
    }

    private void OnDestroy()
    {
        UnbindButtons();
    }

    public bool PrepareHidden(string expectedLevelId)
    {
        if (!ValidateBindings(out string missing))
        {
            Debug.LogError(
                $"ProductDesignScoringExplanationHost: Scene panel '{name}' is missing '{missing}'.",
                this);
            return false;
        }

        string expected = Normalize(expectedLevelId);
        if (!string.IsNullOrEmpty(expected) && Normalize(levelId) != expected)
        {
            Debug.LogError(
                $"ProductDesignScoringExplanationHost: Scene panel '{name}' owns level '{levelId}', " +
                $"but coordinator expected '{expectedLevelId}'.",
                this);
            return false;
        }

        ApplyCanvasOrder();
        BindButtons();
        latestSpeaker = "Mentor";
        latestLine = string.Empty;
        RefreshDialoguePanel();
        HideAllImmediately();
        isPrepared = true;
        return true;
    }

    public void Show()
    {
        if (!isPrepared && !PrepareHidden(levelId))
            return;

        SetControlsVisible(true);
        SetPanelVisible(true);
        RefreshDialoguePanel();
    }

    public void HideAll()
    {
        HideAllImmediately();
    }

    public void ApplyDialogueLine(string speaker, string line)
    {
        if (!string.IsNullOrWhiteSpace(speaker))
            latestSpeaker = speaker.Trim();
        if (line != null)
            latestLine = line;

        RefreshDialoguePanel();
    }

    public bool ValidateBindings(out string missing)
    {
        if (overlayCanvas == null)
            return Missing(nameof(overlayCanvas), out missing);
        if (panelRoot == null)
            return Missing(nameof(panelRoot), out missing);
        if (panelCanvasGroup == null)
            return Missing(nameof(panelCanvasGroup), out missing);
        if (contentRoot == null)
            return Missing(nameof(contentRoot), out missing);
        if (controlsRoot == null)
            return Missing(nameof(controlsRoot), out missing);
        if (controlsCanvasGroup == null)
            return Missing(nameof(controlsCanvasGroup), out missing);
        if (speakerNameText == null)
            return Missing(nameof(speakerNameText), out missing);
        if (dialogueText == null)
            return Missing(nameof(dialogueText), out missing);
        if (speakerImage == null)
            return Missing(nameof(speakerImage), out missing);
        if (hideShowButton == null)
            return Missing(nameof(hideShowButton), out missing);
        if (hideShowButtonText == null)
            return Missing(nameof(hideShowButtonText), out missing);
        if (nextButton == null)
            return Missing(nameof(nextButton), out missing);
        if (nextButtonText == null)
            return Missing(nameof(nextButtonText), out missing);
        if (controlsRoot.IsChildOf(panelRoot))
            return Missing("controlsRoot must be outside panelRoot", out missing);

        missing = string.Empty;
        return true;
    }

    private void TogglePanelVisibility()
    {
        SetPanelVisible(!isPanelVisible);
        SetControlsVisible(true);
    }

    private void SetPanelVisible(bool visible)
    {
        isPanelVisible = visible;
        panelRoot.gameObject.SetActive(visible);
        panelCanvasGroup.alpha = visible ? 1f : 0f;
        panelCanvasGroup.interactable = visible;
        panelCanvasGroup.blocksRaycasts = visible;

        if (visible)
        {
            panelRoot.SetAsLastSibling();
            controlsRoot.SetAsLastSibling();
        }

        SetHideShowLabel(visible ? "Hide" : "Show");
    }

    private void SetControlsVisible(bool visible)
    {
        controlsRoot.gameObject.SetActive(visible);
        controlsCanvasGroup.alpha = visible ? 1f : 0f;
        controlsCanvasGroup.interactable = visible;
        controlsCanvasGroup.blocksRaycasts = visible;
        if (visible)
            controlsRoot.SetAsLastSibling();
    }

    private void HideAllImmediately()
    {
        isPanelVisible = false;

        if (panelCanvasGroup != null)
        {
            panelCanvasGroup.alpha = 0f;
            panelCanvasGroup.interactable = false;
            panelCanvasGroup.blocksRaycasts = false;
        }

        if (controlsCanvasGroup != null)
        {
            controlsCanvasGroup.alpha = 0f;
            controlsCanvasGroup.interactable = false;
            controlsCanvasGroup.blocksRaycasts = false;
        }

        if (panelRoot != null)
            panelRoot.gameObject.SetActive(false);
        if (controlsRoot != null)
            controlsRoot.gameObject.SetActive(false);

        SetHideShowLabel("Hide");
    }

    private void RefreshDialoguePanel()
    {
        string resolvedSpeaker = IsPlayerSpeaker(latestSpeaker)
            ? PlayerAvatarProfile.PlayerDisplayName
            : (string.IsNullOrWhiteSpace(latestSpeaker) ? "Mentor" : latestSpeaker.Trim());

        if (speakerNameText != null)
            speakerNameText.text = $"<i>{resolvedSpeaker}</i>";
        if (dialogueText != null)
            dialogueText.text = latestLine ?? string.Empty;

        if (speakerImage == null)
            return;

        Sprite portrait = IsPlayerSpeaker(latestSpeaker)
            ? PlayerBigAvatarApplier.LoadSprite("Big_" + PlayerAvatarProfile.SelectedAvatarId)
            : ResolveConfiguredPortrait(latestSpeaker);

        speakerImage.sprite = portrait;
        speakerImage.enabled = portrait != null;
        speakerImage.preserveAspect = true;
    }

    private Sprite ResolveConfiguredPortrait(string speaker)
    {
        string normalized = Normalize(speaker);
        int portraitCount = speakerPortraits != null ? speakerPortraits.Count : 0;
        for (int i = 0; i < portraitCount; i++)
        {
            ProductDesignScoringSpeakerPortrait entry = speakerPortraits[i];
            if (entry != null && entry.portrait != null && Normalize(entry.speakerName) == normalized)
                return entry.portrait;
        }

        return defaultMentorPortrait;
    }

    private void ApplyCanvasOrder()
    {
        if (overlayCanvas == null)
            overlayCanvas = GetComponent<Canvas>();
        if (overlayCanvas == null)
            return;

        overlayCanvas.sortingOrder = overlayCanvasSortingOrder;
    }

    private void BindButtons()
    {
        if (buttonsBound)
            return;

        if (hideShowButton != null)
            hideShowButton.onClick.AddListener(TogglePanelVisibility);
        if (nextButton != null)
            nextButton.onClick.AddListener(EnterToAdvanceDialogue.AdvanceCurrentDialogueImmediately);

        buttonsBound = true;
    }

    private void UnbindButtons()
    {
        if (!buttonsBound)
            return;

        if (hideShowButton != null)
            hideShowButton.onClick.RemoveListener(TogglePanelVisibility);
        if (nextButton != null)
            nextButton.onClick.RemoveListener(EnterToAdvanceDialogue.AdvanceCurrentDialogueImmediately);

        buttonsBound = false;
    }

    private void SetHideShowLabel(string value)
    {
        if (hideShowButtonText != null)
            hideShowButtonText.text = value;
    }

    private static bool IsPlayerSpeaker(string speaker)
    {
        string normalized = Normalize(speaker);
        return normalized == "you"
            || normalized == "player"
            || normalized == "intern"
            || normalized == "internengineer";
    }

    private static string Normalize(string value)
    {
        return string.IsNullOrWhiteSpace(value)
            ? string.Empty
            : value.Trim().ToLowerInvariant().Replace(" ", string.Empty).Replace("-", string.Empty);
    }

    private static bool Missing(string value, out string missing)
    {
        missing = value;
        return false;
    }
}
