using System.Collections.Generic;
using System.Linq;

// Presentation adapter: assessment, shuffling and scoring stay in the session controller.
public partial class ConceptTestMinigameController
{
    private string activePlanningKey = ObjectiveKey;
    private string visualPlanningRequirementId;
    private bool visualPlanningRevisionMode;
    private readonly Dictionary<string, HashSet<string>> expertCorrectedCells = new Dictionary<string, HashSet<string>>();

    private void BuildVisualPlanningOptions(ConceptTestRequirementData requirement, bool revisionMode)
    {
        ClearOptions();
        var plan = plans[requirement.requirementId];
        var editable = revisionMode
            ? new HashSet<string>(GetCurrentRevisionPageCells().Select(cell => cell.key))
            : new HashSet<string>(planningKeys);
        bool changedRequirement = visualPlanningRequirementId != requirement.requirementId
            || visualPlanningRevisionMode != revisionMode;
        if (!planningKeys.Contains(activePlanningKey) || (revisionMode && changedRequirement))
            activePlanningKey = planningKeys.FirstOrDefault(editable.Contains) ?? ObjectiveKey;
        visualPlanningRequirementId = requirement.requirementId;
        visualPlanningRevisionMode = revisionMode;
        string heading = $"{GetRequirementDisplayId(requirement)} · {requirement.label}";
        string body = $"<b>{requirement.priority}</b>\n{requirement.threshold}";
        visualWorkspace.ShowChoices(heading, body, requirement.illustrationResourcePath,
            requirement.illustrationTitle, requirement.illustrationDescription, true);
        visualWorkspace.SetTabs(planningKeys.Select(key => new ConceptTestWorkspaceTab
        {
            key = key,
            label = FormatPlanningKey(key),
            selectedSummary = ShortSelection(requirement, plan, key),
            enabled = true,
            readOnly = !editable.Contains(key),
            complete = !string.IsNullOrEmpty(plan.GetSelection(key))
        }).ToList(), activePlanningKey, key =>
        {
            if (phase != (revisionMode ? Phase.MatrixRevision : Phase.Planning) || !planningKeys.Contains(key)) return;
            activePlanningKey = key;
            BuildVisualPlanningOptions(requirement, revisionMode);
            RefreshPrimaryButton();
            NotifySessionStateChanged();
        });

        string selectedKey = activePlanningKey;
        bool readOnly = !editable.Contains(selectedKey);
        if (revisionMode)
            SetGuide(readOnly
                ? "Verified answer (read only). Switch to another category to review or revise its answer."
                : IsLastRevisionPage()
                    ? "Review all four categories, revise the weak answers, then submit all revisions."
                    : "Review all four categories and revise the weak answers, then select Next Verification.");
        var options = GetShuffledOptions(GetOptionsForKey(requirement, selectedKey), $"planning:{requirement.requirementId}:{selectedKey}");
        for (int i = 0; i < options.Count && i < choiceSlots.Count; i++)
        {
            var option = options[i];
            var slot = choiceSlots[i];
            slot.SetActive(true);
            slot.SetText(option.label);
            slot.SetInteractable(!readOnly);
            bool selected = plan.GetSelection(selectedKey) == option.optionId;
            slot.SetState(readOnly
                ? selected ? ConceptTestOptionState.Correct : ConceptTestOptionState.Disabled
                : selected ? ConceptTestOptionState.Selected : ConceptTestOptionState.Normal);
            string selectedId = option.optionId;
            slot.SetClickAction(() =>
            {
                if (phase != (revisionMode ? Phase.MatrixRevision : Phase.Planning) || readOnly) return;
                plan.SetSelection(selectedKey, selectedId);
                BuildVisualPlanningOptions(requirement, revisionMode);
                SetContent(revisionMode ? BuildRevisionOverviewText() : BuildPlanningText(requirement, false));
                RefreshPrimaryButton();
                NotifySessionStateChanged();
            });
        }
        RefreshActiveChoiceLayouts();
    }

    private string ShortSelection(ConceptTestRequirementData requirement, ConceptTestRequirementPlan plan, string key)
    {
        var option = GetOptionsForKey(requirement, key).FirstOrDefault(item => item.optionId == plan.GetSelection(key));
        return option == null ? "Not selected" : string.IsNullOrWhiteSpace(option.shortLabel) ? option.label : option.shortLabel;
    }

    private void ShowVisualMatrix()
    {
        if (visualWorkspace == null) return;
        var rows = new List<ConceptTestWorkspaceRow>();
        foreach (var requirement in taskData.requirements)
        {
            var plan = plans[requirement.requirementId];
            var row = new ConceptTestWorkspaceRow
            {
                id = GetRequirementDisplayId(requirement), title = requirement.label, priority = requirement.priority,
                imagePath = requirement.illustrationResourcePath, imageTitle = requirement.illustrationTitle,
                cells = new List<ConceptTestWorkspaceCell>()
            };
            foreach (string key in planningKeys)
            {
                bool corrected = expertCorrectedCells.TryGetValue(requirement.requirementId, out var keys) && keys.Contains(key);
                row.cells.Add(new ConceptTestWorkspaceCell
                {
                    key = key, title = FormatPlanningKey(key), summary = ShortSelection(requirement, plan, key),
                    detail = GetSelectedLabel(GetOptionsForKey(requirement, key), plan.GetSelection(key)),
                    state = corrected ? ConceptTestWorkspaceCellState.Corrected
                        : IsCellCorrect(requirement, plan, key) ? ConceptTestWorkspaceCellState.Valid : ConceptTestWorkspaceCellState.Weak
                });
            }
            rows.Add(row);
        }
        visualWorkspace.ShowMatrix(rows, (index, key) =>
        {
            if (phase != Phase.MatrixReview || index < 0 || index >= taskData.requirements.Count) return;
            string requirementId = taskData.requirements[index].requirementId;
            // Start with the inspected row, then visit every other weak requirement.
            // Rotating the queue avoids skipping earlier weak rows when a later one is opened.
            ShowMatrixRevision(true, requirementId);
            if (revisionPageIndex > 0)
            {
                var order = revisionPageRequirementIds.Skip(revisionPageIndex).Concat(revisionPageRequirementIds.Take(revisionPageIndex)).ToList();
                revisionPageRequirementIds.Clear();
                revisionPageRequirementIds.AddRange(order);
                revisionPageIndex = 0;
            }
            activePlanningKey = key;
            ShowCurrentRevisionPage();
        });
    }

    private void ShowVisualResults()
    {
        if (visualWorkspace == null) return;
        visualWorkspace.ShowResults(taskData.requirements.Select(requirement =>
        {
            bool valid = CountCorrectCells(requirement, plans[requirement.requirementId]) == planningKeys.Length;
            return new ConceptTestWorkspaceResult
            {
                id = GetRequirementDisplayId(requirement), title = requirement.label,
                imagePath = requirement.illustrationResourcePath, imageTitle = requirement.illustrationTitle,
                status = valid ? requirement.status : "Inconclusive",
                summary = !valid ? requirement.inconclusiveFeedback
                    : requirement.resultMetrics != null && requirement.resultMetrics.Count > 0 ? requirement.passFeedback : requirement.testResult,
                metrics = requirement.resultMetrics ?? new List<ConceptTestResultMetricData>()
            };
        }).ToList());
    }

    private void ShowVisualDiagnosis(ConceptTestDiagnosisStepData step, bool reveal)
    {
        if (visualWorkspace == null) return;
        bool correct = selectedDiagnosisOptionId == step.correctOptionId;
        string body = reveal ? $"<b>Evidence</b>\n{step.evidence}\n\n<b>Decision review</b>\n{(correct ? step.correctFeedback : step.wrongFeedback)}" : step.prompt;
        visualWorkspace.ShowChoices(step.title, reveal ? string.Empty : body,
            reveal ? step.afterSubmitVisualResourcePath : step.beforeSubmitVisualResourcePath,
            reveal ? step.afterSubmitVisualTitle : step.beforeSubmitVisualTitle,
            reveal ? step.afterSubmitVisualDescription : step.beforeSubmitVisualDescription, false);
        visualWorkspace.SetDiagnosisFeedback(reveal ? body : string.Empty);
    }
}
