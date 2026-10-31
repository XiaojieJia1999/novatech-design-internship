using System;
using System.Collections.Generic;

[Serializable]
public class ProjectIntroductionTaskData
{
    public string taskId;
    public string projectName;
    public string projectTitle;
    public string projectContext;
    public string projectGoal;
    public string instruction;
    public string finalTakeaway;
    public string briefImageResourcePath;
    public List<ProjectIntroductionGoalData> goals = new List<ProjectIntroductionGoalData>();
    public List<string> situationPoints = new List<string>();
    public List<string> goalPoints = new List<string>();
    public List<ProjectIntroductionVisualData> visuals = new List<ProjectIntroductionVisualData>();
    public List<ProjectIntroductionStakeholderData> stakeholders = new List<ProjectIntroductionStakeholderData>();
    public List<ProjectIntroductionConceptData> concepts = new List<ProjectIntroductionConceptData>();
    public List<ProjectIntroductionOpportunityData> opportunities = new List<ProjectIntroductionOpportunityData>();
    public List<ProjectIntroductionRoadmapStepData> roadmap = new List<ProjectIntroductionRoadmapStepData>();
}

[Serializable]
public class ProjectIntroductionVisualData
{
    public string visualId;
    public string title;
    public string caption;
    public string imageResourcePath;
}

[Serializable]
public class ProjectIntroductionStakeholderData
{
    public string stakeholderId;
    public string role;
    public string need;
    public string developmentStepConnection;
}

[Serializable]
public class ProjectIntroductionConceptData
{
    public string conceptId;
    public string label;
    public string definition;
    public string focus;
    public string imageResourcePath;
    public List<string> examples = new List<string>();
}

[Serializable]
public class ProjectIntroductionOpportunityData
{
    public string itemId;
    public string title;
    public string projectProblem;
    public string conceptOpportunity;
    public string evidence;
    public string imageResourcePath;
    public string imageTitle;
    public List<string> correctConceptIds = new List<string>();
    public string correctFeedback;
    public string wrongFeedback;
    public string designValue;
}

[Serializable]
public class ProjectIntroductionRoadmapStepData
{
    public string step;
    public string title;
    public string task;
    public string imageResourcePath;
    public string outputLabel;
}

[Serializable]
public class ProjectIntroductionGoalData
{
    public string goalId;
    public string title;
    public string currentProblem;
    public string desiredState;
    public string imageResourcePath;
}
