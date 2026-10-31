using TMPro;
using UnityEngine;
using UnityEngine.UI;
using System;
using System.IO;

/// <summary>
/// Card-style question row: splits all fields into vertically stacked sub-rows.
/// No horizontal scrolling needed. Layout is built entirely in code inside Awake().
/// Public API matches TableRowUI.
/// </summary>
public class TableRowCardUI : MonoBehaviour
{
    // ---- Public fields (same interface as TableRowUI) ----
    public TMP_InputField idInput;
    public TMP_InputField conceptInput;
    public TMP_InputField questionInput;
    public TMP_InputField optionAInput;
    public TMP_InputField optionBInput;
    public TMP_InputField optionCInput;
    public TMP_InputField correctAnswerInput;
    public TMP_InputField correctFeedbackInput;
    public TMP_InputField wrongFeedbackAInput;
    public TMP_InputField wrongFeedbackBInput;
    public TMP_InputField wrongFeedbackCInput;
    public Button deleteButton;

    // Image preview (replaces imagePathInput text field)
    private string _imagePath = string.Empty;
    private Image  _previewImage;

    private Action<TableRowCardUI> onDelete;

    private void Awake()
    {
        BuildUI();
    }

    // ----------------------------------------------------------------
    // UI Construction
    // ----------------------------------------------------------------

    private void BuildUI()
    {
        // Root: background colour + vertical layout
        var bg = gameObject.AddComponent<Image>();
        bg.color = new Color(0.92f, 0.95f, 0.98f, 1f);

        var rootVLG = gameObject.AddComponent<VerticalLayoutGroup>();
        rootVLG.padding = new RectOffset(8, 8, 8, 8);
        rootVLG.spacing = 6;
        rootVLG.childAlignment = TextAnchor.UpperLeft;
        rootVLG.childControlWidth = true;
        rootVLG.childForceExpandWidth = true;
        rootVLG.childControlHeight = false;
        rootVLG.childForceExpandHeight = false;

        var rootCSF = gameObject.AddComponent<ContentSizeFitter>();
        rootCSF.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

        // Row 1: ID + Concept
        var row1 = CreateHRow("Row_IdConcept");
        idInput      = AddLabeledInput(row1, "ID",      0.25f);
        conceptInput = AddLabeledInput(row1, "Concept", 0.75f);

        // Row 2: Question (multi-line, taller)
        var row2 = CreateHRow("Row_Question");
        questionInput = AddLabeledInput(row2, "Question", 1f, inputHeight: 60f);

        // Row 3: Options A / B / C
        var row3 = CreateHRow("Row_Options");
        optionAInput = AddLabeledInput(row3, "Option A", 1f);
        optionBInput = AddLabeledInput(row3, "Option B", 1f);
        optionCInput = AddLabeledInput(row3, "Option C", 1f);

        // Row 4: Correct Answer + Correct Feedback
        var row4 = CreateHRow("Row_Correct");
        correctAnswerInput   = AddLabeledInput(row4, "Answer",           0.4f);
        correctFeedbackInput = AddLabeledInput(row4, "Correct Feedback", 0.6f);

        // Row 5: Wrong feedbacks A / B / C
        var row5 = CreateHRow("Row_Wrong");
        wrongFeedbackAInput = AddLabeledInput(row5, "Wrong Feedback A", 1f);
        wrongFeedbackBInput = AddLabeledInput(row5, "Wrong Feedback B", 1f);
        wrongFeedbackCInput = AddLabeledInput(row5, "Wrong Feedback C", 1f);

        // Row 6: Image preview (left) + stacked buttons (right)
        var row6 = CreateHRow("Row_ImageDelete");
        _previewImage = AddImagePreview(row6);
        AddImageButtons(row6);

        // Bottom separator
        AddSeparator();
    }

    // ----------------------------------------------------------------
    // Layout helpers
    // ----------------------------------------------------------------

    /// <summary>Creates a horizontal row container whose height auto-expands.</summary>
    private GameObject CreateHRow(string name)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(transform, false);

        var hlg = go.AddComponent<HorizontalLayoutGroup>();
        hlg.spacing = 6;
        hlg.childAlignment = TextAnchor.UpperLeft;
        hlg.childControlWidth = true;
        hlg.childForceExpandWidth = true;
        hlg.childControlHeight = false;
        hlg.childForceExpandHeight = false;

        var csf = go.AddComponent<ContentSizeFitter>();
        csf.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

        return go;
    }

    /// <summary>Adds a [label + input field] vertical group inside a row and returns the TMP_InputField.</summary>
    private TMP_InputField AddLabeledInput(GameObject row, string label,
                                           float flexWidth, float inputHeight = 30f)
    {
        // 列容器
        var col = new GameObject(label + "_Col", typeof(RectTransform));
        col.transform.SetParent(row.transform, false);

        var le = col.AddComponent<LayoutElement>();
        le.flexibleWidth = flexWidth;

        var vlg = col.AddComponent<VerticalLayoutGroup>();
        vlg.spacing = 2;
        vlg.childAlignment = TextAnchor.UpperLeft;
        vlg.childControlWidth = true;
        vlg.childForceExpandWidth = true;
        vlg.childControlHeight = false;
        vlg.childForceExpandHeight = false;

        var csf = col.AddComponent<ContentSizeFitter>();
        csf.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

        // Label text
        var labelGo = new GameObject("Label", typeof(RectTransform));
        labelGo.transform.SetParent(col.transform, false);

        var labelTMP = labelGo.AddComponent<TextMeshProUGUI>();
        labelTMP.text = label;
        labelTMP.fontSize = 12f;
        labelTMP.color = new Color(0.25f, 0.35f, 0.55f, 1f);
        labelTMP.fontStyle = FontStyles.Bold;

        var labelLE = labelGo.AddComponent<LayoutElement>();
        labelLE.preferredHeight = 18f;

        // Input field
        return CreateTMPInputField(col, label + "_Input", inputHeight);
    }

    /// <summary>Creates a fully functional TMP_InputField in code, including Text Area / Placeholder / Text children.</summary>
    private TMP_InputField CreateTMPInputField(GameObject parent, string name, float height = 30f)
    {
        // Root node
        var fieldGo = new GameObject(name, typeof(RectTransform));
        fieldGo.transform.SetParent(parent.transform, false);

        var bgImg = fieldGo.AddComponent<Image>();
        bgImg.color = Color.white;

        var le = fieldGo.AddComponent<LayoutElement>();
        le.preferredHeight = height;
        le.minHeight = Mathf.Min(height, 28f);

        // Text Area (viewport + mask)
        var textAreaGo = new GameObject("Text Area", typeof(RectTransform));
        textAreaGo.transform.SetParent(fieldGo.transform, false);
        var taRT = (RectTransform)textAreaGo.transform;
        taRT.anchorMin = Vector2.zero;
        taRT.anchorMax = Vector2.one;
        taRT.offsetMin = new Vector2(5f, 3f);
        taRT.offsetMax = new Vector2(-5f, -3f);
        textAreaGo.AddComponent<RectMask2D>();

        // Placeholder
        var phGo = new GameObject("Placeholder", typeof(RectTransform));
        phGo.transform.SetParent(textAreaGo.transform, false);
        var phRT = (RectTransform)phGo.transform;
        phRT.anchorMin = Vector2.zero;
        phRT.anchorMax = Vector2.one;
        phRT.offsetMin = Vector2.zero;
        phRT.offsetMax = Vector2.zero;
        var phTMP = phGo.AddComponent<TextMeshProUGUI>();
        phTMP.text = string.Empty;
        phTMP.fontSize = 14f;
        phTMP.color = new Color(0.6f, 0.6f, 0.6f, 0.5f);
        phTMP.enableWordWrapping = true;
        var phLE = phGo.AddComponent<LayoutElement>();
        phLE.ignoreLayout = true;

        // Text
        var txtGo = new GameObject("Text", typeof(RectTransform));
        txtGo.transform.SetParent(textAreaGo.transform, false);
        var txtRT = (RectTransform)txtGo.transform;
        txtRT.anchorMin = Vector2.zero;
        txtRT.anchorMax = Vector2.one;
        txtRT.offsetMin = Vector2.zero;
        txtRT.offsetMax = Vector2.zero;
        var txtTMP = txtGo.AddComponent<TextMeshProUGUI>();
        txtTMP.fontSize = 14f;
        txtTMP.color = new Color(0.15f, 0.15f, 0.15f, 1f);
        txtTMP.enableWordWrapping = true;
        var txtLE = txtGo.AddComponent<LayoutElement>();
        txtLE.ignoreLayout = true;

        // TMP_InputField
        var inputField = fieldGo.AddComponent<TMP_InputField>();
        inputField.textViewport  = taRT;
        inputField.textComponent = txtTMP;
        inputField.placeholder   = phTMP;
        inputField.targetGraphic = bgImg;
        inputField.lineType      = TMP_InputField.LineType.MultiLineNewline;

        // 焦点高亮：ColorBlock 控制背景色过渡
        var colors = inputField.colors;
        colors.normalColor      = Color.white;
        colors.highlightedColor = new Color(0.90f, 0.95f, 1.00f, 1f); // 悬停：淡蓝
        colors.selectedColor    = new Color(0.78f, 0.91f, 1.00f, 1f); // 聚焦：明显蓝
        colors.pressedColor     = new Color(0.70f, 0.85f, 1.00f, 1f);
        colors.colorMultiplier  = 1f;
        inputField.colors = colors;

        // 焦点高亮：蓝色描边（仅聚焦时显示）
        var outline = fieldGo.AddComponent<Outline>();
        outline.effectColor    = new Color(0.18f, 0.50f, 0.90f, 0.85f);
        outline.effectDistance = new Vector2(2f, -2f);
        outline.enabled        = false;

        inputField.onSelect.AddListener(_ => outline.enabled = true);
        inputField.onDeselect.AddListener(_ => outline.enabled = false);

        return inputField;
    }

    /// <summary>Creates an image preview box inside the row (left side, flexible width).</summary>
    private Image AddImagePreview(GameObject row)
    {
        // Column container
        var col = new GameObject("Image_Col", typeof(RectTransform));
        col.transform.SetParent(row.transform, false);
        var le = col.AddComponent<LayoutElement>();
        le.flexibleWidth = 1f;
        var vlg = col.AddComponent<VerticalLayoutGroup>();
        vlg.spacing = 2;
        vlg.childControlWidth = true;
        vlg.childForceExpandWidth = true;
        vlg.childControlHeight = false;
        vlg.childForceExpandHeight = false;
        var csf = col.AddComponent<ContentSizeFitter>();
        csf.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

        // Label
        var labelGo = new GameObject("Label", typeof(RectTransform));
        labelGo.transform.SetParent(col.transform, false);
        var labelTMP = labelGo.AddComponent<TextMeshProUGUI>();
        labelTMP.text      = "Image";
        labelTMP.fontSize  = 12f;
        labelTMP.color     = new Color(0.25f, 0.35f, 0.55f, 1f);
        labelTMP.fontStyle = FontStyles.Bold;
        var labelLE = labelGo.AddComponent<LayoutElement>();
        labelLE.preferredHeight = 18f;

        // Preview box
        var previewGo = new GameObject("Preview", typeof(RectTransform));
        previewGo.transform.SetParent(col.transform, false);
        var previewLE = previewGo.AddComponent<LayoutElement>();
        previewLE.preferredHeight = 120f;
        previewLE.minHeight       = 120f;
        var previewImg = previewGo.AddComponent<Image>();
        previewImg.color          = new Color(0.80f, 0.82f, 0.85f, 1f); // placeholder grey
        previewImg.preserveAspect = true;

        return previewImg;
    }

    /// <summary>Adds a vertical column of Browse / Clear / Delete buttons (right side).</summary>
    private void AddImageButtons(GameObject row)
    {
        var col = new GameObject("ImageBtn_Col", typeof(RectTransform));
        col.transform.SetParent(row.transform, false);
        var le = col.AddComponent<LayoutElement>();
        le.preferredWidth = 80f;
        le.minWidth       = 80f;
        var vlg = col.AddComponent<VerticalLayoutGroup>();
        vlg.spacing = 4;
        vlg.childControlWidth  = true;
        vlg.childForceExpandWidth  = true;
        vlg.childControlHeight = false;
        vlg.childForceExpandHeight = false;
        var csf = col.AddComponent<ContentSizeFitter>();
        csf.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

        MakeIconButton(col, "Browse", new Color(0.20f, 0.50f, 0.85f, 1f), OnBrowseClicked);
        MakeIconButton(col, "Clear",  new Color(0.55f, 0.55f, 0.55f, 1f), OnClearClicked);
        deleteButton = MakeIconButton(col, "Delete", new Color(0.8f, 0.2f, 0.2f, 1f), null);
    }

    private Button MakeIconButton(GameObject parent, string label, Color color, UnityEngine.Events.UnityAction action)
    {
        var btnGo  = new GameObject(label + "Btn", typeof(RectTransform));
        btnGo.transform.SetParent(parent.transform, false);
        var btnImg = btnGo.AddComponent<Image>();
        btnImg.color = color;
        var btnLE = btnGo.AddComponent<LayoutElement>();
        btnLE.preferredHeight = 34f;
        btnLE.minHeight       = 34f;
        var btn = btnGo.AddComponent<Button>();
        btn.targetGraphic = btnImg;
        var lblGo = new GameObject("Label", typeof(RectTransform));
        lblGo.transform.SetParent(btnGo.transform, false);
        var lblRT = (RectTransform)lblGo.transform;
        lblRT.anchorMin = Vector2.zero;
        lblRT.anchorMax = Vector2.one;
        lblRT.offsetMin = Vector2.zero;
        lblRT.offsetMax = Vector2.zero;
        var lbl = lblGo.AddComponent<TextMeshProUGUI>();
        lbl.text      = label;
        lbl.fontSize  = 13f;
        lbl.color     = Color.white;
        lbl.alignment = TextAlignmentOptions.Center;
        if (action != null) btn.onClick.AddListener(action);
        return btn;
    }

    private void OnBrowseClicked()
    {
        string sourcePath = NativeFileDialog.OpenImageFile("选择题目图片");
        if (string.IsNullOrEmpty(sourcePath)) return;

        string questionId = (idInput != null && !string.IsNullOrWhiteSpace(idInput.text))
            ? idInput.text.Trim() : "0";
        string key = CopyImageToPersistent(sourcePath, questionId);
        if (key != null)
        {
            _imagePath = key;
            RefreshPreview();
        }
    }

    private void OnClearClicked()
    {
        _imagePath = string.Empty;
        RefreshPreview();
    }

    private void RefreshPreview()
    {
        if (_previewImage == null) return;
        if (string.IsNullOrEmpty(_imagePath))
        {
            _previewImage.sprite = null;
            _previewImage.color  = new Color(0.80f, 0.82f, 0.85f, 1f);
        }
        else
        {
            Sprite s = QuestionImageDisplay.LoadSprite(_imagePath);
            _previewImage.sprite = s;
            _previewImage.color  = s != null ? Color.white : new Color(0.90f, 0.70f, 0.70f, 1f);
        }
    }

    private string CopyImageToPersistent(string sourcePath, string questionId)
    {
        try
        {
            byte[] bytes = File.ReadAllBytes(sourcePath);

            // 解码为 Texture2D，统一转存为 PNG
            Texture2D tex = new Texture2D(2, 2);
            if (!tex.LoadImage(bytes))
            {
                Debug.LogWarning($"Browse: 无法解析图片 {sourcePath}");
                Destroy(tex);
                return null;
            }

            // key = question_<id>，与题目序号绑定
            string key = "question_" + questionId;

            string destDir  = Path.Combine(Application.persistentDataPath, "images");
            Directory.CreateDirectory(destDir);
            string destFile = Path.Combine(destDir, key + ".png");

            File.WriteAllBytes(destFile, tex.EncodeToPNG());
            Destroy(tex);

            Debug.Log($"图片已保存: {destFile}，key = {key}");
            return key;
        }
        catch (Exception e)
        {
            Debug.LogError($"Browse: 复制图片失败 — {e.Message}");
            return null;
        }
    }


    /// <summary>Adds a decorative separator at the bottom of the card.</summary>
    private void AddSeparator()
    {
        var go = new GameObject("Separator", typeof(RectTransform));
        go.transform.SetParent(transform, false);
        var img = go.AddComponent<Image>();
        img.color = new Color(0.5f, 0.65f, 0.8f, 0.5f);
        var le = go.AddComponent<LayoutElement>();
        le.preferredHeight = 2f;
    }

    // ----------------------------------------------------------------
    // Public API (same interface as TableRowUI)
    // ----------------------------------------------------------------

    public void Init(Action<TableRowCardUI> deleteCallback)
    {
        onDelete = deleteCallback;
        deleteButton.onClick.RemoveAllListeners();
        deleteButton.onClick.AddListener(DeleteSelf);
    }

    public void SetData(YarnQuestionData data)
    {
        idInput.text             = data.id.ToString();
        conceptInput.text        = data.concept;
        questionInput.text       = data.questionText;
        optionAInput.text        = data.optionA;
        optionBInput.text        = data.optionB;
        optionCInput.text        = data.optionC;
        correctAnswerInput.text  = data.correctAnswer;
        correctFeedbackInput.text = data.correctFeedback;
        wrongFeedbackAInput.text = data.wrongFeedbackA;
        wrongFeedbackBInput.text = data.wrongFeedbackB;
        wrongFeedbackCInput.text = data.wrongFeedbackC;
        _imagePath = data.imagePath ?? string.Empty;
        RefreshPreview();
    }

    public YarnQuestionData GetData()
    {
        return new YarnQuestionData
        {
            id              = int.TryParse(idInput.text, out int parsedId) ? parsedId : 0,
            concept         = conceptInput.text,
            questionText    = questionInput.text,
            optionA         = optionAInput.text,
            optionB         = optionBInput.text,
            optionC         = optionCInput.text,
            correctAnswer   = correctAnswerInput.text,
            correctFeedback = correctFeedbackInput.text,
            wrongFeedbackA  = wrongFeedbackAInput.text,
            wrongFeedbackB  = wrongFeedbackBInput.text,
            wrongFeedbackC  = wrongFeedbackCInput.text,
            imagePath       = _imagePath
        };
    }

    private void DeleteSelf()
    {
        onDelete?.Invoke(this);
    }
}
