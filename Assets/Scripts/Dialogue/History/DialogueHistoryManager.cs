using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

[DefaultExecutionOrder(-10001)]
public class DialogueHistoryManager : MonoBehaviour
{
    public static DialogueHistoryManager Instance { get; private set; }
    public const int CanvasSortingOrder = 25000;
    private static int closedFrame = -1;
    public static bool IsHistoryOpen => Instance != null && Instance.historyPanel != null && Instance.historyPanel.activeInHierarchy;
    public static bool BlocksGameplayInput => IsHistoryOpen || (Application.isPlaying && closedFrame == Time.frameCount);

    [Header("UI References")]
    public GameObject historyPanel;
    public Transform historyContent;
    public GameObject historyLinePrefab;
    [Header("Performance")]
    [Min(20)] public int maxRenderedEntries = 200;
    [Min(10)] public int historyPageSize = 100;
    [Min(1f)] public float autoSaveIntervalSeconds = 5f;

    private readonly List<DialogueHistoryEntry> _history = new();
    private readonly List<int> _filtered = new();
    private readonly List<GameObject> _lineObjects = new();
    private readonly Dictionary<string, List<DialogueHistoryEntry>> _pendingSlotSnapshots = new();
    private DialogueHistoryFilter _filter = new();
    private DialogueHistoryPanelView _view;
    private ScrollRect _historyScrollRect;
    private Coroutine _pendingAutoSave;
    private bool _historyDirty;
    private bool _historyLoaded;
    private bool _loadFailed;
    private bool _hasWindow;
    private bool _isChangingHistoryWindow;
    private bool _warnedInvalidLinePrefab;
    private string _loadedSlotId;
    private string _loadNotice;
    private int _renderedStartIndex;
    private int _renderedEndIndex;
    private int _lastCurrentDay;
    private float _nextHistoryPageLoadTime;
    private GameObject _previousSelection;
    private Vector2 _closedScrollPosition;
    private int CurrentStoryDay => GameManager.Instance != null ? GameManager.Instance.StoryDay : 0;
    public int RecordCount => _history.Count;
    public int FilteredRecordCount => _filtered.Count;
    public string LoadedSlotId => _loadedSlotId;
    public bool HasHistoryLoadError => _loadFailed;

    private struct ReadingAnchor { public string id; public float bottom; }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStaticState() { Instance = null; closedFrame = -1; }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void BootstrapRuntimeHistory() { EnsureInstance(); }

    public static DialogueHistoryManager EnsureInstance()
    {
        if (Instance != null) return Instance;
        var existing = FindFirstObjectByType<DialogueHistoryManager>(FindObjectsInactive.Include);
        if (existing != null) { Instance = existing; return existing; }
        var system = new GameObject("DialogueHistorySystem");
        var manager = system.AddComponent<DialogueHistoryManager>();
        system.AddComponent<DialogueHistoryAutoBinder>();
        return manager;
    }

    private void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
        DontDestroyOnLoad(gameObject);
        ResolveMissingReferences();
        EnsureRuntimeUi();
        ApplyCanvasSortingOrder();
        BindHistoryScroll();
        BindPanelView();
        if (historyPanel != null) historyPanel.SetActive(false);
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    private void Update()
    {
        if (!IsHistoryOpen) return;
        // A Yarn presenter may select its first option while the history overlay is open.
        // Keep keyboard submission inside this panel without stealing focus from its inputs.
        if (EventSystem.current != null && _view != null)
        {
            var selected = EventSystem.current.currentSelectedGameObject;
            if (selected != null && !selected.transform.IsChildOf(historyPanel.transform))
                EventSystem.current.SetSelectedGameObject(_view.closeButton != null ? _view.closeButton.gameObject : null);
        }
#if ENABLE_INPUT_SYSTEM
        if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame) { CloseHistory(); return; }
#elif ENABLE_LEGACY_INPUT_MANAGER
        if (Input.GetKeyDown(KeyCode.Escape)) { CloseHistory(); return; }
#endif
        if (_lastCurrentDay != CurrentStoryDay)
        {
            _lastCurrentDay = CurrentStoryDay;
            RefreshFilterChoices();
            if (_filter.day == -1) ApplyFilter(_filter);
        }
    }

    private void OnSceneLoaded(Scene scene, LoadSceneMode mode) { if (IsHistoryOpen) CloseHistory(); }
    private void OnDestroy()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
        if (_historyScrollRect != null) _historyScrollRect.onValueChanged.RemoveListener(OnHistoryScrolled);
        if (Instance != this) return;
        if (Application.isPlaying) SaveHistorySnapshotToDisk(false);
        Instance = null;
    }
    private void OnApplicationPause(bool paused) { if (paused && Instance == this) SaveHistorySnapshotToDisk(false); }
    private void OnApplicationQuit() { if (Instance == this) SaveHistorySnapshotToDisk(false); }

    public void ToggleHistory() { if (IsHistoryOpen) CloseHistory(); else OpenHistory(); }
    public void OpenHistory()
    {
        EnsureActiveHistory(false);
        EnsureRuntimeUi();
        BindPanelView();
        if (historyPanel == null || historyPanel.activeInHierarchy) return;
        _previousSelection = EventSystem.current != null ? EventSystem.current.currentSelectedGameObject : null;
        historyPanel.SetActive(true);
        BindHistoryScroll();
        RefreshFilterChoices();
        int currentDay = CurrentStoryDay;
        bool changedDayFilter = _filter.day == -1 && currentDay != _lastCurrentDay;
        _lastCurrentDay = currentDay;
        Refilter();
        if (!_hasWindow || changedDayFilter || (_renderedEndIndex <= _renderedStartIndex && _filtered.Count > 0)) ShowLatestHistoryWindow();
        else
        {
            RebuildHistoryWindow(_renderedStartIndex, _renderedEndIndex, null);
            if (_historyScrollRect != null) _historyScrollRect.content.anchoredPosition = _closedScrollPosition;
        }
        if (EventSystem.current != null)
            EventSystem.current.SetSelectedGameObject(_view != null && _view.closeButton != null ? _view.closeButton.gameObject : null);
    }

    public void CloseHistory()
    {
        if (historyPanel == null || !historyPanel.activeSelf) return;
        if (_historyScrollRect != null) _closedScrollPosition = _historyScrollRect.content.anchoredPosition;
        if (_view != null)
        {
            if (_view.dayDropdown != null) _view.dayDropdown.Hide();
            if (_view.activityDropdown != null) _view.activityDropdown.Hide();
        }
        historyPanel.SetActive(false);
        closedFrame = Time.frameCount;
        if (EventSystem.current != null)
            EventSystem.current.SetSelectedGameObject(_previousSelection != null && _previousSelection.activeInHierarchy ? _previousSelection : null);
        _previousSelection = null;
    }

    public void AddLine(string characterName, string text, DialogueHistoryContext context = null)
    {
        if (string.IsNullOrWhiteSpace(text)) return;
        var entry = NewEntry(context);
        entry.kind = "line"; entry.speaker = characterName ?? ""; entry.text = text;
        Append(entry);
    }
    public void AddOptions(List<string> options, int chosenIndex, DialogueHistoryContext context = null)
    {
        if (options == null || chosenIndex < 0 || chosenIndex >= options.Count) return;
        var entry = NewEntry(context);
        entry.kind = "options"; entry.options = new List<string>(options); entry.chosenIndex = chosenIndex;
        Append(entry);
    }
    private DialogueHistoryEntry NewEntry(DialogueHistoryContext context)
    {
        context ??= DialogueHistoryContext.Capture(SceneManager.GetActiveScene().name, "", "");
        return new DialogueHistoryEntry {
            id = Guid.NewGuid().ToString("N"), storyDay = context.storyDay, sceneName = context.sceneName,
            activityId = context.activityId, activityName = context.activityName, sessionId = context.sessionId, nodeName = context.nodeName
        };
    }

    public List<string> ExportHistorySnapshot()
    {
        var result = new List<string>(_history.Count);
        foreach (var entry in _history) result.Add(entry.ToRichText());
        return result;
    }
    public List<DialogueHistoryEntry> ExportEntries()
    {
        var result = new List<DialogueHistoryEntry>(_history.Count);
        foreach (var entry in _history) result.Add(entry.Clone());
        return result;
    }
    public void ImportHistorySnapshot(IEnumerable<string> entries)
    {
        var records = new List<DialogueHistoryEntry>();
        if (entries != null) foreach (var entry in entries)
            if (!string.IsNullOrWhiteSpace(entry)) records.Add(DialogueHistoryEntry.FromLegacy(entry));
        ImportEntries(records);
    }
    public void ImportEntries(IEnumerable<DialogueHistoryEntry> entries)
    {
        CancelPendingSave();
        _history.Clear();
        if (entries != null) foreach (var entry in entries) if (entry != null) _history.Add(entry.Clone());
        _historyDirty = false;
        _hasWindow = false;
        RefreshFilterChoices();
        Refilter();
        if (historyPanel != null && historyPanel.activeInHierarchy) ShowLatestHistoryWindow();
    }

    public bool LoadHistoryForSlot(string slotId, bool forceReload = false)
    {
        if (string.IsNullOrWhiteSpace(slotId)) return false;
        if (_historyLoaded && string.Equals(_loadedSlotId, slotId, StringComparison.Ordinal) && !forceReload) return !_loadFailed;
        if (_historyDirty && !string.IsNullOrEmpty(_loadedSlotId) && !SaveOwnedHistory(true))
        {
            // Keep failed writes in memory across a slot switch instead of silently discarding them.
            if (string.Equals(_loadedSlotId, slotId, StringComparison.Ordinal)) return false;
            _pendingSlotSnapshots[_loadedSlotId] = ExportEntries();
            Debug.LogWarning("Dialogue history could not be saved. Its snapshot is retained for this session.");
        }
        CancelPendingSave();
        var status = DialogueHistoryPersistence.LoadEntries(slotId, out var records);
        _loadedSlotId = slotId;
        _historyLoaded = true;
        _loadFailed = status == DialogueHistoryLoadStatus.Corrupt;
        _loadNotice = _loadFailed ? "History could not be loaded. The original file has been preserved."
            : status == DialogueHistoryLoadStatus.RecoveredBackup ? "History recovered from backup." : "";
        bool pending = _pendingSlotSnapshots.TryGetValue(slotId, out var pendingRecords);
        ImportEntries(pending ? pendingRecords : records);
        _historyDirty = pending;
        if (pending && !_loadFailed)
        {
            _loadNotice = "Unsaved records restored from this session.";
            ScheduleHistoryAutoSave();
        }
        return !_loadFailed;
    }
    private void EnsureActiveHistory(bool createSlot)
    {
        if (!Application.isPlaying) return;
        if (!SaveSlotManager.HasActiveSlot)
        {
            if (!createSlot) return;
            SaveSlotManager.EnsureActiveSlot();
        }
        LoadHistoryForSlot(SaveSlotManager.ActiveSlotId);
    }
    public bool SaveHistorySnapshotToDisk(bool createSlotIfMissing = true, bool allowEmptyHistory = false)
    {
        // A snapshot always belongs to its loaded slot, never whichever slot became active later.
        if (!_historyLoaded) EnsureActiveHistory(createSlotIfMissing);
        return SaveOwnedHistory(allowEmptyHistory);
    }
    private bool SaveOwnedHistory(bool allowEmpty)
    {
        if (!_historyLoaded || _loadFailed || !SaveSlotManager.SlotExists(_loadedSlotId)) return false;
        if (_history.Count == 0 && !allowEmpty) return false;
        bool saved = DialogueHistoryPersistence.SaveEntriesForSlot(_loadedSlotId, _history);
        if (saved)
        {
            _historyDirty = false;
            _pendingSlotSnapshots.Remove(_loadedSlotId);
        }
        else _loadNotice = "History has not been saved yet. It is retained for this session.";
        return saved;
    }
    public void ClearHistory(bool saveToDisk = true)
    {
        EnsureActiveHistory(saveToDisk);
        CancelPendingSave();
        _history.Clear(); _historyDirty = true; _hasWindow = false;
        RefreshFilterChoices(); Refilter();
        if (historyPanel != null && historyPanel.activeInHierarchy) ShowLatestHistoryWindow();
        if (saveToDisk && Application.isPlaying) SaveOwnedHistory(true);
    }
    private void Append(DialogueHistoryEntry entry)
    {
        EnsureActiveHistory(true);
        bool isOpen = historyPanel != null && historyPanel.activeInHierarchy;
        bool followLatest = isOpen && _renderedEndIndex >= _filtered.Count
            && (_historyScrollRect == null || _historyScrollRect.verticalNormalizedPosition <= 0.02f);
        _history.Add(entry); _historyDirty = true;
        ScheduleHistoryAutoSave();
        if (_filter.Matches(entry, CurrentStoryDay)) _filtered.Add(_history.Count - 1);
        if (!isOpen) return;
        RefreshFilterChoices();
        if (followLatest) ShowLatestHistoryWindow();
        else UpdateStatus();
    }
    private void ScheduleHistoryAutoSave()
    {
        if (!Application.isPlaying || _pendingAutoSave != null || _loadFailed) return;
        _pendingAutoSave = StartCoroutine(SaveHistoryAfterDelay());
    }
    private IEnumerator SaveHistoryAfterDelay()
    {
        yield return new WaitForSecondsRealtime(Mathf.Max(1f, autoSaveIntervalSeconds));
        while (GameSaveService.IsLoadingSavedGame) yield return null;
        _pendingAutoSave = null;
        if (_historyDirty && SaveOwnedHistory(false)
            && string.Equals(_loadedSlotId, SaveSlotManager.ActiveSlotId, StringComparison.Ordinal)) GameSaveService.SaveCurrentGame();
    }
    private void CancelPendingSave()
    {
        if (_pendingAutoSave == null) return;
        StopCoroutine(_pendingAutoSave); _pendingAutoSave = null;
    }
    public void FlushPendingHistorySave()
    {
        if (!_historyDirty || !Application.isPlaying || GameSaveService.IsLoadingSavedGame) return;
        CancelPendingSave();
        if (SaveOwnedHistory(false) && string.Equals(_loadedSlotId, SaveSlotManager.ActiveSlotId, StringComparison.Ordinal))
            GameSaveService.SaveCurrentGame();
    }

    private void BindPanelView()
    {
        if (historyPanel == null) return;
        _view = historyPanel.GetComponent<DialogueHistoryPanelView>();
        if (_view == null) return;
        _view.Bind(OnFiltersChanged, ShowLatestHistoryWindow);
        if (_view.closeButton != null)
        {
            _view.closeButton.onClick.RemoveListener(CloseHistory);
            _view.closeButton.onClick.AddListener(CloseHistory);
        }
    }
    private void RefreshFilterChoices()
    {
        if (_view == null) return;
        var days = new SortedSet<int>();
        var activities = new SortedDictionary<string, string>(StringComparer.Ordinal);
        foreach (var entry in _history)
        {
            if (entry.storyDay > 0) days.Add(entry.storyDay);
            if (!string.IsNullOrEmpty(entry.activityId) && !activities.ContainsKey(entry.activityId))
                activities.Add(entry.activityId, string.IsNullOrEmpty(entry.activityName) ? entry.activityId : entry.activityName);
        }
        _view.SetChoices(new List<int>(days), new List<string>(activities.Keys), new List<string>(activities.Values), CurrentStoryDay);
    }
    private void OnFiltersChanged()
    {
        if (_view == null) return;
        ApplyFilter(new DialogueHistoryFilter { day = _view.SelectedDay, fromDay = _view.FromDay, toDay = _view.ToDay,
            activityId = _view.SelectedActivityId, search = _view.SearchTerm });
    }
    public void ApplyFilter(DialogueHistoryFilter filter)
    {
        _filter = filter ?? new DialogueHistoryFilter();
        Refilter(); _hasWindow = false;
        if (historyPanel != null && historyPanel.activeInHierarchy) ShowLatestHistoryWindow();
    }
    private void Refilter()
    {
        _filtered.Clear();
        for (int i = 0; i < _history.Count; i++) if (_filter.Matches(_history[i], CurrentStoryDay)) _filtered.Add(i);
    }
    private void UpdateStatus()
    {
        if (_view == null) return;
        string span = _filtered.Count == 0 ? "" : $"  |  Showing {_renderedStartIndex + 1}-{_renderedEndIndex}";
        string notice = string.IsNullOrEmpty(_loadNotice) ? "" : "  |  " + _loadNotice;
        string criteria = _filter.day > 0 ? $"Day {_filter.day}" : _filter.day == -1 ? $"Current day ({CurrentStoryDay})"
            : _filter.day == -2 ? "Unknown day" : _filter.day == -3 ? $"Day {(_filter.fromDay > 0 ? _filter.fromDay.ToString() : "...")}-{(_filter.toDay > 0 ? _filter.toDay.ToString() : "...")}" : "All days";
        if (!string.IsNullOrEmpty(_filter.activityId)) criteria += " / " + (_view.activityDropdown != null ? _view.activityDropdown.captionText.text : _filter.activityId);
        string empty = _loadFailed ? _loadNotice : _filter.HasInvalidRange ? "The starting day must not be after the ending day."
            : _history.Count == 0 ? "No dialogue yet. Your conversations will appear here, grouped by story day."
            : "No matching records. Try another day, activity, or keyword.";
        _view.SetStatus($"{_filtered.Count} of {_history.Count} records  |  {criteria}{span}{notice}", _filtered.Count == 0, empty);
    }

    public void ShowLatestHistoryWindow()
    {
        RebuildHistoryWindow(Mathf.Max(0, _filtered.Count - GetRenderedEntryLimit()), _filtered.Count, 0f);
    }
    private void ShowOlderHistoryWindow()
    {
        if (_renderedStartIndex <= 0) return;
        int start = Mathf.Max(0, _renderedStartIndex - GetHistoryPageSize());
        RebuildHistoryWindow(start, Mathf.Min(_filtered.Count, start + GetRenderedEntryLimit()), null);
    }
    private void ShowNewerHistoryWindow()
    {
        if (_renderedEndIndex >= _filtered.Count) return;
        int end = Mathf.Min(_filtered.Count, _renderedEndIndex + GetHistoryPageSize());
        RebuildHistoryWindow(Mathf.Max(0, end - GetRenderedEntryLimit()), end, null);
    }
    private void RebuildHistoryWindow(int start, int end, float? scrollPosition)
    {
        if (!CanRenderHistory() || !historyPanel.activeInHierarchy) return;
        _isChangingHistoryWindow = true;
        var anchor = scrollPosition.HasValue ? default : CaptureReadingAnchor();
        _renderedStartIndex = Mathf.Clamp(start, 0, _filtered.Count);
        _renderedEndIndex = Mathf.Clamp(end, _renderedStartIndex, _filtered.Count);
        int count = _renderedEndIndex - _renderedStartIndex;
        for (int i = 0; i < count; i++)
        {
            if (i >= _lineObjects.Count) _lineObjects.Add(Instantiate(historyLinePrefab, historyContent));
            var row = _lineObjects[i]; row.SetActive(true);
            var text = row.GetComponentInChildren<TMP_Text>(true);
            text.text = FormatTimelineEntry(_renderedStartIndex + i, i == 0);
        }
        for (int i = count; i < _lineObjects.Count; i++) _lineObjects[i].SetActive(false);
        Canvas.ForceUpdateCanvases();
        LayoutRebuilder.ForceRebuildLayoutImmediate((RectTransform)historyContent);
        var scroll = ResolveHistoryScroll();
        if (scroll != null)
        {
            scroll.StopMovement();
            if (scrollPosition.HasValue) scroll.verticalNormalizedPosition = scrollPosition.Value;
            else RestoreReadingAnchor(anchor);
        }
        _hasWindow = true;
        _nextHistoryPageLoadTime = Time.unscaledTime + 0.2f;
        _isChangingHistoryWindow = false;
        UpdateStatus();
    }
    private string FormatTimelineEntry(int filteredIndex, bool firstInWindow)
    {
        var entry = _history[_filtered[filteredIndex]];
        var previous = filteredIndex > 0 ? _history[_filtered[filteredIndex - 1]] : null;
        var sb = new System.Text.StringBuilder();
        bool newDay = previous == null || entry.storyDay != previous.storyDay;
        if (firstInWindow || newDay)
            sb.Append("<size=75%><color=#71C7EF><b>").Append(entry.storyDay > 0 ? $"DAY {entry.storyDay}" : "UNKNOWN STORY DAY").Append("</b></color></size>\n");
        if (firstInWindow || newDay || previous.sessionId != entry.sessionId || previous.activityId != entry.activityId)
        {
            string source = string.IsNullOrWhiteSpace(entry.activityName) ? "Unknown activity" : entry.activityName;
            sb.Append("<size=65%><color=#ABC1D1>").Append(EscapeLabel(source)).Append("  /  ")
                .Append(string.IsNullOrEmpty(entry.sessionId) ? "Earlier records" : "Conversation").Append("</color></size>\n");
        }
        sb.Append(entry.ToRichText());
        return sb.ToString();
    }
    private static string EscapeLabel(string value) { return value.Replace("<", "‹").Replace(">", "›"); }
    private ReadingAnchor CaptureReadingAnchor()
    {
        var scroll = ResolveHistoryScroll();
        if (scroll == null || scroll.viewport == null) return default;
        var corners = new Vector3[4];
        for (int i = 0; i < _renderedEndIndex - _renderedStartIndex && i < _lineObjects.Count; i++)
        {
            if (_renderedStartIndex + i >= _filtered.Count || !_lineObjects[i].activeSelf) break;
            var rect = (RectTransform)_lineObjects[i].transform;
            rect.GetWorldCorners(corners);
            float bottom = scroll.viewport.InverseTransformPoint(corners[0]).y;
            float top = scroll.viewport.InverseTransformPoint(corners[1]).y;
            if (bottom <= scroll.viewport.rect.yMax && top >= scroll.viewport.rect.yMin)
                return new ReadingAnchor { id = _history[_filtered[_renderedStartIndex + i]].id, bottom = bottom };
        }
        return default;
    }
    private void RestoreReadingAnchor(ReadingAnchor anchor)
    {
        if (string.IsNullOrEmpty(anchor.id) || _historyScrollRect == null) return;
        var viewport = _historyScrollRect.viewport;
        var corners = new Vector3[4];
        for (int i = 0; i < _renderedEndIndex - _renderedStartIndex; i++)
        {
            if (_history[_filtered[_renderedStartIndex + i]].id != anchor.id) continue;
            ((RectTransform)_lineObjects[i].transform).GetWorldCorners(corners);
            // Window-edge context headings may disappear after paging. The body's bottom
            // stays stable even when its preceding day/session heading changes height.
            float bottom = viewport.InverseTransformPoint(corners[0]).y;
            _historyScrollRect.content.anchoredPosition += new Vector2(0, anchor.bottom - bottom);
            break;
        }
    }
    private int GetRenderedEntryLimit() { return Mathf.Max(20, maxRenderedEntries); }
    private int GetHistoryPageSize() { return Mathf.Clamp(historyPageSize, 10, GetRenderedEntryLimit() / 2); }
    private void BindHistoryScroll()
    {
        var scroll = ResolveHistoryScroll();
        if (scroll == null) return;
        scroll.onValueChanged.RemoveListener(OnHistoryScrolled);
        scroll.onValueChanged.AddListener(OnHistoryScrolled);
    }
    private ScrollRect ResolveHistoryScroll()
    {
        if (_historyScrollRect != null && _historyScrollRect.content == historyContent) return _historyScrollRect;
        if (historyContent != null)
        {
            var owner = historyContent.GetComponentInParent<ScrollRect>(true);
            if (owner != null && owner.content == historyContent) return _historyScrollRect = owner;
        }
        if (historyPanel == null) return null;
        _historyScrollRect = historyPanel.transform.Find("ScrollView")?.GetComponent<ScrollRect>();
        if (_historyScrollRect == null)
            foreach (var candidate in historyPanel.GetComponentsInChildren<ScrollRect>(true))
                if (candidate.GetComponentInParent<TMP_Dropdown>(true) == null) { _historyScrollRect = candidate; break; }
        return _historyScrollRect;
    }
    private void OnHistoryScrolled(Vector2 normalizedPosition)
    {
        if (_isChangingHistoryWindow || !IsHistoryOpen || Time.unscaledTime < _nextHistoryPageLoadTime) return;
        if (normalizedPosition.y >= 0.98f && _renderedStartIndex > 0) ShowOlderHistoryWindow();
        else if (normalizedPosition.y <= 0.02f && _renderedEndIndex < _filtered.Count) ShowNewerHistoryWindow();
    }
    private bool CanRenderHistory()
    {
        ResolveMissingReferences();
        if (historyPanel == null || historyContent == null || historyLinePrefab == null) return false;
        bool invalid = historyLinePrefab == historyPanel || historyLinePrefab == gameObject
            || historyLinePrefab.transform == historyContent || historyLinePrefab.transform.IsChildOf(historyPanel.transform)
            || historyLinePrefab.GetComponentInChildren<TMP_Text>(true) == null;
        if (invalid && !_warnedInvalidLinePrefab)
        {
            Debug.LogError("DialogueHistoryManager: assign a separate history line prefab containing TMP_Text.", this);
            _warnedInvalidLinePrefab = true;
        }
        return !invalid;
    }
    private void ResolveMissingReferences()
    {
        if (historyPanel == null)
        {
            var panel = transform.Find("Canvas/HistoryPanel") ?? transform.Find("HistoryPanel");
            if (panel != null) historyPanel = panel.gameObject;
        }
        if (historyContent == null && historyPanel != null)
        {
            var scroll = ResolveHistoryScroll();
            if (scroll != null) historyContent = scroll.content;
        }
    }

    void EnsureRuntimeUi()
    {
        if (historyPanel == null)
        {
            var prefab = Resources.Load<GameObject>("UI/DialogueHistory/HistoryPanel");
            if (prefab != null)
            {
                historyPanel = Instantiate(prefab, EnsureRuntimeCanvas());
                historyPanel.name = "HistoryPanel";
                ResolveMissingReferences();
            }
            else CreateRuntimeHistoryPanel();
        }
        else if (historyContent == null)
            CreateRuntimeHistoryContent(historyPanel.transform);

        if (historyLinePrefab == null)
        {
            historyLinePrefab = Resources.Load<GameObject>("UI/DialogueHistory/HistoryLine");
            if (historyLinePrefab == null) CreateRuntimeLinePrefab();
        }
    }

    void ApplyCanvasSortingOrder()
    {
        var canvas = GetComponentInChildren<Canvas>(true);
        if (canvas == null)
            return;

        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = CanvasSortingOrder;
    }

    void CreateRuntimeHistoryPanel()
    {
        var canvasTransform = EnsureRuntimeCanvas();

        var panel = CreateUiObject("HistoryPanel", canvasTransform, typeof(Image));
        historyPanel = panel;

        var panelRect = panel.GetComponent<RectTransform>();
        panelRect.anchorMin = new Vector2(0.5f, 0.5f);
        panelRect.anchorMax = new Vector2(0.5f, 0.5f);
        panelRect.anchoredPosition = Vector2.zero;
        panelRect.sizeDelta = new Vector2(1240f, 760f);

        var panelImage = panel.GetComponent<Image>();
        panelImage.color = new Color(0.04f, 0.07f, 0.1f, 0.96f);

        CreateText(panel.transform, "Title", "Dialogue History", 38, FontStyles.Bold, TextAlignmentOptions.Center,
            new Vector2(0f, 338f), new Vector2(940f, 68f), new Color(0.92f, 0.98f, 1f, 1f));

        var closeButton = CreateButton(panel.transform, "CloseButton", "X", new Vector2(558f, 338f), new Vector2(58f, 50f));
        closeButton.onClick.AddListener(CloseHistory);

        CreateRuntimeHistoryContent(panel.transform);
    }

    void CreateRuntimeHistoryContent(Transform panelTransform)
    {
        var scrollView = CreateUiObject("ScrollView", panelTransform, typeof(Image), typeof(ScrollRect));
        var scrollRect = scrollView.GetComponent<RectTransform>();
        scrollRect.anchorMin = Vector2.zero;
        scrollRect.anchorMax = Vector2.one;
        scrollRect.offsetMin = new Vector2(54f, 56f);
        scrollRect.offsetMax = new Vector2(-54f, -104f);

        var scrollImage = scrollView.GetComponent<Image>();
        scrollImage.color = new Color(0.02f, 0.035f, 0.055f, 0.88f);

        var scroll = scrollView.GetComponent<ScrollRect>();
        scroll.vertical = true;
        scroll.horizontal = false;
        scroll.movementType = ScrollRect.MovementType.Clamped;
        scroll.scrollSensitivity = 36f;

        var viewport = CreateUiObject("Viewport", scrollView.transform, typeof(Image), typeof(Mask));
        var viewportRect = viewport.GetComponent<RectTransform>();
        viewportRect.anchorMin = Vector2.zero;
        viewportRect.anchorMax = Vector2.one;
        viewportRect.offsetMin = new Vector2(16f, 16f);
        viewportRect.offsetMax = new Vector2(-52f, -16f);

        var viewportImage = viewport.GetComponent<Image>();
        viewportImage.color = new Color(0f, 0f, 0f, 0.01f);
        viewport.GetComponent<Mask>().showMaskGraphic = false;

        var content = CreateUiObject("Content", viewport.transform, typeof(VerticalLayoutGroup), typeof(ContentSizeFitter));
        historyContent = content.transform;

        var contentRect = content.GetComponent<RectTransform>();
        contentRect.anchorMin = new Vector2(0f, 1f);
        contentRect.anchorMax = new Vector2(1f, 1f);
        contentRect.pivot = new Vector2(0.5f, 1f);
        contentRect.anchoredPosition = Vector2.zero;
        contentRect.sizeDelta = Vector2.zero;

        var layout = content.GetComponent<VerticalLayoutGroup>();
        layout.spacing = 10f;
        layout.childControlWidth = true;
        layout.childControlHeight = true;
        layout.childForceExpandWidth = true;
        layout.childForceExpandHeight = false;

        var fitter = content.GetComponent<ContentSizeFitter>();
        fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

        scroll.viewport = viewportRect;
        scroll.content = contentRect;

        var scrollbar = CreateVerticalScrollbar(scrollView.transform);
        scroll.verticalScrollbar = scrollbar;
        scroll.verticalScrollbarVisibility = ScrollRect.ScrollbarVisibility.Permanent;
        scroll.verticalScrollbarSpacing = 8f;
    }

    Scrollbar CreateVerticalScrollbar(Transform parent)
    {
        var scrollbarObject = CreateUiObject("VerticalScrollbar", parent, typeof(Image), typeof(Scrollbar));
        var scrollbarRect = scrollbarObject.GetComponent<RectTransform>();
        scrollbarRect.anchorMin = new Vector2(1f, 0f);
        scrollbarRect.anchorMax = new Vector2(1f, 1f);
        scrollbarRect.pivot = new Vector2(1f, 0.5f);
        scrollbarRect.anchoredPosition = new Vector2(-14f, 0f);
        scrollbarRect.sizeDelta = new Vector2(22f, -32f);

        var trackImage = scrollbarObject.GetComponent<Image>();
        trackImage.color = new Color(0.09f, 0.14f, 0.19f, 0.95f);

        var slidingArea = CreateUiObject("SlidingArea", scrollbarObject.transform);
        var slidingRect = slidingArea.GetComponent<RectTransform>();
        slidingRect.anchorMin = Vector2.zero;
        slidingRect.anchorMax = Vector2.one;
        slidingRect.offsetMin = new Vector2(4f, 4f);
        slidingRect.offsetMax = new Vector2(-4f, -4f);

        var handle = CreateUiObject("Handle", slidingArea.transform, typeof(Image));
        var handleRect = handle.GetComponent<RectTransform>();
        handleRect.anchorMin = Vector2.zero;
        handleRect.anchorMax = Vector2.one;
        handleRect.offsetMin = Vector2.zero;
        handleRect.offsetMax = Vector2.zero;

        var handleImage = handle.GetComponent<Image>();
        handleImage.color = new Color(0.36f, 0.72f, 1f, 0.92f);

        var scrollbar = scrollbarObject.GetComponent<Scrollbar>();
        scrollbar.handleRect = handleRect;
        scrollbar.targetGraphic = handleImage;
        scrollbar.direction = Scrollbar.Direction.BottomToTop;
        scrollbar.size = 0.28f;
        return scrollbar;
    }

    Transform EnsureRuntimeCanvas()
    {
        var existing = transform.Find("Canvas");
        if (existing != null)
            return existing;

        var canvasGo = new GameObject("Canvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        canvasGo.transform.SetParent(transform, false);

        var canvas = canvasGo.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = CanvasSortingOrder;

        var scaler = canvasGo.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
        scaler.matchWidthOrHeight = 0.5f;

        return canvasGo.transform;
    }

    void CreateRuntimeLinePrefab()
    {
        var line = CreateUiObject("RuntimeHistoryLinePrefab", transform, typeof(TextMeshProUGUI), typeof(LayoutElement));
        line.SetActive(false);

        var rect = line.GetComponent<RectTransform>();
        rect.sizeDelta = new Vector2(0f, 72f);

        var text = line.GetComponent<TextMeshProUGUI>();
        text.text = "";
        text.fontSize = 24f;
        text.color = new Color(0.94f, 0.97f, 1f, 1f);
        text.alignment = TextAlignmentOptions.TopLeft;
        text.textWrappingMode = TextWrappingModes.Normal;
        text.margin = new Vector4(8f, 4f, 8f, 4f);

        var layout = line.GetComponent<LayoutElement>();
        layout.minHeight = 44f;
        layout.preferredHeight = -1f;

        historyLinePrefab = line;
    }

    static GameObject CreateUiObject(string name, Transform parent, params System.Type[] components)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer));
        go.transform.SetParent(parent, false);

        foreach (var component in components)
            go.AddComponent(component);

        return go;
    }

    static TMP_Text CreateText(Transform parent, string name, string text, float fontSize, FontStyles fontStyle,
        TextAlignmentOptions alignment, Vector2 anchoredPosition, Vector2 size, Color color)
    {
        var go = CreateUiObject(name, parent, typeof(TextMeshProUGUI));
        var rect = go.GetComponent<RectTransform>();
        rect.anchorMin = new Vector2(0.5f, 0.5f);
        rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = anchoredPosition;
        rect.sizeDelta = size;

        var label = go.GetComponent<TextMeshProUGUI>();
        label.text = text;
        label.fontSize = fontSize;
        label.fontStyle = fontStyle;
        label.alignment = alignment;
        label.color = color;
        return label;
    }

    Button CreateButton(Transform parent, string name, string label, Vector2 anchoredPosition, Vector2 size)
    {
        var go = CreateUiObject(name, parent, typeof(Image), typeof(Button));
        var rect = go.GetComponent<RectTransform>();
        rect.anchorMin = new Vector2(0.5f, 0.5f);
        rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = anchoredPosition;
        rect.sizeDelta = size;

        var image = go.GetComponent<Image>();
        image.color = new Color(0.18f, 0.26f, 0.34f, 0.96f);

        CreateText(go.transform, "Text", label, 24f, FontStyles.Bold, TextAlignmentOptions.Center, Vector2.zero, size, Color.white);
        return go.GetComponent<Button>();
    }
}
