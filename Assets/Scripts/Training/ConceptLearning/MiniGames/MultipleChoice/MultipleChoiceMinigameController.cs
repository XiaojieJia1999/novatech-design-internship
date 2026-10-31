using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Yarn.Unity;

/// <summary>
/// Four-option single-select quiz used by concept learning rooms.
/// Attempts and scoring are handled through TrainingDataLoader like the other room mini-games.
/// </summary>
public class MultipleChoiceMinigameController : MonoBehaviour
{
    private const string YarnQuestionNode = "ConceptRoom_MultipleChoiceQuestion";
    private const string YarnFeedbackNode = "ConceptRoom_MultipleChoiceFeedback";
    private const string YarnMentorNameVariable = "$conceptChoiceMentorName";
    private const string YarnQuestionLineVariable = "$conceptChoiceQuestionLine";
    private const string YarnOptionAVariable = "$conceptChoiceOptionA";
    private const string YarnOptionBVariable = "$conceptChoiceOptionB";
    private const string YarnOptionCVariable = "$conceptChoiceOptionC";
    private const string YarnOptionDVariable = "$conceptChoiceOptionD";
    private const string YarnOptionAIdVariable = "$conceptChoiceOptionAId";
    private const string YarnOptionBIdVariable = "$conceptChoiceOptionBId";
    private const string YarnOptionCIdVariable = "$conceptChoiceOptionCId";
    private const string YarnOptionDIdVariable = "$conceptChoiceOptionDId";
    private const string YarnAnswerAVariable = "$conceptChoiceAnswerA";
    private const string YarnAnswerBVariable = "$conceptChoiceAnswerB";
    private const string YarnAnswerCVariable = "$conceptChoiceAnswerC";
    private const string YarnAnswerDVariable = "$conceptChoiceAnswerD";
    private const string YarnSelectedVariable = "$conceptChoiceSelected";
    private const string YarnPassedVariable = "$conceptChoicePassed";
    private const string YarnLockedVariable = "$conceptChoiceLocked";
    private const string YarnFeedbackLineVariable = "$conceptChoiceFeedbackLine";
    private const string YarnScoreLineVariable = "$conceptChoiceScoreLine";
    private const string YarnCorrectLineVariable = "$conceptChoiceCorrectLine";
    private const string YarnRetryLineVariable = "$conceptChoiceRetryLine";

    [Header("Layout")]
    public RectTransform rootPanel;
    public RectTransform optionContainer;
    public float optionHeight = 112f;
    public float optionSpacing = 12f;

    [Header("UI")]
    public TMP_Text instructionText;
    public TMP_Text questionText;
    public TMP_Text feedbackText;
    public Button submitButton;
    public TMP_Text attemptsText;

    public bool IsFinished { get; private set; }

    private MultipleChoiceTaskData taskData;
    private string roomId;
    private MiniGameResult result;
    private string selectedOptionId;

    private readonly List<MultipleChoiceOptionView> optionViews = new List<MultipleChoiceOptionView>();
    private readonly List<MultipleChoiceOptionData> displayOptions = new List<MultipleChoiceOptionData>();

    public void StartYarnMiniGame(MultipleChoiceTaskData data, string roomId, DialogueRunner runner)
    {
        if (!isActiveAndEnabled)
        {
            Debug.LogWarning("MultipleChoiceMinigameController: Cannot self-start Yarn choice while this controller is inactive. Use RunYarnMiniGame from an active coordinator.");
            IsFinished = true;
            return;
        }

        StartCoroutine(RunYarnMiniGame(data, roomId, runner));
    }

    public IEnumerator RunYarnMiniGame(MultipleChoiceTaskData data, string roomId, DialogueRunner runner)
    {
        taskData = data;
        this.roomId = roomId;
        selectedOptionId = string.Empty;
        IsFinished = false;

        result = TrainingDataLoader.Instance.GetOrCreateResult(roomId, data.taskId);

        if (!HasValidTaskData())
        {
            Debug.LogWarning("MultipleChoiceMinigameController: Multiple-choice task data is incomplete.");
            IsFinished = true;
            yield break;
        }

        if (runner == null || runner.VariableStorage == null)
        {
            Debug.LogWarning("MultipleChoiceMinigameController: DialogueRunner is missing; cannot run Yarn choice.");
            IsFinished = true;
            yield break;
        }

        if (!result.CanAttempt())
        {
            IsFinished = true;
            yield break;
        }

        PrepareDisplayOptions();
        yield return RunYarnChoiceLoop(runner);
    }

    public void StartMiniGame(MultipleChoiceTaskData data, string roomId)
    {
        taskData = data;
        this.roomId = roomId;
        selectedOptionId = string.Empty;
        IsFinished = false;

        if (rootPanel == null)
            rootPanel = GetComponent<RectTransform>();

        ProductDesignMiniGameUi.ApplyPanelStyle(rootPanel);
        ProductDesignMiniGameUi.ApplyCommandButtonStyle(submitButton);
        ProductDesignMiniGameUi.ApplyReadableTextFloor(rootPanel);

        result = TrainingDataLoader.Instance.GetOrCreateResult(roomId, data.taskId);

        if (!HasValidTaskData())
        {
            SetFeedback("Multiple-choice task data is incomplete.");
            IsFinished = true;
            return;
        }

        if (!result.CanAttempt())
        {
            IsFinished = true;
            return;
        }

        PrepareDisplayOptions();
        BuildOptions();
        RefreshUI();

        if (submitButton != null)
        {
            submitButton.onClick.RemoveAllListeners();
            submitButton.onClick.AddListener(OnSubmit);
            submitButton.gameObject.SetActive(true);
        }
    }

    private bool HasValidTaskData()
    {
        if (taskData == null
            || string.IsNullOrWhiteSpace(taskData.taskId)
            || string.IsNullOrWhiteSpace(taskData.question)
            || string.IsNullOrWhiteSpace(taskData.correctOptionId)
            || taskData.options == null
            || taskData.options.Count == 0)
        {
            return false;
        }

        return GetOption(taskData.correctOptionId) != null;
    }

    private IEnumerator RunYarnChoiceLoop(DialogueRunner runner)
    {
        while (result != null && result.CanAttempt())
        {
            selectedOptionId = string.Empty;
            SetYarnQuestionVariables(runner);

            yield return PlayYarnNodeAndWait(runner, YarnQuestionNode);

            if (!runner.VariableStorage.TryGetValue<string>(YarnSelectedVariable, out selectedOptionId)
                || string.IsNullOrWhiteSpace(selectedOptionId))
            {
                Debug.LogWarning($"MultipleChoiceMinigameController: Yarn node '{YarnQuestionNode}' did not set a selected option.");
                IsFinished = true;
                yield break;
            }

            bool passed = selectedOptionId == taskData.correctOptionId;
            MultipleChoiceOptionData selectedOption = GetOption(selectedOptionId);

            TrainingDataLoader.Instance.RecordSubmission(roomId, taskData.taskId, passed);
            result = TrainingDataLoader.Instance.GetOrCreateResult(roomId, taskData.taskId);

            SetYarnFeedbackVariables(runner, selectedOption, passed);
            yield return PlayYarnNodeAndWait(runner, YarnFeedbackNode);

            if (passed || !result.CanAttempt())
                break;
        }

        IsFinished = true;
    }

    private IEnumerator PlayYarnNodeAndWait(DialogueRunner runner, string nodeName)
    {
        bool done = false;
        runner.onDialogueComplete.AddListener(OnDialogueDone);
        try
        {
            runner.StartDialogue(nodeName);
            yield return new WaitUntil(() => done);
        }
        finally
        {
            if (runner != null) runner.onDialogueComplete.RemoveListener(OnDialogueDone);
        }

        void OnDialogueDone() => done = true;
    }

    private void SetYarnQuestionVariables(DialogueRunner runner)
    {
        string mentor = GetMentorName(roomId);
        runner.VariableStorage.SetValue(YarnMentorNameVariable, mentor);
        string questionLine = BuildMentorQuestionLine(mentor);
        runner.VariableStorage.SetValue(YarnQuestionLineVariable, questionLine);
        SetYarnOptionSlot(runner, 0, YarnOptionAVariable, YarnAnswerAVariable, YarnOptionAIdVariable);
        SetYarnOptionSlot(runner, 1, YarnOptionBVariable, YarnAnswerBVariable, YarnOptionBIdVariable);
        SetYarnOptionSlot(runner, 2, YarnOptionCVariable, YarnAnswerCVariable, YarnOptionCIdVariable);
        SetYarnOptionSlot(runner, 3, YarnOptionDVariable, YarnAnswerDVariable, YarnOptionDIdVariable);
        runner.VariableStorage.SetValue(YarnSelectedVariable, string.Empty);

        PreloadVariableSpeech(runner, YarnQuestionLineVariable, "line:tts_choice_question");
        PreloadVariableSpeech(runner, YarnAnswerAVariable, "line:tts_choice_answer_a");
        PreloadVariableSpeech(runner, YarnAnswerBVariable, "line:tts_choice_answer_b");
        PreloadVariableSpeech(runner, YarnAnswerCVariable, "line:tts_choice_answer_c");
        PreloadVariableSpeech(runner, YarnAnswerDVariable, "line:tts_choice_answer_d");
    }

    private void SetYarnFeedbackVariables(DialogueRunner runner, MultipleChoiceOptionData selectedOption, bool passed)
    {
        string mentor = GetMentorName(roomId);
        int remaining = MiniGameResult.MaxAttempts - result.attempts;
        bool locked = !passed && remaining <= 0;
        float earned = passed ? result.ScoreForCurrentPass() : 0f;

        runner.VariableStorage.SetValue(YarnMentorNameVariable, mentor);
        runner.VariableStorage.SetValue(YarnPassedVariable, passed);
        runner.VariableStorage.SetValue(YarnLockedVariable, locked);

        if (passed)
        {
            string feedback = GetPassedSpeechFeedback(taskData);
            runner.VariableStorage.SetValue(YarnFeedbackLineVariable, $"{mentor}: {feedback}");
            runner.VariableStorage.SetValue(YarnScoreLineVariable, BuildScoreLine(mentor, earned));
            runner.VariableStorage.SetValue(YarnCorrectLineVariable, string.Empty);
            runner.VariableStorage.SetValue(YarnRetryLineVariable, string.Empty);
            PreloadFeedbackSpeech(runner, mentor);
            return;
        }

        runner.VariableStorage.SetValue(YarnFeedbackLineVariable, $"{mentor}: {GetWrongFeedback(selectedOption)}");
        runner.VariableStorage.SetValue(YarnScoreLineVariable, string.Empty);

        if (locked)
        {
            MultipleChoiceOptionData correctOption = GetOption(taskData.correctOptionId);
            string correctLabel = correctOption != null ? GetOptionDisplayLabel(correctOption) : taskData.correctOptionId;
            runner.VariableStorage.SetValue(YarnCorrectLineVariable, $"{mentor}: {BuildLockedSpeech(taskData, correctLabel)}");
            runner.VariableStorage.SetValue(YarnRetryLineVariable, string.Empty);
        }
        else
        {
            runner.VariableStorage.SetValue(YarnCorrectLineVariable, string.Empty);
            runner.VariableStorage.SetValue(YarnRetryLineVariable, BuildRetryLine(mentor, remaining));
        }

        PreloadFeedbackSpeech(runner, mentor);
    }

    private void PreloadFeedbackSpeech(DialogueRunner runner, string mentor)
    {
        PreloadVariableSpeech(runner, YarnFeedbackLineVariable, "line:tts_choice_feedback");
        PreloadVariableSpeech(runner, YarnScoreLineVariable, "line:tts_choice_score");
        PreloadVariableSpeech(runner, YarnCorrectLineVariable, "line:tts_choice_correct");
        PreloadVariableSpeech(runner, YarnRetryLineVariable, "line:tts_choice_retry");
    }

    private static void PreloadVariableSpeech(
        DialogueRunner runner,
        string variableName,
        string lineId)
    {
        if (runner?.VariableStorage == null
            || !runner.VariableStorage.TryGetValue<string>(variableName, out string value)
            || string.IsNullOrWhiteSpace(value))
        {
            return;
        }

        DialogueTtsController.PreloadYarnVariables(runner, lineId, variableName);
    }

    private string BuildMentorQuestionLine(string mentor)
        => $"{mentor}: {BuildQuestionSpeech(taskData, result != null ? result.attempts : 0)}";

    private static string BuildQuestionSpeech(MultipleChoiceTaskData data, int attemptsSoFar)
    {
        string question = data.question?.Trim() ?? string.Empty;

        if (attemptsSoFar >= 2)
            return $"One last pass on this one. {question}";

        if (attemptsSoFar == 1)
            return $"Let's look at it again. {question}";

        return question;
    }

    private static string BuildRetryLine(string mentor, int remaining)
        => $"{mentor}: {BuildRetrySpeech(remaining)}";

    private static string BuildRetrySpeech(int remaining)
    {
        return remaining <= 1
            ? "One more try. Focus on what the system actually needs."
            : "Try it once more with that feedback in mind.";
    }

    private string GetOptionLabel(string optionId)
    {
        MultipleChoiceOptionData option = GetOption(optionId);
        return option != null ? GetOptionDisplayLabel(option) : optionId;
    }

    private string BuildPlayerAnswerLine(string optionId)
    {
        return BuildAnswerSpeech(GetOptionLabel(optionId));
    }

    private void SetYarnOptionSlot(DialogueRunner runner, int index, string optionVariable, string answerVariable, string optionIdVariable)
    {
        MultipleChoiceOptionData option = GetDisplayOption(index);
        string label = GetOptionDisplayLabel(option);
        string optionId = option != null ? option.optionId : string.Empty;

        runner.VariableStorage.SetValue(optionVariable, label);
        runner.VariableStorage.SetValue(answerVariable, BuildAnswerSpeech(label));
        runner.VariableStorage.SetValue(optionIdVariable, optionId);
    }

    private static string BuildAnswerSpeech(string label)
        => string.IsNullOrWhiteSpace(label) ? string.Empty : $"I would choose {label}.";

    private static string GetPassedSpeechFeedback(MultipleChoiceTaskData data)
        => !string.IsNullOrWhiteSpace(data.correctFeedback) ? data.correctFeedback : "That is the answer I was looking for.";

    private static string BuildLockedSpeech(MultipleChoiceTaskData data, string correctLabel)
    {
        string explanation = GetCorrectAnswerExplanation(data.correctFeedback,
            "Keep that answer in mind before the next engineering decision.");
        return $"We will stop this check here. The answer I wanted was {correctLabel}. {explanation}";
    }

    public static IEnumerable<RoomTtsPreloadPlan.Line> GetRoomPreloadLines(YarnProject project, MultipleChoiceTaskData data, string roomId)
    {
        if (data == null || string.IsNullOrWhiteSpace(data.question)) yield break;
        string mentor = GetMentorName(roomId);
        for (int attempt = 0; attempt < MiniGameResult.MaxAttempts; attempt++)
            yield return YarnTtsText.Resolve(project, "line:tts_choice_question", $"{mentor}: {BuildQuestionSpeech(data, attempt)}");
        string correctLabel = data.correctOptionId;
        if (data.options != null)
            foreach (var option in data.options)
            {
                if (option == null) continue;
                string label = GetOptionDisplayLabel(option);
                foreach (string slot in new[] { "a", "b", "c", "d" })
                    yield return YarnTtsText.Resolve(project, "line:tts_choice_answer_" + slot, BuildAnswerSpeech(label));
                if (option.optionId == data.correctOptionId) correctLabel = label;
                else yield return YarnTtsText.Resolve(project, "line:tts_choice_feedback", $"{mentor}: {GetWrongFeedback(data, option)}");
            }
        yield return YarnTtsText.Resolve(project, "line:tts_choice_feedback", $"{mentor}: {GetPassedSpeechFeedback(data)}");
        // Authored choice tasks use full, half, then zero credit in TrainingDataLoader.
        // Resolve every pass through the same score and speech builders as live feedback.
        var scoreResult = new MiniGameResult
        {
            pointValue = data.pointValue > 0f ? data.pointValue : 2f,
            halfScoreAttempt = 2,
            zeroScoreAttempt = MiniGameResult.MaxAttempts
        };
        for (int attempt = 1; attempt <= MiniGameResult.MaxAttempts; attempt++)
        {
            scoreResult.attempts = attempt;
            yield return YarnTtsText.Resolve(project, "line:tts_choice_score",
                BuildScoreLine(mentor, scoreResult.ScoreForCurrentPass()));
        }
        yield return YarnTtsText.Resolve(project, "line:tts_choice_correct", $"{mentor}: {BuildLockedSpeech(data, correctLabel)}");
        yield return YarnTtsText.Resolve(project, "line:tts_choice_retry", BuildRetryLine(mentor, 1));
        yield return YarnTtsText.Resolve(project, "line:tts_choice_retry", BuildRetryLine(mentor, 2));
    }

    private static string BuildScoreLine(string mentor, float earned)
    {
        if (earned <= 0f)
            return $"{mentor}: I will mark the answer as complete, but this third try does not add score credit.";

        string points = earned.ToString("0.##", System.Globalization.CultureInfo.InvariantCulture);
        return $"{mentor}: I will log {points} points for that answer.";
    }

    private static string GetCorrectAnswerExplanation(string feedback, string fallback)
    {
        if (string.IsNullOrWhiteSpace(feedback))
            return fallback;

        string explanation = feedback.Trim();
        const string successPrefix = "Correct.";
        if (explanation.StartsWith(successPrefix, System.StringComparison.OrdinalIgnoreCase))
            explanation = explanation.Substring(successPrefix.Length).TrimStart();

        return string.IsNullOrWhiteSpace(explanation) ? fallback : explanation;
    }

    private static string GetMentorName(string roomId)
    {
        switch (roomId)
        {
            case "iot":
                return "Emily";
            case "cps":
                return "Jim";
            case "big_data":
                return "Chris";
            case "mechatronics":
            default:
                return "Mike";
        }
    }

    private void BuildOptions()
    {
        ClearOptions();

        if (optionContainer == null || taskData?.options == null)
            return;

        if (displayOptions.Count == 0)
            PrepareDisplayOptions();

        int count = displayOptions.Count;
        float totalHeight = count * optionHeight + Mathf.Max(0, count - 1) * optionSpacing;
        optionContainer.sizeDelta = new Vector2(optionContainer.sizeDelta.x, totalHeight);

        for (int i = 0; i < count; i++)
        {
            MultipleChoiceOptionData option = displayOptions[i];
            if (option == null)
                continue;

            var go = new GameObject(option.optionId, typeof(RectTransform), typeof(Image), typeof(Button));
            go.transform.SetParent(optionContainer, false);

            RectTransform rt = go.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0f, 1f);
            rt.anchorMax = new Vector2(1f, 1f);
            rt.pivot = new Vector2(0.5f, 1f);
            rt.anchoredPosition = new Vector2(0f, -(i * (optionHeight + optionSpacing)));
            rt.sizeDelta = new Vector2(-24f, optionHeight);

            Image image = go.GetComponent<Image>();
            image.color = new Color(0.12f, 0.14f, 0.16f, 0.96f);

            TMP_Text label = CreateText(go.transform, "Label", 32, TextAlignmentOptions.MidlineLeft);
            label.margin = new Vector4(72f, 8f, 16f, 8f);
            label.text = GetOptionDisplayLabel(option);

            Button button = go.GetComponent<Button>();
            string capturedId = option.optionId;
            button.onClick.AddListener(() => SelectOption(capturedId));

            var view = new MultipleChoiceOptionView(go, button, image, label, option);
            view.SetState(MultipleChoiceOptionState.Normal);
            optionViews.Add(view);
        }
    }

    private void SelectOption(string optionId)
    {
        if (result == null || !result.CanAttempt())
            return;

        selectedOptionId = optionId;
        foreach (MultipleChoiceOptionView view in optionViews)
        {
            bool selected = view.Option.optionId == selectedOptionId;
            view.SetState(selected ? MultipleChoiceOptionState.Selected : MultipleChoiceOptionState.Normal);
        }

        SetFeedback("Submit when ready.");
        RefreshUI();
    }

    private void OnSubmit()
    {
        if (result == null || !result.CanAttempt())
            return;

        if (string.IsNullOrWhiteSpace(selectedOptionId))
        {
            SetFeedback("Choose one answer before submitting.");
            return;
        }

        bool passed = selectedOptionId == taskData.correctOptionId;
        MultipleChoiceOptionData selectedOption = GetOption(selectedOptionId);

        TrainingDataLoader.Instance.RecordSubmission(roomId, taskData.taskId, passed);
        result = TrainingDataLoader.Instance.GetOrCreateResult(roomId, taskData.taskId);

        if (passed)
        {
            SetSubmittedOptionStates(showCorrectAnswer: true);
            SetFeedback(BuildCorrectFeedback());
            SetOptionsInteractable(false);
            StartCoroutine(FinishAfterDelay(1.5f));
        }
        else
        {
            AttemptsHeartDisplay.PlayLostAttemptSound(attemptsText);
            int remaining = MiniGameResult.MaxAttempts - result.attempts;
            bool locked = remaining <= 0;
            SetSubmittedOptionStates(showCorrectAnswer: locked);

            if (locked)
            {
                SetOptionsInteractable(false);
                SetFeedback(BuildLockedFeedback(selectedOption));
                StartCoroutine(FinishAfterDelay(2.25f));
            }
            else
            {
                SetFeedback(BuildRetryFeedback(selectedOption, remaining));
            }
        }

        RefreshUI();
    }

    private void SetSubmittedOptionStates(bool showCorrectAnswer)
    {
        foreach (MultipleChoiceOptionView view in optionViews)
        {
            if (view.Option.optionId == taskData.correctOptionId && showCorrectAnswer)
            {
                view.SetState(MultipleChoiceOptionState.Correct);
            }
            else if (view.Option.optionId == selectedOptionId)
            {
                view.SetState(MultipleChoiceOptionState.Wrong);
            }
            else
            {
                view.SetState(MultipleChoiceOptionState.Normal);
            }
        }
    }

    private string BuildCorrectFeedback()
    {
        float earned = result != null ? result.ScoreForCurrentPass() : 0f;
        string feedback = !string.IsNullOrWhiteSpace(taskData.correctFeedback)
            ? taskData.correctFeedback
            : "Correct.";

        return $"{feedback} (+{earned:0.##} pts)";
    }

    private string BuildRetryFeedback(MultipleChoiceOptionData selectedOption, int remaining)
    {
        string feedback = GetWrongFeedback(selectedOption);
        string attemptLabel = remaining == 1 ? "attempt" : "attempts";
        return $"{feedback}\n\nTry again. {remaining} {attemptLabel} remaining.";
    }

    private string BuildLockedFeedback(MultipleChoiceOptionData selectedOption)
    {
        string selectedFeedback = GetWrongFeedback(selectedOption);
        MultipleChoiceOptionData correctOption = GetOption(taskData.correctOptionId);
        string correctLabel = correctOption != null ? GetOptionDisplayLabel(correctOption) : taskData.correctOptionId;
        string correctExplanation = GetCorrectAnswerExplanation(
            taskData.correctFeedback,
            "Review the correct answer before moving on.");

        return $"{selectedFeedback}\n\nNo attempts remaining. Correct answer: {correctLabel}\n{correctExplanation}";
    }

    private string GetWrongFeedback(MultipleChoiceOptionData selectedOption)
        => GetWrongFeedback(taskData, selectedOption);

    private static string GetWrongFeedback(MultipleChoiceTaskData data, MultipleChoiceOptionData selectedOption)
    {
        if (selectedOption != null && !string.IsNullOrWhiteSpace(selectedOption.feedback))
            return selectedOption.feedback;

        if (!string.IsNullOrWhiteSpace(data.wrongFeedback))
            return data.wrongFeedback;

        return "That answer does not match the concept. Use the feedback from the teaching step and try again.";
    }

    private MultipleChoiceOptionData GetOption(string optionId)
    {
        if (taskData?.options == null || string.IsNullOrWhiteSpace(optionId))
            return null;

        foreach (MultipleChoiceOptionData option in taskData.options)
        {
            if (option != null && option.optionId == optionId)
                return option;
        }

        return null;
    }

    private MultipleChoiceOptionData GetDisplayOption(int index)
    {
        if (index < 0 || index >= displayOptions.Count)
            return null;

        return displayOptions[index];
    }

    private static string GetOptionDisplayLabel(MultipleChoiceOptionData option)
    {
        return option != null ? StripChoicePrefix(option.label) : string.Empty;
    }

    private static string StripChoicePrefix(string label)
    {
        if (string.IsNullOrWhiteSpace(label))
            return string.Empty;

        string trimmed = label.Trim();
        if (trimmed.Length < 3 || !IsChoiceLetter(trimmed[0]))
            return trimmed;

        int separatorIndex = 1;
        while (separatorIndex < trimmed.Length && char.IsWhiteSpace(trimmed[separatorIndex]))
            separatorIndex++;

        if (separatorIndex >= trimmed.Length || !IsChoiceSeparator(trimmed[separatorIndex]))
            return trimmed;

        int contentStart = separatorIndex + 1;
        while (contentStart < trimmed.Length && char.IsWhiteSpace(trimmed[contentStart]))
            contentStart++;

        return contentStart < trimmed.Length ? trimmed.Substring(contentStart) : string.Empty;
    }

    private static bool IsChoiceLetter(char value)
    {
        char upper = char.ToUpperInvariant(value);
        return upper == 'A' || upper == 'B' || upper == 'C' || upper == 'D';
    }

    private static bool IsChoiceSeparator(char value)
    {
        return value == ')' || value == '.' || value == ':' || value == '）' || value == '、';
    }

    private void PrepareDisplayOptions()
    {
        displayOptions.Clear();
        if (taskData?.options == null)
            return;

        displayOptions.AddRange(TrainingDisplayRandomizer.ShuffledCopy(taskData.options));

        if (displayOptions.Count > 1 && IsOriginalOptionOrder(displayOptions))
        {
            MultipleChoiceOptionData first = displayOptions[0];
            displayOptions.RemoveAt(0);
            displayOptions.Add(first);
        }
    }

    private bool IsOriginalOptionOrder(List<MultipleChoiceOptionData> options)
    {
        if (taskData?.options == null || options == null || options.Count != taskData.options.Count)
            return false;

        for (int i = 0; i < options.Count; i++)
        {
            if (!ReferenceEquals(options[i], taskData.options[i]))
                return false;
        }

        return true;
    }

    private void RefreshUI()
    {
        if (instructionText != null)
            instructionText.text = taskData != null ? taskData.instruction : string.Empty;

        if (questionText != null)
            questionText.text = taskData != null ? taskData.question : string.Empty;

        if (attemptsText != null && result != null)
            AttemptsHeartDisplay.SetAttempts(attemptsText, result.LostAttemptsForDisplay, MiniGameResult.MaxAttempts);

        if (submitButton != null)
            submitButton.interactable = result != null && result.CanAttempt() && !string.IsNullOrWhiteSpace(selectedOptionId);
    }

    private IEnumerator FinishAfterDelay(float seconds)
    {
        if (submitButton != null)
            submitButton.interactable = false;

        yield return new WaitForSeconds(seconds);
        IsFinished = true;
    }

    private void SetOptionsInteractable(bool interactable)
    {
        foreach (MultipleChoiceOptionView view in optionViews)
        {
            if (view.Button != null)
                view.Button.interactable = interactable;
        }
    }

    private void ClearOptions()
    {
        foreach (MultipleChoiceOptionView view in optionViews)
        {
            if (view?.Root != null)
                Destroy(view.Root);
        }

        optionViews.Clear();
    }

    private void SetFeedback(string message)
    {
        if (feedbackText != null)
            feedbackText.text = message;
    }

    private static TMP_Text CreateText(Transform parent, string name, int fontSize, TextAlignmentOptions alignment)
    {
        GameObject go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        RectTransform rt = go.GetComponent<RectTransform>();
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;

        TextMeshProUGUI text = go.AddComponent<TextMeshProUGUI>();
        text.fontSize = fontSize;
        text.enableAutoSizing = true;
        text.fontSizeMin = 24f;
        text.fontSizeMax = fontSize;
        text.alignment = alignment;
        text.color = Color.white;
        text.textWrappingMode = TextWrappingModes.Normal;
        text.raycastTarget = false;
        return text;
    }
}

public class MultipleChoiceOptionView
{
    public GameObject Root { get; }
    public Button Button { get; }
    public MultipleChoiceOptionData Option { get; }

    private readonly Image image;
    private readonly TMP_Text label;

    public MultipleChoiceOptionView(GameObject root, Button button, Image image, TMP_Text label, MultipleChoiceOptionData option)
    {
        Root = root;
        Button = button;
        this.image = image;
        this.label = label;
        Option = option;
    }

    public void SetState(MultipleChoiceOptionState state)
    {
        if (image != null)
        {
            switch (state)
            {
                case MultipleChoiceOptionState.Selected:
                    image.color = new Color(0.18f, 0.32f, 0.46f, 0.96f);
                    break;
                case MultipleChoiceOptionState.Correct:
                    image.color = new Color(0.06f, 0.42f, 0.22f, 0.96f);
                    break;
                case MultipleChoiceOptionState.Wrong:
                    image.color = new Color(0.46f, 0.12f, 0.10f, 0.96f);
                    break;
                default:
                    image.color = new Color(0.12f, 0.14f, 0.16f, 0.96f);
                    break;
            }
        }

        bool marked = state == MultipleChoiceOptionState.Selected
            || state == MultipleChoiceOptionState.Correct
            || state == MultipleChoiceOptionState.Wrong;
        ProductDesignMiniGameUi.SetChoiceIndicator(Root, label, ProductDesignChoiceIndicatorKind.Radio, marked);
    }
}

public enum MultipleChoiceOptionState
{
    Normal,
    Selected,
    Correct,
    Wrong
}
