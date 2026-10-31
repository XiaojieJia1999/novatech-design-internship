using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

public static class SetupBadgeAchievementPopup
{
    private const string ScenePath = "Assets/Scenes/GameScene.unity";
    private const string PopupName = "BadgeAchievementPopup";

    [MenuItem("Tools/UI/Setup Badge Achievement Popup")]
    public static void Execute()
    {
        var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        var gameManager = GameObject.Find("GameManager");
        if (gameManager == null)
        {
            Debug.LogError("SetupBadgeAchievementPopup: GameManager not found.");
            return;
        }

        var manager = gameManager.GetComponent<GameManager>();
        if (manager == null)
        {
            Debug.LogError("SetupBadgeAchievementPopup: GameManager component not found.");
            return;
        }

        var canvas = gameManager.GetComponentsInChildren<Canvas>(true).FirstOrDefault();
        if (canvas == null)
        {
            Debug.LogError("SetupBadgeAchievementPopup: Canvas under GameManager not found.");
            return;
        }

        var popupTransform = canvas.transform.Cast<Transform>()
            .FirstOrDefault(child => child.name == PopupName);
        BadgeAchievementPopup popup;

        if (popupTransform == null)
        {
            popup = BadgeAchievementPopup.CreateDefault(canvas);
            popup.gameObject.name = PopupName;
        }
        else
        {
            popup = popupTransform.GetComponent<BadgeAchievementPopup>();
            if (popup == null)
                popup = popupTransform.gameObject.AddComponent<BadgeAchievementPopup>();
        }

        manager.badgePopup = popup;
        popup.transform.SetAsLastSibling();

        var popupCanvas = popup.GetComponent<Canvas>();
        if (popupCanvas == null)
            popupCanvas = popup.gameObject.AddComponent<Canvas>();
        popupCanvas.overrideSorting = true;
        popupCanvas.sortingOrder = BadgeAchievementPopup.PopupSortingOrder;
        var serializedCanvas = new SerializedObject(popupCanvas);
        var overrideSorting = serializedCanvas.FindProperty("m_OverrideSorting");
        var sortingOrder = serializedCanvas.FindProperty("m_SortingOrder");
        if (overrideSorting != null)
            overrideSorting.boolValue = true;
        if (sortingOrder != null)
            sortingOrder.intValue = BadgeAchievementPopup.PopupSortingOrder;
        serializedCanvas.ApplyModifiedProperties();
        EditorUtility.SetDirty(popupCanvas);

        var popupRaycaster = popup.GetComponent<GraphicRaycaster>();
        if (popupRaycaster == null)
            popupRaycaster = popup.gameObject.AddComponent<GraphicRaycaster>();
        EditorUtility.SetDirty(popupRaycaster);

        var canvasGroup = popup.GetComponent<CanvasGroup>();
        if (canvasGroup != null)
        {
            canvasGroup.alpha = 1f;
            canvasGroup.interactable = true;
            canvasGroup.blocksRaycasts = true;
        }
        popup.gameObject.SetActive(false);

        EditorUtility.SetDirty(popup);
        EditorUtility.SetDirty(popup.gameObject);
        EditorUtility.SetDirty(manager);
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        AssetDatabase.SaveAssets();

        Debug.Log("SetupBadgeAchievementPopup: Saved editable BadgeAchievementPopup under GameManager/Canvas and assigned it to GameManager.");
    }
}
