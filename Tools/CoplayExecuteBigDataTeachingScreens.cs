#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;

public static class CoplayExecuteBigDataTeachingScreens
{
    public static string Execute()
    {
        AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
        SetupEditableTeachingScreens.ExecuteBigDataOverwrite();
        string validation = SetupEditableTeachingScreens.ValidateBigDataTeachingScreens();
        Debug.Log($"Big Data teaching screens: {validation}");
        return validation;
    }

    public static string ExecuteClassificationFlow()
    {
        AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
        SetupEditableTeachingScreens.ExecuteBigDataClassificationFlowOverwrite();
        string validation = SetupEditableTeachingScreens.ValidateBigDataTeachingScreens();
        Debug.Log($"Big Data classification teaching screen: {validation}");
        return validation;
    }

    public static string ExecuteAnalyticsTasks()
    {
        AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
        string result = SetupEditableTeachingScreens.ExecuteBigDataAnalyticsTasksOverwrite();
        Debug.Log("Big Data analytics tasks: " + result);
        return result;
    }

    public static string ExecuteNoSqlFamilies()
    {
        AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
        string rebuild = SetupEditableTeachingScreens.ExecuteBigDataNoSqlFamiliesOverwrite();
        string validation = SetupEditableTeachingScreens.ValidateBigDataTeachingScreens();
        Debug.Log($"Big Data NoSQL families: {rebuild} {validation}");
        return $"{rebuild} {validation}";
    }

    public static string ExecuteNoSqlFamiliesRebuildOnly()
    {
        return SetupEditableTeachingScreens.ExecuteBigDataNoSqlFamiliesOverwrite();
    }

    public static string ExecuteGraphTopic()
    {
        AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
        string rebuild = SetupEditableTeachingScreens.ExecuteBigDataGraphTopicOverwrite();
        string validation = SetupEditableTeachingScreens.ValidateBigDataTeachingScreens();
        Debug.Log($"Big Data graph topic: {rebuild} {validation}");
        return $"{rebuild} {validation}";
    }

    public static string ExecuteGraphTopicRebuildOnly()
    {
        return SetupEditableTeachingScreens.ExecuteBigDataGraphTopicOverwrite();
    }

    public static string ExecuteGraphModelRebuildOnly()
    {
        return SetupEditableTeachingScreens.ExecuteBigDataGraphModelOverwrite();
    }

    public static string ExecutePipelineTopic()
    {
        AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
        string rebuild = SetupEditableTeachingScreens.ExecuteBigDataPipelineTopicOverwrite();
        string validation = SetupEditableTeachingScreens.ValidateBigDataTeachingScreens();
        Debug.Log($"Big Data pipeline topic: {rebuild} {validation}");
        return $"{rebuild} {validation}";
    }

    public static string ExecutePipelineTopicRebuildOnly()
    {
        return SetupEditableTeachingScreens.ExecuteBigDataPipelineTopicOverwrite();
    }

    public static string ExecuteRequirementsMeasurable()
    {
        AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
        string rebuild = SetupEditableTeachingScreens.ExecuteBigDataRequirementsMeasurableOverwrite();
        string validation = SetupEditableTeachingScreens.ValidateBigDataTeachingScreens();
        Debug.Log($"Big Data measurable requirement: {rebuild} {validation}");
        return $"{rebuild} {validation}";
    }

    public static string ExecuteRequirementsMeasurableRebuildOnly()
    {
        return SetupEditableTeachingScreens.ExecuteBigDataRequirementsMeasurableOverwrite();
    }

    public static string Validate()
    {
        return SetupEditableTeachingScreens.ValidateBigDataTeachingScreens();
    }

    public static string ExecuteConceptExplanations()
    {
        AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
        SetupEditableTeachingScreens.ExecuteBigDataConceptExplanationOverwrite();
        string validation = SetupEditableTeachingScreens.ValidateBigDataTeachingScreens();
        Debug.Log($"Big Data concept explanations: {validation}");
        return validation;
    }

    public static string ExecuteRegressionMetrics()
    {
        AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
        string validation = SetupEditableTeachingScreens.ValidateBigDataTeachingScreens();
        Debug.Log($"Big Data regression metrics visual refreshed: {validation}");
        return validation;
    }

    public static string ExecuteBatch1() => SetupEditableTeachingScreens.ExecuteBigDataRangeOverwrite(0, 5);
    public static string ExecuteBatch2() => SetupEditableTeachingScreens.ExecuteBigDataRangeOverwrite(5, 5);
    public static string ExecuteBatch3() => SetupEditableTeachingScreens.ExecuteBigDataRangeOverwrite(10, 5);
    public static string ExecuteBatch4() => SetupEditableTeachingScreens.ExecuteBigDataRangeOverwrite(15, 5);
    public static string ExecuteBatch5() => SetupEditableTeachingScreens.ExecuteBigDataRangeOverwrite(20, 5);
    public static string ExecuteBatch6() => SetupEditableTeachingScreens.ExecuteBigDataRangeOverwrite(25, 5);
    public static string ExecuteBatch7() => SetupEditableTeachingScreens.ExecuteBigDataRangeOverwrite(30, 5);
    public static string ExecuteBatch8() => SetupEditableTeachingScreens.ExecuteBigDataRangeOverwrite(35, 5);

    public static string ExecuteExpandedExplanations()
    {
        AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
        SetupEditableTeachingScreens.ExecuteBigDataExpandedExplanationOverwrite();
        string validation = SetupEditableTeachingScreens.ValidateBigDataTeachingScreens();
        Debug.Log($"Big Data expanded explanations: {validation}");
        return validation;
    }
}
#endif
