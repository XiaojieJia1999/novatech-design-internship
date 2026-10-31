using System.IO;
using UnityEngine;
using UnityEngine.UI;

public class JsonTableManager : MonoBehaviour
{
    [Header("UI 引用")]
    public Transform contentParent;      // Scroll View/Viewport/Content
    public TableRowCardUI rowPrefab;      // TableRowCard 预制体（卡片式多行布局）
    public Button addButton;
    public Button saveButton;
    public Button loadButton;

    [Header("文件名")]
    public string fileName = "questions.json";

    private string FilePath => Path.Combine(Application.persistentDataPath, fileName);

    private void Start()
    {
        // onClick 已在 Inspector 中通过 Persistent Listener 绑定，无需再次 AddListener
        // 先给你生成一行，方便测试
        AddEmptyRow();
    }

    public void AddEmptyRow()
    {
        CreateRow(new YarnQuestionData
        {
            id = 0,
            concept = "",
            questionText = "",
            optionA = "",
            optionB = "",
            optionC = "",
            correctAnswer = "",
            correctFeedback = "",
            wrongFeedbackA = "",
            wrongFeedbackB = "",
            wrongFeedbackC = ""


        });
    }

    private void CreateRow(YarnQuestionData data)
    {
        TableRowCardUI row = Instantiate(rowPrefab);
        RectTransform rt = row.GetComponent<RectTransform>();

        row.transform.SetParent(contentParent, false);
        rt.localScale = Vector3.one;
        rt.localRotation = Quaternion.identity;
        rt.anchoredPosition = Vector2.zero;

        row.Init(RemoveRow);
        row.SetData(data);

        Canvas.ForceUpdateCanvases();
        LayoutRebuilder.ForceRebuildLayoutImmediate((RectTransform)contentParent);
    }

    private void RemoveRow(TableRowCardUI row)
    {
        Destroy(row.gameObject);
    }

    public void SaveJson()
    {
        YarnQuestionList tableData = new YarnQuestionList();

        for (int i = 0; i < contentParent.childCount; i++)
        {
            TableRowCardUI row = contentParent.GetChild(i).GetComponent<TableRowCardUI>();
            if (row != null)
            {
                tableData.questions.Add(row.GetData());
            }
        }

        string json = JsonUtility.ToJson(tableData, true);
        File.WriteAllText(FilePath, json);

        Debug.Log("保存成功: " + FilePath);
        Debug.Log(json);

        // 将所有题目的图片从 Resources 导出到 persistentDataPath/images/
        ExportImagesToPersistentPath(tableData);
    }

    private void ExportImagesToPersistentPath(YarnQuestionList tableData)
    {
        int exported = 0;
        foreach (YarnQuestionData data in tableData.questions)
        {
            if (string.IsNullOrEmpty(data.imagePath)) continue;

            string destFile = Path.Combine(Application.persistentDataPath, "images", data.imagePath + ".png");

            // 已存在则跳过
            if (File.Exists(destFile)) continue;

            Sprite sprite = Resources.Load<Sprite>(data.imagePath);
            if (sprite == null)
            {
                Debug.LogWarning($"保存图片：Resources 中找不到 '{data.imagePath}'，跳过");
                continue;
            }

            // 确保目录存在
            string dir = Path.GetDirectoryName(destFile);
            if (!Directory.Exists(dir)) Directory.CreateDirectory(dir);

            // 将 Sprite 的 Texture 编码为 PNG 并写入文件
            Texture2D tex = sprite.texture;
            // 如果纹理不可读（isReadable == false），先拷贝到临时 RenderTexture
            if (!tex.isReadable)
            {
                RenderTexture rt = RenderTexture.GetTemporary(tex.width, tex.height, 0, RenderTextureFormat.ARGB32);
                Graphics.Blit(tex, rt);
                RenderTexture prev = RenderTexture.active;
                RenderTexture.active = rt;
                Texture2D readable = new Texture2D(tex.width, tex.height, TextureFormat.RGBA32, false);
                readable.ReadPixels(new Rect(0, 0, tex.width, tex.height), 0, 0);
                readable.Apply();
                RenderTexture.active = prev;
                RenderTexture.ReleaseTemporary(rt);
                tex = readable;
            }

            byte[] pngBytes = tex.EncodeToPNG();
            File.WriteAllBytes(destFile, pngBytes);
            exported++;
            Debug.Log($"图片已导出: {destFile}");
        }

        if (exported > 0)
            Debug.Log($"共导出 {exported} 张图片到 persistentDataPath/images/");
    }

    public void LoadJson()
    {
        string json;

        if (File.Exists(FilePath))
        {
            json = File.ReadAllText(FilePath);
            Debug.Log("从持久化路径读取: " + FilePath);
        }
        else
        {
            TextAsset textAsset = Resources.Load<TextAsset>("Questions/questions");
            if (textAsset == null)
            {
                Debug.LogWarning("JSON文件不存在且Resources中也找不到 Questions/questions");
                return;
            }
            json = textAsset.text;
            Debug.Log("从 Resources/Questions/questions 读取");
        }

        YarnQuestionList tableData = JsonUtility.FromJson<YarnQuestionList>(json);

        ClearAllRows();

        if (tableData != null && tableData.questions != null)
        {
            foreach (YarnQuestionData rowData in tableData.questions)
            {
                CreateRow(rowData);
            }
        }

        Debug.Log("读取成功");
    }

    private void ClearAllRows()
    {
        for (int i = contentParent.childCount - 1; i >= 0; i--)
        {
            Destroy(contentParent.GetChild(i).gameObject);
        }
    }
}