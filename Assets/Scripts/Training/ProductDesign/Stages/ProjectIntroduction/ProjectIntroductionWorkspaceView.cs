using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Binds project data to the three editable native panel layouts, without owning assessment state.</summary>
public class ProjectIntroductionWorkspaceView : MonoBehaviour
{
    public GameObject overviewRoot;
    public RectTransform overviewImageRegion;
    public TMP_Text overviewTitle;
    public TMP_Text overviewBody;
    public ScrollRect overviewTextScroll;
    public ProductDesignIllustrationView illustration;
    public GameObject questionRoot;
    public RectTransform questionImageRegion;
    public Image questionImage;
    public Button questionImageButton;
    public TMP_Text questionTitle;
    public TMP_Text questionBody;
    public ScrollRect questionScroll;
    public GameObject collectionRoot;
    public ScrollRect collectionScroll;
    public RectTransform collectionContent;
    public ProjectIntroductionCardView cardTemplate;

    private readonly List<ProjectIntroductionCardView> cards = new List<ProjectIntroductionCardView>();

    public sealed class Card
    {
        public string title;
        public string body;
        public string imageResourcePath;
        public Card(string title, string body, string path)
        {
            this.title = title;
            this.body = body;
            imageResourcePath = path;
        }
    }

    public void ShowOverview(string title, string body, string imageResourcePath)
    {
        SetMode(overviewRoot);
        overviewTitle.text = title;
        overviewBody.text = body;
        overviewImageRegion.gameObject.SetActive(illustration.Show(imageResourcePath, title));
        Refresh(overviewTextScroll);
    }

    public void ShowQuestion(string title, string body, string imageResourcePath, string imageTitle)
    {
        SetMode(questionRoot);
        questionTitle.text = title;
        questionBody.text = body;
        Sprite sprite = string.IsNullOrWhiteSpace(imageResourcePath) ? null : Resources.Load<Sprite>(imageResourcePath);
        questionImage.sprite = sprite;
        questionImageRegion.gameObject.SetActive(sprite != null);
        questionImageButton.onClick.RemoveAllListeners();
        questionImageButton.onClick.AddListener(() => illustration.Open(imageResourcePath,
            string.IsNullOrWhiteSpace(imageTitle) ? title : imageTitle));
        questionImageButton.interactable = sprite != null;
        Refresh(questionScroll);
    }

    public void ShowCards(List<Card> data)
    {
        SetMode(collectionRoot);
        for (int i = 0; i < data.Count; i++)
        {
            if (i >= cards.Count)
            {
                var row = Instantiate(cardTemplate, collectionContent);
                row.name = "IllustratedCard_" + (i + 1);
                cards.Add(row);
            }
            cards[i].gameObject.SetActive(true);
            cards[i].Bind(data[i].title, data[i].body, data[i].imageResourcePath, illustration);
        }
        for (int i = data.Count; i < cards.Count; i++) cards[i].gameObject.SetActive(false);
        Refresh(collectionScroll);
    }

    private void SetMode(GameObject active)
    {
        illustration.Close();
        overviewRoot.SetActive(active == overviewRoot);
        questionRoot.SetActive(active == questionRoot);
        collectionRoot.SetActive(active == collectionRoot);
    }

    private static void Refresh(ScrollRect scroll)
    {
        // Width must be assigned by parent layout before wrapped text reports a preferred height.
        Canvas.ForceUpdateCanvases();
        LayoutRebuilder.ForceRebuildLayoutImmediate((RectTransform)scroll.transform);
        LayoutRebuilder.ForceRebuildLayoutImmediate(scroll.content);
        Canvas.ForceUpdateCanvases();
        scroll.verticalNormalizedPosition = 1f;
    }

    private void OnDisable()
    {
        if (illustration != null) illustration.Close();
    }
}
