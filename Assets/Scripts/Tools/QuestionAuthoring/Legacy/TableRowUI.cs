using TMPro;
using UnityEngine;
using UnityEngine.UI;
using System;
using System.Collections;

public class TableRowUI : MonoBehaviour
{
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
    public TMP_InputField imagePathInput;

    public Button deleteButton;

    private Action<TableRowUI> onDelete;

    private TMP_InputField[] allInputs;
    private bool isSyncing = false;

    private void Awake()
    {
        SetupAutoHeight();
    }

    private void SetupAutoHeight()
    {
        allInputs = new TMP_InputField[]
        {
            idInput, conceptInput, questionInput,
            optionAInput, optionBInput, optionCInput,
            correctAnswerInput, correctFeedbackInput,
            wrongFeedbackAInput, wrongFeedbackBInput, wrongFeedbackCInput,
            imagePathInput
        };

        foreach (TMP_InputField input in allInputs)
        {
            if (input == null) continue;

            // 允许多行输入
            input.lineType = TMP_InputField.LineType.MultiLineNewline;

            // 每个格子自己的 ContentSizeFitter，根据文字内容自然增高
            ContentSizeFitter csf = input.GetComponent<ContentSizeFitter>();
            if (csf == null) csf = input.gameObject.AddComponent<ContentSizeFitter>();
            csf.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            // 内容变化时触发同步
            input.onValueChanged.AddListener(_ => TriggerSync());
        }

        // 行本身也响应 ContentSizeFitter，高度由内部最高格子决定
        ContentSizeFitter rowFitter = GetComponent<ContentSizeFitter>();
        if (rowFitter == null) rowFitter = gameObject.AddComponent<ContentSizeFitter>();
        rowFitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
    }

    private void TriggerSync()
    {
        if (!isSyncing)
            StartCoroutine(SyncRowHeights());
    }

    /// <summary>
    /// 两阶段同步：先让各格子自然增高，再统一到最高值，使同行所有格子高度一致。
    /// </summary>
    private IEnumerator SyncRowHeights()
    {
        isSyncing = true;

        // 阶段一：清除 LayoutElement 覆盖，让 ContentSizeFitter 反映各自真实文字高度
        foreach (var input in allInputs)
        {
            if (input == null) continue;
            LayoutElement le = input.GetComponent<LayoutElement>();
            if (le != null) le.preferredHeight = -1f;
        }
        LayoutRebuilder.ForceRebuildLayoutImmediate(GetComponent<RectTransform>());

        // 等一帧，让 Unity 布局系统完成更新
        yield return null;

        // 阶段二：读取各格子实际高度，找最大值
        float maxHeight = 0f;
        foreach (var input in allInputs)
        {
            if (input == null) continue;
            float h = ((RectTransform)input.transform).rect.height;
            if (h > maxHeight) maxHeight = h;
        }

        // 阶段三：将所有格子统一到最高值（LayoutElement 优先级高于 TMP 自身报告）
        foreach (var input in allInputs)
        {
            if (input == null) continue;
            LayoutElement le = input.GetComponent<LayoutElement>();
            if (le == null) le = input.gameObject.AddComponent<LayoutElement>();
            le.preferredHeight = maxHeight;
        }

        // 同步行自身高度：告知父容器（VerticalLayoutGroup）此行需要多高
        LayoutElement rowLE = GetComponent<LayoutElement>();
        if (rowLE == null) rowLE = gameObject.AddComponent<LayoutElement>();
        rowLE.preferredHeight = maxHeight;

        // 刷新整行和父容器
        LayoutRebuilder.ForceRebuildLayoutImmediate(GetComponent<RectTransform>());
        if (transform.parent != null)
            LayoutRebuilder.ForceRebuildLayoutImmediate(transform.parent.GetComponent<RectTransform>());

        isSyncing = false;
    }

    public void Init(Action<TableRowUI> deleteCallback)
    {
        onDelete = deleteCallback;
        deleteButton.onClick.RemoveAllListeners();
        deleteButton.onClick.AddListener(DeleteSelf);
    }

    public void SetData(YarnQuestionData data)
    {
        idInput.text = data.id.ToString();
        conceptInput.text = data.concept;
        questionInput.text = data.questionText;
        optionAInput.text = data.optionA;
        optionBInput.text = data.optionB;
        optionCInput.text = data.optionC;
        correctAnswerInput.text = data.correctAnswer;
        correctFeedbackInput.text = data.correctFeedback;
        wrongFeedbackAInput.text = data.wrongFeedbackA;
        wrongFeedbackBInput.text = data.wrongFeedbackB;
        wrongFeedbackCInput.text = data.wrongFeedbackC;
        if (imagePathInput != null) imagePathInput.text = data.imagePath ?? string.Empty;
    }

    public YarnQuestionData GetData()
    {
        return new YarnQuestionData
        {
            id = int.Parse(idInput.text),
            concept = conceptInput.text,
            questionText = questionInput.text,
            optionA = optionAInput.text,
            optionB = optionBInput.text,
            optionC = optionCInput.text,
            correctAnswer = correctAnswerInput.text,
            correctFeedback = correctFeedbackInput.text,
            wrongFeedbackA = wrongFeedbackAInput.text,
            wrongFeedbackB = wrongFeedbackBInput.text,
            wrongFeedbackC = wrongFeedbackCInput.text,
            imagePath = imagePathInput != null ? imagePathInput.text : string.Empty
        };
    }

    private void DeleteSelf()
    {
        onDelete?.Invoke(this);
    }
}