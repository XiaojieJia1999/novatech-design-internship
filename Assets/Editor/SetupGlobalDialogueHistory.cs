using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public static class SetupGlobalDialogueHistory
{
    const string SourceScenePath = "Assets/Scenes/Dialogue/dialogue1.unity";
    const string TargetScenePath = "Assets/Scenes/MainMenu.unity";
    const string SystemName = "DialogueHistorySystem";

    [MenuItem("Tools/Dialogue/Setup Global Dialogue History")]
    public static void Execute()
    {
        var targetScene = EditorSceneManager.OpenScene(TargetScenePath, OpenSceneMode.Single);
        var sourceScene = EditorSceneManager.OpenScene(SourceScenePath, OpenSceneMode.Additive);

        var sourceManager = FindInScene<DialogueHistoryManager>(sourceScene);
        if (sourceManager == null)
        {
            Debug.LogError("SetupGlobalDialogueHistory: Could not find DialogueHistoryManager in dialogue1.");
            return;
        }

        if (sourceManager.historyPanel == null)
        {
            Debug.LogError("SetupGlobalDialogueHistory: Source DialogueHistoryManager has no HistoryPanel reference.");
            return;
        }

        SceneManager.SetActiveScene(targetScene);

        var existing = GameObject.Find(SystemName);
        if (existing != null)
            Object.DestroyImmediate(existing);

        var system = new GameObject(SystemName);
        SceneManager.MoveGameObjectToScene(system, targetScene);

        var manager = system.AddComponent<DialogueHistoryManager>();
        system.AddComponent<DialogueHistoryAutoBinder>();

        var canvasGo = new GameObject("Canvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        canvasGo.transform.SetParent(system.transform, false);

        var canvas = canvasGo.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 100;

        var scaler = canvasGo.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.matchWidthOrHeight = 0.5f;

        var panelClone = Object.Instantiate(sourceManager.historyPanel, canvasGo.transform);
        panelClone.name = "HistoryPanel";
        panelClone.SetActive(false);

        manager.historyPanel = panelClone;
        manager.historyContent = ResolveClonedTransform(
            sourceManager.historyPanel.transform,
            sourceManager.historyContent,
            panelClone.transform);
        var clonedLinePrefab = ResolveClonedGameObject(
            sourceManager.historyPanel.transform,
            sourceManager.historyLinePrefab,
            panelClone.transform);

        manager.historyLinePrefab = clonedLinePrefab != null && clonedLinePrefab != panelClone
            ? clonedLinePrefab
            : sourceManager.historyLinePrefab;

        if (manager.historyContent == null)
            Debug.LogWarning("SetupGlobalDialogueHistory: Could not map historyContent from cloned HistoryPanel.");

        if (manager.historyLinePrefab == null)
            Debug.LogWarning("SetupGlobalDialogueHistory: Could not map historyLinePrefab from cloned HistoryPanel.");

        EditorSceneManager.CloseScene(sourceScene, true);
        EditorUtility.SetDirty(system);
        EditorSceneManager.MarkSceneDirty(targetScene);
        EditorSceneManager.SaveScene(targetScene);

        Debug.Log("SetupGlobalDialogueHistory: Global dialogue history installed in MainMenu.");
    }

    static T FindInScene<T>(Scene scene) where T : Component
    {
        foreach (var root in scene.GetRootGameObjects())
        {
            var component = root.GetComponentInChildren<T>(true);
            if (component != null)
                return component;
        }

        return null;
    }

    static Transform ResolveClonedTransform(Transform sourceRoot, Transform sourceTarget, Transform cloneRoot)
    {
        if (sourceTarget == null)
            return null;

        var path = GetRelativePath(sourceRoot, sourceTarget);
        return string.IsNullOrEmpty(path) ? cloneRoot : cloneRoot.Find(path);
    }

    static GameObject ResolveClonedGameObject(Transform sourceRoot, GameObject sourceTarget, Transform cloneRoot)
    {
        if (sourceTarget == null)
            return null;

        var transform = ResolveClonedTransform(sourceRoot, sourceTarget.transform, cloneRoot);
        return transform == null ? null : transform.gameObject;
    }

    static string GetRelativePath(Transform root, Transform target)
    {
        if (root == target)
            return string.Empty;

        var path = target.name;
        var current = target.parent;
        while (current != null && current != root)
        {
            path = current.name + "/" + path;
            current = current.parent;
        }

        return current == root ? path : string.Empty;
    }
}
