using UnityEngine;
using UnityEditor;

/// <summary>
/// 修复 imagePath 列与 wrongFeedbackC 重叠的问题：
/// 将 imagePath 的 anchoredPosition.x 改为 1888 (1728+160)，
/// 并将父容器行宽从原来的值扩展 160。
/// </summary>
public class FixImagePathColumnPosition
{
    private const string PrefabPath = "Assets/Prefab/TableRowItem.prefab";

    public static void Execute()
    {
        GameObject prefabRoot = PrefabUtility.LoadPrefabContents(PrefabPath);
        if (prefabRoot == null)
        {
            Debug.LogError("FixImagePathColumnPosition: Cannot load prefab.");
            return;
        }

        // Find the imagePath child
        Transform imagePathTransform = FindChild(prefabRoot.transform, "imagePath");
        if (imagePathTransform == null)
        {
            Debug.LogError("FixImagePathColumnPosition: 'imagePath' child not found in prefab.");
            PrefabUtility.UnloadPrefabContents(prefabRoot);
            return;
        }

        RectTransform imagePathRT = imagePathTransform as RectTransform ?? imagePathTransform.GetComponent<RectTransform>();
        if (imagePathRT == null)
        {
            Debug.LogError("FixImagePathColumnPosition: No RectTransform on imagePath.");
            PrefabUtility.UnloadPrefabContents(prefabRoot);
            return;
        }

        // Move imagePath to x = 1728 + 160 = 1888
        Vector2 pos = imagePathRT.anchoredPosition;
        pos.x = 1888f;
        imagePathRT.anchoredPosition = pos;
        Debug.Log($"FixImagePathColumnPosition: imagePath anchoredPosition set to x={pos.x}");

        // The parent container's sizeDelta.x is managed by ContentSizeFitter at runtime.
        // Restore it to 0 in case it was accidentally set by a previous run.
        Transform parent = imagePathRT.transform.parent;
        if (parent != null)
        {
            RectTransform parentRT = parent as RectTransform ?? parent.GetComponent<RectTransform>();
            if (parentRT != null && parentRT.sizeDelta.x != 0f)
            {
                Vector2 size = parentRT.sizeDelta;
                size.x = 0f;
                parentRT.sizeDelta = size;
                Debug.Log("FixImagePathColumnPosition: Restored container sizeDelta.x to 0.");
            }
        }

        PrefabUtility.SaveAsPrefabAsset(prefabRoot, PrefabPath);
        PrefabUtility.UnloadPrefabContents(prefabRoot);
        Debug.Log("FixImagePathColumnPosition: Prefab saved.");
    }

    private static Transform FindChild(Transform root, string name)
    {
        foreach (Transform child in root)
        {
            if (child.name == name) return child;
            Transform found = FindChild(child, name);
            if (found != null) return found;
        }
        return null;
    }
}
