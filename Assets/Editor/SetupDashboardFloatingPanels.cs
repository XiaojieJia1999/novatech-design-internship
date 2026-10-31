using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

public static class SetupDashboardFloatingPanels
{
    private const string ScenePath = "Assets/Scenes/GameScene.unity";

    [MenuItem("Tools/UI/Setup Dashboard Floating Panels")]
    public static void Execute()
    {
        var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        var manager = GameObject.Find("GameManager")?.GetComponent<GameManager>();
        if (manager == null)
        {
            Debug.LogError("SetupDashboardFloatingPanels: GameManager not found.");
            return;
        }

        ConfigureFloatingPanel(manager.scorePanelRoot, "CloseButton");
        ConfigureFloatingPanel(manager.learningDetailsPanel, "CloseButton");

        EditorUtility.SetDirty(manager);
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        AssetDatabase.SaveAssets();

        Debug.Log("SetupDashboardFloatingPanels: ScorePanel and LearningDetailsPanel are now independent draggable panels. Close buttons are expected to exist in the scene.");
    }

    private static void ConfigureFloatingPanel(GameObject panel, string closeButtonName)
    {
        if (panel == null)
            return;

        var floatingPanel = panel.GetComponent<DashboardFloatingPanel>();
        if (floatingPanel == null)
            floatingPanel = panel.AddComponent<DashboardFloatingPanel>();

        floatingPanel.bringToFrontOnOpen = true;
        floatingPanel.dragEnabled = true;

        var button = panel.transform.Find(closeButtonName)?.GetComponent<Button>();
        if (button == null)
        {
            Debug.LogWarning($"SetupDashboardFloatingPanels: '{closeButtonName}' was not found under '{panel.name}'. Create and style the close button in the scene, then bind it to DashboardFloatingPanel.Close().");
            EditorUtility.SetDirty(floatingPanel);
            return;
        }

        button.onClick = new Button.ButtonClickedEvent();
        UnityEventTools.AddPersistentListener(button.onClick, floatingPanel.Close);

        EditorUtility.SetDirty(button);
        EditorUtility.SetDirty(floatingPanel);
    }
}
