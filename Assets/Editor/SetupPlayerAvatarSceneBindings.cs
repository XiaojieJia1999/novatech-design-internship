using System.Linq;
using GameBasedLearning.Avatar;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class SetupPlayerAvatarSceneBindings
{
    private const string DefaultAvatarId = "InternEngineer_01";
    private const string AvatarSheetFolder = "Assets/Resources/Avatars/Directional/RuntimeSheets";
    private const string AvatarAnimationFolder = "Assets/Resources/Avatars/Animation";

    [MenuItem("Tools/Avatar/Setup Player Avatar Scene Bindings")]
    public static void Execute()
    {
        AssetDatabase.Refresh();

        ConfigurePlayerPrefab("Assets/Prefab/Engineer.prefab", DefaultAvatarId);
        ConfigurePlayerPrefab("Assets/Prefab/Engineer_HD.prefab", DefaultAvatarId);

        foreach (var prefabGuid in AssetDatabase.FindAssets("t:Prefab", new[] { "Assets/Resources/Avatars/Prefabs" }))
        {
            var prefabPath = AssetDatabase.GUIDToAssetPath(prefabGuid);
            var avatarId = System.IO.Path.GetFileNameWithoutExtension(prefabPath);
            ConfigurePlayerPrefab(prefabPath, avatarId);
        }

        foreach (var sceneGuid in AssetDatabase.FindAssets("t:Scene", new[] { "Assets/Scenes" }))
        {
            var scenePath = AssetDatabase.GUIDToAssetPath(sceneGuid);
            ConfigureScene(scenePath);
        }

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Debug.Log("SetupPlayerAvatarSceneBindings: configured player avatar bindings in prefabs and scenes.");
    }

    private static void ConfigurePlayerPrefab(string prefabPath, string avatarId)
    {
        var prefabRoot = PrefabUtility.LoadPrefabContents(prefabPath);
        try
        {
            var playerObject = FindPlayerObject(prefabRoot);
            if (playerObject == null)
            {
                return;
            }

            ConfigurePlayerObject(playerObject, avatarId);
            PrefabUtility.SaveAsPrefabAsset(prefabRoot, prefabPath);
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(prefabRoot);
        }
    }

    private static void ConfigureScene(string scenePath)
    {
        var scene = EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);
        var changed = false;

        var players = Object.FindObjectsByType<GameObject>(FindObjectsInactive.Include, FindObjectsSortMode.None)
            .Where(IsPlayerLikeObject)
            .Distinct()
            .ToArray();

        foreach (var player in players)
        {
            ConfigurePlayerObject(player, DefaultAvatarId);
            changed = true;
        }

        if (changed)
        {
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
        }
    }

    private static void ConfigurePlayerObject(GameObject playerObject, string avatarId)
    {
        var bigApplier = playerObject.GetComponent<PlayerBigAvatarApplier>();
        if (bigApplier != null)
        {
            Object.DestroyImmediate(bigApplier);
        }

        var renderer = playerObject.GetComponent<SpriteRenderer>() ?? playerObject.GetComponentInChildren<SpriteRenderer>(true);
        var animator = playerObject.GetComponent<Animator>() ?? playerObject.GetComponentInChildren<Animator>(true);
        var applier = playerObject.GetComponent<PlayerAvatarApplier>();
        if (applier == null)
        {
            applier = playerObject.AddComponent<PlayerAvatarApplier>();
        }

        var sprite = LoadAvatarSprite(avatarId);
        var controller = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>($"{AvatarAnimationFolder}/{avatarId}.controller");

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
        EditorUtility.SetDirty(playerObject);
    }

    private static GameObject FindPlayerObject(GameObject root)
    {
        if (IsPlayerLikeObject(root))
        {
            return root;
        }

        return root.GetComponentsInChildren<Transform>(true)
            .Select(transform => transform.gameObject)
            .FirstOrDefault(IsPlayerLikeObject);
    }

    private static bool IsPlayerLikeObject(GameObject gameObject)
    {
        if (gameObject.GetComponent<PlayerController2D>() != null)
        {
            return true;
        }

        if (gameObject.GetComponent<PlayerAvatarApplier>() != null)
        {
            return true;
        }

        if (gameObject.CompareTag("Player"))
        {
            return true;
        }

        return false;
    }

    private static Sprite LoadAvatarSprite(string avatarId)
    {
        var spriteName = $"Avatar_{avatarId}_Idle_Down_0";
        var sheetPath = $"{AvatarSheetFolder}/{avatarId}_Directional_sheet.png";
        return AssetDatabase.LoadAllAssetsAtPath(sheetPath)
            .OfType<Sprite>()
            .FirstOrDefault(sprite => sprite.name == spriteName);
    }
}
