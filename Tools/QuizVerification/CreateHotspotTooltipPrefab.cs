using System;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>Creates the new editable resource once; never replaces authored assets or saves scenes.</summary>
public static class CreateHotspotTooltipPrefab
{
    public static string Execute()
    {
        const string path = "Assets/Resources/UI/ConceptLearning/HotspotDescriptionTooltip.prefab";
        if (EditorApplication.isPlayingOrWillChangePlaymode)
            throw new InvalidOperationException("Create the tooltip prefab in Edit Mode.");
        if (AssetDatabase.LoadAssetAtPath<GameObject>(path) != null)
            return "Existing tooltip prefab preserved: " + path;
        if (!AssetDatabase.IsValidFolder("Assets/Resources/UI/ConceptLearning"))
            AssetDatabase.CreateFolder("Assets/Resources/UI", "ConceptLearning");

        Scene preview = EditorSceneManager.NewPreviewScene();
        try
        {
            var root = new GameObject("HotspotDescriptionTooltip", typeof(RectTransform), typeof(CanvasGroup), typeof(Image));
            SceneManager.MoveGameObjectToScene(root, preview);
            root.layer = LayerMask.NameToLayer("UI");
            var rect = (RectTransform)root.transform;
            rect.anchorMin = rect.anchorMax = new Vector2(.5f, .5f);
            rect.pivot = new Vector2(0f, 1f);
            rect.sizeDelta = new Vector2(460f, 100f);
            ProductDesignMiniGameUi.ApplyRaisedSurface(root);
            root.GetComponent<Image>().raycastTarget = false;
            var group = root.GetComponent<CanvasGroup>();
            group.blocksRaycasts = false;
            group.interactable = false;

            var textObject = new GameObject("Description", typeof(RectTransform));
            textObject.transform.SetParent(root.transform, false);
            textObject.layer = root.layer;
            var textRect = (RectTransform)textObject.transform;
            textRect.anchorMin = Vector2.zero;
            textRect.anchorMax = Vector2.one;
            textRect.offsetMin = new Vector2(16f, 12f);
            textRect.offsetMax = new Vector2(-16f, -12f);
            var text = textObject.AddComponent<TextMeshProUGUI>();
            text.font = TMP_Settings.defaultFontAsset;
            text.text = "The item's description appears here while the pointer rests on its card.";
            text.color = ProductDesignMiniGameUi.PrimaryTextColor;
            text.fontSize = 22f;
            text.fontSizeMin = 14f;
            text.fontSizeMax = 22f;
            text.enableAutoSizing = true;
            text.textWrappingMode = TextWrappingModes.Normal;
            text.alignment = TextAlignmentOptions.TopLeft;
            text.richText = false;
            text.raycastTarget = false;

            var tooltip = root.AddComponent<HotspotDescriptionTooltip>();
            tooltip.descriptionText = text;
            tooltip.hoverDelay = .35f;
            tooltip.preferredWidth = 460f;
            tooltip.padding = new Vector2(16f, 12f);
            tooltip.cursorOffset = new Vector2(20f, -18f);
            tooltip.edgeMargin = 12f;
            PrefabUtility.SaveAsPrefabAsset(root, path);
            return "Created editable hover tooltip prefab: " + path + ". Existing scenes and Prefabs unchanged.";
        }
        finally { EditorSceneManager.ClosePreviewScene(preview); }
    }
}
