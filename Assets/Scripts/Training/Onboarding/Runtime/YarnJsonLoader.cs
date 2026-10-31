using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using Yarn.Unity;

[Serializable]
public class YarnQuestionData
{
    public int id;
    public string concept;
    public string questionText;
    public string optionA;
    public string optionB;
    public string optionC;
    public string correctAnswer;
    public string correctFeedback;
    public string wrongFeedbackA;
    public string wrongFeedbackB;
    public string wrongFeedbackC;
    public string imagePath;
}

[Serializable]
public class YarnQuestionList
{
    public List<YarnQuestionData> questions = new List<YarnQuestionData>();
}

[Serializable]
public class ConceptStatEntry
{
    public string concept;
    public int attempts;
    public int correct;
    public float accuracy;
    public string status;
}

[Serializable]
public class ConceptStatsSnapshot
{
    public string generatedAtUtc;
    public float score;
    public bool marryReviewed;
    public bool signedOffEver;
    public bool previouslySignedOff;
    public bool hasLatestAttempt;
    public float latestAttemptScore;
    public string latestAttemptFormattedText;
    public List<ConceptStatEntry> latestAttemptConcepts;
    public int totalAttempts;
    public string formattedText;
    public List<ConceptStatEntry> concepts = new List<ConceptStatEntry>();
}




public class YarnJsonLoader : MonoBehaviour
{
    public const float OnboardingMasteryThreshold = 6.25f;

    [Header("Yarn Runner")]
    public DialogueRunner dialogueRunner;

    [Header("JSON Settings")]
    public string jsonResourcePath = "Questions/questions";
    public string conceptStatsFileName = "concept_stats.json";

    [Header("Question Settings")]
    public int startQuestionIndex = 0;
    public float firstOrSecondAttemptScore = 2.5f;
    public float thirdAttemptScore = 1.25f;
    public float maxScore = 10f;

    [Header("Dashboard Exit Guidance")]
    public string roomDisplayName = "Onboarding Knowledge Check";
    public string incompleteExitInstruction = "Return to Nick and complete the onboarding knowledge check.";
    public string completionExitInstruction = "Press ESC and return to Marry so she can review your onboarding report.";

    private YarnQuestionList questionList;
    private int currentQuestionIndex = -1;
    private float score = 0f;
    private string lastAnswerFeedback = string.Empty;

    // concepts 按题库首次出现顺序排列
    private List<string> conceptOrder = new List<string>();
    // 已答对的 concepts
    private HashSet<string> correctConceptsAnswered = new HashSet<string>();
    // 已被「答错 3 次」耗尽的 concepts
    private HashSet<string> exhaustedConcepts = new HashSet<string>();
    // 每个 concept 的答题次数
    private Dictionary<string, int> conceptAttemptCount = new Dictionary<string, int>();
    // 每个 concept 的答对次数
    private Dictionary<string, int> conceptCorrectCount = new Dictionary<string, int>();
    // 每个 concept 的连续答错次数
    private Dictionary<string, int> conceptWrongCount = new Dictionary<string, int>();
    // 已出现过的题目 id（避免同概念重复出题）
    private HashSet<int> askedQuestionIds = new HashSet<int>();
    // 已发放过 +2 奖励的 concepts（每个 concept 最多一次）
    private HashSet<string> conceptBonusAwarded = new HashSet<string>();

    private void Awake()
    {
        if (dialogueRunner == null)
            dialogueRunner = FindFirstObjectByType<DialogueRunner>();

        // Level 1 must not race the global save restore. The scene is also
        // configured with autoStart disabled, but keep this defensive guard so
        // older scene revisions still use the coordinated startup path.
        if (dialogueRunner != null)
            dialogueRunner.autoStart = false;
    }

    private IEnumerator Start()
    {
        TrainingRoomExitGuidance.BeginSession(1, roomDisplayName, incompleteExitInstruction);

        if (dialogueRunner != null)
        {
            dialogueRunner.AddCommandHandler<string>("checkAnswer", CheckAnswer);
            dialogueRunner.AddCommandHandler<bool>("GetNextQuestionByCorrectness", HandleGetNextQuestion);
            dialogueRunner.AddCommandHandler("NextQuestion", (Action)NextQuestion);
            dialogueRunner.AddCommandHandler("PrepareConceptStats", PrepareConceptStats);
        }

        if (LoadQuestionsFromJson())
        {
            RoomTtsPreloader.PrepareKnownLines(gameObject.scene, GetRoomPreloadLines());
            SetQuestionByIndex(startQuestionIndex, true);
        }

        yield return GameSaveService.WaitForStartupRestoreWindow();
        TrainingRoomExitGuidance.BeginSession(1, roomDisplayName, incompleteExitInstruction);

        if (dialogueRunner != null
            && !dialogueRunner.IsDialogueRunning
            && !string.IsNullOrWhiteSpace(dialogueRunner.startNode))
        {
            dialogueRunner.StartDialogue(dialogueRunner.startNode);
        }
    }

    private void HandleGetNextQuestion(bool isCorrect)
    {
        GetNextQuestionByCorrectness(isCorrect);
    }

    public bool LoadQuestionsFromJson()
    {
        if (dialogueRunner == null)
        {
            Debug.LogError("YarnJsonLoader: dialogueRunner is not assigned.");
            return false;
        }

        if (dialogueRunner.VariableStorage == null)
        {
            Debug.LogError("YarnJsonLoader: dialogueRunner.VariableStorage is not available.");
            return false;
        }

        // 优先从 persistentDataPath 加载（支持运行时替换题目文件）
        string fileName = Path.GetFileName(jsonResourcePath) + ".json";
        string persistentPath = Path.Combine(Application.persistentDataPath, fileName);
        string jsonText;

        if (File.Exists(persistentPath))
        {
            jsonText = File.ReadAllText(persistentPath);
            Debug.Log($"YarnJsonLoader: Loaded from persistentDataPath: {persistentPath}");
        }
        else
        {
            var textAsset = Resources.Load<TextAsset>(jsonResourcePath);
            if (textAsset == null)
            {
                Debug.LogError($"YarnJsonLoader: Could not load Resources/{jsonResourcePath}.json");
                return false;
            }
            jsonText = textAsset.text;
            Debug.Log($"YarnJsonLoader: Loaded from Resources/{jsonResourcePath}.json");
        }

        questionList = JsonUtility.FromJson<YarnQuestionList>(jsonText);
        if (questionList == null || questionList.questions == null || questionList.questions.Count == 0)
        {
            Debug.LogError("YarnJsonLoader: JSON data is empty or malformed.");
            return false;
        }

        // 按题库首次出现顺序收集 concept
        conceptOrder.Clear();
        askedQuestionIds.Clear();
        foreach (var q in questionList.questions)
            if (!string.IsNullOrEmpty(q.concept) && !conceptOrder.Contains(q.concept))
                conceptOrder.Add(q.concept);

        Debug.Log($"YarnJsonLoader: Loaded {questionList.questions.Count} questions across {conceptOrder.Count} concepts.");
        return true;
    }

    public bool SetQuestionByIndex(int index)
    {
        return SetQuestionByIndex(index, true);
    }

    private bool SetQuestionByIndex(int index, bool showConceptIntro)
    {
        if (questionList == null || questionList.questions == null || questionList.questions.Count == 0)
        {
            Debug.LogWarning("YarnJsonLoader: No questions loaded.");
            return false;
        }

        if (index < 0 || index >= questionList.questions.Count)
        {
            Debug.LogWarning($"YarnJsonLoader: Question index {index} is out of range.");
            return false;
        }

        currentQuestionIndex = index;
        var question = questionList.questions[index];
        askedQuestionIds.Add(question.id);

        dialogueRunner.VariableStorage.SetValue("$concept", question.concept ?? string.Empty);
        dialogueRunner.VariableStorage.SetValue("$questionId", question.id);
        dialogueRunner.VariableStorage.SetValue("$questionText", question.questionText ?? string.Empty);
        dialogueRunner.VariableStorage.SetValue("$optionA", question.optionA ?? string.Empty);
        dialogueRunner.VariableStorage.SetValue("$optionB", question.optionB ?? string.Empty);
        dialogueRunner.VariableStorage.SetValue("$optionC", question.optionC ?? string.Empty);
        dialogueRunner.VariableStorage.SetValue("$correctAnswer", question.correctAnswer ?? string.Empty);
        dialogueRunner.VariableStorage.SetValue("$score", score);
        dialogueRunner.VariableStorage.SetValue("$imagePath", question.imagePath ?? string.Empty);
        dialogueRunner.VariableStorage.SetValue("$showConceptIntro", showConceptIntro);

        PreloadQuestionSpeech(question);

        Debug.Log($"YarnJsonLoader: Set question id {question.id} from concept '{question.concept}'.");
        return true;
    }

    /// <summary>
    /// 获取当前题目的反馈信息
    /// </summary>
    public string GetFeedback(string answer)
    {
        if (questionList == null || currentQuestionIndex < 0 || currentQuestionIndex >= questionList.questions.Count)
        {
            return string.Empty;
        }

        var question = questionList.questions[currentQuestionIndex];
        
        if (string.Equals(answer, question.correctAnswer, StringComparison.OrdinalIgnoreCase))
        {
            return question.correctFeedback ?? string.Empty;
        }

        // 根据答案返回相应的错误反馈
        switch (answer.ToUpper())
        {
            case "A":
                return question.wrongFeedbackA ?? string.Empty;
            case "B":
                return question.wrongFeedbackB ?? string.Empty;
            case "C":
                return question.wrongFeedbackC ?? string.Empty;
            default:
                return "Invalid answer option.";
        }
    }

    public void CheckAnswer(string answer)
    {
        if (questionList == null || currentQuestionIndex < 0 || currentQuestionIndex >= questionList.questions.Count)
            return;

        var question = questionList.questions[currentQuestionIndex];
        var correctAnswer = question.correctAnswer ?? string.Empty;
        bool isCorrect = string.Equals(answer, correctAnswer, StringComparison.OrdinalIgnoreCase);
        string concept = question.concept ?? string.Empty;

        // 累计该 concept 作答次数
        if (!conceptAttemptCount.ContainsKey(concept)) conceptAttemptCount[concept] = 0;
        conceptAttemptCount[concept]++;

        // 保存反馈信息
        lastAnswerFeedback = GetFeedback(answer);
        dialogueRunner.VariableStorage.SetValue("$lastAnswerCorrect", isCorrect);
        dialogueRunner.VariableStorage.SetValue("$lastAnswer", answer ?? string.Empty);
        dialogueRunner.VariableStorage.SetValue("$lastFeedback", lastAnswerFeedback);

        if (isCorrect)
        {
            // First or second attempt earns full concept credit; third attempt earns reduced credit.
            int wrongsBefore = conceptWrongCount.ContainsKey(concept) ? conceptWrongCount[concept] : 0;
            if (!conceptBonusAwarded.Contains(concept) && wrongsBefore <= 1)
            {
                score += firstOrSecondAttemptScore;
                conceptBonusAwarded.Add(concept);
            }
            else
            {
                score += thirdAttemptScore;
            }

            if (!conceptCorrectCount.ContainsKey(concept)) conceptCorrectCount[concept] = 0;
            conceptCorrectCount[concept]++;
            correctConceptsAnswered.Add(concept);
            // 答对后重置该 concept 的连续错误计数
            conceptWrongCount[concept] = 0;
            dialogueRunner.VariableStorage.SetValue("$score", score);
            dialogueRunner.VariableStorage.SetValue("$conceptExhausted", false);
        }
        else
        {
            if (!conceptWrongCount.ContainsKey(concept)) conceptWrongCount[concept] = 0;
            conceptWrongCount[concept]++;
            bool exhausted = conceptWrongCount[concept] >= 3;
            if (exhausted) exhaustedConcepts.Add(concept);
            dialogueRunner.VariableStorage.SetValue("$conceptExhausted", exhausted);
        }

        DialogueTtsController.PreloadYarnVariables(dialogueRunner,
            isCorrect ? "line:tts_onboarding_feedback_correct" : "line:tts_onboarding_feedback_wrong", "$lastFeedback");
        if (isCorrect)
        {
            DialogueTtsController.PreloadYarnVariables(dialogueRunner, "line:tts_onboarding_score", "$score");
        }
    }

    /// <summary>
    /// 根据答题情况推进题目：
    /// isCorrect=true 或该 concept 已被耗尽（错 3 次）→ 切换到未完成的其他 concept
    /// isCorrect=false 且 concept 未耗尽 → 同 concept 下一题
    /// 同时更新 $allConceptsDone。
    /// </summary>
    public bool GetNextQuestionByCorrectness(bool isCorrect)
    {
        if (questionList == null || questionList.questions == null || questionList.questions.Count == 0)
        {
            Debug.LogWarning("YarnJsonLoader: No questions loaded.");
            return false;
        }

        if (currentQuestionIndex < 0 || currentQuestionIndex >= questionList.questions.Count)
            return false;

        var currentQuestion = questionList.questions[currentQuestionIndex];
        string currentConcept = currentQuestion.concept ?? string.Empty;

        // 当前 concept 已完成（答对 或 已耗尽 3 次错误）
        bool currentConceptDone = isCorrect || exhaustedConcepts.Contains(currentConcept);

        // 先检查是否全部概念已完成
        bool allDone = CheckAllConceptsDone();
        dialogueRunner.VariableStorage.SetValue("$allConceptsDone", allDone);

        if (allDone)
        {
            Debug.Log("YarnJsonLoader: All concepts completed. Quiz done.");
            return true;
        }

        int nextIndex;
        if (currentConceptDone)
        {
            // 切换到下一个未完成的 concept（按首次出现顺序），取其 id 最小的题
            nextIndex = GetFirstQuestionOfNextConcept(currentConcept);
        }
        else
        {
            // 同 concept 下一题（未出现过且 id 最小）
            nextIndex = GetNextQuestionOfSameConcept(currentConcept);
        }

        if (nextIndex >= 0)
            return SetQuestionByIndex(nextIndex, currentConceptDone);

        // 找不到合适的题目时强制结束
        Debug.LogWarning("YarnJsonLoader: No suitable next question. Forcing quiz complete.");
        dialogueRunner.VariableStorage.SetValue("$allConceptsDone", true);
        return false;
    }

    /// <summary>
    /// 检查所有 concept 是否都已完成（已答对 或 已错 3 次）
    /// </summary>
    private bool CheckAllConceptsDone()
    {
        foreach (var concept in conceptOrder)
        {
            if (!correctConceptsAnswered.Contains(concept) && !exhaustedConcepts.Contains(concept))
                return false;
        }
        return conceptOrder.Count > 0;
    }

    /// <summary>
    /// 生成每个 concept 的正确率字符串，并写入 $conceptStats
    /// </summary>
    private void PrepareConceptStats()
    {
        ConceptStatsSnapshot snapshot = BuildConceptStatsSnapshot();
        SaveConceptStatsSnapshot(snapshot);

        bool isRevision = snapshot.previouslySignedOff;
        TrainingRoomExitGuidance.MarkRoomCompleted(
            isRevision
                ? string.Empty
                : string.IsNullOrWhiteSpace(completionExitInstruction)
                    ? "Press ESC and return to Marry so she can review your onboarding report."
                    : completionExitInstruction);

        // Keep the current Yarn variable path available for old dialogue scripts.
        dialogueRunner.VariableStorage.SetValue("$conceptStats", snapshot.formattedText);
        dialogueRunner.VariableStorage.SetValue("$onboardingPreviouslySignedOff", isRevision);
        dialogueRunner.VariableStorage.SetValue("$onboardingNewSignOff", false);
        DialogueTtsController.PreloadYarnVariables(dialogueRunner, "line:tts_onboarding_report", "$conceptStats");
    }

    private IEnumerable<RoomTtsPreloadPlan.Line> GetRoomPreloadLines()
    {
        foreach (var question in questionList.questions)
        {
            if (question == null) continue;
            foreach (var line in GetQuestionPreloadLines(dialogueRunner.YarnProject, question))
                yield return line;
        }
    }

    // The editor uses these same spoken templates with the bundled bank, independently of player progress.
    public static IEnumerable<RoomTtsPreloadPlan.Line> GetQuestionPreloadLines(YarnProject project, YarnQuestionData question)
    {
        yield return YarnTtsText.Resolve(project, "line:tts_onboarding_question", question.questionText);
        yield return YarnTtsText.Resolve(project, "line:tts_onboarding_answer_a", question.optionA);
        yield return YarnTtsText.Resolve(project, "line:tts_onboarding_answer_b", question.optionB);
        yield return YarnTtsText.Resolve(project, "line:tts_onboarding_answer_c", question.optionC);
        yield return YarnTtsText.Resolve(project, "line:tts_onboarding_feedback_correct", question.correctFeedback);
        foreach (string feedback in new[] { question.wrongFeedbackA, question.wrongFeedbackB, question.wrongFeedbackC })
            yield return YarnTtsText.Resolve(project, "line:tts_onboarding_feedback_wrong", feedback);
    }

    private void PreloadQuestionSpeech(YarnQuestionData question)
    {
        if (dialogueRunner == null || question == null)
        {
            return;
        }

        DialogueTtsController.PreloadYarnVariables(dialogueRunner, "line:tts_onboarding_question", "$questionText");
        DialogueTtsController.PreloadYarnVariables(dialogueRunner, "line:tts_onboarding_answer_a", "$optionA");
        DialogueTtsController.PreloadYarnVariables(dialogueRunner, "line:tts_onboarding_answer_b", "$optionB");
        DialogueTtsController.PreloadYarnVariables(dialogueRunner, "line:tts_onboarding_answer_c", "$optionC");

        foreach (string option in new[] { "A", "B", "C" })
            DialogueTtsController.PreloadYarnLine(dialogueRunner,
                string.Equals(option, question.correctAnswer, StringComparison.OrdinalIgnoreCase)
                    ? "line:tts_onboarding_feedback_correct" : "line:tts_onboarding_feedback_wrong", GetFeedback(option));
        DialogueTtsController.PreloadYarnLine(dialogueRunner, "line:tts_onboarding_score", PredictScoreAfterCorrectAnswer(question));
    }

    private float PredictScoreAfterCorrectAnswer(YarnQuestionData question)
    {
        string concept = question?.concept ?? string.Empty;
        int wrongsBefore = conceptWrongCount.TryGetValue(concept, out int wrongCount) ? wrongCount : 0;
        float earnedScore = !conceptBonusAwarded.Contains(concept) && wrongsBefore <= 1
            ? firstOrSecondAttemptScore
            : thirdAttemptScore;
        return score + earnedScore;
    }

    private ConceptStatsSnapshot BuildConceptStatsSnapshot()
    {
        var sb = new System.Text.StringBuilder();
        sb.AppendLine($" Onboarding score: {score:0.#} / {maxScore:0.#}");
        sb.AppendLine(" Concept Performance:");

        var snapshot = new ConceptStatsSnapshot
        {
            generatedAtUtc = DateTime.UtcNow.ToString("o"),
            score = score
        };

        foreach (var concept in conceptOrder)
        {
            int attempts = conceptAttemptCount.ContainsKey(concept) ? conceptAttemptCount[concept] : 0;
            int correct  = conceptCorrectCount.ContainsKey(concept) ? conceptCorrectCount[concept] : 0;
            float rate   = attempts > 0 ? (float)correct / attempts * 100f : 0f;
            string status = correctConceptsAnswered.Contains(concept) ? "Mastered"
                          : exhaustedConcepts.Contains(concept)       ? "Needs Review"
                          :                                              "Skipped";
            sb.AppendLine($"  {concept}: {correct}/{attempts} ({rate:F0}%)  {status}");

            snapshot.totalAttempts += attempts;
            snapshot.concepts.Add(new ConceptStatEntry
            {
                concept = concept,
                attempts = attempts,
                correct = correct,
                accuracy = rate,
                status = status
            });
        }

        snapshot.formattedText = sb.ToString().TrimEnd();
        return snapshot;
    }

    private void SaveConceptStatsSnapshot(ConceptStatsSnapshot snapshot)
    {
        if (snapshot == null)
            return;

        string path = SaveSlotManager.GetActiveSlotFilePath(conceptStatsFileName);
        ConceptStatsSnapshot previousSnapshot = null;
        snapshot.previouslySignedOff = LearningPrerequisiteGuard.HasBadgeOrLocalResult(1);
        if (File.Exists(path))
        {
            try
            {
                previousSnapshot = JsonUtility.FromJson<ConceptStatsSnapshot>(File.ReadAllText(path));
                snapshot.previouslySignedOff = snapshot.previouslySignedOff
                    || ConceptStatsPersistentLoader.IsSignedOff(previousSnapshot);
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"YarnJsonLoader: Failed to inspect previous concept stats at {path}: {ex.Message}");
            }
        }

        snapshot.hasLatestAttempt = true;
        snapshot.latestAttemptScore = snapshot.score;
        snapshot.latestAttemptFormattedText = snapshot.formattedText;
        snapshot.latestAttemptConcepts = ConceptStatsPersistentLoader.CloneConcepts(snapshot.concepts);

        if (snapshot.previouslySignedOff && previousSnapshot != null && previousSnapshot.score > snapshot.score)
        {
            snapshot.score = previousSnapshot.score;
            snapshot.formattedText = previousSnapshot.formattedText;
            snapshot.totalAttempts = previousSnapshot.totalAttempts;
            snapshot.concepts = previousSnapshot.concepts;
        }

        // A legacy or partially damaged save can retain Badge 1 and its score
        // while concept_stats.json is missing. Preserve that official score;
        // the latestAttempt fields above still describe this replay accurately.
        if (snapshot.previouslySignedOff
            && LearningPrerequisiteGuard.TryGetSavedOfficialScore(1, out float savedOfficialScore)
            && savedOfficialScore > snapshot.score)
        {
            snapshot.score = savedOfficialScore;
        }

        snapshot.marryReviewed = false;
        snapshot.signedOffEver = snapshot.previouslySignedOff;
        string json = JsonUtility.ToJson(snapshot, true);
        File.WriteAllText(path, json);
        Debug.Log($"YarnJsonLoader: Saved concept stats to {path}");
        GameSaveService.SaveCurrentGame();
    }

    /// <summary>
    /// 按 conceptOrder 顺序找下一个未完成的 concept，返回其 id 最小的题目在列表中的下标；找不到返回 -1
    /// </summary>
    private int GetFirstQuestionOfNextConcept(string currentConcept)
    {
        int currentConceptIdx = conceptOrder.IndexOf(currentConcept);

        for (int ci = currentConceptIdx + 1; ci < conceptOrder.Count; ci++)
        {
            string nextConcept = conceptOrder[ci];
            if (correctConceptsAnswered.Contains(nextConcept) || exhaustedConcepts.Contains(nextConcept))
                continue;

            // 取该 concept 中 id 最小的题
            int minId = int.MaxValue;
            int minIdx = -1;
            for (int qi = 0; qi < questionList.questions.Count; qi++)
            {
                var q = questionList.questions[qi];
                if (string.Equals(q.concept, nextConcept, StringComparison.OrdinalIgnoreCase) && q.id < minId)
                {
                    minId = q.id;
                    minIdx = qi;
                }
            }
            if (minIdx >= 0) return minIdx;
        }

        return -1;
    }

    /// <summary>
    /// 在同一 concept 中，取尚未出现过（askedQuestionIds 不含）且 id 最小的题；找不到返回 -1
    /// </summary>
    private int GetNextQuestionOfSameConcept(string concept)
    {
        int minId = int.MaxValue;
        int minIdx = -1;

        for (int qi = 0; qi < questionList.questions.Count; qi++)
        {
            var q = questionList.questions[qi];
            if (string.Equals(q.concept, concept, StringComparison.OrdinalIgnoreCase)
                && !askedQuestionIds.Contains(q.id)
                && q.id < minId)
            {
                minId = q.id;
                minIdx = qi;
            }
        }

        return minIdx;
    }

    /// <summary>
    /// 获取当前题目
    /// </summary>
    public YarnQuestionData GetCurrentQuestion()
    {
        if (currentQuestionIndex >= 0 && currentQuestionIndex < questionList.questions.Count)
        {
            return questionList.questions[currentQuestionIndex];
        }
        return null;
    }

    /// <summary>
    /// 获取当前反馈信息
    /// </summary>
    public string GetLastFeedback()
    {
        return lastAnswerFeedback;
    }

    public void NextQuestion()
    {
        // 这个方法现在由Yarn脚本直接调用GetNextQuestionByCorrectness
        // 保留这个方法以保证向后兼容性
        Debug.LogWarning("YarnJsonLoader: NextQuestion() called without correctness parameter. Use GetNextQuestionByCorrectness(bool) instead.");
    }
}
