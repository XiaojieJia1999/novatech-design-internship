using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Applies a stronger, scene-local guidance pulse to the two internship hubs.
/// The tool only edits existing ObjectBlinker parameters and marker opacity;
/// it does not rebuild scene art, move objects, or change routing components.
/// </summary>
public static class EnhanceHubBlinkGuidance
{
    private sealed class Profile
    {
        public string ScenePath;
        public string BackupPath;
        public string VisualName;
        public string[] TargetNames;
        public float BaseAlpha;
        public float BlinkSpeed;
        public float HighlightAmount;
        public float MinGlowAlpha;
        public float MaxGlowAlpha;
        public float GlowScale;
        public float PulseScaleAmount;
        public float MinLightIntensity;
        public float MaxLightIntensity;
        public float LightInnerRadius;
        public float LightOuterRadius;
    }

    private static readonly Profile[] Profiles =
    {
        new Profile
        {
            ScenePath = "Assets/Scenes/GameScene2.unity",
            BackupPath = "Temp/SceneBackups/GameScene2_before_stronger_blink_20260730.unity",
            VisualName = "ConceptLearningGuidanceVisual",
            TargetNames = new[]
            {
                "EnterMechantronicsRoomTrigger",
                "EnterCPSRoomTrigger",
                "EnterIoTRoomTrigger",
                "EnterBigDataRoomTrigger",
                "ResultTrigger",
                "ExitTrigger"
            },
            BaseAlpha = 0.78f,
            BlinkSpeed = 1.95f,
            HighlightAmount = 0.95f,
            MinGlowAlpha = 0.04f,
            MaxGlowAlpha = 0.82f,
            GlowScale = 1.45f,
            PulseScaleAmount = 0.16f,
            MinLightIntensity = 0.08f,
            MaxLightIntensity = 1.85f,
            LightInnerRadius = 0.16f,
            LightOuterRadius = 1.42f
        },
        new Profile
        {
            ScenePath = "Assets/Scenes/GameSceneProject.unity",
            BackupPath = "Temp/SceneBackups/GameSceneProject_before_stronger_blink_20260730.unity",
            VisualName = "NovaTechGuidanceVisual",
            TargetNames = new[]
            {
                "EnterProjectIntroductionTrigger",
                "EnterRequirementGenerationTrigger",
                "EnterFunctionModelingTrigger",
                "EnterConceptDevelopmentTrigger",
                "EnterConceptTestingTrigger",
                "ResultTrigger",
                "ExitTrigger"
            },
            BaseAlpha = 0.80f,
            BlinkSpeed = 2.05f,
            HighlightAmount = 0.96f,
            MinGlowAlpha = 0.04f,
            MaxGlowAlpha = 0.85f,
            GlowScale = 1.50f,
            PulseScaleAmount = 0.18f,
            MinLightIntensity = 0.08f,
            MaxLightIntensity = 2.00f,
            LightInnerRadius = 0.18f,
            LightOuterRadius = 1.55f
        }
    };

    [MenuItem("Tools/Internship Hubs/Enhance Blink Guidance")]
    public static void Execute()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
            throw new InvalidOperationException("Exit Play Mode before enhancing hub guidance.");

        string originalScenePath = SceneManager.GetActiveScene().path;

        try
        {
            foreach (Profile profile in Profiles)
            {
                CreateBackupOnce(profile.ScenePath, profile.BackupPath);
                Scene scene = EditorSceneManager.OpenScene(profile.ScenePath, OpenSceneMode.Single);
                ApplyProfile(scene, profile);
                EditorSceneManager.MarkSceneDirty(scene);

                if (!EditorSceneManager.SaveScene(scene))
                    throw new InvalidOperationException($"Could not save {profile.ScenePath}.");

                ValidateProfile(scene, profile);
            }
        }
        finally
        {
            if (!string.IsNullOrEmpty(originalScenePath) && File.Exists(originalScenePath))
                EditorSceneManager.OpenScene(originalScenePath, OpenSceneMode.Single);
        }

        AssetDatabase.Refresh();
        Debug.Log("EnhanceHubBlinkGuidance: Updated 6 GameScene2 and 7 GameSceneProject guidance targets.");
    }

    public static void Schedule()
    {
        EditorApplication.delayCall += Execute;
        Debug.Log("EnhanceHubBlinkGuidance: Update scheduled for the next editor tick.");
    }

    public static void ValidateCurrentScene()
    {
        Scene scene = SceneManager.GetActiveScene();
        Profile profile = Array.Find(Profiles, candidate => candidate.ScenePath == scene.path);
        if (profile == null)
            throw new InvalidOperationException("Open GameScene2 or GameSceneProject before validating hub guidance.");

        ValidateProfile(scene, profile);
        Debug.Log($"EnhanceHubBlinkGuidance: {scene.name} stronger blink validation passed.");
    }

    private static void ApplyProfile(Scene scene, Profile profile)
    {
        foreach (string targetName in profile.TargetNames)
        {
            GameObject target = FindUnique(scene, targetName);
            ObjectBlinker blinker = target.GetComponent<ObjectBlinker>();
            if (blinker == null)
                throw new InvalidOperationException($"{scene.name}/{targetName} is missing ObjectBlinker.");

            Transform visualTransform = target.transform.Find(profile.VisualName);
            SpriteRenderer visual = visualTransform != null ? visualTransform.GetComponent<SpriteRenderer>() : null;
            if (visual == null)
                throw new InvalidOperationException($"{scene.name}/{targetName} is missing {profile.VisualName}.");

            Color markerColor = visual.color;
            markerColor.a = Mathf.Max(markerColor.a, profile.BaseAlpha);
            visual.color = markerColor;

            SerializedObject serializedBlinker = new SerializedObject(blinker);
            SetObjectReference(serializedBlinker, "visualTarget", visual);
            SetFloat(serializedBlinker, "blinkSpeed", profile.BlinkSpeed);
            SetFloat(serializedBlinker, "highlightAmount", profile.HighlightAmount);
            SetFloat(serializedBlinker, "minGlowAlpha", profile.MinGlowAlpha);
            SetFloat(serializedBlinker, "maxGlowAlpha", profile.MaxGlowAlpha);
            SetFloat(serializedBlinker, "glowScale", profile.GlowScale);
            SetFloat(serializedBlinker, "pulseScaleAmount", profile.PulseScaleAmount);
            SetFloat(serializedBlinker, "minLightIntensity", profile.MinLightIntensity);
            SetFloat(serializedBlinker, "maxLightIntensity", profile.MaxLightIntensity);
            SetFloat(serializedBlinker, "lightInnerRadius", profile.LightInnerRadius);
            SetFloat(serializedBlinker, "lightOuterRadius", profile.LightOuterRadius);
            serializedBlinker.ApplyModifiedPropertiesWithoutUndo();

            EditorUtility.SetDirty(visual);
            EditorUtility.SetDirty(blinker);
        }
    }

    private static void ValidateProfile(Scene scene, Profile profile)
    {
        int validated = 0;
        foreach (string targetName in profile.TargetNames)
        {
            GameObject target = FindUnique(scene, targetName);
            ObjectBlinker blinker = target.GetComponent<ObjectBlinker>();
            Transform visualTransform = target.transform.Find(profile.VisualName);
            SpriteRenderer visual = visualTransform != null ? visualTransform.GetComponent<SpriteRenderer>() : null;
            if (blinker == null || visual == null)
                throw new InvalidOperationException($"{scene.name}/{targetName} lost its guidance binding.");

            SerializedObject serializedBlinker = new SerializedObject(blinker);
            AssertApproximately(serializedBlinker, "blinkSpeed", profile.BlinkSpeed, scene.name, targetName);
            AssertApproximately(serializedBlinker, "maxGlowAlpha", profile.MaxGlowAlpha, scene.name, targetName);
            AssertApproximately(serializedBlinker, "pulseScaleAmount", profile.PulseScaleAmount, scene.name, targetName);
            AssertApproximately(serializedBlinker, "maxLightIntensity", profile.MaxLightIntensity, scene.name, targetName);
            validated++;
        }

        if (validated != profile.TargetNames.Length)
            throw new InvalidOperationException($"{scene.name}: expected {profile.TargetNames.Length} blink targets, found {validated}.");
    }

    private static void AssertApproximately(
        SerializedObject serializedObject,
        string propertyName,
        float expected,
        string sceneName,
        string targetName)
    {
        SerializedProperty property = serializedObject.FindProperty(propertyName);
        if (property == null || !Mathf.Approximately(property.floatValue, expected))
            throw new InvalidOperationException($"{sceneName}/{targetName}: {propertyName} is not {expected}.");
    }

    private static GameObject FindUnique(Scene scene, string objectName)
    {
        var matches = new List<GameObject>();
        foreach (GameObject root in scene.GetRootGameObjects())
        {
            foreach (Transform child in root.GetComponentsInChildren<Transform>(true))
            {
                if (child.name == objectName)
                    matches.Add(child.gameObject);
            }
        }

        if (matches.Count != 1)
            throw new InvalidOperationException($"{scene.name}: expected one {objectName}, found {matches.Count}.");

        return matches[0];
    }

    private static void CreateBackupOnce(string scenePath, string backupPath)
    {
        string backupDirectory = Path.GetDirectoryName(backupPath);
        if (!string.IsNullOrEmpty(backupDirectory))
            Directory.CreateDirectory(backupDirectory);

        if (!File.Exists(backupPath))
            File.Copy(scenePath, backupPath);
    }

    private static void SetFloat(SerializedObject serializedObject, string propertyName, float value)
    {
        SerializedProperty property = serializedObject.FindProperty(propertyName);
        if (property == null)
            throw new InvalidOperationException($"ObjectBlinker is missing serialized property {propertyName}.");
        property.floatValue = value;
    }

    private static void SetObjectReference(
        SerializedObject serializedObject,
        string propertyName,
        UnityEngine.Object value)
    {
        SerializedProperty property = serializedObject.FindProperty(propertyName);
        if (property == null)
            throw new InvalidOperationException($"ObjectBlinker is missing serialized property {propertyName}.");
        property.objectReferenceValue = value;
    }
}
