using UnityEngine;
using UnityEditor;
using UnityEngine.UI;

/// <summary>
/// 修复表格行宽被 Viewport 压缩的问题：
/// 1. Content RT: 取消水平 anchor 拉伸，改为固定宽度由 ContentSizeFitter 控制
/// 2. Content ContentSizeFitter: 开启水平 PreferredSize
/// 3. 行 Prefab root: 添加 LayoutElement.minWidth = 2100
/// </summary>
public class FixTableRowWidth
{
    private const string PrefabPath = "Assets/Prefab/TableRowItem.prefab";
    private const float RowMinWidth = 2100f;

    public static void Execute()
    {
        FixContentRT();
        FixPrefabLayoutElement();
    }

    private static void FixContentRT()
    {
        // Find the table Content by name (it's the contentParent of JsonTableManager)
        var allGOs = Object.FindObjectsByType<GameObject>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        RectTransform contentRT = null;
        ContentSizeFitter contentCSF = null;
        VerticalLayoutGroup wrongVLG = null;      // Options Presenter that was incorrectly changed
        ContentSizeFitter wrongCSF = null;

        foreach (var go in allGOs)
        {
            if (go.name == "Content")
            {
                var vlg = go.GetComponent<VerticalLayoutGroup>();
                var csf = go.GetComponent<ContentSizeFitter>();
                if (vlg != null && csf != null)
                {
                    contentRT = go.GetComponent<RectTransform>();
                    contentCSF = csf;
                    break;
                }
            }
        }

        // Revert the incorrect change on Options Presenter
        foreach (var go in allGOs)
        {
            if (go.name == "Options Presenter")
            {
                wrongVLG = go.GetComponent<VerticalLayoutGroup>();
                wrongCSF = go.GetComponent<ContentSizeFitter>();
                break;
            }
        }

        if (wrongCSF != null && wrongCSF.horizontalFit == ContentSizeFitter.FitMode.PreferredSize)
        {
            Undo.RecordObjects(new Object[] { wrongCSF, wrongVLG != null ? (Object)wrongVLG.GetComponent<RectTransform>() : wrongCSF }, "Revert Options Presenter");
            wrongCSF.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;
            RectTransform opRT = wrongCSF.GetComponent<RectTransform>();
            if (opRT != null)
            {
                Vector2 am = opRT.anchorMax;
                am.x = 1f;
                opRT.anchorMax = am;
            }
            EditorUtility.SetDirty(wrongCSF);
            Debug.Log("FixTableRowWidth: Reverted incorrect changes on Options Presenter.");
        }

        if (contentRT == null || contentCSF == null)
        {
            Debug.LogError("FixTableRowWidth: Could not find table Content (VerticalLayoutGroup + ContentSizeFitter named 'Content').");
            return;
        }

        Undo.RecordObjects(new Object[] { contentRT, contentCSF }, "Fix Table Row Width");

        // 1. Stop horizontal anchor stretch: set anchorMax.x to 0 so CSF can control width
        Vector2 anchorMax = contentRT.anchorMax;
        anchorMax.x = 0f;
        contentRT.anchorMax = anchorMax;

        // Keep sizeDelta.x as initial preferred width (will be overridden by CSF at runtime)
        Vector2 sizeDelta = contentRT.sizeDelta;
        sizeDelta.x = RowMinWidth;
        contentRT.sizeDelta = sizeDelta;

        // 2. Enable horizontal PreferredSize on ContentSizeFitter
        contentCSF.horizontalFit = ContentSizeFitter.FitMode.PreferredSize;

        EditorUtility.SetDirty(contentRT);
        EditorUtility.SetDirty(contentCSF);

        Debug.Log($"FixTableRowWidth: Content RT anchor fixed, CSF horizontalFit = PreferredSize. GameObject: {contentRT.gameObject.name}");

        UnityEditor.SceneManagement.EditorSceneManager.SaveOpenScenes();
    }

    private static void FixPrefabLayoutElement()
    {
        GameObject prefabRoot = PrefabUtility.LoadPrefabContents(PrefabPath);
        if (prefabRoot == null)
        {
            Debug.LogError("FixTableRowWidth: Cannot load prefab.");
            return;
        }

        LayoutElement le = prefabRoot.GetComponent<LayoutElement>();
        if (le == null)
            le = prefabRoot.AddComponent<LayoutElement>();

        le.minWidth = RowMinWidth;
        le.preferredWidth = RowMinWidth;

        PrefabUtility.SaveAsPrefabAsset(prefabRoot, PrefabPath);
        PrefabUtility.UnloadPrefabContents(prefabRoot);

        Debug.Log($"FixTableRowWidth: Prefab LayoutElement.minWidth = {RowMinWidth} set.");
    }
}
