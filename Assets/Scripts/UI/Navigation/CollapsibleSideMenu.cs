using UnityEngine;
using UnityEngine.UI;

public sealed class CollapsibleSideMenu : MonoBehaviour
{
    [SerializeField] GameObject[] menuObjects = new GameObject[0];
    [SerializeField] RectTransform toggleRect;
    [SerializeField] Image toggleImage;
    [SerializeField] Image toggleHoverBorderImage;
    [SerializeField] Sprite closedToggleSprite;
    [SerializeField] Sprite openToggleSprite;
    [SerializeField] Sprite closedToggleHoverBorderSprite;
    [SerializeField] Sprite openToggleHoverBorderSprite;
    [SerializeField] Vector2 closedTogglePosition = new Vector2(-934f, 0f);
    [SerializeField] Vector2 openTogglePosition = new Vector2(-695f, 0f);
    [SerializeField] bool startOpen;

    Button toggleButton;
    bool isOpen;

    void Awake()
    {
        toggleButton = GetComponent<Button>();
        if (toggleButton != null)
            toggleButton.onClick.AddListener(Toggle);

        SetOpen(startOpen);
    }

    void OnDestroy()
    {
        if (toggleButton != null)
            toggleButton.onClick.RemoveListener(Toggle);
    }

    public void Toggle()
    {
        SetOpen(!isOpen);
    }

    public void SetOpen(bool open)
    {
        isOpen = open;

        foreach (var menuObject in menuObjects)
        {
            if (menuObject != null)
                menuObject.SetActive(open);
        }

        if (toggleRect != null)
            toggleRect.anchoredPosition = open ? openTogglePosition : closedTogglePosition;

        if (toggleImage != null)
            toggleImage.sprite = open && openToggleSprite != null ? openToggleSprite : closedToggleSprite;

        if (toggleHoverBorderImage != null)
            toggleHoverBorderImage.sprite = open && openToggleHoverBorderSprite != null ? openToggleHoverBorderSprite : closedToggleHoverBorderSprite;
    }
}
