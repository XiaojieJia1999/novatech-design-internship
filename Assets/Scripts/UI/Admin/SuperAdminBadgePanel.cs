using System;
using System.Globalization;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class SuperAdminBadgePanel : MonoBehaviour
{
    [SerializeField] private Toggle[] badgeToggles = new Toggle[SuperAdminBadgeGrantService.BadgeCount];
    [SerializeField] private TMP_InputField[] scoreInputs = new TMP_InputField[SuperAdminBadgeGrantService.BadgeCount];
    [SerializeField] private Button[] singleApplyButtons = new Button[SuperAdminBadgeGrantService.BadgeCount];
    [SerializeField] private TMP_Text statusText;
    [SerializeField] private bool showOnStart;
    [SerializeField] private bool createMissingScoreControls = true;

    private const float InputWidth = 62f;
    private const float ButtonWidth = 54f;
    private const float ControlHeight = 28f;
    private const float LabelRightInset = 152f;

    private void Awake()
    {
        EnsureScoreControls();
        gameObject.SetActive(showOnStart);
    }

    private void OnEnable()
    {
        SyncTogglesFromCurrentBadges();
    }

    public void TogglePanel()
    {
        bool nextVisible = !gameObject.activeSelf;
        gameObject.SetActive(nextVisible);
        if (nextVisible)
        {
            transform.SetAsLastSibling();
            SyncTogglesFromCurrentBadges();
        }
    }

    public void ShowPanel()
    {
        gameObject.SetActive(true);
        transform.SetAsLastSibling();
        SyncTogglesFromCurrentBadges();
    }

    public void HidePanel()
    {
        gameObject.SetActive(false);
    }

    public void SelectAll()
    {
        SetAllToggles(true);
        SetStatus("All modules selected. Apply will create pending results only; Marry still handles sign-off.");
    }

    public void ClearAll()
    {
        SetAllToggles(false);
        SetStatus("Selection cleared. Existing scores, sign-offs, and dates were not changed.");
    }

    public void SyncTogglesFromCurrentBadges()
    {
        EnsureScoreControls();
        float[] currentScores = SuperAdminBadgeGrantService.GetCurrentScores();
        bool[] signedStates = SuperAdminBadgeGrantService.GetCurrentBadgeStates();
        int signedCount = 0;

        for (int i = 0; i < SuperAdminBadgeGrantService.BadgeCount; i++)
        {
            if (i < signedStates.Length && signedStates[i])
                signedCount++;

            if (i < badgeToggles.Length && badgeToggles[i] != null)
                badgeToggles[i].SetIsOnWithoutNotify(false);

            if (i < scoreInputs.Length && scoreInputs[i] != null)
            {
                float score = i < currentScores.Length && currentScores[i] > 0f
                    ? currentScores[i]
                    : SuperAdminBadgeGrantService.DefaultPendingScore;
                scoreInputs[i].SetTextWithoutNotify(FormatScore(score));
            }
        }

        SetStatus($"Scores refreshed. {signedCount} sign-off(s) exist. Select rows or use Set on one row to create pending review results.");
    }

    public void ApplySelectedBadges()
    {
        EnsureScoreControls();

        var selected = new bool[SuperAdminBadgeGrantService.BadgeCount];
        var scores = new float[SuperAdminBadgeGrantService.BadgeCount];
        for (int i = 0; i < selected.Length; i++)
        {
            selected[i] = i < badgeToggles.Length && badgeToggles[i] != null && badgeToggles[i].isOn;
            scores[i] = ReadScore(i);
        }

        int appliedCount = SuperAdminBadgeGrantService.ApplyPendingResults(selected, scores);
        if (appliedCount <= 0)
        {
            SetStatus("No rows selected. Use a row Set button or select modules before Apply.");
            return;
        }

        SetAllToggles(false);
        SetStatus($"{appliedCount} pending result(s) saved. Go to Marry for review; sign-off, transition, and dates are still normal.");
    }

    public void ApplySingleBadgePending(int badgeNumber)
    {
        int index = badgeNumber - 1;
        if (index < 0 || index >= SuperAdminBadgeGrantService.BadgeCount)
        {
            SetStatus($"Badge {badgeNumber} is out of range.");
            return;
        }

        float score = ReadScore(index);
        SuperAdminBadgeGrantService.ApplyPendingResultForBadge(badgeNumber, score);
        if (index < badgeToggles.Length && badgeToggles[index] != null)
            badgeToggles[index].SetIsOnWithoutNotify(false);

        SetStatus($"{SuperAdminBadgeGrantService.GetBadgeDisplayName(badgeNumber)} pending result saved at {FormatScore(score)}/10. Marry still needs to review it.");
    }

    private void EnsureScoreControls()
    {
        EnsureArraySizes();
        if (!createMissingScoreControls)
            return;

        for (int i = 0; i < SuperAdminBadgeGrantService.BadgeCount && i < badgeToggles.Length; i++)
        {
            Toggle toggle = badgeToggles[i];
            if (toggle == null)
                continue;

            RectTransform row = toggle.transform as RectTransform;
            if (row == null)
                continue;

            TMP_Text label = toggle.GetComponentInChildren<TMP_Text>(true);
            if (label != null)
            {
                RectTransform labelRect = label.transform as RectTransform;
                if (labelRect != null)
                    labelRect.offsetMax = new Vector2(-LabelRightInset, labelRect.offsetMax.y);
            }

            if (scoreInputs[i] == null)
                scoreInputs[i] = FindOrCreateScoreInput(row, i);

            if (singleApplyButtons[i] == null)
                singleApplyButtons[i] = FindOrCreateApplyButton(row, i);
        }
    }

    private TMP_InputField FindOrCreateScoreInput(RectTransform row, int index)
    {
        string objectName = $"ScoreInput_{index + 1:00}";
        Transform existing = row.Find(objectName);
        if (existing != null && existing.TryGetComponent(out TMP_InputField existingInput))
            return existingInput;

        var inputObject = new GameObject(objectName, typeof(RectTransform), typeof(Image), typeof(TMP_InputField));
        inputObject.layer = row.gameObject.layer;
        inputObject.transform.SetParent(row, false);

        var rect = inputObject.GetComponent<RectTransform>();
        rect.anchorMin = new Vector2(1f, 0.5f);
        rect.anchorMax = new Vector2(1f, 0.5f);
        rect.pivot = new Vector2(1f, 0.5f);
        rect.anchoredPosition = new Vector2(-(ButtonWidth + 20f), 0f);
        rect.sizeDelta = new Vector2(InputWidth, ControlHeight);

        var image = inputObject.GetComponent<Image>();
        image.color = new Color(0.02f, 0.025f, 0.03f, 0.96f);

        TMP_Text text = CreateInputText(rect, "Text", string.Empty, new Color(0.95f, 0.97f, 1f, 1f));
        TMP_Text placeholder = CreateInputText(rect, "Placeholder", FormatScore(SuperAdminBadgeGrantService.DefaultPendingScore), new Color(0.55f, 0.6f, 0.68f, 0.8f));

        TMP_InputField input = inputObject.GetComponent<TMP_InputField>();
        input.targetGraphic = image;
        input.textViewport = rect;
        input.textComponent = text;
        input.placeholder = placeholder;
        input.contentType = TMP_InputField.ContentType.DecimalNumber;
        input.lineType = TMP_InputField.LineType.SingleLine;
        input.characterLimit = 4;
        input.SetTextWithoutNotify(FormatScore(SuperAdminBadgeGrantService.DefaultPendingScore));
        return input;
    }

    private Button FindOrCreateApplyButton(RectTransform row, int index)
    {
        string objectName = $"SetPendingButton_{index + 1:00}";
        Transform existing = row.Find(objectName);
        if (existing != null && existing.TryGetComponent(out Button existingButton))
            return existingButton;

        var buttonObject = new GameObject(objectName, typeof(RectTransform), typeof(Image), typeof(Button));
        buttonObject.layer = row.gameObject.layer;
        buttonObject.transform.SetParent(row, false);

        var rect = buttonObject.GetComponent<RectTransform>();
        rect.anchorMin = new Vector2(1f, 0.5f);
        rect.anchorMax = new Vector2(1f, 0.5f);
        rect.pivot = new Vector2(1f, 0.5f);
        rect.anchoredPosition = new Vector2(-10f, 0f);
        rect.sizeDelta = new Vector2(ButtonWidth, ControlHeight);

        var image = buttonObject.GetComponent<Image>();
        image.color = new Color(0.12f, 0.22f, 0.32f, 1f);

        Button button = buttonObject.GetComponent<Button>();
        button.targetGraphic = image;
        int badgeNumber = index + 1;
        button.onClick.AddListener(() => ApplySingleBadgePending(badgeNumber));

        TMP_Text label = CreateButtonText(rect, "Set");
        label.raycastTarget = false;
        return button;
    }

    private TMP_Text CreateInputText(RectTransform parent, string name, string value, Color color)
    {
        var textObject = new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI));
        textObject.layer = parent.gameObject.layer;
        textObject.transform.SetParent(parent, false);

        var rect = textObject.GetComponent<RectTransform>();
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = new Vector2(6f, 2f);
        rect.offsetMax = new Vector2(-6f, -2f);

        TMP_Text text = textObject.GetComponent<TMP_Text>();
        text.text = value;
        text.color = color;
        text.fontSize = 15f;
        text.alignment = TextAlignmentOptions.Center;
        text.raycastTarget = false;
        return text;
    }

    private TMP_Text CreateButtonText(RectTransform parent, string value)
    {
        var textObject = new GameObject("Label", typeof(RectTransform), typeof(TextMeshProUGUI));
        textObject.layer = parent.gameObject.layer;
        textObject.transform.SetParent(parent, false);

        var rect = textObject.GetComponent<RectTransform>();
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;

        TMP_Text text = textObject.GetComponent<TMP_Text>();
        text.text = value;
        text.color = Color.white;
        text.fontSize = 13f;
        text.fontStyle = FontStyles.Bold;
        text.alignment = TextAlignmentOptions.Center;
        text.raycastTarget = false;
        return text;
    }

    private void EnsureArraySizes()
    {
        if (badgeToggles == null)
            badgeToggles = new Toggle[SuperAdminBadgeGrantService.BadgeCount];
        if (scoreInputs == null)
            scoreInputs = new TMP_InputField[SuperAdminBadgeGrantService.BadgeCount];
        if (singleApplyButtons == null)
            singleApplyButtons = new Button[SuperAdminBadgeGrantService.BadgeCount];

        if (badgeToggles.Length != SuperAdminBadgeGrantService.BadgeCount)
            Array.Resize(ref badgeToggles, SuperAdminBadgeGrantService.BadgeCount);
        if (scoreInputs.Length != SuperAdminBadgeGrantService.BadgeCount)
            Array.Resize(ref scoreInputs, SuperAdminBadgeGrantService.BadgeCount);
        if (singleApplyButtons.Length != SuperAdminBadgeGrantService.BadgeCount)
            Array.Resize(ref singleApplyButtons, SuperAdminBadgeGrantService.BadgeCount);
    }

    private float ReadScore(int index)
    {
        string text = index >= 0 && index < scoreInputs.Length && scoreInputs[index] != null
            ? scoreInputs[index].text
            : string.Empty;

        if (!float.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out float score)
            && !float.TryParse(text, NumberStyles.Float, CultureInfo.CurrentCulture, out score))
        {
            score = SuperAdminBadgeGrantService.DefaultPendingScore;
        }

        score = Mathf.Clamp(score, 0f, 10f);
        if (index >= 0 && index < scoreInputs.Length && scoreInputs[index] != null)
            scoreInputs[index].SetTextWithoutNotify(FormatScore(score));

        return score;
    }

    private static string FormatScore(float score)
    {
        return score.ToString("0.#", CultureInfo.InvariantCulture);
    }

    private void SetAllToggles(bool isOn)
    {
        foreach (Toggle toggle in badgeToggles)
        {
            if (toggle != null)
                toggle.SetIsOnWithoutNotify(isOn);
        }
    }

    private void SetStatus(string message)
    {
        if (statusText != null)
            statusText.text = message;
    }
}
