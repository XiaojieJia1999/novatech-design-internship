using System;
using System.Collections.Generic;

[Serializable]
public class ConceptDevelopmentTaskData
{
    public int contentVersion = 1;
    public string projectTitle;
    public List<ConceptAbbreviationData> abbreviationGlossary = new List<ConceptAbbreviationData>();
    public List<ConceptSubfunctionData> subfunctions = new List<ConceptSubfunctionData>();
    public ConceptEvaluationData evaluation = new ConceptEvaluationData();
}

[Serializable]
public class ConceptAbbreviationData
{
    public string abbreviation;
    public string fullName;
}

[Serializable]
public class ConceptSubfunctionData
{
    public string functionId;
    public string functionType;
    public string functionLabel;
    public string context;
    public List<ConceptImplementationMethodData> methods = new List<ConceptImplementationMethodData>();
}

[Serializable]
public class ConceptImplementationMethodData
{
    public string methodId;
    public string name;
    public ConceptMethodVisualData visual;
    public string description;
    public string application;
    public string operationalSequence;
    public string systemIntegration;
    public string input;
    public string output;
    public string advantages;
    public string limitations;
    public bool isCorrect;
    public string feedback;
    public ConceptMethodCoverageData coverage = new ConceptMethodCoverageData();
    public string dataImplementation;
}

[Serializable]
public class ConceptMethodVisualData
{
    public string imageResourcePath;
    public string title;
    public string caption;
}

[Serializable]
public class ConceptMethodCoverageData
{
    public string principleDomain;
    public List<string> dataRoles = new List<string>();
    public List<string> industry40Concepts = new List<string>();
}

[Serializable]
public class ConceptEvaluationData
{
    public string expertConceptId;
    public ConceptMethodVisualData generationVisual;
    public List<ConceptRequirementData> requirements = new List<ConceptRequirementData>();
    public List<ConceptAlternativeData> concepts = new List<ConceptAlternativeData>();
}

[Serializable]
public class ConceptRequirementData
{
    public string requirementId;
    public string name;
    public string priority;
    public string target;
}

[Serializable]
public class ConceptAlternativeData
{
    public string conceptId;
    public string name;
    public ConceptMethodVisualData visual;
    public string summary;
    public string description;
    public ConceptImplementationSummaryData implementations = new ConceptImplementationSummaryData();
    public List<ConceptMethodSelectionData> methodSelections = new List<ConceptMethodSelectionData>();
    public int selectionScore;
    public string comparison;
    public List<ConceptRequirementIndicatorData> indicators = new List<ConceptRequirementIndicatorData>();
}

[Serializable]
public class ConceptMethodSelectionData
{
    public string functionId;
    public List<string> methodIds = new List<string>();
}

[Serializable]
public class ConceptImplementationSummaryData
{
    public string physical;
    public string control;
    public string data;
    public string industry40;
}

[Serializable]
public class ConceptRequirementIndicatorData
{
    public string requirementId;
    public string value;
}
