using System;
using System.Collections.Generic;

[Serializable]
public class FunctionModelingTaskData
{
    public string taskId;
    public string projectTitle;
    public string projectContext;
    public string instruction;
    public string boundaryImageResourcePath;
    public string boundaryImageTitle;
    public List<RequirementSummaryData> requirements = new List<RequirementSummaryData>();
    public List<OverallFunctionOptionData> overallFunctionOptions = new List<OverallFunctionOptionData>();
    public List<string> inputs = new List<string>();
    public List<string> outputs = new List<string>();
    public List<FunctionBlockOptionData> subfunctionOptions = new List<FunctionBlockOptionData>();
    public List<FunctionDiagramBlockData> diagramBlocks = new List<FunctionDiagramBlockData>();
    public List<FunctionDiagramConnectionData> diagramConnections = new List<FunctionDiagramConnectionData>();
}

[Serializable]
public class RequirementSummaryData
{
    public string requirementId;
    public string text;
}

[Serializable]
public class OverallFunctionOptionData
{
    public string optionId;
    public string text;
    public bool isCorrect;
    public string feedback;
}

[Serializable]
public class FunctionBlockOptionData
{
    public string functionId;
    public string label;
    public string functionType;
    public string imageResourcePath;
    public string imageTitle;
    public string description;
    public bool isCorrect;
    public List<string> requirementIds = new List<string>();
}

public static class FunctionModelingFunctionTypes
{
    public const string Physical = "physical";
    public const string Control = "control";
    public const string Data = "data";

    public static string Normalize(string functionType)
    {
        string normalized = string.IsNullOrWhiteSpace(functionType)
            ? string.Empty
            : functionType.Trim().ToLowerInvariant();

        if (normalized == Control)
            return Control;
        if (normalized == Data)
            return Data;
        return Physical;
    }

    public static string GetDisplayName(string functionType)
    {
        switch (Normalize(functionType))
        {
            case Control: return "CONTROL";
            case Data: return "DATA";
            default: return "PHYSICAL";
        }
    }

    public static int GetSortOrder(string functionType)
    {
        switch (Normalize(functionType))
        {
            case Control: return 1;
            case Data: return 2;
            default: return 0;
        }
    }
}

[Serializable]
public class FunctionDiagramBlockData
{
    public string functionId;
    public string label;
    public float width = 140f;
    public float height = 64f;
    public FunctionDiagramPositionData defaultPosition;
    public List<FunctionDiagramPortData> inputPorts = new List<FunctionDiagramPortData>();
    public List<FunctionDiagramPortData> outputPorts = new List<FunctionDiagramPortData>();
}

[Serializable]
public class FunctionDiagramPositionData
{
    public float x;
    public float y;
}

[Serializable]
public class FunctionDiagramPortData
{
    public string portId;
    public string label;
}

[Serializable]
public class FunctionDiagramConnectionData
{
    public string fromFunctionId;
    public string fromPortId;
    public string toFunctionId;
    public string toPortId;
    public string flowType;
    public string flowLabel;
    public string feedbackHint;
    public bool prefilled;
}
