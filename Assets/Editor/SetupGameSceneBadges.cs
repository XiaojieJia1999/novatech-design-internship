using System;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

public static class SetupGameSceneBadges
{
    private const string ScenePath = "Assets/Scenes/GameScene.unity";
    private const string Level6BadgeName = "Level6Badge";
    private const string RequirementBadgeName = "RequirementGenerationBadge";
    private const string FunctionModelingBadgeName = "FunctionModelingBadge";
    private const string ConceptDevelopmentBadgeName = "ConceptDevelopmentBadge";
    private const string ConceptTestBadgeName = "ConceptTestBadge";

    private static readonly string[] BadgeSpritePaths =
    {
        "Assets/Action Icons/Badges/GameBadge_LearningMaster.png",
        "Assets/Action Icons/Badges/GameBadge_Mechatronics.png",
        "Assets/Action Icons/Badges/GameBadge_IoT.png",
        "Assets/Action Icons/Badges/GameBadge_CPS.png",
        "Assets/Action Icons/Badges/GameBadge_BigData.png",
        "Assets/Action Icons/Badges/GameBadge_ProjectIntroduction.png",
        "Assets/Action Icons/Badges/GameBadge_RequirementGeneration.png",
        "Assets/Action Icons/Badges/GameBadge_FunctionModeling.png",
        "Assets/Action Icons/Badges/GameBadge_ConceptDevelopment.png",
        "Assets/Action Icons/Badges/GameBadge_ConceptTest.png",
    };

    [MenuItem("Tools/UI/Setup GameScene Badges")]
    public static void Execute()
    {
        var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        var gameManager = GameObject.Find("GameManager");
        if (gameManager == null)
        {
            Debug.LogError("SetupGameSceneBadges: GameManager not found.");
            return;
        }

        var manager = gameManager.GetComponent<GameManager>();
        if (manager == null)
        {
            Debug.LogError("SetupGameSceneBadges: GameManager component not found.");
            return;
        }

        var badgesIcon = FindChildByPathIgnoreCase(gameManager.transform, "Canvas/Dashboard/BadgePanel/BadgesIcon")
            ?? FindChildByPathIgnoreCase(gameManager.transform, "Dashboard/BadgePanel/BadgesIcon")
            ?? FindChildByPathIgnoreCase(gameManager.transform, "Dashboard/Badgepanel/BadgesIcon");
        if (badgesIcon == null)
        {
            Debug.LogError("SetupGameSceneBadges: Dashboard/BadgePanel/BadgesIcon not found.");
            return;
        }

        var existingImages = badgesIcon.GetComponentsInChildren<Image>(true)
            .Where(image => image.transform.parent == badgesIcon)
            .Where(image => image.gameObject.name != Level6BadgeName
                && image.gameObject.name != RequirementBadgeName
                && image.gameObject.name != FunctionModelingBadgeName
                && image.gameObject.name != ConceptDevelopmentBadgeName
                && image.gameObject.name != ConceptTestBadgeName)
            .OrderBy(image => ((RectTransform)image.transform).anchoredPosition.x)
            .ToArray();

        if (existingImages.Length < 5)
        {
            Debug.LogError($"SetupGameSceneBadges: Expected at least 5 existing direct badge Image children, found {existingImages.Length}.");
            return;
        }

        var images = new Image[BadgeSpritePaths.Length];
        Array.Copy(existingImages, images, 5);
        images[5] = GetOrCreateBadgeImage(badgesIcon, Level6BadgeName, new Vector2(-165f, -52f));
        images[6] = GetOrCreateBadgeImage(badgesIcon, RequirementBadgeName, new Vector2(-55f, -52f));
        images[7] = GetOrCreateBadgeImage(badgesIcon, FunctionModelingBadgeName, new Vector2(55f, -52f));
        images[8] = GetOrCreateBadgeImage(badgesIcon, ConceptDevelopmentBadgeName, new Vector2(165f, -52f));
        images[9] = GetOrCreateBadgeImage(badgesIcon, ConceptTestBadgeName, new Vector2(275f, -52f));

        var unlockedStates = new[]
        {
            manager.isBadge1,
            manager.isBadge2,
            manager.isBadge3,
            manager.isBadge4,
            manager.isBadge5,
            manager.isBadge6,
            manager.isBadge7,
            manager.isBadge8,
            manager.isBadge9,
            manager.isBadge10
        };

        for (var i = 0; i < BadgeSpritePaths.Length; i++)
        {
            var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(BadgeSpritePaths[i])
                ?? AssetDatabase.LoadAllAssetsAtPath(BadgeSpritePaths[i]).OfType<Sprite>().FirstOrDefault();
            if (sprite == null)
            {
                Debug.LogError($"SetupGameSceneBadges: Could not load sprite at {BadgeSpritePaths[i]}.");
                return;
            }

            images[i].sprite = sprite;
            images[i].preserveAspect = true;
            images[i].color = unlockedStates[i] ? manager.unlockedBadgeColor : manager.lockedBadgeColor;
            EditorUtility.SetDirty(images[i]);
        }

        manager.badgeImage6 = images[5].gameObject;
        manager.badgeImage7 = images[6].gameObject;
        manager.badgeImage8 = images[7].gameObject;
        manager.badgeImage9 = images[8].gameObject;
        manager.badgeImage10 = images[9].gameObject;
        EditorUtility.SetDirty(manager);

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        AssetDatabase.SaveAssets();
        Debug.Log($"SetupGameSceneBadges: Replaced {BadgeSpritePaths.Length} badge sprites in GameScene.");
    }

    private static Image GetOrCreateBadgeImage(Transform parent, string name, Vector2 anchoredPosition)
    {
        var existing = parent.Cast<Transform>()
            .FirstOrDefault(child => child.name == name);
        var image = existing != null ? existing.GetComponent<Image>() : null;
        if (image != null)
            return image;

        var badgeObject = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        badgeObject.layer = parent.gameObject.layer;
        badgeObject.transform.SetParent(parent, false);

        var rect = (RectTransform)badgeObject.transform;
        rect.anchorMin = new Vector2(0.5f, 0.5f);
        rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = anchoredPosition;
        rect.sizeDelta = new Vector2(100f, 100f);

        image = badgeObject.GetComponent<Image>();
        image.raycastTarget = false;
        return image;
    }

    private static Transform FindChildByPathIgnoreCase(Transform root, string path)
    {
        var current = root;
        foreach (var segment in path.Split('/'))
        {
            current = current.Cast<Transform>()
                .FirstOrDefault(child => string.Equals(child.name, segment, StringComparison.OrdinalIgnoreCase));
            if (current == null)
                return null;
        }

        return current;
    }
}
