using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// UI ordering mini-game. Cards are generated from SequenceTaskData and can be
/// reordered by dragging or by using up/down buttons on each card.
/// </summary>
public class SequenceMinigameController : MonoBehaviour
{
    [Header("List")]
    public RectTransform cardContainer;
    public float cardHeight = 96f;
    public float cardSpacing = 8f;

    [Header("UI")]
    public TMP_Text instructionText;
    public TMP_Text feedbackText;
    public Button submitButton;
    public TMP_Text attemptsText;

    public bool IsFinished { get; private set; }

    private SequenceTaskData taskData;
    private string roomId;
    private MiniGameResult result;
    private readonly List<SequenceCardView> cardViews = new List<SequenceCardView>();
    private readonly List<SequenceCard> displayCards = new List<SequenceCard>();

    public void StartMiniGame(SequenceTaskData data, string roomId)
    {
        taskData = data;
        this.roomId = roomId;
        result = TrainingDataLoader.Instance.GetOrCreateResult(roomId, data.taskId);

        IsFinished = false;

        if (!result.CanAttempt())
        {
            IsFinished = true;
            return;
        }

        ApplySharedStyle();
        SetFeedback(string.Empty);
        PrepareCardDisplayOrder();
        SpawnCards();
        RefreshUI();

        if (submitButton != null)
        {
            submitButton.onClick.RemoveAllListeners();
            submitButton.onClick.AddListener(OnSubmit);
            submitButton.gameObject.SetActive(true);
        }
    }

    private void SpawnCards()
    {
        foreach (var view in cardViews)
            if (view != null) Destroy(view.gameObject);
        cardViews.Clear();

        if (taskData == null || taskData.cards == null || cardContainer == null) return;

        if (displayCards.Count == 0)
            PrepareCardDisplayOrder();

        float totalHeight = displayCards.Count * cardHeight + Mathf.Max(0, displayCards.Count - 1) * cardSpacing;
        cardContainer.sizeDelta = new Vector2(cardContainer.sizeDelta.x, totalHeight);

        for (int i = 0; i < displayCards.Count; i++)
        {
            SequenceCard card = displayCards[i];
            if (card == null)
                continue;

            var go = new GameObject(card.cardId, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(cardContainer, false);

            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0, 1);
            rt.anchorMax = new Vector2(1, 1);
            rt.pivot = new Vector2(0.5f, 1);
            rt.sizeDelta = new Vector2(-20f, cardHeight);

            var view = go.AddComponent<SequenceCardView>();
            view.Init(card, this);
            cardViews.Add(view);
        }

        LayoutCards();
    }

    private void PrepareCardDisplayOrder()
    {
        displayCards.Clear();
        if (taskData?.cards == null)
            return;

        displayCards.AddRange(TrainingDisplayRandomizer.ShuffledCopy(taskData.cards));

        if (displayCards.Count > 1 && IsCorrectDisplayOrder(displayCards))
        {
            SequenceCard first = displayCards[0];
            displayCards.RemoveAt(0);
            displayCards.Add(first);
        }
    }

    private static bool IsCorrectDisplayOrder(List<SequenceCard> cards)
    {
        if (cards == null || cards.Count == 0)
            return false;

        for (int i = 0; i < cards.Count; i++)
        {
            if (cards[i] == null || cards[i].correctIndex != i)
                return false;
        }

        return true;
    }

    private void ApplySharedStyle()
    {
        RectTransform panel = instructionText != null
            ? instructionText.transform.parent as RectTransform
            : transform as RectTransform;

        ProductDesignMiniGameUi.ApplyPanelStyle(panel);
        ProductDesignMiniGameUi.ApplyHeaderRegionStyles(panel, instructionText, feedbackText, attemptsText);
        ProductDesignMiniGameUi.ApplyCommandButtonStyle(submitButton);
        ProductDesignMiniGameUi.ApplyInstructionRegionStyle(instructionText);
        ProductDesignMiniGameUi.ApplyFeedbackRegionStyle(feedbackText);
        ProductDesignMiniGameUi.ApplyScrollRegionStyle(cardContainer);
    }

    public void MoveCard(SequenceCardView view, int direction)
    {
        int index = cardViews.IndexOf(view);
        int nextIndex = Mathf.Clamp(index + direction, 0, cardViews.Count - 1);
        if (index < 0 || index == nextIndex) return;

        cardViews.RemoveAt(index);
        cardViews.Insert(nextIndex, view);
        LayoutCards();
    }

    public void PlaceCardByScreenPosition(SequenceCardView view, Vector2 screenPosition)
    {
        if (cardContainer == null || view == null) return;

        RectTransformUtility.ScreenPointToLocalPointInRectangle(
            cardContainer, screenPosition, null, out var localPoint);

        float yFromTop = -localPoint.y;
        int nextIndex = Mathf.Clamp(
            Mathf.RoundToInt(yFromTop / Mathf.Max(1f, cardHeight + cardSpacing)),
            0,
            cardViews.Count - 1);

        cardViews.Remove(view);
        cardViews.Insert(nextIndex, view);
        LayoutCards();
    }

    private void LayoutCards()
    {
        for (int i = 0; i < cardViews.Count; i++)
        {
            var rt = cardViews[i].GetComponent<RectTransform>();
            rt.anchoredPosition = new Vector2(0, -(i * (cardHeight + cardSpacing)));
            rt.SetSiblingIndex(i);
            cardViews[i].SetPositionLabel(i + 1);
        }
    }

    private void OnSubmit()
    {
        if (result == null || !result.CanAttempt()) return;

        bool passed = true;
        var feedbackLines = new List<string>();

        for (int i = 0; i < cardViews.Count; i++)
        {
            bool correct = cardViews[i].Data.correctIndex == i;
            cardViews[i].SetValidationState(correct);
            if (!correct)
            {
                passed = false;
                if (!string.IsNullOrEmpty(cardViews[i].Data.wrongPosFeedback))
                    feedbackLines.Add(cardViews[i].Data.wrongPosFeedback);
            }
        }

        TrainingDataLoader.Instance.RecordSubmission(roomId, taskData.taskId, passed);
        result = TrainingDataLoader.Instance.GetOrCreateResult(roomId, taskData.taskId);

        if (passed)
        {
            SetFeedback($"Correct sequence. The order is coherent. (+{result.ScoreForCurrentPass():0.##} pts)");
            StartCoroutine(FinishAfterDelay(1.5f));
        }
        else
        {
            AttemptsHeartDisplay.PlayLostAttemptSound(attemptsText);
            int remaining = MiniGameResult.MaxAttempts - result.attempts;
            if (remaining <= 0)
            {
                SetFeedback("No attempts remaining. Moving on.");
                StartCoroutine(FinishAfterDelay(2f));
            }
            else
            {
                string hint = feedbackLines.Count > 0
                    ? string.Join("\n", feedbackLines)
                    : "Some steps are out of order. Try again.";
                SetFeedback(hint);
            }
        }

        RefreshUI();
    }

    private IEnumerator FinishAfterDelay(float seconds)
    {
        if (submitButton != null) submitButton.interactable = false;
        yield return new WaitForSeconds(seconds);
        IsFinished = true;
    }

    private void RefreshUI()
    {
        if (instructionText != null && taskData != null)
        {
            int itemCount = taskData.cards != null ? taskData.cards.Count : 0;
            string itemLabel = itemCount == 1 ? "item" : "items";
            instructionText.text =
                $"{taskData.instruction}\n\n" +
                $"There are {itemCount} {itemLabel} to order. Drag cards to reorder them, or use the up/down buttons on each card. Put the first correct step at the top, then click Submit to check the sequence.";
        }

        if (attemptsText != null && result != null)
            AttemptsHeartDisplay.SetAttempts(attemptsText, result.LostAttemptsForDisplay, MiniGameResult.MaxAttempts);

        if (submitButton != null)
            submitButton.interactable = result != null && result.CanAttempt();
    }

    private void SetFeedback(string message)
    {
        ProductDesignMiniGameUi.SetFeedbackMessage(feedbackText, message);
    }
}

public class SequenceCardView : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler
{
    public SequenceCard Data { get; private set; }

    private SequenceMinigameController controller;
    private Image background;
    private TMP_Text positionLabel;
    private TMP_Text titleLabel;

    public void Init(SequenceCard data, SequenceMinigameController controller)
    {
        Data = data;
        this.controller = controller;

        background = GetComponent<Image>();
        ProductDesignMiniGameUi.ApplyRaisedSurface(gameObject);

        BuildLayout();
    }

    public void SetPositionLabel(int position)
    {
        if (positionLabel != null) positionLabel.text = position.ToString();
    }

    public void SetValidationState(bool correct)
    {
        if (background == null) return;
        background.color = correct
            ? ProductDesignMiniGameUi.GetSuccessColor(transform)
            : ProductDesignMiniGameUi.GetDangerColor(transform);
    }

    public void OnBeginDrag(PointerEventData eventData)
    {
        if (background != null) background.color = ProductDesignMiniGameUi.GetSurfaceActiveColor(transform);
    }

    public void OnDrag(PointerEventData eventData)
    {
        controller.PlaceCardByScreenPosition(this, eventData.position);
    }

    public void OnEndDrag(PointerEventData eventData)
    {
        if (background != null) background.color = ProductDesignMiniGameUi.GetSurfaceRaisedColor(transform);
    }

    private void BuildLayout()
    {
        ProductDesignMiniGameUi.ApplyAccentRail(transform);

        positionLabel = CreateText("Position", new Vector2(0.02f, 0.15f), new Vector2(0.12f, 0.85f), 32, TextAlignmentOptions.Center);
        positionLabel.color = ProductDesignMiniGameUi.GetAccentGoldColor(transform);
        positionLabel.fontStyle = FontStyles.Bold;
        titleLabel = CreateText("Label", new Vector2(0.15f, 0.05f), new Vector2(0.78f, 0.95f), 26, TextAlignmentOptions.MidlineLeft);
        titleLabel.text = Data.label;

        CreateButton("Up", "^", new Vector2(0.81f, 0.52f), new Vector2(0.97f, 0.92f), () => controller.MoveCard(this, -1));
        CreateButton("Down", "v", new Vector2(0.81f, 0.08f), new Vector2(0.97f, 0.48f), () => controller.MoveCard(this, 1));
    }

    private TMP_Text CreateText(string name, Vector2 anchorMin, Vector2 anchorMax, int fontSize, TextAlignmentOptions alignment)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(transform, false);
        var rt = go.GetComponent<RectTransform>();
        rt.anchorMin = anchorMin;
        rt.anchorMax = anchorMax;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;

        var text = go.AddComponent<TextMeshProUGUI>();
        text.fontSize = fontSize;
        text.alignment = alignment;
        text.color = ProductDesignMiniGameUi.GetPrimaryTextColor(transform);
        text.raycastTarget = false;
        return text;
    }

    private void CreateButton(string name, string label, Vector2 anchorMin, Vector2 anchorMax, UnityEngine.Events.UnityAction action)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button));
        go.transform.SetParent(transform, false);
        var rt = go.GetComponent<RectTransform>();
        rt.anchorMin = anchorMin;
        rt.anchorMax = anchorMax;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;

        Button button = go.GetComponent<Button>();
        button.onClick.AddListener(action);
        var text = CreateText("Text", Vector2.zero, Vector2.one, 30, TextAlignmentOptions.Center);
        text.transform.SetParent(go.transform, false);
        text.text = label;
        text.fontStyle = FontStyles.Bold;
        ProductDesignMiniGameUi.ApplyCompactButtonStyle(button);
    }
}
