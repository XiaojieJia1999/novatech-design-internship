#if UNITY_EDITOR
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

public static class SetupConceptMiniGamePanelSceneStyles
{
    private static readonly string[] ConceptScenePaths =
    {
        "Assets/Scenes/RoomMechantronics.unity",
        "Assets/Scenes/RoomIoT.unity",
        "Assets/Scenes/RoomCPS.unity",
        "Assets/Scenes/RoomBigData.unity"
    };

    [MenuItem("Tools/Training/Setup Concept Mini Game Panel Scene Styles")]
    public static void Execute()
    {
        foreach (string scenePath in ConceptScenePaths)
            ConfigureScene(scenePath);

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Debug.Log("SetupConceptMiniGamePanelSceneStyles: scene-editable panel styles are configured for all concept rooms.");
    }

    private static void ConfigureScene(string scenePath)
    {
        var scene = EditorSceneManager.OpenScene(scenePath);

        foreach (HotspotMinigameController controller in Object.FindObjectsByType<HotspotMinigameController>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            RectTransform panel = ResolvePanel(controller.instructionText, controller.transform);
            ConfigurePanelRoot(panel);
            ConfigureSharedRegions(panel, controller.instructionText, controller.feedbackText, controller.attemptsText);
            ProductDesignMiniGameUi.ApplyScrollRegionStyle(controller.scrollContent);
            ProductDesignMiniGameUi.ApplyScrollRegionStyle(controller.systemFunctionContainer);
            if (controller.systemFunctionScrollView != null)
                ProductDesignMiniGameUi.ApplyContentRegionStyle(controller.systemFunctionScrollView);
        }

        foreach (SequenceMinigameController controller in Object.FindObjectsByType<SequenceMinigameController>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            RectTransform panel = ResolvePanel(controller.instructionText, controller.transform);
            ConfigurePanelRoot(panel);
            ConfigureSharedRegions(panel, controller.instructionText, controller.feedbackText, controller.attemptsText);
            ProductDesignMiniGameUi.ApplyScrollRegionStyle(controller.cardContainer);
        }

        foreach (AssemblyMinigameController controller in Object.FindObjectsByType<AssemblyMinigameController>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            RectTransform panel = ResolvePanel(controller.instructionText, controller.transform);
            ConfigurePanelRoot(panel);
            ConfigureSharedRegions(panel, controller.instructionText, controller.feedbackText, controller.attemptsText);
            ProductDesignMiniGameUi.ApplyScrollRegionStyle(controller.modulePalette);
            if (controller.modulePalette != null)
                ProductDesignMiniGameUi.ApplyContentRegionStyle(controller.modulePalette.gameObject);
            if (controller.workspace != null)
                ProductDesignMiniGameUi.ApplyContentRegionStyle(controller.workspace.gameObject);
        }

        MarkAllPanelThemesDirty();
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        Debug.Log($"SetupConceptMiniGamePanelSceneStyles: configured {scenePath}.");
    }

    private static RectTransform ResolvePanel(TMP_Text instructionText, Transform fallback)
    {
        if (instructionText != null && instructionText.transform.parent is RectTransform textParent)
            return textParent;

        return fallback as RectTransform;
    }

    private static void ConfigurePanelRoot(RectTransform panel)
    {
        if (panel == null)
            return;

        if (panel.GetComponent<Image>() == null)
            panel.gameObject.AddComponent<Image>();

        if (panel.GetComponent<ProductDesignMiniGamePanelTheme>() == null)
            panel.gameObject.AddComponent<ProductDesignMiniGamePanelTheme>();

        ProductDesignMiniGameUi.ApplyPanelStyle(panel);
        ConfigureHeaderBand(panel);
        EditorUtility.SetDirty(panel.gameObject);
    }

    private static void ConfigureHeaderBand(RectTransform panel)
    {
        if (panel == null)
            return;

        ProductDesignMiniGamePanelTheme theme = panel.GetComponent<ProductDesignMiniGamePanelTheme>();
        RectTransform band = ResolveOrCreateChildRect(panel, "HeaderRegionBackplate", out bool created);
        if (created)
        {
            band.anchorMin = new Vector2(0f, 1f);
            band.anchorMax = new Vector2(1f, 1f);
            band.pivot = new Vector2(0.5f, 1f);
            band.anchoredPosition = new Vector2(0f, -18f);
            band.sizeDelta = new Vector2(-36f, 84f);
        }

        Image image = band.GetComponent<Image>();
        if (image == null)
            image = band.gameObject.AddComponent<Image>();
        image.color = theme != null ? theme.headerRegionColor : ProductDesignMiniGameUi.HeaderRegionColor;
        image.raycastTarget = false;

        Outline outline = band.GetComponent<Outline>();
        if (outline == null)
            outline = band.gameObject.AddComponent<Outline>();
        outline.effectColor = theme != null ? theme.headerBorderColor : new Color(0.46f, 0.68f, 0.88f, 0.56f);
        outline.effectDistance = new Vector2(1.5f, -1.5f);
        outline.useGraphicAlpha = true;

        Shadow shadow = GetOrAddPlainShadow(band.gameObject);
        shadow.effectColor = theme != null ? theme.panelShadowColor : new Color(0f, 0f, 0f, 0.22f);
        shadow.effectDistance = new Vector2(0f, -1.5f);
        shadow.useGraphicAlpha = true;

        LayoutElement layout = band.GetComponent<LayoutElement>();
        if (layout == null)
            layout = band.gameObject.AddComponent<LayoutElement>();
        layout.ignoreLayout = true;

        band.SetSiblingIndex(0);
        EditorUtility.SetDirty(band.gameObject);
    }

    private static RectTransform ResolveOrCreateChildRect(RectTransform parent, string name, out bool created)
    {
        Transform existing = parent.Find(name);
        if (existing != null && existing.TryGetComponent(out RectTransform existingRect))
        {
            created = false;
            return existingRect;
        }

        GameObject child = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(LayoutElement));
        child.transform.SetParent(parent, false);
        created = true;
        return child.GetComponent<RectTransform>();
    }

    private static Shadow GetOrAddPlainShadow(GameObject target)
    {
        Shadow[] shadows = target.GetComponents<Shadow>();
        foreach (Shadow shadow in shadows)
        {
            if (shadow != null && shadow.GetType() == typeof(Shadow))
                return shadow;
        }

        return target.AddComponent<Shadow>();
    }

    private static void ConfigureSharedRegions(RectTransform panel, TMP_Text instructionText, TMP_Text feedbackText, TMP_Text attemptsText)
    {
        if (panel == null)
            return;

        ProductDesignMiniGameUi.ApplyHeaderRegionStyles(panel, instructionText, feedbackText, attemptsText);
        ProductDesignMiniGameUi.ApplyInstructionRegionStyle(instructionText);
        ProductDesignMiniGameUi.ApplyFeedbackRegionStyle(feedbackText);
    }

    private static void MarkAllPanelThemesDirty()
    {
        foreach (ProductDesignMiniGamePanelTheme theme in Object.FindObjectsByType<ProductDesignMiniGamePanelTheme>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (theme == null)
                continue;

            EditorUtility.SetDirty(theme);
            MarkHierarchyDirty(theme.transform);
        }
    }

    private static void MarkHierarchyDirty(Transform root)
    {
        if (root == null)
            return;

        EditorUtility.SetDirty(root.gameObject);
        foreach (Transform child in root)
            MarkHierarchyDirty(child);
    }
}
#endif
