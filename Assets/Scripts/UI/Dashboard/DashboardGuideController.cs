using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Yarn.Unity;

public class DashboardGuideController : MonoBehaviour
{
    public static DashboardGuideController Instance { get; private set; }

    [Header("Guide Root")]
    public GameObject overlayRoot;
    public CanvasGroup overlayCanvasGroup;
    public RectTransform overlayRect;
    public GameObject interactionBlocker;
    public GameObject dashboardRoot;
    public GameObject conceptMasteryPanelRoot;
    public GameObject settingsPanelRoot;
    public CollapsibleSideMenu sideMenu;

    [Header("Dim Overlay")]
    public RectTransform dimTop;
    public RectTransform dimBottom;
    public RectTransform dimLeft;
    public RectTransform dimRight;

    [Header("Highlight Border")]
    public RectTransform highlightTop;
    public RectTransform highlightBottom;
    public RectTransform highlightLeft;
    public RectTransform highlightRight;
    public float highlightPadding = 8f;
    public float highlightThickness = 4f;

    [Header("Callout")]
    public RectTransform calloutPanel;
    public TMP_Text titleText;
    public TMP_Text bodyText;
    public TMP_Text stepCounterText;
    public Button nextButton;
    public TMP_Text nextButtonText;
    public Button backButton;
    public Button skipButton;

    [Header("Behaviour")]
    public bool restorePanelVisibilityOnComplete = true;
    public bool keepDashboardOpenAfterGuide = true;
    public bool startWithSideMenuClosed = true;
    public bool playOnlyOnce = false;
    public string playedKey = "DashboardGuidePlayed";

    [Header("Steps")]
    public List<DashboardGuideStep> steps = new List<DashboardGuideStep>();

    private int currentStepIndex;
    private bool isRunning;
    private bool dashboardWasActive;
    private bool scorePanelWasActive;
    private bool learningDetailsPanelWasActive;
    private bool conceptMasteryPanelWasActive;
    private Button activeClickTarget;

    private void Awake()
    {
        if (Instance == null)
            Instance = this;
        else if (Instance != this)
            return;

        ResolveReferences();
        EnsureOverlayCanvasPriority();
        BindButtons();
        SetOverlayVisible(false);
    }

    private void OnDestroy()
    {
        if (Instance == this)
            Instance = null;
    }

    private void LateUpdate()
    {
        if (isRunning)
            UpdateHighlight();
    }

    [YarnCommand("ShowDashboardGuide")]
    public static IEnumerator ShowDashboardGuideCommand()
    {
        if (Instance == null || GameSaveService.ShouldSuppressStartupTutorials)
            yield break;

        yield return Instance.PlayGuideRoutine();
    }

    public void ShowGuide()
    {
        if (!isRunning && !GameSaveService.ShouldSuppressStartupTutorials)
            StartCoroutine(PlayGuideRoutine());
    }

    public IEnumerator PlayGuideRoutine()
    {
        if (GameSaveService.ShouldSuppressStartupTutorials)
            yield break;

        if (steps == null || steps.Count == 0)
            yield break;

        if (playOnlyOnce && PlayerPrefs.GetInt(playedKey, 0) == 1)
            yield break;

        ResolveReferences();
        CapturePanelState();
        if (startWithSideMenuClosed && sideMenu != null)
            sideMenu.SetOpen(false);

        currentStepIndex = 0;
        isRunning = true;
        SetOverlayVisible(true);
        ApplyCurrentStep();

        while (isRunning)
            yield return null;

        if (restorePanelVisibilityOnComplete)
            RestorePanelState();

        RestoreDashboardState();
        CloseDialogueHistoryPanel();
        SetSettingsPanelVisible(false);

        SetOverlayVisible(false);

        if (playOnlyOnce)
        {
            PlayerPrefs.SetInt(playedKey, 1);
            PlayerPrefs.Save();
        }
    }

    public void NextStep()
    {
        if (!isRunning)
            return;

        if (currentStepIndex >= steps.Count - 1)
        {
            CompleteGuide();
            return;
        }

        currentStepIndex++;
        ApplyCurrentStep();
    }

    public void PreviousStep()
    {
        if (!isRunning || currentStepIndex <= 0)
            return;

        currentStepIndex--;
        ApplyCurrentStep();
    }

    public void SkipGuide()
    {
        if (isRunning)
            CompleteGuide();
    }

    private void CompleteGuide()
    {
        UnbindActiveClickTarget();
        isRunning = false;
    }

    private void ApplyCurrentStep()
    {
        UnbindActiveClickTarget();

        DashboardGuideStep step = steps[Mathf.Clamp(currentStepIndex, 0, steps.Count - 1)];

        SetDashboardVisible(step.showDashboard);

        if (titleText != null)
            titleText.text = step.title;
        if (bodyText != null)
            bodyText.text = step.body;
        if (stepCounterText != null)
            stepCounterText.text = $"{currentStepIndex + 1} / {steps.Count}";
        if (nextButtonText != null)
            nextButtonText.text = step.waitForTargetClick ? "Click Highlighted Area" : currentStepIndex >= steps.Count - 1 ? "Done" : "Next";
        if (nextButton != null)
            nextButton.interactable = !step.waitForTargetClick;
        if (backButton != null)
            backButton.interactable = currentStepIndex > 0;

        if (GameManager.Instance != null)
        {
            GameManager.Instance.SetScorePanelVisible(step.showScorePanel);
            GameManager.Instance.SetLearningDetailsPanelVisible(step.showLearningDetailsPanel);
        }
        SetConceptMasteryPanelVisible(step.showConceptMasteryPanel);

        if (step.closeDialogueHistoryPanel)
            CloseDialogueHistoryPanel();
        if (step.closeSettingsPanel)
            SetSettingsPanelVisible(false);

        SetSettingsPanelVisible(step.showSettingsPanel);
        SetDialogueHistoryPanelVisible(step.showDialogueHistoryPanel);

        if (step.waitForTargetClick)
            BindStepClickTarget(step);

        Canvas.ForceUpdateCanvases();
        UpdateHighlight();
    }

    private void UpdateHighlight()
    {
        if (overlayRect == null)
            return;

        DashboardGuideStep step = steps[Mathf.Clamp(currentStepIndex, 0, steps.Count - 1)];
        Rect targetRect = GetTargetRect(GetStepTarget(step));
        Rect overlayBounds = overlayRect.rect;

        float minX = Mathf.Clamp(targetRect.xMin - highlightPadding, overlayBounds.xMin, overlayBounds.xMax);
        float maxX = Mathf.Clamp(targetRect.xMax + highlightPadding, overlayBounds.xMin, overlayBounds.xMax);
        float minY = Mathf.Clamp(targetRect.yMin - highlightPadding, overlayBounds.yMin, overlayBounds.yMax);
        float maxY = Mathf.Clamp(targetRect.yMax + highlightPadding, overlayBounds.yMin, overlayBounds.yMax);

        SetChildRect(dimTop, overlayBounds.xMin, maxY, overlayBounds.xMax, overlayBounds.yMax);
        SetChildRect(dimBottom, overlayBounds.xMin, overlayBounds.yMin, overlayBounds.xMax, minY);
        SetChildRect(dimLeft, overlayBounds.xMin, minY, minX, maxY);
        SetChildRect(dimRight, maxX, minY, overlayBounds.xMax, maxY);

        float t = highlightThickness;
        SetChildRect(highlightTop, minX - t, maxY, maxX + t, maxY + t);
        SetChildRect(highlightBottom, minX - t, minY - t, maxX + t, minY);
        SetChildRect(highlightLeft, minX - t, minY, minX, maxY);
        SetChildRect(highlightRight, maxX, minY, maxX + t, maxY);

        PositionCallout(new Rect(minX, minY, maxX - minX, maxY - minY), overlayBounds);
    }

    private Rect GetTargetRect(RectTransform target)
    {
        if (target == null || !target.gameObject.activeInHierarchy)
            return new Rect(overlayRect.rect.center - new Vector2(180f, 120f), new Vector2(360f, 240f));

        Vector3[] worldCorners = new Vector3[4];
        target.GetWorldCorners(worldCorners);

        Vector3 first = overlayRect.InverseTransformPoint(worldCorners[0]);
        float minX = first.x;
        float maxX = first.x;
        float minY = first.y;
        float maxY = first.y;

        for (int i = 1; i < worldCorners.Length; i++)
        {
            Vector3 local = overlayRect.InverseTransformPoint(worldCorners[i]);
            minX = Mathf.Min(minX, local.x);
            maxX = Mathf.Max(maxX, local.x);
            minY = Mathf.Min(minY, local.y);
            maxY = Mathf.Max(maxY, local.y);
        }

        return Rect.MinMaxRect(minX, minY, maxX, maxY);
    }

    private void PositionCallout(Rect targetRect, Rect overlayBounds)
    {
        if (calloutPanel == null)
            return;

        Vector2 size = calloutPanel.rect.size;
        if (size.x <= 0f)
            size.x = 480f;
        if (size.y <= 0f)
            size.y = 250f;

        float margin = 24f;
        float gap = 28f;
        float minX = overlayBounds.xMin + margin;
        float maxX = overlayBounds.xMax - margin - size.x;
        float minY = overlayBounds.yMin + margin;
        float maxY = overlayBounds.yMax - margin - size.y;
        Rect paddedTarget = ExpandRect(targetRect, gap);

        Rect[] candidates =
        {
            new Rect(targetRect.xMax + gap, Mathf.Clamp(targetRect.center.y - size.y * 0.5f, minY, maxY), size.x, size.y),
            new Rect(targetRect.xMin - size.x - gap, Mathf.Clamp(targetRect.center.y - size.y * 0.5f, minY, maxY), size.x, size.y),
            new Rect(Mathf.Clamp(targetRect.center.x - size.x * 0.5f, minX, maxX), targetRect.yMin - size.y - gap, size.x, size.y),
            new Rect(Mathf.Clamp(targetRect.center.x - size.x * 0.5f, minX, maxX), targetRect.yMax + gap, size.x, size.y),
            new Rect(minX, maxY, size.x, size.y),
            new Rect(maxX, maxY, size.x, size.y),
            new Rect(minX, minY, size.x, size.y),
            new Rect(maxX, minY, size.x, size.y)
        };

        Rect best = ClampRectToBounds(candidates[0], overlayBounds, margin);
        float bestScore = float.MaxValue;
        foreach (Rect candidate in candidates)
        {
            Rect clamped = ClampRectToBounds(candidate, overlayBounds, margin);
            float overlapPenalty = OverlapArea(clamped, paddedTarget) * 1000f;
            float distancePenalty = Vector2.Distance(clamped.center, targetRect.center);
            float score = overlapPenalty + distancePenalty;
            if (score < bestScore)
            {
                bestScore = score;
                best = clamped;
            }
        }

        SetChildRect(calloutPanel, best.xMin, best.yMin, best.xMax, best.yMax);
    }

    private Rect ExpandRect(Rect rect, float amount)
    {
        return new Rect(rect.xMin - amount, rect.yMin - amount, rect.width + amount * 2f, rect.height + amount * 2f);
    }

    private Rect ClampRectToBounds(Rect rect, Rect bounds, float margin)
    {
        float width = rect.width;
        float height = rect.height;
        float minX = bounds.xMin + margin;
        float maxX = bounds.xMax - margin - width;
        float minY = bounds.yMin + margin;
        float maxY = bounds.yMax - margin - height;

        if (maxX < minX)
            maxX = minX;
        if (maxY < minY)
            maxY = minY;

        return new Rect(
            Mathf.Clamp(rect.xMin, minX, maxX),
            Mathf.Clamp(rect.yMin, minY, maxY),
            width,
            height);
    }

    private float OverlapArea(Rect a, Rect b)
    {
        if (!a.Overlaps(b))
            return 0f;

        float x = Mathf.Min(a.xMax, b.xMax) - Mathf.Max(a.xMin, b.xMin);
        float y = Mathf.Min(a.yMax, b.yMax) - Mathf.Max(a.yMin, b.yMin);
        return Mathf.Max(0f, x) * Mathf.Max(0f, y);
    }

    private void SetChildRect(RectTransform rect, float xMin, float yMin, float xMax, float yMax)
    {
        if (rect == null || overlayRect == null)
            return;

        Rect parent = overlayRect.rect;
        float width = Mathf.Max(0f, xMax - xMin);
        float height = Mathf.Max(0f, yMax - yMin);

        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.zero;
        rect.pivot = Vector2.zero;
        rect.anchoredPosition = new Vector2(xMin - parent.xMin, yMin - parent.yMin);
        rect.sizeDelta = new Vector2(width, height);
    }

    private void CapturePanelState()
    {
        if (dashboardRoot != null)
            dashboardWasActive = dashboardRoot.activeSelf;

        if (GameManager.Instance == null)
            return;

        scorePanelWasActive = GameManager.Instance.scorePanelRoot != null
            && GameManager.Instance.scorePanelRoot.activeSelf;
        learningDetailsPanelWasActive = GameManager.Instance.learningDetailsPanel != null
            && GameManager.Instance.learningDetailsPanel.activeSelf;
        conceptMasteryPanelWasActive = conceptMasteryPanelRoot != null
            && conceptMasteryPanelRoot.activeSelf;
    }

    private void RestorePanelState()
    {
        if (GameManager.Instance == null)
            return;

        GameManager.Instance.SetScorePanelVisible(scorePanelWasActive);
        GameManager.Instance.SetLearningDetailsPanelVisible(learningDetailsPanelWasActive);
        SetConceptMasteryPanelVisible(conceptMasteryPanelWasActive);
    }

    private void EnsureDashboardVisible()
    {
        SetDashboardVisible(true);
    }

    private void SetDashboardVisible(bool visible)
    {
        if (dashboardRoot != null && dashboardRoot.activeSelf != visible)
            dashboardRoot.SetActive(visible);
    }

    private void RestoreDashboardState()
    {
        if (dashboardRoot == null)
            return;

        if (keepDashboardOpenAfterGuide)
            dashboardRoot.SetActive(true);
        else
            dashboardRoot.SetActive(dashboardWasActive);
    }

    private void ResolveReferences()
    {
        if (overlayRoot == null)
            overlayRoot = gameObject;
        if (interactionBlocker == null && overlayRoot != null)
        {
            Transform blocker = overlayRoot.transform.Find("InteractionBlocker");
            if (blocker != null)
                interactionBlocker = blocker.gameObject;
        }
        if (overlayCanvasGroup == null && overlayRoot != null)
            overlayCanvasGroup = overlayRoot.GetComponent<CanvasGroup>();
        if (overlayRect == null && overlayRoot != null)
            overlayRect = overlayRoot.GetComponent<RectTransform>();
        if (dashboardRoot == null)
        {
            GameObject dashboardObject = GameObject.Find("Dashboard");
            if (dashboardObject != null)
                dashboardRoot = dashboardObject;
        }
        if (conceptMasteryPanelRoot == null)
        {
            GameObject conceptMasteryObject = GameObject.Find("ConceptMasteryPanel");
            if (conceptMasteryObject != null)
                conceptMasteryPanelRoot = conceptMasteryObject;
        }
        if (settingsPanelRoot == null)
        {
            GameObject settingsObject = GameObject.Find("AudioSettingsWindow");
            if (settingsObject != null)
                settingsPanelRoot = settingsObject;
        }
        if (sideMenu == null)
            sideMenu = FindFirstObjectByType<CollapsibleSideMenu>(FindObjectsInactive.Include);
    }

    private void BindButtons()
    {
        if (nextButton != null)
        {
            nextButton.onClick.RemoveListener(NextStep);
            nextButton.onClick.AddListener(NextStep);
        }

        if (backButton != null)
        {
            backButton.onClick.RemoveListener(PreviousStep);
            backButton.onClick.AddListener(PreviousStep);
        }

        if (skipButton != null)
        {
            skipButton.onClick.RemoveListener(SkipGuide);
            skipButton.onClick.AddListener(SkipGuide);
        }
    }

    private void BindStepClickTarget(DashboardGuideStep step)
    {
        Button button = step.clickTarget;
        RectTransform stepTarget = GetStepTarget(step);
        if (button == null && stepTarget != null)
            button = stepTarget.GetComponent<Button>();

        if (button == null)
        {
            if (nextButton != null)
                nextButton.interactable = true;
            return;
        }

        activeClickTarget = button;
        activeClickTarget.onClick.RemoveListener(OnHighlightedTargetClicked);
        activeClickTarget.onClick.AddListener(OnHighlightedTargetClicked);
    }

    private void OnHighlightedTargetClicked()
    {
        StartCoroutine(AdvanceAfterTargetClick());
    }

    private IEnumerator AdvanceAfterTargetClick()
    {
        yield return null;

        if (isRunning)
            NextStep();
    }

    private void UnbindActiveClickTarget()
    {
        if (activeClickTarget == null)
            return;

        activeClickTarget.onClick.RemoveListener(OnHighlightedTargetClicked);
        activeClickTarget = null;
    }

    private RectTransform GetStepTarget(DashboardGuideStep step)
    {
        if (step.target != null && step.target.gameObject.activeInHierarchy)
            return step.target;

        if (!string.IsNullOrWhiteSpace(step.dynamicTargetName))
        {
            GameObject dynamicTarget = FindActiveObjectByNameOrPath(step.dynamicTargetName);
            if (dynamicTarget != null)
                return dynamicTarget.GetComponent<RectTransform>();
        }

        return step.target;
    }

    private GameObject FindActiveObjectByNameOrPath(string objectNameOrPath)
    {
        foreach (GameObject candidate in Resources.FindObjectsOfTypeAll<GameObject>())
        {
            if (!candidate.scene.IsValid() || candidate.hideFlags != HideFlags.None)
                continue;
            if (!candidate.activeInHierarchy)
                continue;

            if (string.Equals(candidate.name, objectNameOrPath, System.StringComparison.Ordinal)
                || GetHierarchyPath(candidate.transform).EndsWith(objectNameOrPath, System.StringComparison.Ordinal))
                return candidate;
        }

        return null;
    }

    private string GetHierarchyPath(Transform transform)
    {
        string path = transform.name;
        Transform current = transform.parent;
        while (current != null)
        {
            path = current.name + "/" + path;
            current = current.parent;
        }

        return path;
    }

    private void CloseDialogueHistoryPanel()
    {
        if (DialogueHistoryManager.Instance != null)
            DialogueHistoryManager.Instance.CloseHistory();
    }

    private void SetDialogueHistoryPanelVisible(bool visible)
    {
        if (DialogueHistoryManager.Instance == null)
            return;

        if (visible)
            DialogueHistoryManager.Instance.OpenHistory();
        else
            DialogueHistoryManager.Instance.CloseHistory();
    }

    private void SetConceptMasteryPanelVisible(bool visible)
    {
        if (conceptMasteryPanelRoot == null)
            return;

        conceptMasteryPanelRoot.SetActive(visible);
        if (visible)
            conceptMasteryPanelRoot.transform.SetAsLastSibling();
    }

    private void SetSettingsPanelVisible(bool visible)
    {
        if (settingsPanelRoot != null)
            settingsPanelRoot.SetActive(visible);
    }

    private void SetOverlayVisible(bool visible)
    {
        if (overlayRoot != null)
        {
            overlayRoot.SetActive(visible);
            if (visible)
            {
                EnsureOverlayCanvasPriority();
                overlayRoot.transform.SetAsLastSibling();
            }
        }

        if (interactionBlocker != null)
            interactionBlocker.SetActive(false);

        if (overlayCanvasGroup != null)
        {
            overlayCanvasGroup.alpha = visible ? 1f : 0f;
            overlayCanvasGroup.interactable = visible;
            overlayCanvasGroup.blocksRaycasts = visible;
        }
    }

    private void EnsureOverlayCanvasPriority()
    {
        if (overlayRoot == null)
            return;

        Canvas overlayCanvas = overlayRoot.GetComponent<Canvas>();
        if (overlayCanvas == null)
            overlayCanvas = overlayRoot.AddComponent<Canvas>();

        overlayCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
        overlayCanvas.overrideSorting = true;
        overlayCanvas.sortingOrder = 30000;

        if (overlayRoot.GetComponent<GraphicRaycaster>() == null)
            overlayRoot.AddComponent<GraphicRaycaster>();
    }
}

[System.Serializable]
public class DashboardGuideStep
{
    public RectTransform target;
    public Button clickTarget;
    public string dynamicTargetName;
    public string title;
    [TextArea(3, 6)]
    public string body;
    public bool showDashboard = true;
    public bool showScorePanel;
    public bool showLearningDetailsPanel;
    public bool showConceptMasteryPanel;
    public bool showSettingsPanel;
    public bool showDialogueHistoryPanel;
    public bool closeDialogueHistoryPanel;
    public bool closeSettingsPanel;
    public bool waitForTargetClick;
}
