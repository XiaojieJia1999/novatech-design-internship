using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>Optional, replaceable illustrations in scene-authored UI; never owns assessment state.</summary>
public class ProductDesignIllustrationView : MonoBehaviour
{
    [Header("Inline illustration")]
    public GameObject inlineRoot;
    public Image previewImage;
    public Button enlargeButton;

    [Header("Image-only enlargement")]
    public RectTransform modalRoot;
    public Image enlargedImage;
    public TMP_Text imageTitleText;
    public Button closeButton;

    private Sprite currentSprite;
    private string currentTitle;
    private Button boundEnlarge;
    private Button boundClose;
    private GameObject previousSelection;
    private readonly Dictionary<Selectable, bool> backgroundInteraction = new Dictionary<Selectable, bool>();

    public bool IsOpen => modalRoot != null && modalRoot.gameObject.activeSelf;

    private void Awake() { BindButtons(); Close(); }
    private void OnDisable() => Close();
    private void OnDestroy()
    {
        Close();
        Bind(ref boundEnlarge, null, Open);
        Bind(ref boundClose, null, Close);
    }

    public bool Show(string resourcePath, string title)
    {
        BindButtons();
        Close();
        currentSprite = Load(resourcePath);
        currentTitle = title ?? string.Empty;
        SetImage(previewImage, currentSprite);
        if (enlargeButton != null) enlargeButton.gameObject.SetActive(currentSprite != null);
        if (inlineRoot != null) inlineRoot.SetActive(currentSprite != null);
        return currentSprite != null;
    }

    public void Clear() => Show(null, null);
    public void Open() => OpenSprite(currentSprite, currentTitle);

    /// <summary>Used by native thumbnail cards without replacing the main inline illustration.</summary>
    public bool Open(string resourcePath, string title) => OpenSprite(Load(resourcePath), title);

    private bool OpenSprite(Sprite sprite, string title)
    {
        BindButtons();
        if (sprite == null || modalRoot == null || enlargedImage == null) return false;
        Close();
        SetImage(enlargedImage, sprite);
        if (imageTitleText != null) imageTitleText.text = title ?? string.Empty;
        previousSelection = EventSystem.current != null ? EventSystem.current.currentSelectedGameObject : null;
        var canvas = modalRoot.GetComponentInParent<Canvas>();
        if (canvas != null)
        {
            foreach (var selectable in canvas.GetComponentsInChildren<Selectable>(true))
            {
                if (selectable.transform.IsChildOf(modalRoot)) continue;
                backgroundInteraction[selectable] = selectable.interactable;
                selectable.interactable = false;
            }
        }
        modalRoot.SetAsLastSibling();
        modalRoot.gameObject.SetActive(true);
        if (closeButton != null && EventSystem.current != null)
            EventSystem.current.SetSelectedGameObject(closeButton.gameObject);
        return true;
    }

    public void Close()
    {
        if (modalRoot != null) modalRoot.gameObject.SetActive(false);
        foreach (var entry in backgroundInteraction)
            if (entry.Key != null) entry.Key.interactable = entry.Value;
        backgroundInteraction.Clear();
        if (previousSelection != null && previousSelection.activeInHierarchy && EventSystem.current != null)
            EventSystem.current.SetSelectedGameObject(previousSelection);
        previousSelection = null;
    }

    private void BindButtons()
    {
        Bind(ref boundEnlarge, enlargeButton, Open);
        Bind(ref boundClose, closeButton, Close);
    }

    private static void Bind(ref Button previous, Button next, UnityAction action)
    {
        if (previous == next) return;
        if (previous != null) previous.onClick.RemoveListener(action);
        previous = next;
        if (previous != null) previous.onClick.AddListener(action);
    }

    private static Sprite Load(string path) => string.IsNullOrWhiteSpace(path) ? null : Resources.Load<Sprite>(path.Trim());
    private static void SetImage(Image image, Sprite sprite)
    {
        if (image == null) return;
        image.sprite = sprite;
        image.preserveAspect = true;
        image.raycastTarget = false;
        image.gameObject.SetActive(sprite != null);
    }
}
