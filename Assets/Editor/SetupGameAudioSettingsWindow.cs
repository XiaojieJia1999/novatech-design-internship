using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

public static class SetupGameAudioSettingsWindow
{
    private const string GameScenePath = "Assets/Scenes/GameScene.unity";
    private const string PanelName = "AudioSettingsWindow";

    [MenuItem("Tools/Audio/Setup Game Audio Settings Window")]
    public static void Execute()
    {
        var scene = EditorSceneManager.OpenScene(GameScenePath, OpenSceneMode.Single);

        var gameManager = Object.FindFirstObjectByType<GameManager>(FindObjectsInactive.Include);
        if (gameManager == null)
        {
            Debug.LogError("SetupGameAudioSettingsWindow: Could not find GameManager in GameScene.");
            return;
        }

        var canvas = gameManager.GetComponentInChildren<Canvas>(true);
        if (canvas == null)
        {
            Debug.LogError("SetupGameAudioSettingsWindow: Could not find Canvas under GameManager.");
            return;
        }

        var panel = canvas.GetComponent<GameAudioSettingsPanel>();
        if (panel == null)
        {
            panel = canvas.gameObject.AddComponent<GameAudioSettingsPanel>();
        }

        panel.Configure(canvas.transform, gameManager);
        if (panel.panelRoot != null)
        {
            panel.panelRoot.name = PanelName;
            panel.panelRoot.transform.SetAsLastSibling();
            panel.panelRoot.SetActive(false);
            EditorUtility.SetDirty(panel.panelRoot);
        }

        EditorUtility.SetDirty(panel);
        EditorUtility.SetDirty(canvas.gameObject);

        var settingButton = FindSettingButton(canvas.transform);
        if (settingButton != null && panel.panelRoot != null)
        {
            ClearPersistentCalls(settingButton);
            UnityEventTools.AddBoolPersistentListener(settingButton.onClick, panel.panelRoot.SetActive, true);
            EditorUtility.SetDirty(settingButton);
        }

        if (panel.panelRoot != null)
        {
            ConfigureCloseButton(panel.panelRoot.GetComponent<Button>(), panel.panelRoot);

            foreach (Button button in panel.panelRoot.GetComponentsInChildren<Button>(true))
            {
                if (string.Equals(button.name, "Close", System.StringComparison.OrdinalIgnoreCase))
                {
                    ConfigureCloseButton(button, panel.panelRoot);
                }
            }
        }

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        Debug.Log("SetupGameAudioSettingsWindow: Fixed audio settings window saved into GameScene.");
    }

    private static Button FindSettingButton(Transform root)
    {
        foreach (Button button in root.GetComponentsInChildren<Button>(true))
        {
            if (string.Equals(button.name, "Setting", System.StringComparison.OrdinalIgnoreCase))
            {
                return button;
            }
        }

        return null;
    }

    private static void ClearPersistentCalls(Button button)
    {
        for (int i = button.onClick.GetPersistentEventCount() - 1; i >= 0; i--)
        {
            UnityEventTools.RemovePersistentListener(button.onClick, i);
        }
    }

    private static void ConfigureCloseButton(Button button, GameObject panelRoot)
    {
        if (button == null)
        {
            return;
        }

        ClearPersistentCalls(button);
        UnityEventTools.AddBoolPersistentListener(button.onClick, panelRoot.SetActive, false);
        EditorUtility.SetDirty(button);
    }
}
