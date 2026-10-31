using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Yarn.Unity;

// Edit-mode integration checks: production save/review paths, isolated files, no live player state.
public static class ValidateMarryReviewFocus
{
    private const BindingFlags InstancePrivate = BindingFlags.Instance | BindingFlags.NonPublic;
    private const BindingFlags StaticPrivate = BindingFlags.Static | BindingFlags.NonPublic;
    private static int checks;

    public static string Execute()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode || GameManager.Instance != null
            || SceneManager.GetActiveScene().name != "MainMenu")
            throw new InvalidOperationException("Run in MainMenu Edit Mode without a live GameManager.");

        FieldInfo slot = typeof(SaveSlotManager).GetField("activeSlotId", StaticPrivate);
        object original = slot.GetValue(null);
        string selected = PlayerPrefs.GetString("GameSave.ActiveSlotId", string.Empty);
        string directory = Path.GetFullPath(Path.Combine("Temp", "MarryReviewChecks", Guid.NewGuid().ToString("N")));
        Directory.CreateDirectory(directory);
        Scene scene = EditorSceneManager.NewPreviewScene();
        var root = new GameObject("MarryReviewValidation");
        root.SetActive(false);
        SceneManager.MoveGameObjectToScene(root, scene);
        checks = 0;
        var log = new StringBuilder();

        try
        {
            var runner = root.AddComponent<DialogueRunner>();
            runner.VariableStorage = root.AddComponent<InMemoryVariableStorage>();
            CheckYarn("Assets/Yarn/Dialogue/Project.yarnproject", "$onboardingReviewFocus", "line:tts_onboarding_review_focus", "Room1_Result");
            CheckYarn("Assets/Yarn/RoomMechantronics/Project.yarnproject", "$conceptRoomReviewFocus", "line:tts_concept_review_focus", "ConceptRoom_Result");
            CheckYarn("Assets/Yarn/ProductDesignResult/Project.yarnproject", "$productDesignReviewFocus", "line:tts_product_review_focus", "ProductDesign_Result");

            Fixture(slot, directory, "onboarding");
            var trigger = root.AddComponent<ConceptStatsResultTrigger>();
            trigger.dialogueRunner = runner;
            var quiz = root.AddComponent<YarnJsonLoader>();
            quiz.dialogueRunner = runner;
            var questions = JsonUtility.FromJson<YarnQuestionList>(Resources.Load<TextAsset>("Questions/questions").text);
            var names = questions.questions.Select(q => q.concept).Distinct().ToList();
            Set(quiz, "questionList", questions);
            Set(quiz, "conceptOrder", names);
            for (int i = 0; i < names.Count; i++)
            {
                int index = questions.questions.FindIndex(q => q.concept == names[i]);
                Set(quiz, "currentQuestionIndex", index);
                quiz.CheckAnswer(questions.questions[index].correctAnswer);
            }
            var perfect = (ConceptStatsSnapshot)Call(quiz, "BuildConceptStatsSnapshot");
            Call(quiz, "SaveConceptStatsSnapshot", perfect);
            Call(trigger, "LoadConceptStatsIntoDialogue", true);
            Require(Focus(runner, "$onboardingReviewFocus").StartsWith("None"), "Onboarding all mastered");

            // Generate a new snapshot with different weak concepts and persist through the real save method.
            Set(quiz, "score", 2.5f);
            Set(quiz, "correctConceptsAnswered", new HashSet<string> { names[0] });
            Set(quiz, "exhaustedConcepts", new HashSet<string> { names[1] });
            var revision = (ConceptStatsSnapshot)Call(quiz, "BuildConceptStatsSnapshot");
            Call(quiz, "SaveConceptStatsSnapshot", revision);
            Require(ConceptStatsPersistentLoader.TryLoadSnapshot("concept_stats.json", out var onboarding), "Onboarding reload");
            Require(onboarding.score == perfect.score && onboarding.latestAttemptScore == 2.5f, "Onboarding best/latest separated");
            Call(trigger, "LoadConceptStatsIntoDialogue", true);
            string focus = Focus(runner, "$onboardingReviewFocus");
            Require(!focus.Contains(names[0]) && names.Skip(1).All(focus.Contains), "Onboarding latest failed and skipped concepts named");

            foreach (float adminScore in new[] { 3f, 6.25f, 10f })
            {
                Fixture(slot, directory, "onboarding_admin_" + adminScore);
                typeof(SuperAdminBadgeGrantService).GetMethod("SaveOnboardingPendingResult", StaticPrivate).Invoke(null, new object[] { adminScore });
                Call(trigger, "LoadConceptStatsIntoDialogue", true);
                Require(Focus(runner, "$onboardingReviewFocus").Contains("no detailed record"), "Admin onboarding total does not invent concept scores");
                string reviewLine = adminScore > YarnJsonLoader.OnboardingMasteryThreshold
                    ? "You've shown a good understanding of the basics."
                    : "Let's review the basics before you try again.";
                Require(Focus(runner, "$conceptStats") == $"You scored {adminScore:0.#} out of 10 on the onboarding knowledge check. {reviewLine}",
                    "Admin onboarding feedback addresses the learner without test instructions");
                Require(ConceptStatsPersistentLoader.TryLoadSnapshot("concept_stats.json", out var adminSnapshot)
                    && adminSnapshot.signedOffEver == (adminScore > YarnJsonLoader.OnboardingMasteryThreshold),
                    "Natural feedback preserves the onboarding sign-off threshold");
            }
            log.AppendLine("Onboarding: live snapshot creation, save/review, latest focus and Admin checks passed.");

            var loader = root.AddComponent<TrainingDataLoader>();
            loader.preferPersistentJsonOverride = false;
            Require(loader.LoadFromJson(), "Training data loads");
            var conceptTrigger = root.AddComponent<ConceptRoomResultTrigger>();
            conceptTrigger.dialogueRunner = runner;
            TrainingRoomList training = JsonUtility.FromJson<TrainingRoomList>(Resources.Load<TextAsset>("Training/training").text);
            foreach (TrainingRoomData room in training.rooms)
            {
                Fixture(slot, directory, room.roomId);
                Complete(loader, room.roomId, true);
                Call(conceptTrigger, "LoadLatestResultIntoDialogue");
                Require(Focus(runner, "$conceptRoomReviewFocus").StartsWith("None"), "Full-score concept focus");
                Complete(loader, room.roomId, false);
                Call(conceptTrigger, "LoadLatestResultIntoDialogue");
                Require(ConceptRoomResultsPersistence.TryLoad(ConceptRoomResultsPersistence.DefaultFileName, out var snapshot), "Concept reload");
                ConceptRoomResultEntry result = snapshot.GetLatestResult();
                focus = Focus(runner, "$conceptRoomReviewFocus");
                foreach (var item in result.latestAttemptObjectiveMastery)
                {
                    Require(focus.Contains(item.submodule) == item.hasAssessment, "Only current assessed weak submodules named: " + item.submodule);
                }
                Require(result.objectiveMastery.All(e => e.mastered), "Best mastery remains intact after failed replay");
                Require(result.signedOffEver && result.latestAttemptScore == 0f, "Concept sign-off retained");

                Fixture(slot, directory, room.roomId + "_admin");
                var admin = (ConceptRoomResultEntry)typeof(SuperAdminBadgeGrantService).GetMethod("CreateConceptRoomTestResult", StaticPrivate)
                    .Invoke(null, new object[] { room.roomId, room.conceptName, training, 5f });
                Require(ConceptRoomResultsPersistence.SaveLatestResult(admin), "Admin concept saved");
                Call(conceptTrigger, "LoadLatestResultIntoDialogue");
                focus = Focus(runner, "$conceptRoomReviewFocus");
                Require(Focus(runner, "$conceptRoomFeedback") == $"Good work in {room.conceptName}. You understand the main ideas.",
                    "Concept feedback leaves specific review advice to the following focus line");
                foreach (var item in admin.latestAttemptObjectiveMastery)
                    Require(focus.Contains(item.submodule) == (item.hasAssessment && item.score < item.maxScore * 0.5f),
                        "Admin focus follows each recorded submodule score: " + item.submodule);
                Require(ConceptRoomResultsPersistence.TryLoad(ConceptRoomResultsPersistence.DefaultFileName, out snapshot)
                    && snapshot.GetLatestResult().signedOffEver, "Review focus does not block 5/10 sign-off");
                // Some configured room maxima accumulate to slightly above 10 in float arithmetic.
                // A requested total of 5 is then genuinely below half. Construct an exact half
                // boundary per submodule, rather than assuming the Admin ratio is exactly 0.5.
                var exactHalf = JsonUtility.FromJson<ConceptRoomResultEntry>(JsonUtility.ToJson(admin));
                exactHalf.score = exactHalf.maxScore * 0.5f;
                foreach (var item in exactHalf.objectiveMastery.Concat(exactHalf.finalAssessments))
                {
                    if (!item.hasAssessment) continue;
                    item.score = item.maxScore * 0.5f;
                    item.mastered = false;
                }
                Require(ConceptRoomResultsPersistence.SaveLatestResult(exactHalf), "Exact-half concept attempt saved");
                Call(conceptTrigger, "LoadLatestResultIntoDialogue");
                Require(Focus(runner, "$conceptRoomReviewFocus").StartsWith("None"),
                    "Exactly 50% submodules do not need review, matching the dashboard");
                log.AppendLine(room.conceptName + ": normal/Admin, persisted latest submodule focus and sign-off checks passed.");
            }

            var projectTrigger = root.AddComponent<ProductDesignResultTrigger>();
            projectTrigger.dialogueRunner = runner;
            MonoBehaviour[] stages = {
                root.AddComponent<ProjectIntroductionMinigameController>(),
                root.AddComponent<RequirementGenerationMinigameController>(),
                root.AddComponent<FunctionModelingMinigameController>(),
                root.AddComponent<ConceptDevelopmentMinigameController>(),
                root.AddComponent<ConceptTestMinigameController>()
            };
            string[] resourceNames = { "project_introduction", "requirement_generation", "function_modeling", "concept_development", "concept_test" };
            for (int i = 0; i < stages.Length; i++)
            {
                Fixture(slot, directory, "project_" + (i + 6));
                FieldInfo taskData = stages[i].GetType().GetField("taskData", InstancePrivate);
                TextAsset resource = Resources.Load<TextAsset>("ProductDesign/" + resourceNames[i]);
                Require(resource != null, "Project task resource loads");
                taskData.SetValue(stages[i], JsonUtility.FromJson(resource.text, taskData.FieldType));
                var result = (ProductDesignLevelResultEntry)typeof(SuperAdminBadgeGrantService).GetMethod("CreateProductDesignPendingResult", StaticPrivate)
                    .Invoke(null, new object[] { i + 6, 10f });
                result.stepResults = (List<ProductDesignStepResultEntry>)stages[i].GetType().GetMethod("BuildProjectReportStepResults").Invoke(stages[i], null);
                foreach (var step in result.stepResults)
                    if (step.hasScore) step.score = step.maxScore;
                if (i == 0) Require(result.stepResults.Count(s => s.hasScore) == 1, "Project Introduction recall remains merged");
                if (i == 1) Require(result.stepResults.Count == 1, "Requirement conversion remains merged");
                ProductDesignResultsPersistence.SaveLatestResult(result);
                Call(projectTrigger, "LoadLatestResultIntoDialogue");
                Require(Focus(runner, "$productDesignReviewFocus").StartsWith("None"), "Full-score project focus");

                var low = JsonUtility.FromJson<ProductDesignLevelResultEntry>(JsonUtility.ToJson(result));
                low.score = 5f;
                foreach (var step in low.stepResults)
                    if (step.hasScore) step.score = step.maxScore * 0.5f;
                ProductDesignResultsPersistence.SaveLatestResult(low);
                Call(projectTrigger, "LoadLatestResultIntoDialogue");
                Require(ProductDesignResultsPersistence.TryLoad(ProductDesignResultsPersistence.DefaultFileName, out var snapshot), "Project reload");
                var saved = snapshot.GetLatestResult();
                focus = Focus(runner, "$productDesignReviewFocus");
                Require(focus.StartsWith("None"), "Exactly 50% project steps do not need review");
                Require(saved.score == 10f && saved.latestAttemptScore == 5f && saved.signedOffEver, "Project best score/sign-off preserved");
                foreach (var step in saved.latestAttemptStepResults)
                    if (step.hasScore) step.score = step.maxScore * 0.51f;
                Require(MarryReviewFocus.ForProductDesign(saved).StartsWith("None"), "Above-half steps do not need review");

                Fixture(slot, directory, "project_admin_" + (i + 6));
                var admin = (ProductDesignLevelResultEntry)typeof(SuperAdminBadgeGrantService).GetMethod("CreateProductDesignPendingResult", StaticPrivate)
                    .Invoke(null, new object[] { i + 6, 5f });
                ProductDesignResultsPersistence.SaveLatestResult(admin);
                Call(projectTrigger, "LoadLatestResultIntoDialogue");
                Require(Focus(runner, "$productDesignReviewFocus").Contains("no detailed record"), "Admin aggregate project has honest missing-detail fallback");
                log.AppendLine(result.levelName + ": real report step names, latest focus, thresholds, grouping and Admin fallback passed.");
            }

            Fixture(slot, directory, "empty");
            Call(trigger, "LoadConceptStatsIntoDialogue", true);
            Call(conceptTrigger, "LoadLatestResultIntoDialogue");
            Call(projectTrigger, "LoadLatestResultIntoDialogue");
            foreach (string variable in new[] { "$onboardingReviewFocus", "$conceptRoomReviewFocus", "$productDesignReviewFocus" })
                Require(Focus(runner, variable) == string.Empty, "Missing result clears old focus");
            Require(PlayerPrefs.GetString("GameSave.ActiveSlotId", string.Empty) == selected, "Player selected slot unchanged");
            log.AppendLine("PASS: " + checks + " assertions. Compiled Yarn, actual trigger variables and isolated persistence checked.");
            File.WriteAllText(Path.Combine(directory, "verification.txt"), log.ToString());
            return log.ToString();
        }
        finally
        {
            slot.SetValue(null, original);
            EditorSceneManager.ClosePreviewScene(scene);
        }
    }

    private static void CheckYarn(string path, string variable, string line, string node)
    {
        var project = AssetDatabase.LoadAssetAtPath<YarnProject>(path);
        Require(project != null && project.Program.Nodes.ContainsKey(node), "Yarn node compiled: " + node);
        Require(project.InitialValues.ContainsKey(variable), "Review variable compiled: " + variable);
        Require(!string.IsNullOrEmpty(project.baseLocalization.GetLocalizedString(line)), "Review speech line compiled: " + line);
    }

    private static void Complete(TrainingDataLoader loader, string id, bool pass)
    {
        loader.ResetRoomRuntimeState(id);
        foreach (var step in loader.GetRoomTests(id))
            while (loader.GetOrCreateResult(id, step.TaskId).CanAttempt())
                loader.RecordSubmission(id, step.TaskId, pass);
        Require(loader.SaveCompletedRoomResult(id), "Normal concept completion saved");
    }

    private static void Fixture(FieldInfo slot, string root, string name)
    {
        string path = Path.Combine(root, name);
        Directory.CreateDirectory(path);
        slot.SetValue(null, path);
    }

    private static object Call(object target, string method, params object[] args)
    {
        MethodInfo info = target.GetType().GetMethods(InstancePrivate).Single(m => m.Name == method && m.GetParameters().Length == args.Length);
        return info.Invoke(target, args);
    }

    private static void Set(object target, string field, object value)
    {
        target.GetType().GetField(field, InstancePrivate).SetValue(target, value);
    }

    private static string Focus(DialogueRunner runner, string variable)
    {
        Require(runner.VariableStorage.TryGetValue<string>(variable, out var text), "Yarn review variable assigned");
        return text;
    }

    private static void Require(bool condition, string message)
    {
        checks++;
        if (!condition) throw new InvalidOperationException("Marry review regression: " + message);
    }
}
