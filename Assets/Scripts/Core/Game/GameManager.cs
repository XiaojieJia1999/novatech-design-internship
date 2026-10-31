using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Yarn.Unity;
using TMPro;

public class GameManager : MonoBehaviour
{
    public static GameManager Instance;

    private const string DefaultOverallGoal =
        "Grow from an engineering intern into a confident data-driven systems engineer who can understand a smart product brief, choose suitable Industry 4.0 concepts, and complete the product design workflow.";

    private const string DefaultModuleName = "Intro Quiz";

    private const string DefaultModuleGoal =
        "Complete the onboarding quiz.";

    private const string DefaultModuleWhy =
        "The intro quiz creates your first training report, so Marry can explain what you already understand and what you should review next.";

    private const string ConceptUnderstandingTaskName = "Concept Understanding";
    private const string ConceptUnderstandingTaskGoal =
        "Complete the Mechatronics, IoT, CPS, and Big Data concept understanding rooms.";
    private const string ConceptUnderstandingTaskWhy =
        "These concept foundations prepare you for the later smart product design project.";

    private const string ProjectIntroductionTaskName = "Project Introduction";
    private const string ProjectIntroductionTaskGoal =
        "Understand the product design project brief, goals, stakeholders, and development route.";
    private const string ProjectIntroductionTaskWhy =
        "A clear project brief keeps later requirements, functions, concepts, and tests connected to the real system problem.";

    private const string RequirementGenerationTaskName = "Requirement Generation";
    private const string RequirementGenerationTaskGoal =
        "Turn stakeholder needs and project goals into measurable engineering requirements.";
    private const string RequirementGenerationTaskWhy =
        "Good requirements make later function modeling, concept decisions, and verification precise.";

    private const string FunctionModelingTaskName = "Function Modeling";
    private const string FunctionModelingTaskGoal =
        "Build and validate the product function model.";
    private const string FunctionModelingTaskWhy =
        "A function model connects requirements to what the system must do before choosing a solution.";

    private const string ConceptDevelopmentTaskName = "Concept Development";
    private const string ConceptDevelopmentTaskGoal =
        "Develop and select a product concept based on the approved requirements and functions.";
    private const string ConceptDevelopmentTaskWhy =
        "Concept decisions should be based on evidence and fit, not first impressions.";

    private const string ConceptTestTaskName = "Concept Test";
    private const string ConceptTestTaskGoal =
        "Verify the final concept with suitable tests and evidence.";
    private const string ConceptTestTaskWhy =
        "Testing shows whether the selected concept can actually meet the approved requirements.";

    private const int LearningModuleCount = 10;
    private const string HallSceneName = "GameScene";
    private const float OnboardingBadgeThreshold = YarnJsonLoader.OnboardingMasteryThreshold;
    private static readonly string[] InternshipWeekdays = { "Monday", "Tuesday", "Wednesday", "Thursday", "Friday" };

    [Header("Text References")]
    public TMP_Text scoreText;
    public TMP_Text progressText;
    public TMP_Text nextStepText;

    [Header("Learning Dashboard")]
    [TextArea(2, 4)]
    public string overallGoal = DefaultOverallGoal;
    public string currentModuleName = DefaultModuleName;
    [TextArea(2, 4)]
    public string currentModuleGoal = DefaultModuleGoal;
    [TextArea(2, 4)]
    public string currentModuleWhy = DefaultModuleWhy;
    public TMP_Text overallGoalText;
    public TMP_Text currentModuleText;
    public TMP_Text moduleGoalText;
    public TMP_Text moduleWhyText;
    public TMP_Text learningProgressText;
    public TMP_Text abilityGrowthText;

    [Header("Internship Schedule")]
    [Tooltip("Legacy board text kept for older scene bindings. New GameScene UI uses the compact calendar fields below.")]
    public TMP_Text hallScheduleBoardText;
    public GameObject hallCalendarRoot;
    public TMP_Text hallCalendarHeaderText;
    public TMP_Text hallCalendarDayText;

    [Header("Dashboard Secondary Panels")]
    public GameObject scorePanelRoot;
    public Button scorePanelToggleButton;
    public TMP_Text scorePanelToggleButtonText;
    public GameObject learningDetailsPanel;
    public Button learningDetailsToggleButton;
    public TMP_Text learningDetailsToggleButtonText;
    public bool showScorePanelOnStart = false;
    public bool showLearningDetailsOnStart = false;

    [Header("Progress Bar")]
    public RectTransform fillBar;   // 拖 Fill 进来
    public float maxBarWidth = 300f;

    [Header("Game Data")]
  
    public int currentStep = 0;
    public int totalSteps = 10;

    public float AllScore = 0f;

    // Legacy per-room scores (kept for backward compatibility with existing Yarn/ScoreUpdates)
    public float Score1 = 0f;
    public float Score2 = 0f;

    [Header("Product Design Scores")]
    public float RequirementGenerationScore = 0f;
    public float FunctionModelingScore = 0f;
    public float ConceptDevelopmentScore = 0f;
    public float ConceptTestScore = 0f;
    public float ProjectIntroductionScore = 0f;

    // Concept-indexed scores aggregated by TrainingDataLoader
    // conceptScores[i] corresponds to TrainingRoomList.rooms[i]
    [HideInInspector] public List<float> conceptScores = new List<float>();

    public bool isBadge1=false;
    public bool isBadge2=false;
    public bool isBadge3=false;
    public bool isBadge4=false;
    public bool isBadge5=false;
    public bool isBadge6=false;
    public bool isBadge7=false;
    public bool isBadge8=false;
    public bool isBadge9=false;
    public bool isBadge10=false;
    [HideInInspector] public bool[] signedOffBadgeOverrides = new bool[LearningModuleCount];

    [Header("Learning Task Completion")]
    public bool onboardingCompleted;
    public bool mechatronicsCompleted;
    public bool iotCompleted;
    public bool cpsCompleted;
    public bool bigDataCompleted;
    public bool projectIntroductionCompleted;
    public bool requirementGenerationCompleted;
    public bool functionModelingCompleted;
    public bool conceptDevelopmentCompleted;
    public bool conceptTestCompleted;

    [Header("Score Panel")]
    public TMP_Text score1Text;
    public TMP_Text conceptScore1Text;
    public TMP_Text conceptScore2Text;
    public TMP_Text conceptScore3Text;
    public TMP_Text conceptScore4Text;
    public TMP_Text conceptScore5Text;
    public TMP_Text projectIntroductionScoreText;
    public TMP_Text requirementGenerationScoreText;
    public TMP_Text functionModelingScoreText;
    public TMP_Text conceptDevelopmentScoreText;
    public TMP_Text conceptTestScoreText;

    [Header("Badges")]
    public GameObject badgeImage1;
    public GameObject badgeImage2;
    public GameObject badgeImage3;
    public GameObject badgeImage4;
    public GameObject badgeImage5;
    public GameObject badgeImage6;
    public GameObject badgeImage7;
    public GameObject badgeImage8;
    public GameObject badgeImage9;
    public GameObject badgeImage10;

    [Header("Badge Display")]
    public Color lockedBadgeColor = new Color(0.45f, 0.45f, 0.45f, 0.35f);
    public Color unlockedBadgeColor = Color.white;

    [Header("Badge Popup")]
    public BadgeAchievementPopup badgePopup;
    public float badgePopupDuration = 5f;

    public bool hasPlayedIntroDialogue = false;
    public string nextInstruction;
    [System.NonSerialized] public bool suppressBadgeNotifications;

    private readonly bool[] _badgeNotificationsShown = new bool[10];
    private int hallCalendarDisplaySignedOffCount = -1;
    private int uiRefreshSuppressionDepth;

    // Saving can be triggered by a dialogue's OnDisable while Unity unloads its
    // scene. Keep the data side of RefreshUI, but do not resolve or mutate UI.
    internal System.IDisposable SuppressUIRefresh()
    {
        return new UIRefreshSuppressionScope(this);
    }

    private sealed class UIRefreshSuppressionScope : System.IDisposable
    {
        private GameManager owner;

        public UIRefreshSuppressionScope(GameManager manager)
        {
            owner = manager;
            owner.uiRefreshSuppressionDepth++;
        }

        public void Dispose()
        {
            if (ReferenceEquals(owner, null))
                return;

            owner.uiRefreshSuppressionDepth--;
            owner = null;
            // Do not flush here: disposal can still be inside scene teardown.
            // The existing Update / explicit RefreshUI renders the next safe frame.
        }
    }



    private void Awake()
    {
        // 单例（保证只有一个）
        if (Instance == null)
        {
            Instance = this;
            DontDestroyOnLoad(gameObject); // 切场景不销毁，CanvasEdit 等子节点一并持久化
            SceneManager.sceneLoaded += OnSceneLoaded;
        }
        else
        {
            Destroy(gameObject);
        }
    }


    // 记录各分数文本框的原始文本
    private string _score1Label;
    private string _conceptScore1Label;
    private string _conceptScore2Label;
    private string _conceptScore3Label;
    private string _conceptScore4Label;
    private string _conceptScore5Label;
    private string _projectIntroductionScoreLabel;
    private string _requirementGenerationScoreLabel;
    private string _functionModelingScoreLabel;
    private string _conceptDevelopmentScoreLabel;
    private string _conceptTestScoreLabel;

    void Start()
    {
        EnsureLearningDashboardDefaults();
        ResolveDashboardReferences();
        BindDashboardButtons();
        SetScorePanelVisible(showScorePanelOnStart);
        SetLearningDetailsPanelVisible(showLearningDetailsOnStart);
        _score1Label        = score1Text        != null ? score1Text.text        : "";
        _conceptScore1Label = conceptScore1Text != null ? conceptScore1Text.text : "";
        _conceptScore2Label = conceptScore2Text != null ? conceptScore2Text.text : "";
        _conceptScore3Label = conceptScore3Text != null ? conceptScore3Text.text : "";
        _conceptScore4Label = conceptScore4Text != null ? conceptScore4Text.text : "";
        _conceptScore5Label = conceptScore5Text != null ? conceptScore5Text.text : "";
        _projectIntroductionScoreLabel = projectIntroductionScoreText != null ? projectIntroductionScoreText.text : "";
        _requirementGenerationScoreLabel = requirementGenerationScoreText != null ? requirementGenerationScoreText.text : "";
        _functionModelingScoreLabel = functionModelingScoreText != null ? functionModelingScoreText.text : "";
        _conceptDevelopmentScoreLabel = conceptDevelopmentScoreText != null ? conceptDevelopmentScoreText.text : "";
        _conceptTestScoreLabel = conceptTestScoreText != null ? conceptTestScoreText.text : "";
        RefreshUI();
        UpdateHallCalendarVisibility(SceneManager.GetActiveScene().name);
        StartCoroutine(RestoreSavedStateAfterStartup());
    }

    void Update()
    {
        RecalculateAllScore();
        RefreshUI();
    }

    /// <summary>
    /// Called by TrainingDataLoader whenever a mini-game awards points.
    /// Updates the concept score list. Does NOT touch Score1/Score2.
    /// </summary>
    public void RecalculateAllScore(List<float> newConceptScores)
    {
        conceptScores = new List<float>(newConceptScores);
        RecalculateAllScore();
    }

    public void ApplyConceptRoomResults(ConceptRoomResultsSnapshot snapshot)
    {
        var scores = new List<float> { 0f, 0f, 0f, 0f };

        if (snapshot?.rooms != null)
        {
            foreach (ConceptRoomResultEntry entry in snapshot.rooms)
            {
                int index = GetConceptRoomIndex(entry?.roomId);
                if (index >= 0)
                {
                    scores[index] = entry.score;
                    SetConceptTaskCompleted(index);
                    if (ConceptRoomResultsPersistence.IsBadgeUnlocked(entry))
                        SetBadgeSignedOffOverride(index + 2, true);
                }
            }
        }

        conceptScores = scores;
        RecalculateAllScore();
    }

    private IEnumerator RestoreSavedStateAfterStartup()
    {
        yield return null;
        yield return null;

        if (this != Instance)
            yield break;

        GameSaveService.RestoreActiveSlotRuntimeState();
    }

    /// <summary>
    /// Recomputes AllScore = Score1 + Score2 + product design scores + sum(conceptScores).
    /// Call this whenever Score1, Score2, product design scores, or conceptScores change.
    /// </summary>
    public void RecalculateAllScore()
    {
        EnsureSignedOffBadgeOverrides();
        AllScore = Score1 + Score2 + ProjectIntroductionScore + RequirementGenerationScore + FunctionModelingScore + ConceptDevelopmentScore + ConceptTestScore;
        if (conceptScores != null)
            foreach (var s in conceptScores) AllScore += s;

        isBadge1 = HasBadgeSignedOffOverride(1);
        isBadge2 = HasBadgeSignedOffOverride(2);
        isBadge3 = HasBadgeSignedOffOverride(3);
        isBadge4 = HasBadgeSignedOffOverride(4);
        isBadge5 = HasBadgeSignedOffOverride(5);
        isBadge6 = HasBadgeSignedOffOverride(6);
        isBadge7 = HasBadgeSignedOffOverride(7);
        isBadge8 = HasBadgeSignedOffOverride(8);
        isBadge9 = HasBadgeSignedOffOverride(9);
        isBadge10 = HasBadgeSignedOffOverride(10);

        NotifyNewBadgeUnlocks();
    }

    public void SetBadgeSignedOff(int badgeNumber, bool signedOff = true)
    {
        SetBadgeSignedOffOverride(badgeNumber, signedOff);
        RecalculateAllScore();
        RefreshUI();
    }

    public void SetBadgeSignedOffOverrides(bool[] signedOffStates)
    {
        EnsureSignedOffBadgeOverrides();
        for (int i = 0; i < LearningModuleCount; i++)
            signedOffBadgeOverrides[i] = signedOffStates != null && i < signedOffStates.Length && signedOffStates[i];
    }

    public void SetRequirementGenerationScore(float score)
    {
        RequirementGenerationScore = score;
        RecalculateAllScore();
        RefreshUI();
    }

    public void SetProjectIntroductionScore(float score)
    {
        ProjectIntroductionScore = score;
        RecalculateAllScore();
        RefreshUI();
    }

    public void SetFunctionModelingScore(float score)
    {
        FunctionModelingScore = score;
        RecalculateAllScore();
        RefreshUI();
    }

    public void SetConceptDevelopmentScore(float score)
    {
        ConceptDevelopmentScore = score;
        RecalculateAllScore();
        RefreshUI();
    }

    public void SetConceptTestScore(float score)
    {
        ConceptTestScore = score;
        RecalculateAllScore();
        RefreshUI();
    }

    public bool HasBadge(int badgeNumber)
    {
        switch (badgeNumber)
        {
            case 1: return isBadge1;
            case 2: return isBadge2;
            case 3: return isBadge3;
            case 4: return isBadge4;
            case 5: return isBadge5;
            case 6: return isBadge6;
            case 7: return isBadge7;
            case 8: return isBadge8;
            case 9: return isBadge9;
            case 10: return isBadge10;
            default: return false;
        }
    }

    private void EnsureSignedOffBadgeOverrides()
    {
        if (signedOffBadgeOverrides != null && signedOffBadgeOverrides.Length == LearningModuleCount)
            return;

        var resized = new bool[LearningModuleCount];
        if (signedOffBadgeOverrides != null)
        {
            int count = Mathf.Min(signedOffBadgeOverrides.Length, resized.Length);
            for (int i = 0; i < count; i++)
                resized[i] = signedOffBadgeOverrides[i];
        }

        signedOffBadgeOverrides = resized;
    }

    private bool HasBadgeSignedOffOverride(int badgeNumber)
    {
        EnsureSignedOffBadgeOverrides();
        int index = badgeNumber - 1;
        return index >= 0 && index < signedOffBadgeOverrides.Length && signedOffBadgeOverrides[index];
    }

    private void SetBadgeSignedOffOverride(int badgeNumber, bool signedOff)
    {
        EnsureSignedOffBadgeOverrides();
        int index = badgeNumber - 1;
        if (index >= 0 && index < signedOffBadgeOverrides.Length)
            signedOffBadgeOverrides[index] = signedOff;
    }

    private void SetConceptTaskCompleted(int conceptIndex)
    {
        switch (conceptIndex)
        {
            case 0:
                mechatronicsCompleted = true;
                break;
            case 1:
                iotCompleted = true;
                break;
            case 2:
                cpsCompleted = true;
                break;
            case 3:
                bigDataCompleted = true;
                break;
        }
    }

    private void OnDestroy()
    {
        if (Instance == this)
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
            Instance = null;
        }
    }

    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        UpdateHallCalendarVisibility(scene.name);
        StartCoroutine(ApplyPendingTrainingRoomExitGuidance());
    }

    private IEnumerator ApplyPendingTrainingRoomExitGuidance()
    {
        yield return GameSaveService.WaitForStartupRestoreWindow();

        if (this != Instance)
            yield break;

        TrainingRoomExitGuidance.CommitPendingAfterSceneRestore();
    }


    [YarnCommand("AdvanceProgress")]
    public void AdvanceProgress(string newNextInstruction = "")
    {
        if (!string.IsNullOrEmpty(newNextInstruction))
        {
            nextInstruction = newNextInstruction;
        }

        SyncProgressToUnlockedBadges();
        RefreshUI();
    }

    [YarnCommand("SetNextInstruction")]
    public void SetNextInstruction(string instruction)
    {
        nextInstruction = instruction;
        RefreshUI();
    }

    [YarnCommand("RefreshInternshipGuidance")]
    public void RefreshInternshipGuidance()
    {
        ApplyDashboardTask(GetDashboardTaskIdForSignedOffCount(GetSignedOffBadgeCount()));
        nextInstruction = BuildCurrentInternshipNextInstruction();
        RefreshUI();
    }

    [YarnCommand("SetLearningTaskCompleted")]
    public void SetLearningTaskCompleted(string taskId)
    {
        switch (NormalizeTaskId(taskId))
        {
            case "onboarding":
            case "intro_quiz":
                onboardingCompleted = true;
                break;
            case "mechatronics":
                mechatronicsCompleted = true;
                break;
            case "iot":
                iotCompleted = true;
                break;
            case "cps":
                cpsCompleted = true;
                break;
            case "big_data":
            case "bigdata":
                bigDataCompleted = true;
                break;
            case "project_intro":
            case "project_introduction":
                projectIntroductionCompleted = true;
                break;
            case "requirements":
            case "requirement_generation":
                requirementGenerationCompleted = true;
                break;
            case "function_model":
            case "function_modeling":
                functionModelingCompleted = true;
                break;
            case "concept_dev":
            case "concept_development":
                conceptDevelopmentCompleted = true;
                break;
            case "concept_test":
                conceptTestCompleted = true;
                break;
        }

        RefreshUI();
    }

    [YarnCommand("SetOverallGoal")]
    public void SetOverallGoal(string goal)
    {
        if (!string.IsNullOrWhiteSpace(goal))
            overallGoal = goal;

        RefreshUI();
    }

    [YarnCommand("SetCurrentModuleGoal")]
    public void SetCurrentModuleGoal(string moduleName, string moduleGoal, string moduleWhy)
    {
        if (!string.IsNullOrWhiteSpace(moduleName))
            currentModuleName = moduleName;
        if (!string.IsNullOrWhiteSpace(moduleGoal))
            currentModuleGoal = moduleGoal;
        if (!string.IsNullOrWhiteSpace(moduleWhy))
            currentModuleWhy = moduleWhy;

        RefreshUI();
    }

    [YarnCommand("SetDashboardContext")]
    public void SetDashboardContext(string moduleName, string moduleGoal, string moduleWhy)
    {
        if (!string.IsNullOrWhiteSpace(moduleName))
            currentModuleName = moduleName;
        if (!string.IsNullOrWhiteSpace(moduleGoal))
            currentModuleGoal = moduleGoal;
        if (!string.IsNullOrWhiteSpace(moduleWhy))
            currentModuleWhy = moduleWhy;

        RefreshUI();
    }

    [YarnCommand("SetDashboardTask")]
    public void SetDashboardTask(string taskId)
    {
        ApplyDashboardTask(taskId);
    }

    public void SetDashboardTaskById(string taskId)
    {
        ApplyDashboardTask(taskId);
    }

    private void ApplyDashboardTask(string taskId)
    {
        switch (NormalizeTaskId(taskId))
        {
            case "onboarding":
            case "intro_quiz":
                SetDashboardContext(DefaultModuleName, DefaultModuleGoal, DefaultModuleWhy);
                break;
            case "concept_understanding":
            case "concept_learning":
                SetDashboardContext(ConceptUnderstandingTaskName, ConceptUnderstandingTaskGoal, ConceptUnderstandingTaskWhy);
                break;
            case "project_intro":
            case "project_introduction":
                SetDashboardContext(ProjectIntroductionTaskName, ProjectIntroductionTaskGoal, ProjectIntroductionTaskWhy);
                break;
            case "requirements":
            case "requirement_generation":
                SetDashboardContext(RequirementGenerationTaskName, RequirementGenerationTaskGoal, RequirementGenerationTaskWhy);
                break;
            case "function_model":
            case "function_modeling":
                SetDashboardContext(FunctionModelingTaskName, FunctionModelingTaskGoal, FunctionModelingTaskWhy);
                break;
            case "concept_dev":
            case "concept_development":
                SetDashboardContext(ConceptDevelopmentTaskName, ConceptDevelopmentTaskGoal, ConceptDevelopmentTaskWhy);
                break;
            case "concept_test":
                SetDashboardContext(ConceptTestTaskName, ConceptTestTaskGoal, ConceptTestTaskWhy);
                break;
        }
    }

    public void ToggleScorePanel()
    {
        SetScorePanelVisible(true);
    }

    public void ToggleLearningDetailsPanel()
    {
        SetLearningDetailsPanelVisible(true);
    }

    public void SetScorePanelVisible(bool visible)
    {
        if (scorePanelRoot != null)
        {
            scorePanelRoot.SetActive(visible);
            if (visible)
                scorePanelRoot.transform.SetAsLastSibling();
        }

    }

    public void SetLearningDetailsPanelVisible(bool visible)
    {
        if (learningDetailsPanel != null)
        {
            learningDetailsPanel.SetActive(visible);
            if (visible)
                learningDetailsPanel.transform.SetAsLastSibling();
        }

    }

    public void SetProgress(int current, int total)
    {
        currentStep = current;
        totalSteps = total;
        RefreshUI();
    }

    private void SyncProgressToUnlockedBadges()
    {
        int unlockedCount = 0;
        if (isBadge1) unlockedCount++;
        if (isBadge2) unlockedCount++;
        if (isBadge3) unlockedCount++;
        if (isBadge4) unlockedCount++;
        if (isBadge5) unlockedCount++;
        if (isBadge6) unlockedCount++;
        if (isBadge7) unlockedCount++;
        if (isBadge8) unlockedCount++;
        if (isBadge9) unlockedCount++;
        if (isBadge10) unlockedCount++;

        currentStep = Mathf.Clamp(unlockedCount, 0, totalSteps);
    }

    public void RefreshUI()
    {
        SyncProgressToUnlockedBadges();

        if (uiRefreshSuppressionDepth > 0)
        {
            EnsureLearningDashboardDefaults();
            return;
        }

        if (scoreText != null)
            scoreText.text = $"Score: {AllScore:0.#}";

        if (progressText != null)
            progressText.text = $"Progress: {currentStep} / {totalSteps} - Day {GetCurrentInternshipDay()} / {LearningModuleCount}";

        if (nextStepText != null)
            nextStepText.text = $"Next: {nextInstruction}";

        if (fillBar != null)
        {
            float percent = 0f;

            if (totalSteps > 0)
                percent = (float)currentStep / totalSteps;

            percent = Mathf.Clamp01(percent);

            Vector2 size = fillBar.sizeDelta;
            size.x = maxBarWidth * percent;
            fillBar.sizeDelta = size;
        }

        if (score1Text != null)
            score1Text.text = $"{_score1Label}{Score1:0.#}";

        if (conceptScore1Text != null) conceptScore1Text.text = $"{_conceptScore1Label}{(conceptScores != null && conceptScores.Count > 0 ? conceptScores[0] : 0f):0.#}";
        if (conceptScore2Text != null) conceptScore2Text.text = $"{_conceptScore2Label}{(conceptScores != null && conceptScores.Count > 1 ? conceptScores[1] : 0f):0.#}";
        if (conceptScore3Text != null) conceptScore3Text.text = $"{_conceptScore3Label}{(conceptScores != null && conceptScores.Count > 2 ? conceptScores[2] : 0f):0.#}";
        if (conceptScore4Text != null) conceptScore4Text.text = $"{_conceptScore4Label}{(conceptScores != null && conceptScores.Count > 3 ? conceptScores[3] : 0f):0.#}";
        if (conceptScore5Text != null) conceptScore5Text.text = $"{_conceptScore5Label}{(conceptScores != null && conceptScores.Count > 4 ? conceptScores[4] : 0f):0.#}";
        if (projectIntroductionScoreText != null) projectIntroductionScoreText.text = $"{_projectIntroductionScoreLabel}{ProjectIntroductionScore:0.#}";
        if (requirementGenerationScoreText != null) requirementGenerationScoreText.text = $"{_requirementGenerationScoreLabel}{RequirementGenerationScore:0.#}";
        if (functionModelingScoreText != null) functionModelingScoreText.text = $"{_functionModelingScoreLabel}{FunctionModelingScore:0.#}";
        if (conceptDevelopmentScoreText != null) conceptDevelopmentScoreText.text = $"{_conceptDevelopmentScoreLabel}{ConceptDevelopmentScore:0.#}";
        if (conceptTestScoreText != null) conceptTestScoreText.text = $"{_conceptTestScoreLabel}{ConceptTestScore:0.#}";

        ApplyBadgeVisual(badgeImage1, isBadge1);
        ApplyBadgeVisual(badgeImage2, isBadge2);
        ApplyBadgeVisual(badgeImage3, isBadge3);
        ApplyBadgeVisual(badgeImage4, isBadge4);
        ApplyBadgeVisual(badgeImage5, isBadge5);
        ApplyBadgeVisual(badgeImage6, isBadge6);
        ApplyBadgeVisual(badgeImage7, isBadge7);
        ApplyBadgeVisual(badgeImage8, isBadge8);
        ApplyBadgeVisual(badgeImage9, isBadge9);
        ApplyBadgeVisual(badgeImage10, isBadge10);

        RefreshLearningDashboard();
    }

    private void EnsureLearningDashboardDefaults()
    {
        if (string.IsNullOrWhiteSpace(overallGoal))
            overallGoal = DefaultOverallGoal;
        if (string.IsNullOrWhiteSpace(currentModuleName))
            currentModuleName = DefaultModuleName;
        if (string.IsNullOrWhiteSpace(currentModuleGoal))
            currentModuleGoal = DefaultModuleGoal;
        if (string.IsNullOrWhiteSpace(currentModuleWhy))
            currentModuleWhy = DefaultModuleWhy;
    }

    private void ResolveDashboardReferences()
    {
        if (scorePanelRoot == null)
            scorePanelRoot = GameObject.Find("ScorePanel");
        if (learningDetailsPanel == null)
            learningDetailsPanel = GameObject.Find("LearningDetailsPanel");
        if (scorePanelToggleButton == null)
            scorePanelToggleButton = FindButton("ScorePanelToggleButton");
        if (learningDetailsToggleButton == null)
            learningDetailsToggleButton = FindButton("LearningDetailsToggleButton");
        if (scorePanelToggleButtonText == null && scorePanelToggleButton != null)
            scorePanelToggleButtonText = scorePanelToggleButton.GetComponentInChildren<TMP_Text>(true);
        if (learningDetailsToggleButtonText == null && learningDetailsToggleButton != null)
            learningDetailsToggleButtonText = learningDetailsToggleButton.GetComponentInChildren<TMP_Text>(true);
        if (hallScheduleBoardText == null)
        {
            GameObject boardTextObject = GameObject.Find("InternshipScheduleBoardText");
            if (boardTextObject != null)
                hallScheduleBoardText = boardTextObject.GetComponent<TMP_Text>();
        }
        if (hallCalendarRoot == null)
        {
            GameObject calendarObject = GameObject.Find("InternshipCalendarWidget");
            if (calendarObject != null)
                hallCalendarRoot = calendarObject;
        }
        if (hallCalendarHeaderText == null)
        {
            GameObject headerTextObject = GameObject.Find("InternshipCalendarHeaderText");
            if (headerTextObject != null)
            {
                hallCalendarHeaderText = headerTextObject.GetComponent<TMP_Text>();
                if (hallCalendarRoot == null && headerTextObject.transform.parent != null)
                    hallCalendarRoot = headerTextObject.transform.parent.gameObject;
            }
        }
        if (hallCalendarDayText == null)
        {
            GameObject dayTextObject = GameObject.Find("InternshipCalendarDayText");
            if (dayTextObject != null)
            {
                hallCalendarDayText = dayTextObject.GetComponent<TMP_Text>();
                if (hallCalendarRoot == null && dayTextObject.transform.parent != null)
                    hallCalendarRoot = dayTextObject.transform.parent.gameObject;
            }
        }

        EnsureFloatingPanel(scorePanelRoot);
        EnsureFloatingPanel(learningDetailsPanel);
    }

    private void BindDashboardButtons()
    {
        if (scorePanelToggleButton != null && scorePanelToggleButton.onClick.GetPersistentEventCount() == 0)
            scorePanelToggleButton.onClick.AddListener(ToggleScorePanel);

        if (learningDetailsToggleButton != null && learningDetailsToggleButton.onClick.GetPersistentEventCount() == 0)
            learningDetailsToggleButton.onClick.AddListener(ToggleLearningDetailsPanel);
    }

    private Button FindButton(string objectName)
    {
        GameObject buttonObject = GameObject.Find(objectName);
        return buttonObject == null ? null : buttonObject.GetComponent<Button>();
    }

    private void EnsureFloatingPanel(GameObject panel)
    {
        if (panel == null)
            return;

        var floatingPanel = panel.GetComponent<DashboardFloatingPanel>();
        if (floatingPanel == null)
            floatingPanel = panel.AddComponent<DashboardFloatingPanel>();

        floatingPanel.bringToFrontOnOpen = true;
        floatingPanel.dragEnabled = true;
    }

    private void RefreshLearningDashboard()
    {
        EnsureLearningDashboardDefaults();
        ResolveDashboardReferences();
        UpdateHallCalendarVisibility(SceneManager.GetActiveScene().name);

        if (overallGoalText != null)
            overallGoalText.text = FormatDashboardSection("Total Goal", overallGoal);
        if (currentModuleText != null)
            currentModuleText.text = FormatDashboardSection("Task", currentModuleName);
        if (moduleGoalText != null)
            moduleGoalText.text = FormatDashboardSection("Task Goal", currentModuleGoal);
        if (moduleWhyText != null)
            moduleWhyText.text = FormatDashboardSection("Why This Matters", currentModuleWhy);
        if (learningProgressText != null)
            learningProgressText.text = BuildLearningProgressText();
        if (abilityGrowthText != null)
            abilityGrowthText.text = BuildAbilityGrowthText();
        if (hallScheduleBoardText != null)
            hallScheduleBoardText.text = BuildHallScheduleBoardText();
        if (hallCalendarHeaderText != null)
            hallCalendarHeaderText.text = BuildHallCalendarHeaderText();
        if (hallCalendarDayText != null)
            hallCalendarDayText.text = GetHallCalendarDisplayDay().ToString("00");
    }

    private void UpdateHallCalendarVisibility(string sceneName)
    {
        if (hallCalendarRoot == null)
            return;

        bool shouldShow = sceneName == HallSceneName;
        if (hallCalendarRoot.activeSelf != shouldShow)
            hallCalendarRoot.SetActive(shouldShow);
    }

    private string FormatDashboardSection(string title, string body)
    {
        return $"<size=36><b>{title}</b></size>\n{body}";
    }

    private string BuildLearningProgressText()
    {
        var lines = new List<string>
        {
            "<size=36><b>Learning Progress</b></size>",
            $"Distance to goal: {CountModulesWithProgress()} / {LearningModuleCount} modules have recorded progress.",
            $"Current internship day: {BuildInternshipDayLine()}",
            ModuleProgressLine("Onboarding", Score1, onboardingCompleted, isBadge1),
            ModuleProgressLine("Mechatronics", GetConceptScore(0), mechatronicsCompleted, isBadge2),
            ModuleProgressLine("IoT", GetConceptScore(1), iotCompleted, isBadge3),
            ModuleProgressLine("CPS", GetConceptScore(2), cpsCompleted, isBadge4),
            ModuleProgressLine("Big Data", GetConceptScore(3), bigDataCompleted, isBadge5),
            ModuleProgressLine("Project Intro", ProjectIntroductionScore, projectIntroductionCompleted, isBadge6),
            ModuleProgressLine("Requirements", RequirementGenerationScore, requirementGenerationCompleted, isBadge7),
            ModuleProgressLine("Function Model", FunctionModelingScore, functionModelingCompleted, isBadge8),
            ModuleProgressLine("Concept Dev", ConceptDevelopmentScore, conceptDevelopmentCompleted, isBadge9),
            ModuleProgressLine("Concept Test", ConceptTestScore, conceptTestCompleted, isBadge10)
        };

        return string.Join("\n", lines);
    }

    private string BuildHallScheduleBoardText()
    {
        return string.Join("\n", new[]
        {
            "NovaTech Internship",
            $"Day {GetCurrentInternshipDay()} / {LearningModuleCount}",
            $"Week {GetCurrentInternshipWeek()} - {GetCurrentInternshipWeekday()}",
            GetCurrentInternshipPhase(),
            $"Signed off: {GetSignedOffBadgeCount()} / {LearningModuleCount}",
            GetCurrentInternshipNextAction()
        });
    }

    private string BuildHallCalendarHeaderText()
    {
        int displayDay = GetHallCalendarDisplayDay();
        string weekday = GetInternshipWeekdayForDay(displayDay);
        string weekdayShort = weekday.Length <= 3 ? weekday.ToUpperInvariant() : weekday.Substring(0, 3).ToUpperInvariant();
        return $"W{GetInternshipWeekForDay(displayDay)} {weekdayShort}";
    }

    private string BuildInternshipDayLine()
    {
        return $"Day {GetCurrentInternshipDay()} / {LearningModuleCount} - Week {GetCurrentInternshipWeek()} {GetCurrentInternshipWeekday()} - {GetCurrentInternshipPhase()}";
    }

    public string BuildInternshipTransitionLabel()
    {
        return $"Next Working Day\n{BuildInternshipCurrentDateLabel()}";
    }

    public string BuildInternshipCurrentDateLabel()
    {
        return $"Day {GetCurrentInternshipDay():00} / {LearningModuleCount}\nWeek {GetCurrentInternshipWeek()} - {GetCurrentInternshipWeekday()}";
    }

    public void PopulateInternshipArrivalDialogueVariables(VariableStorageBehaviour variableStorage)
    {
        if (variableStorage == null)
            return;

        int day = GetCurrentInternshipDay();
        variableStorage.SetValue("$currentInternshipDay", day);
        variableStorage.SetValue("$currentInternshipDayText", day.ToString("00"));
        variableStorage.SetValue("$currentInternshipWeek", GetCurrentInternshipWeek());
        variableStorage.SetValue("$currentInternshipWeekday", GetCurrentInternshipWeekday());
        variableStorage.SetValue("$currentInternshipPhase", GetCurrentInternshipPhase());
        variableStorage.SetValue("$currentInternshipNextStep", BuildCurrentInternshipNextInstruction());
    }

    public void PreloadInternshipArrivalSpeech(DialogueRunner dialogueRunner)
    {
        if (dialogueRunner == null)
            return;

        DialogueTtsController.PreloadYarnVariables(dialogueRunner, "line:tts_day_arrival",
            "$currentInternshipDayText", "$currentInternshipWeek", "$currentInternshipWeekday");
        DialogueTtsController.PreloadYarnVariables(dialogueRunner, "line:tts_day_assignment", "$currentInternshipNextStep");
    }

    private int GetCurrentInternshipDay()
    {
        return GetInternshipDayForSignedOffCount(GetSignedOffBadgeCount());
    }

    private int GetInternshipDayForSignedOffCount(int signedOff)
    {
        if (signedOff >= LearningModuleCount)
            return LearningModuleCount;

        return Mathf.Clamp(signedOff + 1, 1, LearningModuleCount);
    }

    private int GetCurrentInternshipWeek()
    {
        return GetInternshipWeekForDay(GetCurrentInternshipDay());
    }

    private string GetCurrentInternshipWeekday()
    {
        return GetInternshipWeekdayForDay(GetCurrentInternshipDay());
    }

    private int GetInternshipWeekForDay(int day)
    {
        return Mathf.Clamp(day, 1, LearningModuleCount) <= 5 ? 1 : 2;
    }

    private string GetInternshipWeekdayForDay(int day)
    {
        int dayIndex = Mathf.Clamp(day, 1, LearningModuleCount) - 1;
        return InternshipWeekdays[dayIndex % InternshipWeekdays.Length];
    }

    private int GetHallCalendarDisplayDay()
    {
        int signedOff = hallCalendarDisplaySignedOffCount >= 0
            ? hallCalendarDisplaySignedOffCount
            : GetSignedOffBadgeCount();

        return GetInternshipDayForSignedOffCount(signedOff);
    }

    /// <summary>The narrative internship day, respecting the day-transition calendar hold.</summary>
    public int StoryDay => GetHallCalendarDisplayDay();

    public void HoldHallCalendarUntilDayTransitionCompletes()
    {
        hallCalendarDisplaySignedOffCount = Mathf.Clamp(GetSignedOffBadgeCount() - 1, 0, LearningModuleCount);
        RefreshUI();
    }

    public void CommitHallCalendarAfterDayTransition()
    {
        hallCalendarDisplaySignedOffCount = -1;
        RefreshUI();
    }

    private string GetCurrentInternshipPhase()
    {
        int signedOff = GetSignedOffBadgeCount();
        int day = GetCurrentInternshipDay();

        if (signedOff >= LearningModuleCount)
            return "Technical Training Complete";
        if (day == 1)
            return "Onboarding";
        if (day <= 5)
            return "Core Concept Training";
        if (day <= 9)
            return "Project Practice";

        return "Final Project Work";
    }

    private string GetCurrentInternshipNextAction()
    {
        return $"Next: {BuildCurrentInternshipNextInstruction()}";
    }

    private string BuildCurrentInternshipNextInstruction()
    {
        int signedOff = GetSignedOffBadgeCount();

        switch (signedOff)
        {
            case 0:
                return "Find Nick for the Intro Quiz";
            case 1:
                return "Enter the lab area and choose any concept room";
            case 2:
            case 3:
            case 4:
                return "Enter the lab area and continue any remaining concept room";
            case 5:
                return "Go to the project area, then enter the Project Introduction room";
            case 6:
                return "Go to the project area, then enter the Requirement Generation room";
            case 7:
                return "Go to the project area, then enter the Function Modeling room";
            case 8:
                return "Go to the project area, then enter the Concept Development room";
            case 9:
                return "Go to the project area, then enter the Concept Test room";
            default:
                return "Enter the HR Department for final internship certification";
        }
    }

    private string GetDashboardTaskIdForSignedOffCount(int signedOff)
    {
        switch (signedOff)
        {
            case 0:
                return "intro_quiz";
            case 1:
            case 2:
            case 3:
            case 4:
                return "concept_understanding";
            case 5:
                return "project_introduction";
            case 6:
                return "requirement_generation";
            case 7:
                return "function_modeling";
            case 8:
                return "concept_development";
            default:
                return "concept_test";
        }
    }

    private int GetSignedOffBadgeCount()
    {
        int count = 0;
        if (isBadge1) count++;
        if (isBadge2) count++;
        if (isBadge3) count++;
        if (isBadge4) count++;
        if (isBadge5) count++;
        if (isBadge6) count++;
        if (isBadge7) count++;
        if (isBadge8) count++;
        if (isBadge9) count++;
        if (isBadge10) count++;
        return count;
    }

    private string BuildAbilityGrowthText()
    {
        int foundationMastered = 0;
        if (Score1 > OnboardingBadgeThreshold) foundationMastered++;
        for (int i = 0; i < 4; i++)
            if (ConceptRoomResultsPersistence.MeetsBadgeThreshold(GetConceptScore(i))) foundationMastered++;

        var lines = new List<string>
        {
            "<size=36><b>Ability Growth</b></size>",
            $"Smart tech foundations: {foundationMastered} / 5 mastered",
            $"Project framing: {AbilityStatus(ProjectIntroductionScore)}",
            $"Requirement analysis: {AbilityStatus(RequirementGenerationScore)}",
            $"Function modeling: {AbilityStatus(FunctionModelingScore)}",
            $"Concept design: {AbilityStatus(ConceptDevelopmentScore)}",
            $"Verification thinking: {AbilityStatus(ConceptTestScore)}"
        };

        return string.Join("\n", lines);
    }

    private int CountModulesWithProgress()
    {
        int count = HasModuleProgress(Score1, onboardingCompleted) ? 1 : 0;

        for (int i = 0; i < 4; i++)
        {
            if (HasModuleProgress(GetConceptScore(i), IsConceptCompleted(i)))
                count++;
        }

        if (HasModuleProgress(ProjectIntroductionScore, projectIntroductionCompleted)) count++;
        if (HasModuleProgress(RequirementGenerationScore, requirementGenerationCompleted)) count++;
        if (HasModuleProgress(FunctionModelingScore, functionModelingCompleted)) count++;
        if (HasModuleProgress(ConceptDevelopmentScore, conceptDevelopmentCompleted)) count++;
        if (HasModuleProgress(ConceptTestScore, conceptTestCompleted)) count++;

        return count;
    }

    private string ModuleProgressLine(string moduleName, float score, bool completed, bool badgeUnlocked)
    {
        return $"- {ModuleStatus(score, completed, badgeUnlocked)}: {moduleName} ({score:0.#})";
    }

    private string ModuleStatus(float score, bool completed, bool badgeUnlocked)
    {
        if (badgeUnlocked)
            return "Mastered";
        if (completed)
            return "Awaiting Review";
        if (score > 0f)
            return "Started";
        return "Pending";
    }

    private string AbilityStatus(float score)
    {
        if (score > 7.5f)
            return "Strong";
        if (ProductDesignResultsPersistence.MeetsBadgeThreshold(score))
            return "Ready";
        if (score > 0f)
            return "Practicing";
        return "Not started";
    }

    private float GetConceptScore(int index)
    {
        return conceptScores != null && conceptScores.Count > index ? conceptScores[index] : 0f;
    }

    private int GetConceptRoomIndex(string roomId)
    {
        switch (NormalizeTaskId(roomId))
        {
            case "mechatronics":
                return 0;
            case "iot":
                return 1;
            case "cps":
                return 2;
            case "big_data":
            case "bigdata":
                return 3;
            default:
                return -1;
        }
    }

    private bool HasModuleProgress(float score, bool completed)
    {
        return completed || score > 0f;
    }

    private bool IsConceptCompleted(int index)
    {
        switch (index)
        {
            case 0: return mechatronicsCompleted;
            case 1: return iotCompleted;
            case 2: return cpsCompleted;
            case 3: return bigDataCompleted;
            default: return false;
        }
    }

    private string NormalizeTaskId(string taskId)
    {
        return string.IsNullOrWhiteSpace(taskId)
            ? string.Empty
            : taskId.Trim().ToLowerInvariant().Replace("-", "_").Replace(" ", "_");
    }

    private void ApplyBadgeVisual(GameObject badgeObject, bool unlocked)
    {
        if (badgeObject == null)
            return;

        if (!badgeObject.activeSelf)
            badgeObject.SetActive(true);

        var image = badgeObject.GetComponent<UnityEngine.UI.Image>();
        if (image != null)
            image.color = unlocked ? unlockedBadgeColor : lockedBadgeColor;
    }

    private void NotifyNewBadgeUnlocks()
    {
        if (suppressBadgeNotifications)
            return;

        bool[] badges =
        {
            isBadge1,
            isBadge2,
            isBadge3,
            isBadge4,
            isBadge5,
            isBadge6,
            isBadge7,
            isBadge8,
            isBadge9,
            isBadge10
        };

        for (int i = 0; i < badges.Length; i++)
        {
            if (!badges[i] || _badgeNotificationsShown[i])
                continue;

            _badgeNotificationsShown[i] = true;
            ShowBadgePopup(i);
        }
    }

    public void PrimeBadgeNotificationsFromCurrentState()
    {
        bool[] badges =
        {
            isBadge1,
            isBadge2,
            isBadge3,
            isBadge4,
            isBadge5,
            isBadge6,
            isBadge7,
            isBadge8,
            isBadge9,
            isBadge10
        };

        for (int i = 0; i < badges.Length && i < _badgeNotificationsShown.Length; i++)
            _badgeNotificationsShown[i] = badges[i];
    }

    private void ShowBadgePopup(int badgeIndex)
    {
        var popup = EnsureBadgePopup();
        if (popup == null)
            return;

        popup.Show(
            GetBadgeTitle(badgeIndex),
            GetBadgeDescription(badgeIndex),
            GetBadgeSprite(badgeIndex),
            badgePopupDuration);
    }

    private BadgeAchievementPopup EnsureBadgePopup()
    {
        if (badgePopup != null)
            return badgePopup;

        var canvas = GetComponentInChildren<Canvas>(true);
        if (canvas == null)
            canvas = Object.FindFirstObjectByType<Canvas>(FindObjectsInactive.Include);
        if (canvas == null)
            return null;

        badgePopup = BadgeAchievementPopup.CreateDefault(canvas);
        return badgePopup;
    }

    private Sprite GetBadgeSprite(int badgeIndex)
    {
        var badgeObject = GetBadgeObject(badgeIndex);
        if (badgeObject == null)
            return null;

        var image = badgeObject.GetComponent<UnityEngine.UI.Image>();
        return image != null ? image.sprite : null;
    }

    private GameObject GetBadgeObject(int badgeIndex)
    {
        switch (badgeIndex)
        {
            case 0: return badgeImage1;
            case 1: return badgeImage2;
            case 2: return badgeImage3;
            case 3: return badgeImage4;
            case 4: return badgeImage5;
            case 5: return badgeImage6;
            case 6: return badgeImage7;
            case 7: return badgeImage8;
            case 8: return badgeImage9;
            case 9: return badgeImage10;
            default: return null;
        }
    }

    private string GetBadgeTitle(int badgeIndex)
    {
        switch (badgeIndex)
        {
            case 0: return "Badge Unlocked: Learning Master";
            case 1: return "Badge Unlocked: Mechatronics Explorer";
            case 2: return "Badge Unlocked: IoT Connector";
            case 3: return "Badge Unlocked: CPS Architect";
            case 4: return "Badge Unlocked: Big Data Analyst";
            case 5: return "Badge Unlocked: Project Briefing Analyst";
            case 6: return "Badge Unlocked: Requirement Engineer";
            case 7: return "Badge Unlocked: Function Modeler";
            case 8: return "Badge Unlocked: Concept Developer";
            case 9: return "Badge Unlocked: Concept Tester";
            default: return "Badge Unlocked";
        }
    }

    private string GetBadgeDescription(int badgeIndex)
    {
        switch (badgeIndex)
        {
            case 0:
                return "You scored above 6.25 out of 10 in the onboarding knowledge check and proved you are ready for the engineering challenge.";
            case 1:
                return "You earned at least 5 points in Mechatronics by connecting sensing, processing, and actuation ideas.";
            case 2:
                return "You earned at least 5 points in IoT by understanding connected devices, data flow, and communication.";
            case 3:
                return "You earned at least 5 points in Cyber-Physical Systems by linking digital decisions with physical behavior.";
            case 4:
                return "You earned at least 5 points in Big Data by building analytics pipelines, finding patterns, and turning operational records into decisions.";
            case 5:
                return "You earned at least 5 points by mapping the project brief to Mechatronics, CPS, IoT, and Big Data.";
            case 6:
                return "You earned at least 5 points in Requirement Generation by turning stakeholder needs into precise engineering requirements.";
            case 7:
                return "You earned at least 5 points in Function Modeling by defining connected functions and validating system behavior.";
            case 8:
                return "You earned at least 5 points in Concept Development by selecting implementation methods and evaluating system concepts against requirements.";
            case 9:
                return "You earned at least 5 points in Concept Test by building verification plans, correcting weak evidence, and diagnosing system failures.";
            default:
                return "A new achievement has been added to your dashboard.";
        }
    }
}

