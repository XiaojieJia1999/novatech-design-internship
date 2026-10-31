using System;
using System.Linq;
using GameBasedLearning.Avatar;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class SetupAvatarSceneRoleCorrections
{
    private const string DefaultAvatarId = "InternEngineer_01";
    private const string AvatarSheetFolder = "Assets/Resources/Avatars/Directional/RuntimeSheets";
    private const string AvatarAnimationFolder = "Assets/Resources/Avatars/Animation";
    private const string BigPortraitSheetPath = "Assets/Resources/Avatars/BigPortraits/InternEngineerBig.png";
    private const string DefaultBigPortraitName = "Big_InternEngineer_01";

    [MenuItem("Tools/Avatar/Fix Room1 And Dialogue1 Avatar Roles")]
    public static void Execute()
    {
        AssetDatabase.Refresh();

        ConfigureRoom1AnimatedEngineer();
        ConfigureDialogue1BigEngineer();

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Debug.Log("SetupAvatarSceneRoleCorrections: Room1 uses animated Engineer; dialogue1 uses selected big Engineer portrait.");
    }

    private static void ConfigureRoom1AnimatedEngineer()
    {
        var scene = EditorSceneManager.OpenScene("Assets/Scenes/Room1.unity", OpenSceneMode.Single);
        var engineer = FindEngineerObject();
        if (engineer == null)
        {
            Debug.LogWarning("SetupAvatarSceneRoleCorrections: could not find Engineer in Room1.");
            return;
        }

        var bigApplier = engineer.GetComponent<PlayerBigAvatarApplier>();
        if (bigApplier != null)
        {
            UnityEngine.Object.DestroyImmediate(bigApplier);
        }

        var renderer = engineer.GetComponent<SpriteRenderer>() ?? engineer.GetComponentInChildren<SpriteRenderer>(true);
        var animator = engineer.GetComponent<Animator>() ?? engineer.GetComponentInChildren<Animator>(true);
        var applier = engineer.GetComponent<PlayerAvatarApplier>();
        if (applier == null)
        {
            applier = engineer.AddComponent<PlayerAvatarApplier>();
        }

        var sprite = LoadSmallAvatarSprite(DefaultAvatarId);
        var controller = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>($"{AvatarAnimationFolder}/{DefaultAvatarId}.controller");

        if (renderer != null && sprite != null)
        {
            renderer.sprite = sprite;
            EditorUtility.SetDirty(renderer);
        }

        if (animator != null && controller != null)
        {
            animator.runtimeAnimatorController = controller;
            EditorUtility.SetDirty(animator);
        }

        var serializedApplier = new SerializedObject(applier);
        serializedApplier.FindProperty("targetRenderer").objectReferenceValue = renderer;
        serializedApplier.FindProperty("targetAnimator").objectReferenceValue = animator;
        serializedApplier.ApplyModifiedPropertiesWithoutUndo();

        EditorUtility.SetDirty(applier);
        EditorUtility.SetDirty(engineer);
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
    }

    private static void ConfigureDialogue1BigEngineer()
    {
        var scene = EditorSceneManager.OpenScene("Assets/Scenes/Dialogue/dialogue1.unity", OpenSceneMode.Single);
        var engineer = FindEngineerObject();
        if (engineer == null)
        {
            Debug.LogWarning("SetupAvatarSceneRoleCorrections: could not find engineer in dialogue1.");
            return;
        }

        var smallApplier = engineer.GetComponent<PlayerAvatarApplier>();
        if (smallApplier != null)
        {
            UnityEngine.Object.DestroyImmediate(smallApplier);
        }

        var renderer = engineer.GetComponent<SpriteRenderer>() ?? engineer.GetComponentInChildren<SpriteRenderer>(true);
        var applier = engineer.GetComponent<PlayerBigAvatarApplier>();
        if (applier == null)
        {
            applier = engineer.AddComponent<PlayerBigAvatarApplier>();
        }

        var sprite = LoadDefaultBigPortrait();
        if (renderer != null && sprite != null)
        {
            renderer.sprite = sprite;
            EditorUtility.SetDirty(renderer);
        }

        var serializedApplier = new SerializedObject(applier);
        serializedApplier.FindProperty("targetRenderer").objectReferenceValue = renderer;
        serializedApplier.ApplyModifiedPropertiesWithoutUndo();

        EditorUtility.SetDirty(applier);
        EditorUtility.SetDirty(engineer);
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
    }

    private static GameObject FindEngineerObject()
    {
        return UnityEngine.Object.FindObjectsByType<GameObject>(FindObjectsInactive.Include, FindObjectsSortMode.None)
            .FirstOrDefault(candidate => string.Equals(candidate.name, "Engineer", StringComparison.OrdinalIgnoreCase));
    }

    private static Sprite LoadSmallAvatarSprite(string avatarId)
    {
        var spriteName = $"Avatar_{avatarId}_Idle_Down_0";
        var sheetPath = $"{AvatarSheetFolder}/{avatarId}_Directional_sheet.png";
        return AssetDatabase.LoadAllAssetsAtPath(sheetPath)
            .OfType<Sprite>()
            .FirstOrDefault(sprite => sprite.name == spriteName);
    }

    private static Sprite LoadDefaultBigPortrait()
    {
        return AssetDatabase.LoadAllAssetsAtPath(BigPortraitSheetPath)
            .OfType<Sprite>()
            .FirstOrDefault(sprite => sprite.name == DefaultBigPortraitName);
    }
}
