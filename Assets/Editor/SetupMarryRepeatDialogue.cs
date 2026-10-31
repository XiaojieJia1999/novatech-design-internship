using System;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Yarn.Unity;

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

    [MenuItem("Tools/Dialogue/Setup Marry Progression Visibility")]
    public static void Execute()
    {
        ThrowIfLoadedTargetSceneIsDirty();
        Scene originalActiveScene = SceneManager.GetActiveScene();

        try
        {
            foreach (SceneConfiguration configuration in SceneConfigurations)
                ConfigureScene(configuration);

            AssetDatabase.SaveAssets();
        }
        finally
        {
            if (originalActiveScene.IsValid() && originalActiveScene.isLoaded)
                SceneManager.SetActiveScene(originalActiveScene);
        }

        Debug.Log("SetupMarryRepeatDialogue: Marry now appears in exactly one progression hub, and each active result dialogue remains repeatable.");
    }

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

    private static void ConfigureScene(SceneConfiguration configuration)
    {
        Scene scene = SceneManager.GetSceneByPath(configuration.Path);
        bool openedForSetup = !scene.IsValid() || !scene.isLoaded;
        if (openedForSetup)
            scene = EditorSceneManager.OpenScene(configuration.Path, OpenSceneMode.Additive);

        try
        {
            GameObject trigger = FindSceneObject(scene, "ResultTrigger");
            if (trigger == null)
                throw new InvalidOperationException($"ResultTrigger not found in {configuration.Path}.");

            bool changed = EnsureExpectedResultTrigger(configuration, trigger);
            DialogueRunner runner = GetConfiguredDialogueRunner(configuration.Stage, trigger)
                ?? FindSceneComponent<DialogueRunner>(scene);
            if (runner == null)
                throw new InvalidOperationException($"DialogueRunner not found in {configuration.Path}.");

            GameObject controllerObject = FindSceneObject(scene, ControllerObjectName);
            if (controllerObject == null)
            {
                controllerObject = new GameObject(ControllerObjectName);
                SceneManager.MoveGameObjectToScene(controllerObject, scene);
                changed = true;
            }

            MarryProgressionVisibility controller = controllerObject.GetComponent<MarryProgressionVisibility>();
            if (controller == null)
            {
                controller = controllerObject.AddComponent<MarryProgressionVisibility>();
                changed = true;
            }

            if (controller.VisibleStage != configuration.Stage
                || controller.VisibilityRoot != trigger
                || controller.DialogueRunner != runner)
            {
                controller.Configure(configuration.Stage, trigger, runner);
                EditorUtility.SetDirty(controller);
                changed = true;
            }

            // Keep the scene-authored default active. The separate controller
            // owns runtime hiding and can therefore also re-enable this root.
            if (!trigger.activeSelf)
            {
                trigger.SetActive(true);
                EditorUtility.SetDirty(trigger);
                changed = true;
            }

            if (changed)
            {
                EditorSceneManager.MarkSceneDirty(scene);
                if (!EditorSceneManager.SaveScene(scene))
                    throw new InvalidOperationException($"Could not save {configuration.Path}.");
            }
        }
        finally
        {
            if (openedForSetup && scene.IsValid() && scene.isLoaded)
                EditorSceneManager.CloseScene(scene, true);
        }
    }

    private static bool EnsureExpectedResultTrigger(SceneConfiguration configuration, GameObject trigger)
    {
        bool changed = false;

        switch (configuration.Stage)
        {
            case MarryProgressionStage.Onboarding:
                changed |= SetRepeatable(trigger.GetComponent<ConceptStatsResultTrigger>());
                changed |= RemoveIfPresent<ConceptRoomResultTrigger>(trigger);
                changed |= RemoveIfPresent<ProductDesignResultTrigger>(trigger);
                RequireComponent<ConceptStatsResultTrigger>(trigger, configuration.Path);
                break;

            case MarryProgressionStage.ConceptTraining:
                changed |= RemoveIfPresent<ConceptStatsResultTrigger>(trigger);
                changed |= SetRepeatable(trigger.GetComponent<ConceptRoomResultTrigger>());
                changed |= RemoveIfPresent<ProductDesignResultTrigger>(trigger);
                RequireComponent<ConceptRoomResultTrigger>(trigger, configuration.Path);
                break;

            case MarryProgressionStage.ProductDesign:
                // The base ResultTrigger prefab contains the onboarding
                // trigger. It is invalid in the project hub and previously
                // emitted an unassigned-runner warning beside the real trigger.
                changed |= RemoveIfPresent<ConceptStatsResultTrigger>(trigger);
                changed |= RemoveIfPresent<ConceptRoomResultTrigger>(trigger);
                changed |= SetRepeatable(trigger.GetComponent<ProductDesignResultTrigger>());
                RequireComponent<ProductDesignResultTrigger>(trigger, configuration.Path);
                break;
        }

        return changed;
    }

    private static DialogueRunner GetConfiguredDialogueRunner(
        MarryProgressionStage stage,
        GameObject trigger)
    {
        switch (stage)
        {
            case MarryProgressionStage.Onboarding:
                return trigger.GetComponent<ConceptStatsResultTrigger>()?.dialogueRunner;
            case MarryProgressionStage.ConceptTraining:
                return trigger.GetComponent<ConceptRoomResultTrigger>()?.dialogueRunner;
            case MarryProgressionStage.ProductDesign:
                return trigger.GetComponent<ProductDesignResultTrigger>()?.dialogueRunner;
            default:
                return null;
        }
    }

    private static bool SetRepeatable(ConceptStatsResultTrigger trigger)
    {
        if (trigger == null || !trigger.triggerOnce)
            return false;

        trigger.triggerOnce = false;
        EditorUtility.SetDirty(trigger);
        return true;
    }

    private static bool SetRepeatable(ConceptRoomResultTrigger trigger)
    {
        if (trigger == null || !trigger.triggerOnce)
            return false;

        trigger.triggerOnce = false;
        EditorUtility.SetDirty(trigger);
        return true;
    }

    private static bool SetRepeatable(ProductDesignResultTrigger trigger)
    {
        if (trigger == null || !trigger.triggerOnce)
            return false;

        trigger.triggerOnce = false;
        EditorUtility.SetDirty(trigger);
        return true;
    }

    private static bool RemoveIfPresent<T>(GameObject gameObject) where T : Component
    {
        T component = gameObject.GetComponent<T>();
        if (component == null)
            return false;

        UnityEngine.Object.DestroyImmediate(component, true);
        return true;
    }

    private static void RequireComponent<T>(GameObject gameObject, string scenePath) where T : Component
    {
        if (gameObject.GetComponent<T>() == null)
            throw new InvalidOperationException($"{scenePath}/ResultTrigger is missing {typeof(T).Name}.");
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

    private static void ThrowIfLoadedTargetSceneIsDirty()
    {
        foreach (SceneConfiguration configuration in SceneConfigurations)
        {
            Scene scene = SceneManager.GetSceneByPath(configuration.Path);
            if (scene.IsValid() && scene.isLoaded && scene.isDirty)
            {
                throw new InvalidOperationException(
                    $"Refusing to configure {configuration.Path} because it contains unsaved manual scene changes. Save or revert those changes first.");
            }
        }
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

    private static T FindSceneComponent<T>(Scene scene) where T : Component
    {
        foreach (GameObject root in scene.GetRootGameObjects())
        {
            T component = root.GetComponentInChildren<T>(true);
            if (component != null)
                return component;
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
