using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class BadgeAchievementPopup : MonoBehaviour
{
    public const int PopupSortingOrder = 10000;

    private struct BadgeMessage
    {
        public string title;
        public string description;
        public Sprite icon;
    }

    [Header("UI References")]
    [SerializeField] private CanvasGroup canvasGroup;
    [SerializeField] private Image iconImage;
    [SerializeField] private TMP_Text titleText;
    [SerializeField] private TMP_Text descriptionText;
    [SerializeField] private Button closeButton;

    private readonly Queue<BadgeMessage> pendingMessages = new Queue<BadgeMessage>();
    private Coroutine autoCloseRoutine;
    private float currentDuration;
    private bool isShowing;

    private void Awake()
    {
        ConfigureTopLayer();

        if (closeButton != null)
            closeButton.onClick.AddListener(CloseCurrent);
    }

    public void Show(string title, string description, Sprite icon, float duration)
    {
        ConfigureTopLayer();

        pendingMessages.Enqueue(new BadgeMessage
        {
            title = title,
            description = description,
            icon = icon
        });

        currentDuration = duration;

        if (!isShowing)
            ShowNext();
    }

    public void CloseCurrent()
    {
        if (autoCloseRoutine != null)
        {
            StopCoroutine(autoCloseRoutine);
            autoCloseRoutine = null;
        }

        if (pendingMessages.Count > 0)
        {
            ShowNext();
            return;
        }

        HideImmediate();
    }

    private void ShowNext()
    {
        if (pendingMessages.Count == 0)
        {
            HideImmediate();
            return;
        }

        if (!gameObject.activeSelf)
            gameObject.SetActive(true);

        isShowing = true;

        var message = pendingMessages.Dequeue();
        if (titleText != null)
            titleText.text = message.title;
        if (descriptionText != null)
            descriptionText.text = message.description;
        if (iconImage != null)
        {
            iconImage.sprite = message.icon;
            iconImage.enabled = message.icon != null;
            iconImage.preserveAspect = true;
        }

        if (canvasGroup != null)
        {
            canvasGroup.alpha = 1f;
            canvasGroup.interactable = true;
            canvasGroup.blocksRaycasts = true;
        }

        if (autoCloseRoutine != null)
            StopCoroutine(autoCloseRoutine);
        autoCloseRoutine = StartCoroutine(AutoCloseAfterDelay(currentDuration));
    }

    private IEnumerator AutoCloseAfterDelay(float duration)
    {
        float elapsed = 0f;
        while (elapsed < duration)
        {
            if (!ConceptRoomPauseController.IsPauseActive)
                elapsed += Time.unscaledDeltaTime;
            yield return null;
        }

        autoCloseRoutine = null;
        CloseCurrent();
    }

    private void HideImmediate()
    {
        isShowing = false;

        if (canvasGroup != null)
        {
            canvasGroup.alpha = 1f;
            canvasGroup.interactable = true;
            canvasGroup.blocksRaycasts = true;
        }

        if (gameObject.activeSelf)
            gameObject.SetActive(false);
    }

    private void ConfigureTopLayer()
    {
        var popupCanvas = GetComponent<Canvas>();
        if (popupCanvas == null)
            popupCanvas = gameObject.AddComponent<Canvas>();

        popupCanvas.overrideSorting = true;
        popupCanvas.sortingOrder = CalculatePopupSortingOrder();

        if (GetComponent<GraphicRaycaster>() == null)
            gameObject.AddComponent<GraphicRaycaster>();

        transform.SetAsLastSibling();
    }

    private int CalculatePopupSortingOrder()
    {
        var highestSortingOrder = 0;
        foreach (Canvas canvas in Resources.FindObjectsOfTypeAll<Canvas>())
        {
            if (canvas == null || canvas.transform == transform)
                continue;

            if (!canvas.isActiveAndEnabled)
                continue;

            highestSortingOrder = Mathf.Max(highestSortingOrder, canvas.sortingOrder);
        }

        int desiredOrder = highestSortingOrder >= short.MaxValue - 100
            ? short.MaxValue
            : highestSortingOrder + 100;
        int maximumOrder = ConceptRoomPauseController.IsPauseActive
            ? short.MaxValue - 1
            : short.MaxValue;
        return Mathf.Clamp(Mathf.Max(PopupSortingOrder, desiredOrder), short.MinValue, maximumOrder);
    }

    public static BadgeAchievementPopup CreateDefault(Canvas canvas)
    {
        var root = new GameObject("BadgeAchievementPopup", typeof(RectTransform), typeof(CanvasGroup), typeof(Canvas), typeof(GraphicRaycaster), typeof(Image), typeof(BadgeAchievementPopup));
        root.transform.SetParent(canvas.transform, false);

        var rect = (RectTransform)root.transform;
        rect.anchorMin = new Vector2(0.5f, 1f);
        rect.anchorMax = new Vector2(0.5f, 1f);
        rect.pivot = new Vector2(0.5f, 1f);
        rect.anchoredPosition = new Vector2(0f, -72f);
        rect.sizeDelta = new Vector2(460f, 156f);

        var background = root.GetComponent<Image>();
        background.color = new Color(0.08f, 0.11f, 0.14f, 0.94f);

        var popupCanvas = root.GetComponent<Canvas>();
        popupCanvas.overrideSorting = true;
        popupCanvas.sortingOrder = PopupSortingOrder;

        var popup = root.GetComponent<BadgeAchievementPopup>();
        popup.canvasGroup = root.GetComponent<CanvasGroup>();
        popup.iconImage = CreateImage("Icon", rect, new Vector2(28f, -32f), new Vector2(92f, 92f), Color.white);
        popup.titleText = CreateText("Title", rect, new Vector2(140f, -24f), new Vector2(260f, 36f), 24f, FontStyles.Bold, TextAlignmentOptions.Left);
        popup.descriptionText = CreateText("Description", rect, new Vector2(140f, -64f), new Vector2(280f, 70f), 16f, FontStyles.Normal, TextAlignmentOptions.TopLeft);
        popup.closeButton = CreateCloseButton(rect);
        popup.HideImmediate();
        return popup;
    }

    private static Image CreateImage(string name, RectTransform parent, Vector2 position, Vector2 size, Color color)
    {
        var child = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        child.transform.SetParent(parent, false);
        var rect = (RectTransform)child.transform;
        rect.anchorMin = new Vector2(0f, 1f);
        rect.anchorMax = new Vector2(0f, 1f);
        rect.pivot = new Vector2(0f, 1f);
        rect.anchoredPosition = position;
        rect.sizeDelta = size;

        var image = child.GetComponent<Image>();
        image.color = color;
        return image;
    }

    private static TMP_Text CreateText(string name, RectTransform parent, Vector2 position, Vector2 size, float fontSize, FontStyles style, TextAlignmentOptions alignment)
    {
        var child = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
        child.transform.SetParent(parent, false);
        var rect = (RectTransform)child.transform;
        rect.anchorMin = new Vector2(0f, 1f);
        rect.anchorMax = new Vector2(0f, 1f);
        rect.pivot = new Vector2(0f, 1f);
        rect.anchoredPosition = position;
        rect.sizeDelta = size;

        var text = child.GetComponent<TextMeshProUGUI>();
        text.color = Color.white;
        text.fontSize = fontSize;
        text.fontStyle = style;
        text.alignment = alignment;
        text.textWrappingMode = TextWrappingModes.Normal;
        text.raycastTarget = false;
        return text;
    }

    private static Button CreateCloseButton(RectTransform parent)
    {
        var child = new GameObject("CloseButton", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Button));
        child.transform.SetParent(parent, false);
        var rect = (RectTransform)child.transform;
        rect.anchorMin = new Vector2(1f, 1f);
        rect.anchorMax = new Vector2(1f, 1f);
        rect.pivot = new Vector2(1f, 1f);
        rect.anchoredPosition = new Vector2(-16f, -16f);
        rect.sizeDelta = new Vector2(34f, 34f);

        var image = child.GetComponent<Image>();
        image.color = new Color(1f, 1f, 1f, 0.16f);

        var text = CreateText("Label", rect, Vector2.zero, new Vector2(34f, 34f), 20f, FontStyles.Bold, TextAlignmentOptions.Center);
        text.text = "X";

        return child.GetComponent<Button>();
    }
}
