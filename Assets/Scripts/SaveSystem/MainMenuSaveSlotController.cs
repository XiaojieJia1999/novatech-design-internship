using System;
using System.Collections.Generic;
using System.Globalization;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public sealed class MainMenuSaveSlotController : MonoBehaviour
{
    private const string RuntimeListRootName = "LoadGameRuntimeList";
    private const int SlotsPerPage = 4;
    private const float RuntimeListWidth = 900f;
    private const float RuntimeListHeight = 520f;
    private const float RuntimeRowWidth = 840f;
    private const float RuntimeRowHeight = 94f;
    private const float RuntimeRowSpacing = 12f;
    private static readonly Color RuntimeListBackgroundColor = new Color(0.035f, 0.047f, 0.06f, 0.98f);
    private static readonly Color RuntimeRowBackgroundColor = new Color(0.09f, 0.13f, 0.17f, 1f);
    private static readonly Color RuntimeRowAltBackgroundColor = new Color(0.105f, 0.15f, 0.19f, 1f);
    private static readonly Color RuntimeRowOutlineColor = new Color(0.22f, 0.66f, 1f, 0.92f);
    private static readonly Color RuntimeAccentColor = new Color(0.25f, 0.72f, 1f, 1f);
    private static readonly Color RuntimeTitleColor = Color.white;
    private static readonly Color RuntimeMetaColor = new Color(0.78f, 0.89f, 0.96f, 1f);
    private static readonly Color RuntimeMutedColor = new Color(0.58f, 0.72f, 0.82f, 1f);
    private static readonly Color RuntimeButtonHighlightedColor = new Color(0f, 0.48505524f, 0.98742133f, 1f);
    private static readonly Color RuntimeButtonPressedColor = new Color(0.39751187f, 0.4941368f, 0.63522005f, 1f);
    private static readonly Color RuntimeButtonSelectedColor = new Color(0.36f, 0.45f, 0.54f, 1f);
    private static readonly Color RuntimeButtonDisabledColor = new Color(0.105f, 0.11f, 0.115f, 0.96f);
    private static readonly Color ButtonTextEnabledColor = new Color(0.95f, 0.98f, 1f, 1f);
    private static readonly Color ButtonTextDisabledColor = new Color(0.46f, 0.48f, 0.5f, 1f);

    [Header("Main Buttons")]
    [SerializeField] private Button continueButton;
    [SerializeField] private Button newGameButton;
    [SerializeField] private Button loadGameButton;

    [Header("Load Game Panel")]
    [SerializeField] private GameObject loadGamePanel;
    [SerializeField] private Transform slotListContent;
    [SerializeField] private Button slotButtonTemplate;
    [SerializeField] private Button slotDeleteButtonTemplate;
    [SerializeField] private TMP_Text emptyListText;
    [SerializeField] private Button closeLoadPanelButton;

    [Header("Delete Save Confirmation")]
    [SerializeField] private GameObject deleteSaveConfirmPanel;
    [SerializeField] private TMP_Text deleteSavePromptText;
    [SerializeField] private Button confirmDeleteSaveButton;
    [SerializeField] private Button cancelDeleteSaveButton;

    private readonly List<GameObject> spawnedSlotRows = new List<GameObject>();
    private readonly List<SaveSlotMeta> visibleSlots = new List<SaveSlotMeta>();
    private RectTransform runtimeListRoot;
    private TMP_Text pageIndicatorText;
    private Button previousPageButton;
    private Button nextPageButton;
    private int currentPageIndex;
    private string pendingDeleteSlotId;

    private void Awake()
    {
        ResolveReferences();
        BindButtons();
        RefreshLoadButtonState();

        if (loadGamePanel != null)
            loadGamePanel.SetActive(false);
        if (deleteSaveConfirmPanel != null)
            deleteSaveConfirmPanel.SetActive(false);
    }

    private void OnEnable()
    {
        ResolveReferences();
        RefreshLoadButtonState();
    }

    public void StartNewGame()
    {
        StartCoroutine(GameSaveService.StartNewGameRoutine());
    }

    public void ContinueLatestGame()
    {
        if (!GameSaveService.TryGetLatestSlotId(out string slotId))
            return;

        GameSaveRuntime.BeginLoadSlot(slotId);
    }

    public void ShowLoadGamePanel()
    {
        ResolveReferences();
        HideDeleteSaveConfirmation();

        if (loadGamePanel != null)
        {
            loadGamePanel.SetActive(true);
            loadGamePanel.transform.SetAsLastSibling();
        }

        currentPageIndex = 0;
        RefreshSlotList();
    }

    public void HideLoadGamePanel()
    {
        HideDeleteSaveConfirmation();

        if (loadGamePanel != null)
            loadGamePanel.SetActive(false);
    }

    public void LoadSlot(string slotId)
    {
        if (string.IsNullOrWhiteSpace(slotId))
            return;

        if (loadGamePanel != null)
            loadGamePanel.SetActive(false);

        GameSaveRuntime.BeginLoadSlot(slotId);
    }

    public void RequestDeleteSlot(string slotId)
    {
        if (string.IsNullOrWhiteSpace(slotId) || !SaveSlotManager.SlotExists(slotId))
        {
            RefreshSlotList();
            RefreshLoadButtonState();
            return;
        }

        ResolveReferences();
        if (deleteSaveConfirmPanel == null)
        {
            Debug.LogError("MainMenuSaveSlotController: DeleteSaveConfirmPanel is not configured.");
            return;
        }

        pendingDeleteSlotId = slotId.Trim();
        SaveSlotMeta meta = visibleSlots.Find(slot => slot != null && slot.slotId == pendingDeleteSlotId);
        if (meta == null)
            SaveSlotManager.TryReadSlotMeta(pendingDeleteSlotId, out meta);

        if (deleteSavePromptText != null)
        {
            string displayName = meta == null || string.IsNullOrWhiteSpace(meta.displayName)
                ? pendingDeleteSlotId
                : meta.displayName.Trim();
            string playerName = meta == null || string.IsNullOrWhiteSpace(meta.playerDisplayName)
                ? string.Empty
                : meta.playerDisplayName.Trim();
            string owner = string.IsNullOrWhiteSpace(playerName) ? string.Empty : $" for {playerName}";
            deleteSavePromptText.text = $"Delete \"{displayName}\"{owner}?\nAll progress and dialogue history in this save will be permanently deleted.";
        }

        deleteSaveConfirmPanel.SetActive(true);
        deleteSaveConfirmPanel.transform.SetAsLastSibling();
        if (EventSystem.current != null && cancelDeleteSaveButton != null)
            EventSystem.current.SetSelectedGameObject(cancelDeleteSaveButton.gameObject);
    }

    public void ConfirmDeleteSave()
    {
        if (string.IsNullOrWhiteSpace(pendingDeleteSlotId))
        {
            HideDeleteSaveConfirmation();
            return;
        }

        string slotId = pendingDeleteSlotId;
        if (!SaveSlotManager.DeleteSaveSlot(slotId))
        {
            if (deleteSavePromptText != null)
                deleteSavePromptText.text = "This save could not be deleted. Check the Console for details, then try again or cancel.";
            return;
        }

        HideDeleteSaveConfirmation();
        RefreshSlotList();
        RefreshLoadButtonState();
    }

    public void HideDeleteSaveConfirmation()
    {
        pendingDeleteSlotId = string.Empty;
        if (deleteSaveConfirmPanel != null)
            deleteSaveConfirmPanel.SetActive(false);
    }

    private void ResolveReferences()
    {
        if (continueButton == null)
            continueButton = FindButton("ButtonContinueGame");
        if (newGameButton == null)
            newGameButton = FindButton("ButtonEnterGame");
        if (loadGameButton == null)
            loadGameButton = FindButton("ButtonLoadGame");
        if (loadGamePanel == null)
            loadGamePanel = FindSceneObject("LoadGamePanel");
        if (slotListContent == null)
        {
            GameObject content = FindSceneObject("LoadGameSlotContent");
            if (content != null)
                slotListContent = content.transform;
        }
        if (slotButtonTemplate == null)
            slotButtonTemplate = FindButton("LoadGameSlotButtonTemplate");
        if (slotDeleteButtonTemplate == null)
            slotDeleteButtonTemplate = FindButton("LoadGameSlotDeleteButtonTemplate");
        if (emptyListText == null)
        {
            GameObject empty = FindSceneObject("LoadGameEmptyText");
            if (empty != null)
                emptyListText = empty.GetComponent<TMP_Text>();
        }
        if (closeLoadPanelButton == null)
            closeLoadPanelButton = FindButton("LoadGameCloseButton");
        if (deleteSaveConfirmPanel == null)
            deleteSaveConfirmPanel = FindSceneObject("DeleteSaveConfirmPanel");
        if (deleteSavePromptText == null)
        {
            GameObject prompt = FindSceneObject("DeleteSavePromptText");
            if (prompt != null)
                deleteSavePromptText = prompt.GetComponent<TMP_Text>();
        }
        if (confirmDeleteSaveButton == null)
            confirmDeleteSaveButton = FindButton("DeleteSaveConfirmButton");
        if (cancelDeleteSaveButton == null)
            cancelDeleteSaveButton = FindButton("DeleteSaveCancelButton");
    }

    private void BindButtons()
    {
        if (continueButton != null)
        {
            continueButton.onClick.RemoveListener(ContinueLatestGame);
            continueButton.onClick.AddListener(ContinueLatestGame);
        }

        if (newGameButton != null)
        {
            newGameButton.onClick.RemoveListener(StartNewGame);
            newGameButton.onClick.AddListener(StartNewGame);
        }

        if (loadGameButton != null)
        {
            loadGameButton.onClick.RemoveListener(ShowLoadGamePanel);
            loadGameButton.onClick.AddListener(ShowLoadGamePanel);
        }

        if (closeLoadPanelButton != null)
        {
            closeLoadPanelButton.onClick.RemoveListener(HideLoadGamePanel);
            closeLoadPanelButton.onClick.AddListener(HideLoadGamePanel);
        }

        if (confirmDeleteSaveButton != null)
        {
            confirmDeleteSaveButton.onClick.RemoveListener(ConfirmDeleteSave);
            confirmDeleteSaveButton.onClick.AddListener(ConfirmDeleteSave);
        }

        if (cancelDeleteSaveButton != null)
        {
            cancelDeleteSaveButton.onClick.RemoveListener(HideDeleteSaveConfirmation);
            cancelDeleteSaveButton.onClick.AddListener(HideDeleteSaveConfirmation);
        }
    }

    private void RefreshLoadButtonState()
    {
        bool hasSaveSlots = GameSaveService.HasAnySaveSlots();

        if (loadGameButton != null)
        {
            loadGameButton.interactable = hasSaveSlots;
            UpdateButtonLabelColor(loadGameButton);
        }

        if (continueButton != null)
        {
            continueButton.interactable = hasSaveSlots;
            UpdateButtonLabelColor(continueButton);
        }
    }

    private void RefreshSlotList()
    {
        ClearSpawnedRows();
        visibleSlots.Clear();

        List<SaveSlotMeta> slots = SaveSlotManager.ListSaveSlots();
        if (slots.Count == 0 && GameSaveService.HasAnySaveSlots())
            slots = SaveSlotManager.ListSaveSlots();

        bool hasSlots = slots.Count > 0;
        bool canRenderSlots = !hasSlots || EnsureRuntimeSlotListRoot();
        if (runtimeListRoot != null)
            runtimeListRoot.gameObject.SetActive(hasSlots && canRenderSlots);

        if (emptyListText != null)
        {
            emptyListText.gameObject.SetActive(!hasSlots || !canRenderSlots);
            if (!hasSlots)
            {
                emptyListText.text = "No saved internships yet.";
                Debug.Log($"MainMenuSaveSlotController: No save slots found under {SaveSlotManager.SavesRootPath}");
            }
            else if (!canRenderSlots)
                emptyListText.text = "Saved internships were found, but the Load Game list UI is not configured.";
        }

        if (slotButtonTemplate != null)
            slotButtonTemplate.gameObject.SetActive(false);
        if (slotDeleteButtonTemplate != null)
            slotDeleteButtonTemplate.gameObject.SetActive(false);

        if (!hasSlots || !canRenderSlots)
            return;

        Debug.Log($"MainMenuSaveSlotController: Rendering {slots.Count} save slot(s) from {SaveSlotManager.SavesRootPath}");

        visibleSlots.AddRange(slots);
        currentPageIndex = Mathf.Clamp(currentPageIndex, 0, GetPageCount() - 1);
        RenderCurrentSlotPage();
    }

    private int GetPageCount()
    {
        return Mathf.Max(1, Mathf.CeilToInt(visibleSlots.Count / (float)SlotsPerPage));
    }

    private void ShowPreviousPage()
    {
        if (currentPageIndex <= 0)
            return;

        currentPageIndex--;
        RenderCurrentSlotPage();
    }

    private void ShowNextPage()
    {
        int pageCount = GetPageCount();
        if (currentPageIndex >= pageCount - 1)
            return;

        currentPageIndex++;
        RenderCurrentSlotPage();
    }

    private void RenderCurrentSlotPage()
    {
        ClearSpawnedRows();

        if (runtimeListRoot == null)
            return;

        int startIndex = currentPageIndex * SlotsPerPage;
        int endIndex = Mathf.Min(startIndex + SlotsPerPage, visibleSlots.Count);
        for (int slotIndex = startIndex; slotIndex < endIndex; slotIndex++)
        {
            Button button = CreateRuntimeSlotRow(visibleSlots[slotIndex], slotIndex - startIndex);
            if (button == null)
                continue;

            string slotId = visibleSlots[slotIndex].slotId;
            button.onClick.RemoveAllListeners();
            button.onClick.AddListener(() => LoadSlot(slotId));
            spawnedSlotRows.Add(button.gameObject);
        }

        RefreshPageControls();
        Canvas.ForceUpdateCanvases();
    }

    private void ClearSpawnedRows()
    {
        foreach (GameObject row in spawnedSlotRows)
        {
            if (row != null)
            {
                row.SetActive(false);
                Destroy(row);
            }
        }

        spawnedSlotRows.Clear();
    }

    private bool EnsureRuntimeSlotListRoot()
    {
        if (runtimeListRoot == null)
        {
            GameObject existing = FindSceneObject(RuntimeListRootName);
            if (existing != null)
                runtimeListRoot = existing.GetComponent<RectTransform>();
        }

        if (runtimeListRoot == null)
            runtimeListRoot = CreateRuntimeSlotListRoot();

        if (runtimeListRoot == null)
            return false;

        EnsureTransformVisible(runtimeListRoot);
        runtimeListRoot.SetAsLastSibling();
        EnsurePageControls();
        return true;
    }

    private RectTransform CreateRuntimeSlotListRoot()
    {
        Transform parent = null;
        if (loadGamePanel != null)
        {
            Transform dialog = loadGamePanel.transform.Find("Dialog");
            parent = dialog != null ? dialog : loadGamePanel.transform;
        }

        if (parent == null)
            parent = transform;

        GameObject content = new GameObject(RuntimeListRootName, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Outline));
        content.transform.SetParent(parent, false);

        RectTransform rect = content.GetComponent<RectTransform>();
        rect.anchorMin = new Vector2(0.5f, 0.5f);
        rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.sizeDelta = new Vector2(RuntimeListWidth, RuntimeListHeight);
        rect.anchoredPosition = new Vector2(0f, 10f);

        Image image = content.GetComponent<Image>();
        image.color = RuntimeListBackgroundColor;

        Outline outline = content.GetComponent<Outline>();
        outline.effectColor = new Color(0.16f, 0.44f, 0.68f, 0.65f);
        outline.effectDistance = new Vector2(2f, 2f);
        outline.useGraphicAlpha = false;

        return rect;
    }

    private void EnsurePageControls()
    {
        if (runtimeListRoot == null)
            return;

        if (pageIndicatorText == null)
        {
            Transform existingIndicator = runtimeListRoot.Find("PageIndicator");
            pageIndicatorText = existingIndicator != null
                ? existingIndicator.GetComponent<TMP_Text>()
                : CreateRuntimeText(runtimeListRoot, "PageIndicator", new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 18f), new Vector2(300f, 28f), 18f, FontStyles.Bold, TextAlignmentOptions.Center, RuntimeMetaColor);
        }

        if (previousPageButton == null)
        {
            Transform existingPrev = runtimeListRoot.Find("PreviousPageButton");
            previousPageButton = existingPrev != null
                ? existingPrev.GetComponent<Button>()
                : CreateRuntimeSmallButton(runtimeListRoot, "PreviousPageButton", "Prev", new Vector2(-320f, 18f));
        }

        if (nextPageButton == null)
        {
            Transform existingNext = runtimeListRoot.Find("NextPageButton");
            nextPageButton = existingNext != null
                ? existingNext.GetComponent<Button>()
                : CreateRuntimeSmallButton(runtimeListRoot, "NextPageButton", "Next", new Vector2(320f, 18f));
        }

        if (previousPageButton != null)
        {
            previousPageButton.onClick.RemoveListener(ShowPreviousPage);
            previousPageButton.onClick.AddListener(ShowPreviousPage);
        }

        if (nextPageButton != null)
        {
            nextPageButton.onClick.RemoveListener(ShowNextPage);
            nextPageButton.onClick.AddListener(ShowNextPage);
        }
    }

    private Button CreateRuntimeSlotRow(SaveSlotMeta meta, int visibleIndex)
    {
        if (runtimeListRoot == null || meta == null)
            return null;

        GameObject row = new GameObject(
            $"LoadSlot_{meta.slotId}",
            typeof(RectTransform),
            typeof(CanvasRenderer),
            typeof(Image),
            typeof(Button),
            typeof(Outline));
        row.transform.SetParent(runtimeListRoot, false);

        RectTransform rect = row.GetComponent<RectTransform>();
        rect.anchorMin = new Vector2(0.5f, 1f);
        rect.anchorMax = new Vector2(0.5f, 1f);
        rect.pivot = new Vector2(0.5f, 1f);
        rect.sizeDelta = new Vector2(RuntimeRowWidth, RuntimeRowHeight);
        rect.anchoredPosition = new Vector2(0f, -18f - visibleIndex * (RuntimeRowHeight + RuntimeRowSpacing));

        Image image = row.GetComponent<Image>();
        image.color = visibleIndex % 2 == 0 ? RuntimeRowBackgroundColor : RuntimeRowAltBackgroundColor;

        Outline outline = row.GetComponent<Outline>();
        outline.effectColor = RuntimeRowOutlineColor;
        outline.effectDistance = new Vector2(1.5f, 1.5f);
        outline.useGraphicAlpha = false;

        Button button = row.GetComponent<Button>();
        button.targetGraphic = image;
        ApplyRuntimeButtonColors(button, image.color);

        CreateRuntimeAccent(row.transform);
        CreateRuntimeText(row.transform, "SlotTitle", new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(28f, -10f), new Vector2(560f, 28f), 24f, FontStyles.Bold, TextAlignmentOptions.TopLeft, RuntimeTitleColor).text = FormatSlotTitle(meta);
        CreateRuntimeText(row.transform, "SlotMeta", new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(28f, -40f), new Vector2(600f, 22f), 18f, FontStyles.Bold, TextAlignmentOptions.TopLeft, RuntimeMetaColor).text = FormatSlotMetaLine(meta);
        CreateRuntimeText(row.transform, "SlotTask", new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(28f, -64f), new Vector2(620f, 22f), 16f, FontStyles.Normal, TextAlignmentOptions.TopLeft, RuntimeMutedColor).text = FormatSlotTaskLine(meta);
        CreateRuntimeText(row.transform, "SlotSavedTime", new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-22f, -14f), new Vector2(190f, 44f), 16f, FontStyles.Bold, TextAlignmentOptions.TopRight, RuntimeMetaColor).text = FormatSlotSavedTime(meta);
        CreateSlotDeleteButton(row.transform, meta.slotId);

        return button;
    }

    private void CreateSlotDeleteButton(Transform row, string slotId)
    {
        if (row == null || slotDeleteButtonTemplate == null || string.IsNullOrWhiteSpace(slotId))
            return;

        Button deleteButton = Instantiate(slotDeleteButtonTemplate, row, false);
        deleteButton.gameObject.name = "DeleteButton";
        deleteButton.gameObject.SetActive(true);
        deleteButton.onClick.RemoveAllListeners();

        string capturedSlotId = slotId;
        deleteButton.onClick.AddListener(() => RequestDeleteSlot(capturedSlotId));
        deleteButton.transform.SetAsLastSibling();
    }

    private void CreateRuntimeAccent(Transform row)
    {
        GameObject accent = new GameObject("Accent", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        accent.transform.SetParent(row, false);

        RectTransform rect = accent.GetComponent<RectTransform>();
        rect.anchorMin = new Vector2(0f, 0f);
        rect.anchorMax = new Vector2(0f, 1f);
        rect.pivot = new Vector2(0f, 0.5f);
        rect.anchoredPosition = Vector2.zero;
        rect.sizeDelta = new Vector2(8f, 0f);

        accent.GetComponent<Image>().color = RuntimeAccentColor;
    }

    private Button CreateRuntimeSmallButton(Transform parent, string name, string label, Vector2 anchoredPosition)
    {
        GameObject buttonObject = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Button), typeof(Outline));
        buttonObject.transform.SetParent(parent, false);

        RectTransform rect = buttonObject.GetComponent<RectTransform>();
        rect.anchorMin = new Vector2(0.5f, 0f);
        rect.anchorMax = new Vector2(0.5f, 0f);
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = anchoredPosition;
        rect.sizeDelta = new Vector2(126f, 38f);

        Image image = buttonObject.GetComponent<Image>();
        image.color = new Color(0.16f, 0.25f, 0.32f, 1f);

        Outline outline = buttonObject.GetComponent<Outline>();
        outline.effectColor = RuntimeRowOutlineColor;
        outline.effectDistance = new Vector2(1f, 1f);
        outline.useGraphicAlpha = false;

        CreateRuntimeText(buttonObject.transform, "Label", Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, 18f, FontStyles.Bold, TextAlignmentOptions.Center, RuntimeTitleColor).text = label;

        Button button = buttonObject.GetComponent<Button>();
        button.targetGraphic = image;
        ApplyRuntimeButtonColors(button, image.color);
        return button;
    }

    private TMP_Text CreateRuntimeText(Transform parent, string name, Vector2 anchorMin, Vector2 anchorMax, Vector2 anchoredPosition, Vector2 size, float fontSize, FontStyles fontStyle, TextAlignmentOptions alignment, Color color)
    {
        GameObject textObject = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
        textObject.transform.SetParent(parent, false);

        RectTransform rect = textObject.GetComponent<RectTransform>();
        rect.anchorMin = anchorMin;
        rect.anchorMax = anchorMax;
        rect.pivot = ResolvePivot(alignment);
        rect.anchoredPosition = anchoredPosition;
        rect.sizeDelta = size;

        TMP_Text text = textObject.GetComponent<TMP_Text>();
        text.raycastTarget = false;
        text.fontSize = fontSize;
        text.fontStyle = fontStyle;
        text.alignment = alignment;
        text.color = color;
        text.alpha = 1f;
        text.enableAutoSizing = false;
        text.overflowMode = TextOverflowModes.Ellipsis;
        text.textWrappingMode = TextWrappingModes.NoWrap;
        text.canvasRenderer.SetAlpha(1f);
        return text;
    }

    private static Vector2 ResolvePivot(TextAlignmentOptions alignment)
    {
        if ((alignment & TextAlignmentOptions.Right) == TextAlignmentOptions.Right || (alignment & TextAlignmentOptions.TopRight) == TextAlignmentOptions.TopRight)
            return new Vector2(1f, 1f);
        if ((alignment & TextAlignmentOptions.Center) == TextAlignmentOptions.Center)
            return new Vector2(0.5f, 0.5f);
        return new Vector2(0f, 1f);
    }

    private void RefreshPageControls()
    {
        int pageCount = GetPageCount();
        if (pageIndicatorText != null)
            pageIndicatorText.text = visibleSlots.Count <= SlotsPerPage
                ? $"{visibleSlots.Count} saved internship{(visibleSlots.Count == 1 ? string.Empty : "s")}"
                : $"Page {currentPageIndex + 1} / {pageCount}";

        if (previousPageButton != null)
        {
            previousPageButton.gameObject.SetActive(pageCount > 1);
            previousPageButton.interactable = currentPageIndex > 0;
            UpdateButtonLabelColor(previousPageButton);
        }

        if (nextPageButton != null)
        {
            nextPageButton.gameObject.SetActive(pageCount > 1);
            nextPageButton.interactable = currentPageIndex < pageCount - 1;
            UpdateButtonLabelColor(nextPageButton);
        }
    }

    private static void ApplyRuntimeButtonColors(Button button, Color normalColor)
    {
        if (button == null)
            return;

        if (button.targetGraphic == null)
            button.targetGraphic = button.GetComponent<Graphic>();

        ColorBlock colors = button.colors;
        colors.normalColor = normalColor;
        colors.highlightedColor = RuntimeButtonHighlightedColor;
        colors.pressedColor = RuntimeButtonPressedColor;
        colors.selectedColor = RuntimeButtonSelectedColor;
        colors.disabledColor = RuntimeButtonDisabledColor;
        colors.colorMultiplier = 1f;
        colors.fadeDuration = 0.08f;
        button.colors = colors;

        UpdateButtonLabelColor(button);
    }

    private static void UpdateButtonLabelColor(Button button)
    {
        if (button == null)
            return;

        TMP_Text text = button.GetComponentInChildren<TMP_Text>(true);
        if (text != null)
            text.color = button.interactable ? ButtonTextEnabledColor : ButtonTextDisabledColor;
    }

    private static string FormatSlotTitle(SaveSlotMeta meta)
    {
        string displayName = string.IsNullOrWhiteSpace(meta.displayName) ? "Internship Save" : meta.displayName.Trim();
        string playerName = string.IsNullOrWhiteSpace(meta.playerDisplayName) ? "Intern" : meta.playerDisplayName.Trim();
        return $"{displayName}   {playerName}";
    }

    private static string FormatSlotMetaLine(SaveSlotMeta meta)
    {
        int day = Mathf.Clamp(meta.internshipDay <= 0 ? 1 : meta.internshipDay, 1, 10);
        int badges = Mathf.Clamp(meta.signedOffBadgeCount, 0, 10);
        return $"Day {day} / 10    Badges {badges} / 10    Score {meta.totalScore:0.#}";
    }

    private static string FormatSlotTaskLine(SaveSlotMeta meta)
    {
        string task = string.IsNullOrWhiteSpace(meta.currentTask) ? "New Internship" : meta.currentTask.Trim();
        string scene = string.IsNullOrWhiteSpace(meta.sceneName) ? "GameScene" : meta.sceneName.Trim();
        return $"Task: {TrimForRow(task, 56)}    Scene: {scene}";
    }

    private static string FormatSlotSavedTime(SaveSlotMeta meta)
    {
        string savedTime = FormatLocalTime(meta.savedAtUtc);
        return $"Saved\n{savedTime}";
    }

    private static string TrimForRow(string value, int maxLength)
    {
        if (string.IsNullOrWhiteSpace(value) || value.Length <= maxLength)
            return value;

        return value.Substring(0, Mathf.Max(0, maxLength - 3)) + "...";
    }

    private static string FormatLocalTime(string utcValue)
    {
        if (DateTime.TryParse(utcValue, CultureInfo.InvariantCulture, DateTimeStyles.AdjustToUniversal, out DateTime parsed))
            return parsed.ToLocalTime().ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture);

        return "Unknown";
    }

    private void EnsureTransformVisible(Transform target)
    {
        if (target == null)
            return;

        Transform current = target;
        Transform stopParent = loadGamePanel != null ? loadGamePanel.transform.parent : transform.parent;
        while (current != null && current != stopParent)
        {
            current.gameObject.SetActive(true);
            current = current.parent;
        }
    }

    private static Button FindButton(string objectName)
    {
        GameObject go = FindSceneObject(objectName);
        return go == null ? null : go.GetComponent<Button>();
    }

    private static GameObject FindSceneObject(string objectName)
    {
        if (string.IsNullOrWhiteSpace(objectName))
            return null;

        GameObject activeObject = GameObject.Find(objectName);
        if (activeObject != null)
            return activeObject;

        Transform[] transforms = Resources.FindObjectsOfTypeAll<Transform>();
        foreach (Transform transform in transforms)
        {
            if (transform == null || transform.name != objectName)
                continue;

            GameObject go = transform.gameObject;
            if (go.scene.IsValid() && go.hideFlags == HideFlags.None)
                return go;
        }

        return null;
    }
}
