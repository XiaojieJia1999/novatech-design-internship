using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Yarn.Unity;

/// <summary>
/// Drives the real review-unit runner, scene coordinators and controllers with a
/// controlled dialogue presenter. No play-mode, slots, PlayerPrefs or saves are used.
/// </summary>
public static class ProductReviewDialogueValidation
{
    private const BindingFlags InstanceFields = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
    private static int checks;
    private static int playedNodes;

    [MenuItem("Tools/Training/Validate Product Review Dialogues (Levels 6-10)")]
    private static void FromMenu() => Debug.Log(Execute());

    public static string Execute()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
            throw new InvalidOperationException("Run review dialogue validation in Edit Mode.");
        Scene active = SceneManager.GetActiveScene();
        bool wasDirty = active.isDirty;
        GameManager original = GameManager.Instance;
        Scene sentinelScene = EditorSceneManager.NewPreviewScene();
        checks = playedNodes = 0;
        try
        {
            var holder = new GameObject("Review dialogue validation score sentinel");
            holder.SetActive(false);
            SceneManager.MoveGameObjectToScene(holder, sentinelScene);
            var sentinel = holder.AddComponent<GameManager>();
            sentinel.ProjectIntroductionScore = 1.25f;
            sentinel.RequirementGenerationScore = 2.25f;
            sentinel.FunctionModelingScore = 3.25f;
            sentinel.ConceptDevelopmentScore = 4.25f;
            sentinel.ConceptTestScore = 5.25f;
            sentinel.AllScore = 42f;
            GameManager.Instance = sentinel;
            string scoreState = JsonUtility.ToJson(sentinel);

            ValidateIntroduction();
            ValidateRequirements(false);
            ValidateFunctions();
            ValidateDevelopment(false);
            ValidateTest(false);
            ValidateRequirements(true);
            ValidateDevelopment(true);
            ValidateTest(true);

            Check(GameManager.Instance == sentinel && JsonUtility.ToJson(sentinel) == scoreState,
                "All five official scores and GameManager state remain unchanged.");
            Check(SceneManager.GetActiveScene() == active && active.isDirty == wasDirty,
                "Validation preserves the active scene and its dirty state.");
            return $"Level 6-10 review Yarn: {checks} checks passed; all 16 report units, 12 stakeholder statements, Data/Expert/Testing/Summary transitions, compiled node references and cancellation verified ({playedNodes} controlled playbacks). Official scores/checkpoints unchanged; no saves or PlayerPrefs written. Actual audio/presenter rendering is outside this controlled test.";
        }
        finally
        {
            GameManager.Instance = original;
            if (sentinelScene.IsValid()) EditorSceneManager.ClosePreviewScene(sentinelScene);
        }
    }

    private static void ValidateIntroduction()
    {
        string[] ids = { "brief", "situation", "goals", "development_steps", "concept_recall", "summary" };
        string[] fields = { "openingNode", "briefToSituationNode", "situationToGoalsNode", "goalsToDevelopmentStepsNode", "developmentStepsToConceptRecallNode", "conceptRecallToSummaryNode" };
        using (var scene = new Room("ProjectIntroductionRoom", typeof(ProjectIntroductionMinigameController), typeof(ProjectIntroductionSessionCoordinator), "projectIntroductionPanel"))
        {
            var controller = (ProjectIntroductionMinigameController)scene.Controller;
            for (int i = 0; i < ids.Length; i++)
            {
                scene.Begin(ids[i]);
                scene.ExpectAndRelease(fields[i]);
                scene.ExpectInput();
                var data = Get<ProjectIntroductionTaskData>(controller, "taskData");
                if (ids[i] == "concept_recall")
                {
                    Invoke(controller, "OnPrimaryAction");
                    foreach (var opportunity in data.opportunities)
                    {
                        var selected = Get<HashSet<string>>(controller, "selectedConceptIds");
                        selected.Clear();
                        selected.UnionWith(opportunity.correctConceptIds);
                        Invoke(controller, "OnPrimaryAction");
                        Invoke(controller, "OnPrimaryAction");
                    }
                }
                else if (ids[i] == "situation")
                    for (int image = 0; image < Mathf.Max(1, data.visuals.Count); image++) Invoke(controller, "OnPrimaryAction");
                else Invoke(controller, "OnPrimaryAction");
                scene.Finish(1);
            }
        }
    }

    private static void ValidateRequirements(bool cancel)
    {
        using (var scene = new Room("ConferenceRoom", typeof(RequirementGenerationMinigameController), typeof(ProductDesignSessionCoordinator), "requirementGenerationPanel"))
        {
            var controller = (RequirementGenerationMinigameController)scene.Controller;
            var coordinator = (ProductDesignSessionCoordinator)scene.Coordinator;
            var data = JsonUtility.FromJson<RequirementGenerationTaskData>(Resources.Load<TextAsset>(coordinator.requirementJsonResourcePath).text);
            Set(coordinator, "requirementTaskData", data);
            controller.SetTargetedReviewData(data);
            Check(coordinator.playStakeholderStatementsBeforePanel, "Level 7 scene enables stakeholder Yarn playback.");
            int subscribers = SubscriberCount(controller, "StatementTransitionRequested");
            scene.Begin("requirement_conversion");
            Check(controller.AwaitTargetedReviewDialogue, "Level 7 enables review statement transitions before opening dialogue.");
            scene.ExpectAndRelease("openingNode");
            for (int i = 0; i < data.statements.Count; i++)
            {
                var statement = data.statements[i];
                string node = string.IsNullOrWhiteSpace(statement.speakerYarnNode) ? coordinator.stakeholderStatementNode : statement.speakerYarnNode;
                scene.ExpectDialogue(node);
                Check(controller.CurrentStatement == statement, "Stakeholder dialogue matches the selected statement at index " + i + ".");
                if (cancel)
                {
                    ClearRequirementOptionsForEditMode(controller);
                    scene.Cancel();
                    Check(!controller.AwaitTargetedReviewDialogue && SubscriberCount(controller, "StatementTransitionRequested") == subscribers,
                        "Cancelling a stakeholder dialogue removes its callback and clears its review flag.");
                    return;
                }
                scene.Release();
                scene.ExpectInput();
                ClearRequirementOptionsForEditMode(controller);
                Set(controller, "currentStatementResolved", true);
                SetEnum(controller, "phase", "Resolved");
                Invoke(controller, "OnNext");
                if (i + 1 < data.statements.Count)
                {
                    Check(!scene.Panel.activeSelf, "Advancing a stakeholder immediately hides the old question panel.");
                    scene.Advance();
                }
            }
            scene.Finish(1 + data.statements.Count);
            Check(!controller.AwaitTargetedReviewDialogue && SubscriberCount(controller, "StatementTransitionRequested") == subscribers,
                "Completing all statements removes its dialogue callback and clears the review flag.");
        }
    }

    private static void ValidateFunctions()
    {
        string[] ids = { "overall_function", "subfunctions", "connections" };
        string[] fields = { "openingNode", "overallToSubfunctionsNode", "subfunctionsToConnectionsNode" };
        using (var scene = new Room("FunctionModelingRoom", typeof(FunctionModelingMinigameController), typeof(FunctionModelingSessionCoordinator), "functionModelingPanel"))
        {
            var controller = (FunctionModelingMinigameController)scene.Controller;
            for (int i = 0; i < ids.Length; i++)
            {
                scene.Begin(ids[i]);
                scene.ExpectAndRelease(fields[i]);
                scene.ExpectInput();
                if (ids[i] == "overall_function")
                {
                    var data = Get<FunctionModelingTaskData>(controller, "taskData");
                    Set(controller, "selectedOverallIndex", data.overallFunctionOptions.FindIndex(option => option.isCorrect));
                    Invoke(controller, "OnSubmit");
                }
                else if (ids[i] == "subfunctions")
                {
                    Invoke(controller, "SelectRequiredSubfunctionsOnly");
                    Invoke(controller, "OnSubmit");
                }
                else
                {
                    Invoke(controller, "ShowSummary", "Validation of the connection result confirmation.");
                    Invoke(controller, "CompleteSummary");
                }
                scene.Finish(1);
            }
        }
    }

    private static void ValidateDevelopment(bool cancel)
    {
        using (var scene = new Room("ConceptDevelopmentRoom", typeof(ConceptDevelopmentMinigameController), typeof(ConceptDevelopmentSessionCoordinator), "conceptDevelopmentPanel"))
        {
            var controller = (ConceptDevelopmentMinigameController)scene.Controller;
            scene.Begin("implementation_methods");
            scene.ExpectAndRelease("openingNode");
            scene.ExpectInput();
            var data = Get<ConceptDevelopmentTaskData>(controller, "taskData");
            var selections = Get<Dictionary<string, HashSet<string>>>(controller, "selectedImplementationOptions");
            bool reachedData = false;
            foreach (var task in data.subfunctions)
            {
                selections[task.functionId] = new HashSet<string>(task.methods.Where(method => method.isCorrect).Select(method => method.methodId));
                Invoke(controller, "OnPrimaryAction");
                Invoke(controller, "OnPrimaryAction");
                if (controller.IsWaitingForDialogue)
                {
                    Check(!reachedData && controller.PendingDialogueTransition == ConceptDevelopmentDialogueTransition.DataImplementation,
                        "Methods pause once at the physical-to-data transition.");
                    reachedData = true;
                    scene.Advance();
                    scene.ExpectDialogue(Get<string>(scene.Coordinator, "dataImplementationNode"));
                    Check(controller.IsWaitingForDialogue, "Methods cannot advance past Data dialogue before it completes.");
                    if (cancel)
                    {
                        scene.Cancel();
                        Check(!controller.AwaitTargetedReviewDialogue && !controller.IsWaitingForDialogue,
                            "Cancelling Data dialogue clears the controller wait and review flag.");
                        return;
                    }
                    scene.Release();
                    scene.ExpectInput();
                }
            }
            Check(reachedData, "Implementation review includes the data-processing introduction.");
            scene.Finish(2);
            Check(!controller.AwaitTargetedReviewDialogue, "Methods completion clears its review dialogue flag.");

            scene.Begin("concept_generation");
            scene.ExpectAndRelease("conceptGenerationNode");
            scene.ExpectInput();
            Invoke(controller, "OnPrimaryAction");
            foreach (var concept in data.evaluation.concepts) Invoke(controller, "OnPrimaryAction");
            scene.Finish(1);

            scene.Begin("concept_selection");
            scene.ExpectAndRelease("requirementEvaluationNode");
            scene.ExpectInput();
            Set(controller, "selectedConceptId", data.evaluation.expertConceptId);
            Invoke(controller, "OnPrimaryAction");
            Check(controller.IsWaitingForDialogue, "Concept submission waits for its expert evaluation dialogue.");
            scene.Advance();
            scene.ExpectAndRelease("expertEvaluationNode");
            scene.ExpectInput();
            Check(Get<object>(controller, "phase").ToString() == "FinalSummary", "Expert dialogue reveals the concept comparison result.");
            Invoke(controller, "OnPrimaryAction");
            scene.Finish(2);
        }
    }

    private static void ValidateTest(bool cancel)
    {
        using (var scene = new Room("ConceptTestRoom", typeof(ConceptTestMinigameController), typeof(ConceptTestSessionCoordinator), "conceptTestPanel"))
        {
            var controller = (ConceptTestMinigameController)scene.Controller;
            if (!cancel)
            {
                scene.Begin("test_planning");
                scene.ExpectAndRelease("openingNode");
                scene.ExpectInput();
                var planning = Get<ConceptTestTaskData>(controller, "taskData");
                var plans = Get<Dictionary<string, ConceptTestRequirementPlan>>(controller, "plans");
                foreach (var requirement in planning.requirements)
                {
                    var plan = plans[requirement.requirementId];
                    plan.objectiveId = requirement.correctObjectiveId;
                    plan.methodId = requirement.correctMethodId;
                    plan.metricId = requirement.correctMetricId;
                    plan.passCriteriaId = requirement.correctPassCriteriaId;
                    Invoke(controller, "OnPrimaryAction");
                }
                scene.Finish(1);
            }

            scene.Begin("verification_matrix");
            scene.ExpectAndRelease("planningToMatrixNode");
            scene.ExpectInput();
            var data = Get<ConceptTestTaskData>(controller, "taskData");
            Invoke(controller, "OnPrimaryAction");
            for (int page = 0; page < data.requirements.Count; page++) Invoke(controller, "OnPrimaryAction");
            Invoke(controller, "OnPrimaryAction");
            Check(controller.IsWaitingForDialogue && controller.PendingDialogueTransition == ConceptTestDialogueTransition.MatrixToTesting,
                "Matrix review pauses for the testing introduction.");
            scene.Advance();
            scene.ExpectDialogue(Get<string>(scene.Coordinator, "matrixToTestingNode"));
            if (cancel)
            {
                scene.Cancel();
                Check(!controller.AwaitTargetedReviewDialogue && !controller.IsWaitingForDialogue,
                    "Cancelling test introduction clears the wait and review flag.");
                return;
            }
            scene.Release();
            scene.ExpectInput();
            Check(Get<object>(controller, "phase").ToString() == "TestResults", "Testing dialogue completion reveals the test results.");
            Invoke(controller, "OnPrimaryAction");
            scene.Finish(2);

            scene.Begin("failure_diagnosis");
            scene.ExpectAndRelease("testsToDiagnosisNode");
            scene.ExpectInput();
            Invoke(controller, "OnPrimaryAction");
            foreach (var step in data.diagnosisSteps)
            {
                Set(controller, "selectedDiagnosisOptionId", step.correctOptionId);
                Invoke(controller, "OnPrimaryAction");
                Invoke(controller, "OnPrimaryAction");
            }
            Check(controller.IsWaitingForDialogue && controller.PendingDialogueTransition == ConceptTestDialogueTransition.DiagnosisToSummary,
                "Diagnosis preserves its explanation before showing the final summary.");
            scene.Advance();
            scene.ExpectAndRelease("diagnosisToSummaryNode");
            scene.ExpectInput();
            Invoke(controller, "OnPrimaryAction");
            scene.Finish(2);
            Check(!controller.AwaitTargetedReviewDialogue, "Diagnosis completion clears the review dialogue flag.");
        }
    }

    private sealed class Room : IDisposable
    {
        private readonly Scene scene;
        private readonly IProductDesignTargetedReviewParticipant participant;
        private readonly TrainingReviewFlow flow;
        private readonly ProductDesignRoomSessionEntry checkpoint;
        private readonly string checkpointBefore;
        private TrainingReviewUnitRoutine routine;
        private ControlledDialogue dialogue;
        public readonly Component Controller;
        public readonly Component Coordinator;
        public readonly GameObject Panel;

        public Room(string name, Type controllerType, Type coordinatorType, string panelField)
        {
            scene = EditorSceneManager.OpenPreviewScene("Assets/Scenes/" + name + ".unity");
            Controller = Find(scene, controllerType);
            Coordinator = Find(scene, coordinatorType);
            Panel = Get<GameObject>(Coordinator, panelField);
            Check(Controller != null && Coordinator != null && Panel != null, name + " has editable controller, coordinator and panel bindings.");
            Panel.SetActive(false);
            participant = (IProductDesignTargetedReviewParticipant)Controller;
            flow = (TrainingReviewFlow)Find(scene, typeof(TrainingReviewFlow));
            Check(flow != null, name + " contains its review flow.");
            var runtime = Get<ProductDesignRoomSessionRuntime>(Coordinator, "sessionRuntime");
            if (runtime == null) runtime = Coordinator.GetComponent<ProductDesignRoomSessionRuntime>();
            Check(runtime != null, name + " contains its formal session runtime.");
            checkpoint = new ProductDesignRoomSessionEntry
            {
                status = ProductDesignSessionStatus.InProgress,
                checkpointStepId = "formal-checkpoint-sentinel",
                checkpointStateJson = "{\"preserve\":true}",
                roomStateJson = "{\"formal\":true}",
                score = 3.25f
            };
            // Observe accidental checkpoint mutation, while disabling all disk flushes.
            Set(runtime, "session", checkpoint);
            Set(runtime, "participant", (IProductDesignRoomSessionParticipant)Controller);
            Set(runtime, "hasSession", false);
            checkpointBefore = JsonUtility.ToJson(checkpoint);
        }

        public void Begin(string id)
        {
            Check(routine == null || routine.IsCompleted, "The previous unit has been fully disposed before another starts.");
            dialogue = new ControlledDialogue(Get<DialogueRunner>(Coordinator, "dialogueRunner"), Panel);
            Func<string, ProductDesignReviewDialogueScope, IEnumerator> content = (step, scope) =>
                (IEnumerator)Invoke(Coordinator, "RunTargetedReviewContent", step, scope);
            var method = typeof(ProductDesignTargetedReviewRunner).GetMethod("RunUnit", BindingFlags.Static | BindingFlags.NonPublic);
            var unit = (IEnumerator)method.Invoke(null, new object[] { flow, Panel, participant, new TrainingReviewUnit { id = id }, null, content, dialogue });
            routine = new TrainingReviewUnitRoutine(unit);
            Advance();
            Check(!participant.IsTargetedReviewComplete && !Panel.activeSelf && dialogue.Active,
                id + " opens its dialogue before exposing the question panel.");
        }

        public void ExpectAndRelease(string field)
        {
            ExpectDialogue(Get<string>(Coordinator, field));
            Release();
        }

        public void ExpectDialogue(string node)
        {
            Check(dialogue.Active && dialogue.Nodes.LastOrDefault() == node, "The current review segment plays configured Yarn node " + node + ".");
            int count = dialogue.Nodes.Count;
            Advance();
            Check(dialogue.Active && dialogue.Nodes.Count == count && !Panel.activeSelf,
                "Waiting dialogue cannot skip ahead or reveal the panel before the presenter finishes.");
        }

        public void Release()
        {
            dialogue.ReleaseCurrent = true;
            Advance();
        }

        public void ExpectInput() => Check(Panel.activeSelf && !dialogue.Active && !participant.IsTargetedReviewComplete,
            "Dialogue completion activates the selected exercise and waits for the learner.");

        public void Advance()
        {
            bool running = routine.MoveNext();
            Check(running, "The review remains active at its dialogue/input boundary. " + routine.Error);
            Check(routine.Error == null, "The review iterator tree contains no execution error.");
        }

        public void Finish(int expectedNodes)
        {
            Check(participant.IsTargetedReviewComplete, "The selected report unit reaches its own completion boundary.");
            bool running = routine.MoveNext();
            Check(!running && routine.Succeeded, "The real unit runner completes and disposes its nested content. " + routine.Error);
            Check(dialogue.Nodes.Count == expectedNodes && dialogue.Disposed == expectedNodes,
                "All expected dialogues finished exactly once; no adjacent unit or formal closing was played.");
            Check(!Panel.activeSelf && !participant.IsTargetedReviewComplete, "Runner cleanup hides the panel and restores the controller.");
            Check(JsonUtility.ToJson(checkpoint) == checkpointBefore, "Practice leaves the formal session and checkpoint unchanged.");
        }

        public void Cancel()
        {
            int dialogs = dialogue.Nodes.Count;
            routine.Dispose();
            Check(routine.IsCancelled && routine.Error == null && !routine.MoveNext(), "Cancellation is final and disposes the entire iterator tree.");
            Check(!dialogue.Active && dialogue.Disposed == dialogs && !Panel.activeSelf,
                "Cancelling during dialogue disposes its presenter wait and keeps the exercise hidden.");
            Check(!participant.IsTargetedReviewComplete && participant.GetTargetedReviewResult() == null,
                "An interrupted dialogue creates no practice result.");
            Check(JsonUtility.ToJson(checkpoint) == checkpointBefore, "Dialogue cancellation preserves the formal checkpoint.");
        }

        public void Dispose()
        {
            routine?.Dispose();
            if (scene.IsValid()) EditorSceneManager.ClosePreviewScene(scene);
        }
    }

    private sealed class ControlledDialogue : ProductDesignReviewDialogueScope
    {
        private readonly DialogueRunner runner;
        private readonly GameObject panel;
        public readonly List<string> Nodes = new List<string>();
        public bool Active;
        public bool ReleaseCurrent;
        public int Disposed;

        public ControlledDialogue(DialogueRunner runner, GameObject panel) : base(null)
        {
            this.runner = runner;
            this.panel = panel;
        }

        public override IEnumerator Play(string nodeName)
        {
            Check(runner != null && runner.YarnProject != null && runner.YarnProject.NodeNames.Contains(nodeName),
                "The actual scene Yarn project contains " + nodeName + ".");
            Check(!Active && !panel.activeSelf, "Dialogues never overlap or cover an active question panel.");
            Nodes.Add(nodeName);
            playedNodes++;
            Active = true;
            ReleaseCurrent = false;
            try { while (!ReleaseCurrent) yield return null; }
            finally { Active = false; Disposed++; }
        }
    }

    private static Component Find(Scene scene, Type type) => scene.GetRootGameObjects()
        .SelectMany(root => root.GetComponentsInChildren(type, true)).FirstOrDefault();
    private static T Get<T>(object target, string field) => (T)target.GetType().GetField(field, InstanceFields).GetValue(target);
    private static void Set(object target, string field, object value) => target.GetType().GetField(field, InstanceFields).SetValue(target, value);
    private static void SetEnum(object target, string field, string value)
    {
        var info = target.GetType().GetField(field, InstanceFields);
        info.SetValue(target, Enum.Parse(info.FieldType, value));
    }
    private static object Invoke(object target, string method, params object[] arguments) => target.GetType().GetMethods(InstanceFields)
        .Single(item => item.Name == method && item.GetParameters().Length == arguments.Length).Invoke(target, arguments);
    private static int SubscriberCount(object target, string field) => Get<Delegate>(target, field)?.GetInvocationList().Length ?? 0;
    private static void ClearRequirementOptionsForEditMode(RequirementGenerationMinigameController controller)
    {
        // The production UI uses delayed Destroy during play. These disposable
        // preview scenes need immediate removal before the next statement is built.
        foreach (string field in new[] { "generatedNeedObjects", "generatedRequirementObjects" })
        {
            var objects = Get<List<GameObject>>(controller, field);
            foreach (var option in objects)
                if (option != null) UnityEngine.Object.DestroyImmediate(option);
            objects.Clear();
        }
    }
    private static void Check(bool condition, string message)
    {
        if (!condition) throw new InvalidOperationException("Review dialogue validation failed: " + message);
        checks++;
    }
}
