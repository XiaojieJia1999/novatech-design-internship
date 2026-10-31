using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Scene-owned mode chooser and practice directory. Its editable widgets are installed in the HUD prefab.</summary>
[DisallowMultipleComponent]
public sealed class TrainingReviewFlow : MonoBehaviour
{
    [SerializeField] private ConceptRoomStatusHudView hud;
    [SerializeField] private GameObject modePanel;
    [SerializeField] private TMP_Text modeTitle;
    [SerializeField] private TMP_Text modeDescription;
    [SerializeField] private Button fullRunButton;
    [SerializeField] private Button practiceButton;
    [SerializeField] private GameObject resultPanel;
    [SerializeField] private TMP_Text resultTitle;
    [SerializeField] private TMP_Text resultDescription;
    [SerializeField] private Button returnButton;
    [SerializeField] private Button nextButton;
    [SerializeField] private GameObject contextPanel;
    [SerializeField] private TMP_Text contextDescription;
    [SerializeField] private Button startUnitButton;
    [SerializeField] private Button cancelUnitButton;

    public bool IsPractice { get; private set; }
    public bool OwnsHud { get; private set; }
    public bool IsUnitRunning { get; private set; }
    public bool IsUnitSwitchRequested => pendingUnit != null;
    public static bool IsAnyPracticeActive => activePractice != null && activePractice.IsPractice;
    private static TrainingReviewFlow activePractice;
    private bool modeChosen;
    private int resultAction;
    private int contextAction;
    private string displayName;
    private List<TrainingReviewUnit> units = new List<TrainingReviewUnit>();
    private TrainingReviewRoomRecord record;
    private TrainingReviewUnit selected;
    private TrainingReviewUnit pendingUnit;
    private TrainingReviewUnitRoutine activeUnitRoutine;
    private Coroutine activeUnitCoroutine;
    private TrainingReviewResult outcome;
    private string directoryMessage;
    private string slotId;
    private bool returnToDirectoryAfterReset;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics() => activePractice = null;

    public static TrainingReviewFlow FindInScene(Component context)
    {
        if (context == null) return null;
        foreach (GameObject root in context.gameObject.scene.GetRootGameObjects())
        {
            TrainingReviewFlow flow = root.GetComponentInChildren<TrainingReviewFlow>(true);
            if (flow != null) return flow;
        }
        return null;
    }

    private void Awake()
    {
        if (hud == null) hud = GetComponent<ConceptRoomStatusHudView>();
        if (hud != null) hud.SubmoduleSelected += SelectUnit;
        if (fullRunButton != null) fullRunButton.onClick.AddListener(ChooseFullRun);
        if (practiceButton != null) practiceButton.onClick.AddListener(ChoosePractice);
        if (returnButton != null) returnButton.onClick.AddListener(ReturnToDirectory);
        if (nextButton != null) nextButton.onClick.AddListener(NextWeakUnit);
        if (startUnitButton != null) startUnitButton.onClick.AddListener(ConfirmUnit);
        if (cancelUnitButton != null) cancelUnitButton.onClick.AddListener(CancelUnit);
        HidePanels();
    }

    private void OnDestroy()
    {
        if (hud != null) hud.SubmoduleSelected -= SelectUnit;
        if (activePractice == this) activePractice = null;
    }

    private void OnDisable()
    {
        StopActiveUnit();
        IsUnitRunning = false;
    }

    private void StopActiveUnit()
    {
        if (activeUnitCoroutine != null) StopCoroutine(activeUnitCoroutine);
        activeUnitCoroutine = null;
        activeUnitRoutine?.Dispose();
        activeUnitRoutine = null;
    }

    /// <summary>Cancels practice, including nested cleanup, before restoring the visit's records.</summary>
    public void StopForVisitReset()
    {
        IsPractice = false;
        StopActiveUnit();
        StopAllCoroutines();
        IsUnitRunning = false;
        OwnsHud = false;
        pendingUnit = null;
        selected = null;
        outcome = null;
        TrainingRoomExitGuidance.SetPracticeUnitActive(false);
        if (activePractice == this) activePractice = null;
        HidePanels();
    }

    public IEnumerator SelectMode(string key, string roomName, List<TrainingReviewUnit> availableUnits)
    {
        IsPractice = false;
        if (hud == null || modePanel == null || fullRunButton == null || practiceButton == null)
        {
            Debug.LogError("Targeted review UI is missing. Install the editable review controls on this room's HUD.");
            yield break;
        }
        displayName = roomName;
        units = (availableUnits ?? new List<TrainingReviewUnit>()).Where(unit => unit != null && !string.IsNullOrWhiteSpace(unit.id))
            .GroupBy(unit => unit.id).Select(group => group.First()).ToList();
        slotId = SaveSlotManager.EnsureActiveSlot();
        string error = null;
        try { record = TrainingReviewPersistence.Load(key, slotId); }
        catch (Exception ex) { error = ex.Message; record = null; }
        OwnsHud = true;
        modeChosen = false;
        SetText(modeTitle, "Revisit " + roomName);
        SetText(modeDescription, error == null
            ? "Full learning: learn the whole level in order. Your best official score is kept.\nTargeted review: start with an item that needs review, or choose any item from the map. Your official total does not change."
            : "Practice records could not be read. Full learning is still available.\n" + error);
        practiceButton.interactable = error == null && units.Count > 0;
        returnToDirectoryAfterReset = TrainingRoomVisitReset.IsReviewReplay(this)
            && practiceButton.interactable;
        if (returnToDirectoryAfterReset)
        {
            IsPractice = true;
            modeChosen = true;
        }
        modePanel.SetActive(!modeChosen);
        while (!modeChosen && SaveSlotManager.ActiveSlotId == slotId) yield return null;
        modePanel.SetActive(false);
        // Wait for the scene transition; never let a coordinator start a formal run in the new slot.
        if (SaveSlotManager.ActiveSlotId != slotId)
        {
            while (true) yield return null;
        }
        OwnsHud = IsPractice;
        if (IsPractice)
        {
            activePractice = this;
            TrainingRoomExitGuidance.BeginTargetedPractice();
            TrainingRoomVisitReset.MarkReviewReady(this);
        }
    }

    public IEnumerator RunPractice(Func<TrainingReviewUnit, IEnumerator> runUnit, Func<IEnumerator> afterUnitCleanup = null)
    {
        if (!IsPractice || runUnit == null || record == null) yield break;
        directoryMessage = null;
        pendingUnit = null;
        selected = returnToDirectoryAfterReset ? null : FindDefaultReviewUnit();
        returnToDirectoryAfterReset = false;
        ShowDirectory();
        while (IsPractice && SaveSlotManager.ActiveSlotId == slotId)
        {
            while (selected == null && SaveSlotManager.ActiveSlotId == slotId) yield return null;
            if (SaveSlotManager.ActiveSlotId != slotId) yield break;
            TrainingReviewUnit target = selected;
            if (!string.IsNullOrWhiteSpace(target.prerequisiteNote))
            {
                contextAction = 0;
                SetText(contextDescription, target.prerequisiteNote + "\n\nThese materials are provided for practice and do not earn official points.");
                contextPanel.SetActive(true);
                while (contextAction == 0 && SaveSlotManager.ActiveSlotId == slotId) yield return null;
                contextPanel.SetActive(false);
                if (SaveSlotManager.ActiveSlotId != slotId) yield break;
                if (contextAction < 0) { selected = null; ShowDirectory(); continue; }
            }
            outcome = null;
            record.activeUnitId = target.id;
            bool checkpointSaved = TrainingReviewPersistence.Save(record, slotId);
            IsUnitRunning = true;
            TrainingRoomExitGuidance.SetPracticeUnitActive(true);
            RenderDirectory();
            hud.SetSubmoduleExpanded(false);
            var routine = new TrainingReviewUnitRoutine(runUnit(target));
            activeUnitRoutine = routine;
            try
            {
                activeUnitCoroutine = StartCoroutine(routine);
                while (!routine.IsCompleted && pendingUnit == null && SaveSlotManager.ActiveSlotId == slotId)
                    yield return null;
            }
            finally { StopActiveUnit(); }
            try
            {
                if (afterUnitCleanup != null) yield return afterUnitCleanup();
            }
            finally
            {
                IsUnitRunning = false;
                TrainingRoomExitGuidance.SetPracticeUnitActive(false);
            }
            if (SaveSlotManager.ActiveSlotId != slotId) yield break;
            if (!routine.Succeeded) outcome = null;
            if (routine.Error != null)
            {
                outcome = null;
                Debug.LogError("Targeted review could not finish: " + routine.Error);
            }
            if (pendingUnit != null)
            {
                selected = pendingUnit;
                pendingUnit = null;
                outcome = null;
                record.activeUnitId = string.Empty;
                TrainingReviewPersistence.Save(record, slotId);
                ShowDirectory();
                continue;
            }
            bool saved = false;
            if (outcome != null && SaveSlotManager.ActiveSlotId == slotId)
            {
                TrainingReviewResult prior = record.results.Find(item => item != null && item.unitId == target.id);
                outcome.attempts = (prior?.attempts ?? 0) + 1;
                outcome.completedAtUtc = DateTime.UtcNow.ToString("o", CultureInfo.InvariantCulture);
                outcome.hasSourceBaseline = true;
                outcome.sourceRecordedAtUtc = target.sourceRecordedAtUtc;
                record.results.RemoveAll(item => item == null || item.unitId == target.id);
                record.results.Add(outcome);
                record.activeUnitId = string.Empty;
                saved = TrainingReviewPersistence.Save(record, slotId);
            }
            SetText(resultTitle, outcome == null ? "Practice could not finish" : "Practice complete: " + target.title);
            string score = outcome == null ? "No result was recorded. You can retry this unit."
                : (outcome.hasAssessment ? $"Targeted review score: {outcome.score:0.##} / {outcome.maxScore:0.##}\n" : "Learning material completed (unscored).\n")
                    + "Current mastery: " + (outcome.mastered ? "Mastered" : "Needs review") + "\n" + outcome.feedback;
            SetText(resultDescription, score + "\n\nOfficial total unchanged. Your best full-learning scores are kept."
                + (outcome != null && !saved ? "\nSaving failed. This result is available only for this visit." : "")
                + (!checkpointSaved ? "\nThe practice checkpoint could not be saved." : ""));
            resultAction = 0;
            nextButton.interactable = FindNextWeak(target.id) != null;
            resultPanel.SetActive(true);
            ScrollRect resultScroll = resultDescription.GetComponentInParent<ScrollRect>();
            if (resultScroll != null)
            {
                Canvas.ForceUpdateCanvases();
                resultScroll.StopMovement();
                resultScroll.verticalNormalizedPosition = 1f;
            }
            while (resultAction == 0 && SaveSlotManager.ActiveSlotId == slotId) yield return null;
            resultPanel.SetActive(false);
            if (SaveSlotManager.ActiveSlotId != slotId) yield break;
            selected = resultAction == 2 ? FindNextWeak(target.id) : null;
            directoryMessage = null;
            ShowDirectory();
        }
    }

    public void SetUnitResult(float score, float maxScore, bool hasAssessment, string feedback = null, bool? mastered = null)
    {
        if (TrainingRoomVisitReset.IsRestoring || !IsPractice || !IsUnitRunning || IsUnitSwitchRequested || selected == null || !Finite(score) || !Finite(maxScore)) return;
        maxScore = Mathf.Max(0f, maxScore);
        score = Mathf.Clamp(score, 0f, maxScore);
        outcome = new TrainingReviewResult
        {
            unitId = selected.id, score = score, maxScore = maxScore, hasAssessment = hasAssessment,
            mastered = hasAssessment
                ? ConceptRoomResultsPersistence.IsSubmoduleMastered(true, score, maxScore)
                : mastered ?? true,
            feedback = feedback ?? string.Empty
        };
    }

    private static bool Finite(float value) => !float.IsNaN(value) && !float.IsInfinity(value);
    private bool NeedsReview(TrainingReviewUnit unit) => TrainingReviewPersistence.FindLatest(record, unit)?.mastered is bool mastered ? !mastered : unit.needsReview;
    private TrainingReviewUnit FindDefaultReviewUnit() => units.FirstOrDefault(NeedsReview);
    private TrainingReviewUnit FindNextWeak(string excludedId) => units.FirstOrDefault(unit => unit.id != excludedId && NeedsReview(unit));
    private void ChooseFullRun() { if (ConceptRoomPauseController.IsGameplayInputBlocked) return; IsPractice = false; modeChosen = true; }
    private void ChoosePractice() { if (ConceptRoomPauseController.IsGameplayInputBlocked || !practiceButton.interactable) return; IsPractice = true; modeChosen = true; }
    private void ReturnToDirectory() { if (!ConceptRoomPauseController.IsGameplayInputBlocked) resultAction = 1; }
    private void NextWeakUnit() { if (!ConceptRoomPauseController.IsGameplayInputBlocked) resultAction = 2; }
    private void ConfirmUnit() { if (!ConceptRoomPauseController.IsGameplayInputBlocked) contextAction = 1; }
    private void CancelUnit() { if (!ConceptRoomPauseController.IsGameplayInputBlocked) contextAction = -1; }
    private void SelectUnit(string id)
    {
        if (!IsPractice || ConceptRoomPauseController.IsGameplayInputBlocked) return;
        TrainingReviewUnit target = units.Find(unit => unit.id == id);
        if (target == null) return;
        if (IsUnitRunning)
        {
            if (target != selected) pendingUnit = target;
            return;
        }
        if (selected == null) selected = target;
    }
    private void ShowDirectory()
    {
        RenderDirectory();
        hud.SetHudCollapsed(false, true);
        hud.SetSubmoduleExpanded(true);
    }
    private void RenderDirectory()
    {
        int masteredCount = units.Count(unit => !NeedsReview(unit) && (unit.hasOriginalResult || TrainingReviewPersistence.FindLatest(record, unit) != null));
        var model = new ConceptRoomStatusHudViewModel
        {
            roomName = displayName, status = IsUnitRunning ? "Targeted practice in progress" : "Choose review content",
            isPractice = true, hasSessionData = true, hasTopicData = true,
            completedTopicCount = masteredCount, totalTopicCount = units.Count,
            currentTopic = IsUnitRunning ? selected.title : "Select a row to practise",
            topicSummary = directoryMessage ?? "Orange: needs review • Purple: review passed",
            yarnProgress01 = units.Count > 0 ? (float)masteredCount / units.Count : 0,
            score = outcome?.score ?? 0, maxScore = outcome?.maxScore ?? 0,
            practiceScoreAvailable = outcome != null && outcome.hasAssessment,
            allTopicsCompleteText = "All recorded content mastered"
        };
        foreach (TrainingReviewUnit unit in units)
        {
            TrainingReviewResult latest = TrainingReviewPersistence.FindLatest(record, unit);
            bool needsReview = NeedsReview(unit);
            bool passedInReview = latest?.mastered == true && (unit.needsReview || !unit.hasOriginalResult);
            string assessmentScore = !unit.hasOriginalResult ? "Unavailable"
                : unit.hasAssessment ? $"{unit.score:0.##} / {unit.maxScore:0.##}" : "Completed (unscored)";
            string reviewScore = latest == null ? "None since full learning"
                : latest.hasAssessment ? $"{latest.score:0.##} / {latest.maxScore:0.##}" : "Completed (unscored)";
            string mastery = !unit.hasOriginalResult && latest == null ? "Not assessed"
                : needsReview ? "Needs review"
                : passedInReview ? "Mastered in targeted review" : "Mastered in full learning";
            model.submodules.Add(new ConceptRoomSubmoduleHudItem
            {
                objectiveId = unit.id,
                title = unit.title + "\nLatest full learning: " + assessmentScore
                    + "\nLatest targeted review: " + reviewScore + "\nCurrent mastery: " + mastery,
                state = IsUnitRunning && selected == unit ? ConceptRoomSubmoduleHudState.Current
                    : needsReview || (!unit.hasOriginalResult && latest == null) ? ConceptRoomSubmoduleHudState.Pending : ConceptRoomSubmoduleHudState.Completed,
                stateLabel = IsUnitRunning && selected == unit ? "NOW" : needsReview ? "REVIEW"
                    : !unit.hasOriginalResult && latest == null ? "OPEN" : passedInReview ? "REVIEW\nPASS" : "FULL\nPASS",
                needsReview = needsReview,
                passedInReview = passedInReview,
                selectable = !IsUnitRunning || selected != unit
            });
        }
        hud.Render(model);
    }
    private void HidePanels()
    {
        if (modePanel != null) modePanel.SetActive(false);
        if (resultPanel != null) resultPanel.SetActive(false);
        if (contextPanel != null) contextPanel.SetActive(false);
    }
    private static void SetText(TMP_Text text, string value) { if (text != null) text.text = value; }
}
