using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Runs real Level 9/10 controllers against their serialized scene bindings in
/// disposable preview scenes. No save service, result persistence or PlayerPrefs
/// is called, and the real GameManager singleton is restored in finally.
/// </summary>
public static class ProductLateTargetedReviewValidation
{
    private const BindingFlags PrivateInstance = BindingFlags.Instance | BindingFlags.NonPublic;

    [MenuItem("Tools/Training/Validate Level 9-10 Targeted Review")]
    private static void ExecuteFromMenu() => Debug.Log(Execute());

    public static string Execute()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
            throw new InvalidOperationException("Run Level 9-10 targeted review validation in Edit Mode.");

        GameManager originalManager = GameManager.Instance;
        Scene managerScene = default;
        Scene developmentScene = default;
        Scene testScene = default;
        int checks = 0;
        try
        {
            managerScene = EditorSceneManager.NewPreviewScene();
            var managerObject = new GameObject("Practice validation score sentinel")
            {
                hideFlags = HideFlags.HideAndDontSave
            };
            managerObject.SetActive(false);
            SceneManager.MoveGameObjectToScene(managerObject, managerScene);
            GameManager sentinel = managerObject.AddComponent<GameManager>();
            sentinel.ConceptDevelopmentScore = 7.25f;
            sentinel.ConceptTestScore = 3.75f;
            sentinel.AllScore = 42f;
            GameManager.Instance = sentinel;

            developmentScene = EditorSceneManager.OpenPreviewScene("Assets/Scenes/ConceptDevelopmentRoom.unity");
            ConceptDevelopmentMinigameController development = Find<ConceptDevelopmentMinigameController>(developmentScene);
            development.gameObject.SetActive(false);
            ValidateDevelopment(development, sentinel, ref checks);

            testScene = EditorSceneManager.OpenPreviewScene("Assets/Scenes/ConceptTestRoom.unity");
            ConceptTestMinigameController test = Find<ConceptTestMinigameController>(testScene);
            test.gameObject.SetActive(false);
            ValidateTest(test, sentinel, ref checks);

            CheckScoresUnchanged(sentinel, ref checks);
            return $"Level 9-10 targeted review: {checks} checks passed. Verified selected boundaries, reset, score isolation, report IDs, and matrix corrections at 0/2/4 points. Preview scenes closed; no saves or PlayerPrefs written.";
        }
        finally
        {
            GameManager.Instance = originalManager;
            if (testScene.IsValid()) EditorSceneManager.ClosePreviewScene(testScene);
            if (developmentScene.IsValid()) EditorSceneManager.ClosePreviewScene(developmentScene);
            if (managerScene.IsValid()) EditorSceneManager.ClosePreviewScene(managerScene);
        }
    }

    private static void ValidateDevelopment(ConceptDevelopmentMinigameController controller, GameManager sentinel, ref int checks)
    {
        int formalSubmissions = 0;
        controller.SubmissionEvaluated += _ => formalSubmissions++;
        Check(!controller.BeginTargetedReview("requirement_selection"), "Level 9 rejects the HUD alias in favor of report IDs.", ref checks);
        Check(controller.BeginTargetedReview("implementation_methods"), "Level 9 implementation practice starts from its serialized scene.", ref checks);
        string baseline = Get<string>(controller, "stateBeforeTargetedReview");
        Check(!controller.BeginTargetedReview("concept_selection"), "Nested Level 9 practice cannot overwrite the suspended state.", ref checks);
        Check(controller.GetTargetedReviewResult() == null, "An incomplete Level 9 item has no practice result.", ref checks);
        ConceptDevelopmentTaskData data = Get<ConceptDevelopmentTaskData>(controller, "taskData");
        var selections = Get<Dictionary<string, HashSet<string>>>(controller, "selectedImplementationOptions");
        foreach (ConceptSubfunctionData task in data.subfunctions)
        {
            selections[task.functionId] = new HashSet<string>(task.methods.Where(method => method.isCorrect).Select(method => method.methodId));
            Invoke(controller, "OnPrimaryAction");
            Invoke(controller, "OnPrimaryAction");
        }
        Check(controller.IsTargetedReviewComplete && !controller.IsFinished && !controller.IsWaitingForDialogue,
            "Implementation practice stops at its boundary without formally finishing Level 9.", ref checks);
        CheckResult(controller.GetTargetedReviewResult(), "implementation_methods", true, controller.step1MaxScore, controller.step1MaxScore, ref checks);
        Check(controller.Step3Score == 0f, "Implementation practice does not award concept-selection points.", ref checks);
        controller.EndTargetedReview();
        Check(controller.CaptureSessionStateJson() == baseline, "Level 9 restores the exact original in-memory session after methods practice.", ref checks);
        CheckScoresUnchanged(sentinel, ref checks);

        Check(controller.BeginTargetedReview("concept_generation"), "Concept Generation starts directly.", ref checks);
        Check(Get<object>(controller, "phase").ToString() == "MorphologicalBox", "Concept Generation starts with the standard box.", ref checks);
        Invoke(controller, "OnPrimaryAction");
        for (int i = 0; i < data.evaluation.concepts.Count; i++)
            Invoke(controller, "OnPrimaryAction");
        Check(controller.IsTargetedReviewComplete && !controller.IsFinished, "Concept Generation ends after the final concept.", ref checks);
        CheckResult(controller.GetTargetedReviewResult(), "concept_generation", false, 0f, 0f, ref checks);
        Check(controller.AwardedScore == 0f, "Supplied standard methods do not invent earned points.", ref checks);
        controller.EndTargetedReview();
        Check(controller.CaptureSessionStateJson() == baseline, "Concept Generation restores the original session.", ref checks);

        foreach (ConceptAlternativeData concept in new[]
        {
            data.evaluation.concepts.First(item => item.conceptId == data.evaluation.expertConceptId),
            data.evaluation.concepts.OrderBy(item => item.selectionScore).First()
        })
        {
            Check(controller.BeginTargetedReview("concept_selection"), "Concept Selection can be started and repeated.", ref checks);
            Check(controller.conceptChoiceSlots.Take(data.evaluation.concepts.Count)
                    .All(slot => slot.button != null && slot.button.interactable),
                "Direct/repeated concept selection enables all choice buttons.", ref checks);
            Check(controller.attemptsText == null || !controller.attemptsText.gameObject.activeSelf,
                "Direct concept selection hides the unrelated implementation attempt hearts.", ref checks);
            Set(controller, "selectedConceptId", concept.conceptId);
            Invoke(controller, "OnPrimaryAction");
            Check(!controller.IsTargetedReviewComplete && Get<object>(controller, "phase").ToString() == "FinalSummary",
                "Concept selection retains expert feedback before completing practice.", ref checks);
            Invoke(controller, "OnPrimaryAction");
            Check(controller.IsTargetedReviewComplete && !controller.IsFinished && controller.Step1Score == 0f,
                "Concept selection ends independently of Implementation Methods.", ref checks);
            CheckResult(controller.GetTargetedReviewResult(), "concept_selection", true, concept.selectionScore, controller.step3MaxScore, ref checks);
            controller.EndTargetedReview();
            Check(controller.CaptureSessionStateJson() == baseline, "Repeated concept selection restores the same original session.", ref checks);
        }
        Check(controller.BeginTargetedReview("concept_selection"), "A concept-selection exercise can be interrupted.", ref checks);
        Set(controller, "selectedConceptId", data.evaluation.expertConceptId);
        controller.EndTargetedReview();
        controller.EndTargetedReview();
        Check(!controller.IsTargetedReviewComplete && controller.GetTargetedReviewResult() == null
                && controller.CaptureSessionStateJson() == baseline,
            "Aborting Level 9 practice is idempotent, restores state and creates no result.", ref checks);
        Check(formalSubmissions == 0, "Level 9 practice never emits formal submission events.", ref checks);
        CheckScoresUnchanged(sentinel, ref checks);
    }

    private static void ValidateTest(ConceptTestMinigameController controller, GameManager sentinel, ref int checks)
    {
        int formalSubmissions = 0;
        controller.SubmissionEvaluated += _ => formalSubmissions++;
        Check(!controller.BeginTargetedReview("unknown"), "Level 10 rejects unsupported review IDs.", ref checks);
        Check(controller.BeginTargetedReview("test_planning"), "Test Planning starts directly from serialized scene data.", ref checks);
        string baseline = Get<string>(controller, "stateBeforeTargetedReview");
        Check(!controller.BeginTargetedReview("failure_diagnosis"), "Nested Level 10 practice cannot replace suspended state.", ref checks);
        Check(controller.GetTargetedReviewResult() == null, "Unfinished planning produces no result.", ref checks);
        ConceptTestTaskData data = Get<ConceptTestTaskData>(controller, "taskData");
        var plans = Get<Dictionary<string, ConceptTestRequirementPlan>>(controller, "plans");
        foreach (ConceptTestRequirementData requirement in data.requirements)
        {
            SetCorrectPlan(requirement, plans[requirement.requirementId]);
            Invoke(controller, "OnPrimaryAction");
        }
        Check(controller.IsTargetedReviewComplete && !controller.IsFinished
                && Get<object>(controller, "phase").ToString() == "Planning",
            "Test Planning ends at R12 without entering Verification Matrix.", ref checks);
        CheckResult(controller.GetTargetedReviewResult(), "test_planning", false, 0f, 0f, ref checks);
        controller.EndTargetedReview();
        Check(controller.CaptureSessionStateJson() == baseline, "Planning restores the original Level 10 session.", ref checks);
        CheckScoresUnchanged(sentinel, ref checks);

        foreach (int correctCount in new[] { 0, 6, 12 })
        {
            Check(controller.BeginTargetedReview("verification_matrix"), "Verification Matrix can be started and repeated.", ref checks);
            List<ConceptTestRevisionCell> practiceCells = Get<List<ConceptTestRevisionCell>>(controller, "targetedReviewPracticeCells");
            Check(practiceCells.Count == 12 && practiceCells.Select(cell => cell.requirement.requirementId).Distinct().Count() == 12,
                "The standard matrix supplies exactly one weak cell for every requirement.", ref checks);
            Check(practiceCells.Select(cell => cell.key).Distinct().Count() == 4 && controller.Phase1Score == 0f,
                "All four planning skills are represented and supplied cells award no score.", ref checks);
            Check(data.requirements.All(requirement => (int)Invoke(controller, "CountCorrectCells", requirement, plans[requirement.requirementId]) == 3),
                "Each supplied plan has three valid context cells and one weakness.", ref checks);
            Invoke(controller, "OnPrimaryAction");
            Check(Get<object>(controller, "phase").ToString() == "MatrixRevision", "The practice matrix opens editable weak-cell pages.", ref checks);
            for (int i = 0; i < correctCount; i++)
            {
                ConceptTestRevisionCell cell = practiceCells[i];
                string correctId = (string)Invoke(controller, "GetCorrectId", cell.requirement, cell.key);
                plans[cell.requirement.requirementId].SetSelection(cell.key, correctId);
            }
            for (int page = 0; page < data.requirements.Count; page++)
                Invoke(controller, "OnPrimaryAction");
            float expected = (correctCount / 12f) * controller.phase1MaxScore;
            Check(Mathf.Approximately(controller.Phase1Score, expected), $"Correcting {correctCount}/12 weak cells earns only {expected} practice points.", ref checks);
            Check(Get<object>(controller, "phase").ToString() == "MatrixReview", "Submitted revisions return to the matrix review.", ref checks);
            Invoke(controller, "OnPrimaryAction");
            Check(Get<object>(controller, "phase").ToString() == "TestResults" && !controller.IsTargetedReviewComplete,
                "The standard/expert matrix can execute its tests before completion.", ref checks);
            Check(Mathf.Approximately(controller.Phase1Score, expected), "Expert correction and running tests do not inflate earned practice points.", ref checks);
            Invoke(controller, "OnPrimaryAction");
            Check(controller.IsTargetedReviewComplete && !controller.IsFinished && !controller.IsWaitingForDialogue
                    && controller.Phase3Score == 0f,
                "Matrix practice ends before the diagnosis stage.", ref checks);
            CheckResult(controller.GetTargetedReviewResult(), "verification_matrix", true, expected, controller.phase1MaxScore, ref checks);
            controller.EndTargetedReview();
            Check(controller.CaptureSessionStateJson() == baseline, "Matrix practice restores the original session after every result.", ref checks);
            CheckScoresUnchanged(sentinel, ref checks);
        }

        foreach (bool chooseCorrect in new[] { true, false })
        {
            Check(controller.BeginTargetedReview("failure_diagnosis"), "Failure Diagnosis can start independently and repeat.", ref checks);
            Check(Get<object>(controller, "phase").ToString() == "FailureIntro" && controller.Phase1Score == 0f,
                "Diagnosis starts at the supplied failure scenario without awarding matrix points.", ref checks);
            Invoke(controller, "OnPrimaryAction");
            foreach (ConceptTestDiagnosisStepData step in data.diagnosisSteps)
            {
                Set(controller, "selectedDiagnosisOptionId", chooseCorrect ? step.correctOptionId
                    : step.options.First(option => option.optionId != step.correctOptionId).optionId);
                Invoke(controller, "OnPrimaryAction");
                Invoke(controller, "OnPrimaryAction");
            }
            Check(Get<object>(controller, "phase").ToString() == "FinalSummary" && !controller.IsTargetedReviewComplete,
                "Diagnosis preserves the final engineering conclusion before finishing.", ref checks);
            Invoke(controller, "OnPrimaryAction");
            Check(controller.IsTargetedReviewComplete && !controller.IsFinished, "Diagnosis completion is separate from formal level completion.", ref checks);
            CheckResult(controller.GetTargetedReviewResult(), "failure_diagnosis", true,
                chooseCorrect ? controller.phase3MaxScore : 0f, controller.phase3MaxScore, ref checks);
            controller.EndTargetedReview();
            Check(controller.CaptureSessionStateJson() == baseline, "Diagnosis restores the original session and resets between attempts.", ref checks);
        }
        Check(controller.BeginTargetedReview("verification_matrix"), "A matrix exercise can be interrupted mid-revision.", ref checks);
        Invoke(controller, "OnPrimaryAction");
        Invoke(controller, "OnPrimaryAction");
        controller.EndTargetedReview();
        controller.EndTargetedReview();
        Check(!controller.IsTargetedReviewComplete && controller.GetTargetedReviewResult() == null
                && controller.CaptureSessionStateJson() == baseline,
            "Aborting a matrix revision restores state and clears its temporary revision pages without producing a result.", ref checks);
        Check(formalSubmissions == 0, "Level 10 practice never emits formal submission events.", ref checks);
        CheckScoresUnchanged(sentinel, ref checks);
    }

    private static void SetCorrectPlan(ConceptTestRequirementData requirement, ConceptTestRequirementPlan plan)
    {
        plan.objectiveId = requirement.correctObjectiveId;
        plan.methodId = requirement.correctMethodId;
        plan.metricId = requirement.correctMetricId;
        plan.passCriteriaId = requirement.correctPassCriteriaId;
    }

    private static T Find<T>(Scene scene) where T : Component
    {
        return scene.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<T>(true)).Single();
    }

    private static T Get<T>(object instance, string name) => (T)instance.GetType().GetField(name, PrivateInstance).GetValue(instance);
    private static void Set(object instance, string name, object value) => instance.GetType().GetField(name, PrivateInstance).SetValue(instance, value);
    private static object Invoke(object instance, string name, params object[] arguments)
    {
        MethodInfo method = instance.GetType().GetMethods(PrivateInstance)
            .Single(candidate => candidate.Name == name && candidate.GetParameters().Length == arguments.Length);
        return method.Invoke(instance, arguments);
    }

    private static void CheckResult(ProductDesignStepResultEntry result, string id, bool hasScore, float score, float maxScore, ref int checks)
    {
        Check(result != null && result.stepId == id && result.hasScore == hasScore
            && Mathf.Approximately(result.score, score) && Mathf.Approximately(result.maxScore, maxScore),
            $"The selected result uses report ID '{id}' and its own scoring scale.", ref checks);
    }

    private static void CheckScoresUnchanged(GameManager sentinel, ref int checks)
    {
        Check(GameManager.Instance == sentinel && sentinel.ConceptDevelopmentScore == 7.25f
            && sentinel.ConceptTestScore == 3.75f && sentinel.AllScore == 42f,
            "Practice initialization, answers, completion and restoration never write formal GameManager scores.", ref checks);
    }

    private static void Check(bool condition, string message, ref int checks)
    {
        if (!condition) throw new InvalidOperationException("Level 9-10 targeted review validation failed: " + message);
        checks++;
    }
}
