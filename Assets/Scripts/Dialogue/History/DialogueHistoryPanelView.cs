using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>Editable history controls. All day values refer to story progress, never the clock.</summary>
public sealed class DialogueHistoryPanelView : MonoBehaviour, IPointerClickHandler
{
    [Header("Filters")]
    public TMP_Dropdown dayDropdown;
    public TMP_Dropdown activityDropdown;
    public TMP_InputField fromDayInput;
    public TMP_InputField toDayInput;
    public TMP_InputField searchInput;
    public GameObject rangeFields;

    [Header("Actions and feedback")]
    public Button resetButton;
    public Button latestButton;
    public Button closeButton;
    public TMP_Text statusText;
    public TMP_Text emptyText;
    public RectTransform modalBackdrop;

    public event Action FiltersChanged;
    public event Action LatestRequested;

    private readonly List<int> dayValues = new() { 0, -1, -2, -3 };
    private readonly List<string> activityValues = new() { string.Empty, "__unknown" };
    private Action boundFiltersChanged;
    private Action boundLatestRequested;

    public int SelectedDay => dayDropdown != null && dayDropdown.value < dayValues.Count
        ? dayValues[dayDropdown.value] : 0;
    public string SelectedActivityId => activityDropdown != null && activityDropdown.value < activityValues.Count
        ? activityValues[activityDropdown.value] : string.Empty;
    public string SearchTerm => searchInput != null ? searchInput.text.Trim() : string.Empty;
    public int FromDay => ParseDay(fromDayInput);
    public int ToDay => ParseDay(toDayInput);

    public void Bind(Action filtersChanged, Action latestRequested)
    {
        boundFiltersChanged = filtersChanged;
        boundLatestRequested = latestRequested;
        SetListeners(false);
        SetListeners(true);
        UpdateRangeVisibility();
    }

    public void SetChoices(List<int> days, List<string> activityIds, List<string> activityNames, int currentDay)
    {
        int selectedDay = SelectedDay;
        string selectedActivity = SelectedActivityId;
        string selectedActivityName = activityDropdown != null && activityDropdown.value < activityDropdown.options.Count
            ? activityDropdown.options[activityDropdown.value].text : selectedActivity;
        dayValues.Clear();
        dayValues.AddRange(new[] { 0, -1, -2, -3 });
        var dayLabels = new List<string>
        {
            "All days", currentDay > 0 ? $"Current day (Day {currentDay})" : "Current day",
            "Unknown day", "Day range"
        };
        var orderedDays = days != null ? new List<int>(days) : new List<int>();
        orderedDays.Sort();
        foreach (int day in orderedDays)
        {
            if (day <= 0 || dayValues.Contains(day)) continue;
            dayValues.Add(day);
            dayLabels.Add($"Day {day}");
        }
        // Keep an active exact-day query even when a newly loaded slot has no matching entries.
        if (selectedDay > 0 && !dayValues.Contains(selectedDay))
        {
            dayValues.Add(selectedDay);
            dayLabels.Add($"Day {selectedDay}");
        }
        if (dayDropdown != null)
        {
            dayDropdown.ClearOptions();
            dayDropdown.AddOptions(dayLabels);
            dayDropdown.SetValueWithoutNotify(Mathf.Max(0, dayValues.IndexOf(selectedDay)));
            dayDropdown.RefreshShownValue();
        }

        activityValues.Clear();
        activityValues.Add(string.Empty);
        activityValues.Add("__unknown");
        var activityLabels = new List<string> { "All activities", "Unknown activity" };
        if (activityIds != null)
        {
            for (int i = 0; i < activityIds.Count; i++)
            {
                string id = activityIds[i];
                if (string.IsNullOrEmpty(id) || activityValues.Contains(id)) continue;
                activityValues.Add(id);
                activityLabels.Add(activityNames != null && i < activityNames.Count && !string.IsNullOrEmpty(activityNames[i])
                    ? activityNames[i] : id);
            }
        }
        if (!string.IsNullOrEmpty(selectedActivity) && !activityValues.Contains(selectedActivity))
        {
            activityValues.Add(selectedActivity);
            activityLabels.Add(selectedActivityName);
        }
        if (activityDropdown != null)
        {
            activityDropdown.ClearOptions();
            activityDropdown.AddOptions(activityLabels);
            activityDropdown.SetValueWithoutNotify(Mathf.Max(0, activityValues.IndexOf(selectedActivity)));
            activityDropdown.RefreshShownValue();
        }
        UpdateRangeVisibility();
    }

    public void ResetFilters()
    {
        if (dayDropdown != null) dayDropdown.SetValueWithoutNotify(0);
        if (activityDropdown != null) activityDropdown.SetValueWithoutNotify(0);
        if (fromDayInput != null) fromDayInput.SetTextWithoutNotify(string.Empty);
        if (toDayInput != null) toDayInput.SetTextWithoutNotify(string.Empty);
        if (searchInput != null) searchInput.SetTextWithoutNotify(string.Empty);
        NotifyFiltersChanged();
    }

    public void SetStatus(string message, bool empty, string emptyMessage)
    {
        if (statusText != null) statusText.text = message;
        if (emptyText == null) return;
        emptyText.text = emptyMessage;
        emptyText.gameObject.SetActive(empty);
    }

    public void OnPointerClick(PointerEventData eventData)
    {
        // Makes non-selectable panel regions modal to the dialogue pointer-advance handler.
        eventData.Use();
    }

    private void OnEnable() => FitBackdropToCanvas();
    private void LateUpdate() => FitBackdropToCanvas();
    private void OnDestroy() => SetListeners(false);

    private void FitBackdropToCanvas()
    {
        if (modalBackdrop == null) return;
        Canvas canvas = GetComponentInParent<Canvas>();
        if (canvas == null || !(canvas.rootCanvas.transform is RectTransform canvasRect)) return;
        RectTransform panelRect = transform as RectTransform;
        if (panelRect == null) return;
        Vector3 center = panelRect.InverseTransformPoint(canvasRect.TransformPoint(canvasRect.rect.center));
        Vector3 canvasScale = canvasRect.lossyScale;
        Vector3 panelScale = panelRect.lossyScale;
        var size = new Vector2(canvasRect.rect.width * Mathf.Abs(canvasScale.x / panelScale.x),
            canvasRect.rect.height * Mathf.Abs(canvasScale.y / panelScale.y));
        modalBackdrop.anchorMin = modalBackdrop.anchorMax = new Vector2(0.5f, 0.5f);
        modalBackdrop.pivot = new Vector2(0.5f, 0.5f);
        modalBackdrop.anchoredPosition = center;
        modalBackdrop.sizeDelta = size;
    }

    private static int ParseDay(TMP_InputField field) => field != null && int.TryParse(field.text, out int value)
        ? Mathf.Max(0, value) : 0;
    private void UpdateRangeVisibility()
    {
        if (rangeFields != null) rangeFields.SetActive(SelectedDay == -3);
    }
    private void OnDropdownChanged(int _) => NotifyFiltersChanged();
    private void OnTextChanged(string _) => NotifyFiltersChanged();
    private void NotifyFiltersChanged()
    {
        UpdateRangeVisibility();
        boundFiltersChanged?.Invoke();
        FiltersChanged?.Invoke();
    }
    private void RequestLatest()
    {
        boundLatestRequested?.Invoke();
        LatestRequested?.Invoke();
    }

    private void SetListeners(bool add)
    {
        if (add)
        {
            if (dayDropdown != null) dayDropdown.onValueChanged.AddListener(OnDropdownChanged);
            if (activityDropdown != null) activityDropdown.onValueChanged.AddListener(OnDropdownChanged);
            if (fromDayInput != null) fromDayInput.onValueChanged.AddListener(OnTextChanged);
            if (toDayInput != null) toDayInput.onValueChanged.AddListener(OnTextChanged);
            if (searchInput != null) searchInput.onValueChanged.AddListener(OnTextChanged);
            if (resetButton != null) resetButton.onClick.AddListener(ResetFilters);
            if (latestButton != null) latestButton.onClick.AddListener(RequestLatest);
        }
        else
        {
            if (dayDropdown != null) dayDropdown.onValueChanged.RemoveListener(OnDropdownChanged);
            if (activityDropdown != null) activityDropdown.onValueChanged.RemoveListener(OnDropdownChanged);
            if (fromDayInput != null) fromDayInput.onValueChanged.RemoveListener(OnTextChanged);
            if (toDayInput != null) toDayInput.onValueChanged.RemoveListener(OnTextChanged);
            if (searchInput != null) searchInput.onValueChanged.RemoveListener(OnTextChanged);
            if (resetButton != null) resetButton.onClick.RemoveListener(ResetFilters);
            if (latestButton != null) latestButton.onClick.RemoveListener(RequestLatest);
        }
    }
}
