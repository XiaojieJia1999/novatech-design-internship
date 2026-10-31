using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

public static class PreviewConceptRoomScoringGuide
{
    private const string Folder = "Assets/Resources/Training/TeachingScreens/shared";
    private const string PrefabPath = Folder + "/concept_room_scoring.prefab";
    private const string PreviewCanvasName = "__ConceptRoomScoringGuidePreview__";

    public static void ShowPreviewInActiveScene()
    {
        CleanupPreview();
        GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
        if (prefab == null)
            throw new FileNotFoundException("Scoring guide prefab not found.", PrefabPath);

        GameObject canvasObject = new GameObject(
            PreviewCanvasName,
            typeof(RectTransform),
            typeof(Canvas),
            typeof(CanvasScaler),
            typeof(GraphicRaycaster));
        canvasObject.hideFlags = HideFlags.DontSave;
        Canvas canvas = canvasObject.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 32760;
        CanvasScaler scaler = canvasObject.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1360f, 884f);
        scaler.matchWidthOrHeight = 0.5f;

        GameObject instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab, canvas.transform);
        instance.hideFlags = HideFlags.DontSave;
        RectTransform rect = instance.GetComponent<RectTransform>();
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
        rect.localScale = Vector3.one;

        Canvas.ForceUpdateCanvases();
        Selection.activeGameObject = canvasObject;
        SceneView.RepaintAll();
        Debug.Log("Opened temporary scoring-guide preview canvas. It is not saved with the scene.");
    }

    public static void CleanupPreview()
    {
        GameObject existing = GameObject.Find(PreviewCanvasName);
        if (existing != null && (existing.hideFlags & HideFlags.DontSave) == HideFlags.DontSave)
            Object.DestroyImmediate(existing);
    }
}
