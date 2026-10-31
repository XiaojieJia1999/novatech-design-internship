using System;
using System.Collections.Generic;

[Serializable]
public class ConceptTestTaskData
{
    public int contentVersion;
    public string taskId;
    public string projectTitle;
    public string projectContext;
    public string adoptedConceptName;
    public string instruction;
    public string failureIntroTitle;
    public string failureIntroText;
    public string finalConclusion;
    public string failureIntroVisualResourcePath;
    public string failureIntroVisualTitle;
    public string failureIntroVisualDescription;
    public string summaryVisualResourcePath;
    public string summaryVisualTitle;
    public string summaryVisualDescription;
    public List<ConceptTestRequirementData> requirements = new List<ConceptTestRequirementData>();
    public List<ConceptTestDiagnosisStepData> diagnosisSteps = new List<ConceptTestDiagnosisStepData>();
}

[Serializable]
public class ConceptTestRequirementData
{
    public string requirementId;
    public string displayId;
    public string priority;
    public string label;
    public string threshold;
    public string illustrationResourcePath;
    public string illustrationTitle;
    public string illustrationDescription;
    public List<ConceptTestResultMetricData> resultMetrics = new List<ConceptTestResultMetricData>();
    public List<ConceptTestOptionData> objectiveOptions = new List<ConceptTestOptionData>();
    public List<ConceptTestOptionData> methodOptions = new List<ConceptTestOptionData>();
    public List<ConceptTestOptionData> metricOptions = new List<ConceptTestOptionData>();
    public List<ConceptTestOptionData> passCriteriaOptions = new List<ConceptTestOptionData>();
    public string correctObjectiveId;
    public string correctMethodId;
    public string correctMetricId;
    public string correctPassCriteriaId;
    public string testResult;
    public string status;
    public string passFeedback;
    public string inconclusiveFeedback;
}

[Serializable]
public class ConceptTestOptionData
{
    public string optionId;
    public string label;
    public string shortLabel;
}

[Serializable]
public class ConceptTestResultMetricData
{
    public string label;
    public string targetText;
    public string observedText;
    public string scopeText;
}

[Serializable]
public class ConceptTestDiagnosisStepData
{
    public string stepId;
    public string title;
    public string prompt;
    public string evidence;
    public string beforeSubmitVisualResourcePath;
    public string beforeSubmitVisualTitle;
    public string beforeSubmitVisualDescription;
    public string afterSubmitVisualResourcePath;
    public string afterSubmitVisualTitle;
    public string afterSubmitVisualDescription;
    public List<ConceptTestOptionData> options = new List<ConceptTestOptionData>();
    public string correctOptionId;
    public string correctFeedback;
    public string wrongFeedback;
}
