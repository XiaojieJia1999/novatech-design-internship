using System.Collections.Generic;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public static class PrepareEditableResultPanels
{
    private const string HRScenePath = "Assets/Scenes/HRDepartment.unity";
    private const string GameScenePath = "Assets/Scenes/GameScene.unity";

    [MenuItem("Tools/UI/Prepare Editable Result Panels")]
    public static void Execute()
    {
        PrepareHrCertificatePanel();
        PrepareConceptTranscriptPanel();
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Debug.Log("PrepareEditableResultPanels: HR certificate and concept transcript panels are visible for scene editing.");
    }

    [MenuItem("Tools/Ending/Prepare Editable HR Certificate")]
    public static void PrepareHrCertificatePanel()
    {
        Scene scene = EditorSceneManager.OpenScene(HRScenePath, OpenSceneMode.Single);
        HREndingCertificateController controller = FindInScene<HREndingCertificateController>(scene);
        List<GameObject> panels = FindObjectsByName(scene, "CompletionCertificatePanel");
        GameObject panel = ResolvePreferredPanel(
            panels,
            controller == null ? null : controller.certificatePanel);

        if (panel == null)
        {
            Debug.LogWarning("PrepareEditableResultPanels: No CompletionCertificatePanel was found in HRDepartment.");
            return;
        }

        DestroyAllExcept(panels, panel);

        RectTransform card = ResolvePreferredRect(
            FindTransformsByName(panel.transform, "CertificateCard"),
            controller == null ? null : controller.certificateCard);
        if (card != null)
            DestroyAllExcept(FindObjectsByName(panel, "CertificateCard"), card.gameObject);

        Button returnButton = FindComponentByName<Button>(panel, "ReturnToMainOfficeButton");
        Button savePdfButton = FindComponentByName<Button>(panel, "SaveCertificatePdfButton");
        TMP_Text recipientName = FindComponentByName<TMP_Text>(panel, "RecipientName");
        CanvasGroup canvasGroup = panel.GetComponent<CanvasGroup>() ?? panel.AddComponent<CanvasGroup>();

        SetEditablePreview(panel, canvasGroup);
        if (card != null)
            card.gameObject.SetActive(true);

        if (controller != null)
        {
            controller.certificatePanel = panel;
            controller.certificateCanvasGroup = canvasGroup;
            controller.certificateCard = card;
            controller.pdfCaptureTarget = card;
            controller.returnButton = returnButton;
            controller.savePdfButton = savePdfButton;
            controller.recipientNameText = recipientName;
            EditorUtility.SetDirty(controller);
        }

        EditorUtility.SetDirty(panel);
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
    }

    [MenuItem("Tools/Training/Prepare Editable Concept Transcript")]
    public static void PrepareConceptTranscriptPanel()
    {
        Scene scene = EditorSceneManager.OpenScene(GameScenePath, OpenSceneMode.Single);
        ConceptTranscriptPrinterController controller = FindInScene<ConceptTranscriptPrinterController>(scene);
        List<GameObject> panels = FindObjectsByName(scene, "ConceptTranscriptPanel");
        GameObject panel = ResolvePreferredPanel(
            panels,
            controller == null ? null : controller.panelRoot);

        if (panel == null)
        {
            Debug.LogWarning("PrepareEditableResultPanels: No ConceptTranscriptPanel was found in GameScene.");
            return;
        }

        DestroyAllExcept(panels, panel);

        RectTransform card = ResolvePreferredRect(
            FindTransformsByName(panel.transform, "TranscriptCard"),
            controller == null ? null : controller.transcriptCard);
        if (card != null)
            DestroyAllExcept(FindObjectsByName(panel, "TranscriptCard"), card.gameObject);

        CanvasGroup canvasGroup = panel.GetComponent<CanvasGroup>() ?? panel.AddComponent<CanvasGroup>();
        SetEditablePreview(panel, canvasGroup);
        if (card != null)
            card.gameObject.SetActive(true);

        if (controller != null)
        {
            controller.panelRoot = panel;
            controller.panelCanvasGroup = canvasGroup;
            controller.transcriptCard = card;
            controller.closeButton = FindComponentByName<Button>(panel, "ConceptTranscriptCloseButton");
            controller.savePdfButton = FindComponentByName<Button>(panel, "ConceptTranscriptSavePdfButton");
            controller.recipientNameText = FindComponentByName<TMP_Text>(panel, "ConceptTranscriptRecipientName");
            controller.roomNameText = FindComponentByName<TMP_Text>(panel, "ConceptTranscriptRoomName");
            controller.scoreText = FindComponentByName<TMP_Text>(panel, "ConceptTranscriptScore");
            controller.statusText = FindComponentByName<TMP_Text>(panel, "ConceptTranscriptStatus");
            controller.summaryText = FindComponentByName<TMP_Text>(panel, "ConceptTranscriptSummary");
            controller.feedbackText = FindComponentByName<TMP_Text>(panel, "ConceptTranscriptFeedback");
            controller.detailText = FindComponentByName<TMP_Text>(panel, "ConceptTranscriptDetails");
            controller.detailScrollRect = FindComponentByName<ScrollRect>(panel, "ConceptTranscriptScrollView");
            EditorUtility.SetDirty(controller);
        }

        EditorUtility.SetDirty(panel);
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
    }

    private static void SetEditablePreview(GameObject panel, CanvasGroup canvasGroup)
    {
        panel.SetActive(true);
        panel.transform.SetAsLastSibling();
        canvasGroup.alpha = 1f;
        canvasGroup.interactable = false;
        canvasGroup.blocksRaycasts = false;
        EditorUtility.SetDirty(canvasGroup);
    }

    private static T FindInScene<T>(Scene scene) where T : Component
    {
        foreach (T candidate in Resources.FindObjectsOfTypeAll<T>())
        {
            if (candidate != null && candidate.gameObject.scene == scene)
                return candidate;
        }

        return null;
    }

    private static List<GameObject> FindObjectsByName(Scene scene, string objectName)
    {
        var results = new List<GameObject>();
        foreach (GameObject root in scene.GetRootGameObjects())
            CollectObjectsByName(root.transform, objectName, results);

        return results;
    }

    private static List<GameObject> FindObjectsByName(GameObject root, string objectName)
    {
        var results = new List<GameObject>();
        if (root != null)
            CollectObjectsByName(root.transform, objectName, results);

        return results;
    }

    private static List<Transform> FindTransformsByName(Transform root, string objectName)
    {
        var results = new List<Transform>();
        CollectTransformsByName(root, objectName, results);
        return results;
    }

    private static void CollectObjectsByName(Transform root, string objectName, List<GameObject> results)
    {
        if (root == null)
            return;

        if (root.name == objectName)
            results.Add(root.gameObject);

        foreach (Transform child in root)
            CollectObjectsByName(child, objectName, results);
    }

    private static void CollectTransformsByName(Transform root, string objectName, List<Transform> results)
    {
        if (root == null)
            return;

        if (root.name == objectName)
            results.Add(root);

        foreach (Transform child in root)
            CollectTransformsByName(child, objectName, results);
    }

    private static GameObject ResolvePreferredPanel(List<GameObject> panels, GameObject preferred)
    {
        if (preferred != null && panels.Contains(preferred))
            return preferred;

        return panels.Count == 0 ? null : panels[0];
    }

    private static RectTransform ResolvePreferredRect(List<Transform> matches, RectTransform preferred)
    {
        if (preferred != null)
        {
            foreach (Transform match in matches)
            {
                if (match == preferred)
                    return preferred;
            }
        }

        return matches.Count == 0 ? null : matches[0] as RectTransform;
    }

    private static void DestroyAllExcept(List<GameObject> objects, GameObject keep)
    {
        foreach (GameObject candidate in objects)
        {
            if (candidate == null || candidate == keep)
                continue;

            Object.DestroyImmediate(candidate);
        }
    }

    private static T FindComponentByName<T>(GameObject root, string objectName) where T : Component
    {
        if (root == null)
            return null;

        foreach (T component in root.GetComponentsInChildren<T>(true))
        {
            if (component != null && component.name == objectName)
                return component;
        }

        return null;
    }
}
