using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>A scene-authored, reusable illustrated row. Its layout remains editable in the Inspector.</summary>
public class ProjectIntroductionCardView : MonoBehaviour
{
    public TMP_Text titleText;
    public TMP_Text bodyText;
    public Image thumbnail;
    public Button imageButton;
    public RectTransform imageRegion;

    public void Bind(string title, string body, string resourcePath, ProductDesignIllustrationView viewer)
    {
        titleText.text = title;
        bodyText.text = body;
        Sprite sprite = string.IsNullOrWhiteSpace(resourcePath) ? null : Resources.Load<Sprite>(resourcePath);
        thumbnail.sprite = sprite;
        imageRegion.gameObject.SetActive(sprite != null);
        imageButton.onClick.RemoveAllListeners();
        imageButton.onClick.AddListener(() => viewer.Open(resourcePath, title));
        imageButton.interactable = sprite != null && viewer != null;
    }
}
