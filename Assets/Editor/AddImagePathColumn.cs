using UnityEngine;
using UnityEditor;
using UnityEngine.UI;
using TMPro;

/// <summary>
/// 在 TableRowItem prefab 中新增「图片路径」列，并在 GameScene 的表格表头中补充对应标签。
/// </summary>
public class AddImagePathColumn
{
    private const string PrefabPath = "Assets/Prefab/TableRowItem.prefab";

    [MenuItem("Tools/Table/Add ImagePath Column")]
    public static void Execute()
    {
        AddColumnToPrefab();
        AddHeaderLabelInScene();
    }

    [MenuItem("Tools/Table/Add ImagePath Header Label")]
    public static void ExecuteHeaderOnly()
    {
        AddHeaderLabelInScene();
    }

    // ──────────────────────────────────────────────────────────────────────────
    //  1. Prefab: duplicate wrongFeedbackC → imagePath
    // ──────────────────────────────────────────────────────────────────────────
    private static void AddColumnToPrefab()
    {
        GameObject prefabRoot = PrefabUtility.LoadPrefabContents(PrefabPath);
        if (prefabRoot == null)
        {
            Debug.LogError("AddImagePathColumn: Cannot load prefab at " + PrefabPath);
            return;
        }

        TableRowUI rowUI = prefabRoot.GetComponent<TableRowUI>();
        if (rowUI == null)
        {
            Debug.LogError("AddImagePathColumn: TableRowUI not found on prefab root.");
            PrefabUtility.UnloadPrefabContents(prefabRoot);
            return;
        }

        // Already assigned → skip
        if (rowUI.imagePathInput != null)
        {
            Debug.Log("AddImagePathColumn: imagePathInput already assigned, skipping prefab edit.");
            PrefabUtility.UnloadPrefabContents(prefabRoot);
            return;
        }

        // Source to clone: wrongFeedbackC column
        if (rowUI.wrongFeedbackCInput == null)
        {
            Debug.LogError("AddImagePathColumn: wrongFeedbackCInput is null, cannot clone.");
            PrefabUtility.UnloadPrefabContents(prefabRoot);
            return;
        }

        GameObject sourceGO = rowUI.wrongFeedbackCInput.gameObject;
        GameObject newGO = Object.Instantiate(sourceGO, sourceGO.transform.parent);
        newGO.name = "imagePath";

        // Place it after wrongFeedbackC (last sibling)
        newGO.transform.SetAsLastSibling();

        // Clear text in the clone
        TMP_InputField newInput = newGO.GetComponent<TMP_InputField>();
        if (newInput != null)
        {
            newInput.text = string.Empty;

            // Update placeholder text
            TMP_Text placeholder = newInput.placeholder as TMP_Text;
            if (placeholder != null)
                placeholder.text = "图片路径";
        }

        // Wire to the script
        rowUI.imagePathInput = newInput;

        PrefabUtility.SaveAsPrefabAsset(prefabRoot, PrefabPath);
        PrefabUtility.UnloadPrefabContents(prefabRoot);

        Debug.Log("AddImagePathColumn: imagePath column added to prefab.");
    }

    // ──────────────────────────────────────────────────────────────────────────
    //  2. Scene: add header label for 图片路径
    // ──────────────────────────────────────────────────────────────────────────
    private static void AddHeaderLabelInScene()
    {
        // Find HeaderContent → its single child (the row of labels)
        var allTransforms = Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        Transform headerRow = null;
        foreach (var t in allTransforms)
        {
            if (t.name == "HeaderContent")
            {
                // HeaderContent has one child which is the actual row container
                if (t.childCount > 0)
                    headerRow = t.GetChild(0);
                break;
            }
        }

        if (headerRow == null)
        {
            Debug.LogWarning("AddImagePathColumn: HeaderContent (or its child) not found in open scene. Open GameScene and run again.");
            return;
        }

        // Check if label already exists
        for (int i = 0; i < headerRow.childCount; i++)
        {
            if (headerRow.GetChild(i).name == "Text (TMP) ImagePath")
            {
                Debug.Log("AddImagePathColumn: Header label already exists, skipping scene edit.");
                return;
            }
        }

        // Clone the last existing header label
        Transform lastLabel = headerRow.GetChild(headerRow.childCount - 1);
        GameObject newLabel = Object.Instantiate(lastLabel.gameObject, headerRow);
        newLabel.name = "Text (TMP) ImagePath";
        newLabel.transform.SetAsLastSibling();

        // Set its text to 图片路径
        TMP_Text tmp = newLabel.GetComponent<TMP_Text>();
        if (tmp != null)
            tmp.text = "图片路径";

        // Position: offset by the same width as the last label
        RectTransform lastRT = lastLabel as RectTransform ?? lastLabel.GetComponent<RectTransform>();
        RectTransform newRT = newLabel.GetComponent<RectTransform>();
        if (lastRT != null && newRT != null)
        {
            newRT.anchoredPosition = new Vector2(
                lastRT.anchoredPosition.x + lastRT.sizeDelta.x,
                lastRT.anchoredPosition.y);
        }

        // Mark scene dirty
        UnityEditor.SceneManagement.EditorSceneManager.MarkAllScenesDirty();
        UnityEditor.SceneManagement.EditorSceneManager.SaveOpenScenes();

        Debug.Log("AddImagePathColumn: Header label '图片路径' added to scene.");
    }
}
