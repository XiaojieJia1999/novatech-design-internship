using System;
using System.Collections.Generic;

[Serializable]
public class RequirementGenerationTaskData
{
    public string taskId;
    public string instruction;
    public string priorityGuide;
    public string coachYarnNode;
    public string projectTitle;
    public string projectContext;
    public List<StakeholderStatementData> statements = new List<StakeholderStatementData>();
}

[Serializable]
public class StakeholderStatementData
{
    public string statementId;
    public string stakeholderName;
    public string role;
    public string avatarSpritePath;
    public string imageResourcePath;
    public string imageTitle;
    public string speakerYarnNode;
    public string statement;
    public string priority;
    public List<string> industry40Tags = new List<string>();
    public List<CustomerNeedOption> needOptions = new List<CustomerNeedOption>();
    public List<RequirementOption> requirementOptions = new List<RequirementOption>();
    public List<string> correctNeedIds = new List<string>();
    public List<string> correctRequirementIds = new List<string>();
    public string correctFeedback;
    public string wrongFeedback;
}

[Serializable]
public class CustomerNeedOption
{
    public string needId;
    public string text;
    public string feedback;
}

[Serializable]
public class RequirementOption
{
    public string requirementId;
    public string text;
    public string linkedNeedId;
    public string metric;
    public string verificationMethod;
    public string feedback;
}
