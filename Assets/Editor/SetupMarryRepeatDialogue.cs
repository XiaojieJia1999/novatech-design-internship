using System;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>Checks Marry’s stage resolver and the result triggers in the three hubs.</summary>
public static class SetupMarryRepeatDialogue
{
    private const string ControllerObjectName = "MarryProgressionVisibility";

    private sealed class SceneConfiguration
    {
        public SceneConfiguration(string path, MarryProgressionStage stage)
        {
            Path = path;
            Stage = stage;
        }

        public string Path { get; }
        public MarryProgressionStage Stage { get; }
    }

    private static readonly SceneConfiguration[] SceneConfigurations =
    {
        new SceneConfiguration("Assets/Scenes/Room1.unity", MarryProgressionStage.Onboarding),
        new SceneConfiguration("Assets/Scenes/GameScene2.unity", MarryProgressionStage.ConceptTraining),
        new SceneConfiguration("Assets/Scenes/GameSceneProject.unity", MarryProgressionStage.ProductDesign)
    };

    [MenuItem("Tools/Dialogue/Validate Marry Progression Visibility")]
    public static void Validate()
    {
        Scene originalActiveScene = SceneManager.GetActiveScene();

        try
        {
            ValidateResolverTruthTable();
            foreach (SceneConfiguration configuration in SceneConfigurations)
                ValidateScene(configuration);
        }
        finally
        {
            if (originalActiveScene.IsValid() && originalActiveScene.isLoaded)
                SceneManager.SetActiveScene(originalActiveScene);
        }

        Debug.Log("SetupMarryRepeatDialogue: Marry progression visibility validation passed for Room1, GameScene2, and GameSceneProject.");
    }

    private static void ValidateScene(SceneConfiguration configuration)
    {
        Scene scene = SceneManager.GetSceneByPath(configuration.Path);
        bool openedForValidation = !scene.IsValid() || !scene.isLoaded;
        if (openedForValidation)
            scene = EditorSceneManager.OpenScene(configuration.Path, OpenSceneMode.Additive);

        try
        {
            GameObject trigger = FindSceneObject(scene, "ResultTrigger");
            GameObject controllerObject = FindSceneObject(scene, ControllerObjectName);
            MarryProgressionVisibility controller = controllerObject == null
                ? null
                : controllerObject.GetComponent<MarryProgressionVisibility>();

            if (trigger == null || !trigger.activeSelf)
                throw new InvalidOperationException($"{configuration.Path} must contain an active-by-default ResultTrigger.");
            if (controller == null)
                throw new InvalidOperationException($"{configuration.Path} is missing {ControllerObjectName}.");
            if (controller.VisibleStage != configuration.Stage || controller.VisibilityRoot != trigger)
                throw new InvalidOperationException($"{configuration.Path} has an invalid Marry stage or target binding.");
            if (controller.DialogueRunner == null || controller.DialogueRunner.gameObject.scene != scene)
                throw new InvalidOperationException($"{configuration.Path} has an invalid Marry DialogueRunner binding.");

            ValidateExpectedResultTrigger(configuration, trigger);
        }
        finally
        {
            if (openedForValidation && scene.IsValid() && scene.isLoaded)
                EditorSceneManager.CloseScene(scene, true);
        }
    }

    private static void ValidateExpectedResultTrigger(SceneConfiguration configuration, GameObject trigger)
    {
        bool valid;
        switch (configuration.Stage)
        {
            case MarryProgressionStage.Onboarding:
                valid = IsRepeatable(trigger.GetComponent<ConceptStatsResultTrigger>())
                    && trigger.GetComponent<ConceptRoomResultTrigger>() == null
                    && trigger.GetComponent<ProductDesignResultTrigger>() == null;
                break;
            case MarryProgressionStage.ConceptTraining:
                valid = trigger.GetComponent<ConceptStatsResultTrigger>() == null
                    && IsRepeatable(trigger.GetComponent<ConceptRoomResultTrigger>())
                    && trigger.GetComponent<ProductDesignResultTrigger>() == null;
                break;
            case MarryProgressionStage.ProductDesign:
                valid = trigger.GetComponent<ConceptStatsResultTrigger>() == null
                    && trigger.GetComponent<ConceptRoomResultTrigger>() == null
                    && IsRepeatable(trigger.GetComponent<ProductDesignResultTrigger>());
                break;
            default:
                valid = false;
                break;
        }

        if (!valid)
            throw new InvalidOperationException($"{configuration.Path}/ResultTrigger has invalid stage-specific result components.");
    }

    private static bool IsRepeatable(ConceptStatsResultTrigger trigger)
    {
        return trigger != null && !trigger.triggerOnce;
    }

    private static bool IsRepeatable(ConceptRoomResultTrigger trigger)
    {
        return trigger != null && !trigger.triggerOnce;
    }

    private static bool IsRepeatable(ProductDesignResultTrigger trigger)
    {
        return trigger != null && !trigger.triggerOnce;
    }

    private static void ValidateResolverTruthTable()
    {
        AssertStage(false, false, false, false, MarryProgressionStage.Onboarding);
        AssertStage(false, false, true, false, MarryProgressionStage.Onboarding);
        AssertStage(true, false, false, false, MarryProgressionStage.ConceptTraining);
        AssertStage(true, true, false, true, MarryProgressionStage.ConceptTraining);
        AssertStage(true, true, false, false, MarryProgressionStage.ProductDesign);
    }

    private static void AssertStage(
        bool onboardingSignedOff,
        bool allConceptRoomsSignedOff,
        bool onboardingReviewPending,
        bool conceptReviewPending,
        MarryProgressionStage expected)
    {
        MarryProgressionStage actual = MarryProgressionStageResolver.Resolve(
            onboardingSignedOff,
            allConceptRoomsSignedOff,
            onboardingReviewPending,
            conceptReviewPending);
        if (actual != expected)
            throw new InvalidOperationException($"Marry stage truth-table failure. Expected {expected}, got {actual}.");
    }

    private static GameObject FindSceneObject(Scene scene, string objectName)
    {
        foreach (GameObject root in scene.GetRootGameObjects())
        {
            Transform match = FindChildRecursive(root.transform, objectName);
            if (match != null)
                return match.gameObject;
        }

        return null;
    }

    private static Transform FindChildRecursive(Transform parent, string objectName)
    {
        if (parent.name == objectName)
            return parent;

        for (int i = 0; i < parent.childCount; i++)
        {
            Transform match = FindChildRecursive(parent.GetChild(i), objectName);
            if (match != null)
                return match;
        }

        return null;
    }
}
