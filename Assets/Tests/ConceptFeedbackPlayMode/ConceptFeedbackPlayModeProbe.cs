#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using TMPro;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Yarn.Unity;

/// <summary>Opt-in real-scene Play Mode probe, armed only by the isolated editor launcher.</summary>
public sealed class ConceptFeedbackPlayModeProbe : MonoBehaviour
{
    [Serializable] public sealed class Report
    {
        public string roomId, sourceScene, status, error, saveDirectory;
        public string scope = "Real scene UI and production coroutines; preceding teaching/unrelated tests removed from in-memory fixtures. TTS is intentionally silent. Dialogue history disk persistence is not tested: the disposable absolute slot path is intentionally rejected by its slot-id validator. No results are assigned directly.";
        public List<Scenario> scenarios = new List<Scenario>();
    }
    [Serializable] public sealed class Scenario
    {
        public string name, taskId, type, mode, nextTeaching, status, error, expectedExplanation, expectedFeedback, expectedMentor, expectedSubmission, submissionText;
        public int attempts, feedbackStarts, feedbackCompletes, playerLines, mentorLines;
        public float score, expectedScore;
        public bool panelsHiddenDuringFeedback, nextTeachingAfterFeedback, nextTeachingTextCaptured, transitionObserved, checkpointObserved;
        public string visualStatus;
        public List<string> events = new List<string>();
        public List<string> renderedLines = new List<string>();
        public List<string> screenshots = new List<string>();
        public List<RenderedText> visualEvidence = new List<RenderedText>();
    }
    [Serializable] public sealed class RenderedText
    {
        public string node, speaker, text, objectName, role;
        public float preferredHeight, rectHeight, rectWidth, fontSize;
        public bool isTextOverflowing, screenBoundsValid;
        public float screenLeft, screenBottom, screenRight, screenTop;
        public int screenWidth, screenHeight;
        public List<string> hudOverlapInformation = new List<string>();
        public int characterCount, maxVisibleCharacters;
    }
    [Serializable] private sealed class CasePlan { public List<CaseSelection> cases; }
    [Serializable] private sealed class CaseSelection
    {
        public string roomId, type, taskId, nextTeachingNode, closingNodeAfterFinal;
    }
    private sealed class Candidate
    {
        public LearningObjectiveData objective;
        public TrainingMiniGameStepData step;
        public string nextNode;
    }
    private sealed class Operation { public bool done; public Exception error; }
    private const BindingFlags Private = BindingFlags.Instance | BindingFlags.NonPublic;
    private static readonly Dictionary<string, string[]> ExpectedSubmissionChoices = new Dictionary<string, string[]>
    {
        { "hotspot", new[] { "These are the matches I've chosen.", "I've paired them up like this.", "Here's how I've matched them." } },
        { "sequence", new[] { "This is the order I've chosen.", "I've arranged the steps like this.", "Here's my sequence." } },
        { "assembly", new[] { "Here's my setup.", "I've arranged the components like this.", "This is how I've put it together." } }
    };
    private readonly Dictionary<string, string> lastSubmissionByType = new Dictionary<string, string>();
    private RoomSessionCoordinator coordinator;
    private TrainingDataLoader loader;
    private TrainingRoomData room;
    private DialogueRunner runner;
    private LinePresenter[] linePresenters;
    private Report report;
    private Scenario scenario;
    private string outputDirectory, reportPath, currentNode, lastTextKey, currentSourceScene;
    private float textSince, lastAdvance, capturedAt;
    private bool hurried, capturedCurrentText;
    private IDisposable practice;
    private Coroutine productionCoroutine;
    private ConceptRoomSessionRuntime checkpointRuntime;
    private LearningObjectiveData checkpointObjective;
    public static string Status { get; private set; } = "Not started";

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void AfterSceneLoad()
    {
        if (!ConceptFeedbackPlayModeGuard.IsArmed) return;
        if (FindFirstObjectByType<ConceptFeedbackPlayModeProbe>() != null) return;
        var host = new GameObject("Concept feedback Play Mode probe");
        DontDestroyOnLoad(host);
        host.AddComponent<ConceptFeedbackPlayModeProbe>();
    }

    private IEnumerator Start()
    {
        yield return null;
        float deadline = Time.realtimeSinceStartup + 20f;
        while (!ConceptFeedbackPlayModeGuard.Ready && Time.realtimeSinceStartup < deadline) yield return null;
        var operation = new Operation();
        yield return Pump(RunAllRooms(), operation);
        if (operation.error != null)
        {
            if (report != null) { report.status = "FAILED"; report.error = operation.error.ToString(); WriteReport(); }
            Status = "FAILED: " + operation.error.Message;
            Debug.LogException(operation.error);
        }
        Cleanup();
    }

    private IEnumerator RunAllRooms()
    {
        var sceneNames = new[] { ConceptFeedbackPlayModeGuard.SourceSceneName }
            .Concat(ConceptFeedbackPlayModeGuard.RoomSceneNames.Where(value => value != ConceptFeedbackPlayModeGuard.SourceSceneName));
        var roomStatuses = new List<string>();
        bool first = true;
        foreach (string sceneName in sceneNames)
        {
            yield return CleanupAndWait();
            report = null; scenario = null; reportPath = null;
            coordinator = null; runner = null; checkpointRuntime = null; checkpointObjective = null;
            currentSourceScene = sceneName;
            if (!first)
            {
                EditorSceneManager.LoadSceneInPlayMode(ConceptFeedbackPlayModeGuard.FixturePathFor(sceneName), new LoadSceneParameters(LoadSceneMode.Single));
                ConceptFeedbackPlayModeGuard.QuietSideEffects();
            }
            first = false;
            yield return null;
            yield return null;
            var operation = new Operation();
            yield return Pump(RunAll(), operation);
            if (operation.error != null)
            {
                if (scenario != null) { scenario.status = "FAILED"; scenario.error = operation.error.ToString(); }
                if (report != null) { report.status = "FAILED"; report.error = operation.error.ToString(); WriteReport(); }
                Debug.LogException(operation.error);
            }
            roomStatuses.Add(sceneName + "=" + (operation.error == null ? report.status : "FAILED"));
        }
        yield return CleanupAndWait();
        Status = "Finished all rooms: " + string.Join(", ", roomStatuses);
        Debug.Log(Status);
    }

    private IEnumerator RunAll()
    {
        ConceptFeedbackPlayModeGuard.AssertIsolated();
        coordinator = FindFirstObjectByType<RoomSessionCoordinator>(FindObjectsInactive.Include);
        Require(coordinator != null, "The copied real scene has no RoomSessionCoordinator.");
        Require(!coordinator.enabled, "Launcher must disable automatic coordinator Start before Play Mode.");
        loader = TrainingDataLoader.Instance;
        Require(loader != null && loader.TryGetRoom(coordinator.roomId, out room), "The real local room data was not loaded.");
        runner = coordinator.dialogueRunner;
        Require(runner != null && runner.VariableStorage != null, "The real dialogue runner is unavailable.");
        linePresenters = runner.DialoguePresenters.OfType<LinePresenter>().ToArray();
        Require(linePresenters.Length > 0, "The real scene has no LinePresenter for rendered-text evidence.");
        outputDirectory = Path.GetFullPath(Path.Combine(Application.dataPath, "../Temp/PlayerSubmissionFeedback-20261017/PlayMode"));
        Directory.CreateDirectory(outputDirectory);
        reportPath = Path.Combine(outputDirectory, "playmode-" + room.roomId + ".json");
        report = new Report { roomId = room.roomId, sourceScene = currentSourceScene,
            status = "RUNNING", saveDirectory = ConceptFeedbackPlayModeGuard.SaveDirectory };
        Set(coordinator, "roomData", room);
        Set(coordinator, "activeAssessmentVariantIndex", 0);
        Invoke(coordinator, "RegisterTeachingDialogueSync");
        runner.onNodeStart.AddListener(NodeStarted);
        runner.onNodeComplete.AddListener(NodeCompleted);
        runner.onDialogueComplete.AddListener(DialogueCompleted);
        Invoke(coordinator, "HideAllGameplayPanels");
        if (coordinator.transitionPanel != null) coordinator.transitionPanel.SetActive(false);
        WriteReport();

        foreach (string type in new[] { "hotspot", "sequence", "assembly" })
        {
            Candidate candidate = FindCandidate(type);
            foreach (string mode in new[] { "pass1", "thirdpass", "thirdfail" })
                yield return RunScenario(candidate, mode, false);
            Require(report.scenarios.Where(value => value.type == type).Select(value => value.submissionText).Distinct().Count() == 3,
                "Three consecutive terminal submissions of " + type + " must rotate through all three player lines.");
        }
        // This tenth case uses the full production objective loop and a disposable real
        // session, so checkpoint -> transition -> Continue -> next teaching is automatic.
        yield return RunScenario(FindCandidate("sequence"), "pass1", true);
        report.status = report.scenarios.All(value => value.status == "PASSED") ? "PASSED" : "FAILED";
        WriteReport();
        Status = report.status + ": " + room.roomId + " (" + report.scenarios.Count + " real Play Mode scenarios)";
        Debug.Log(Status + ". Report: " + reportPath);
    }

    private Candidate FindCandidate(string type)
    {
        string planPath = Path.GetFullPath(Path.Combine(Application.dataPath, "../Tools/QuizVerification/concept-feedback-playmode-cases.json"));
        var plan = JsonUtility.FromJson<CasePlan>(File.ReadAllText(planPath));
        var selected = plan.cases.Single(value => value.roomId == room.roomId && value.type == type);
        for (int oi = 0; oi < room.learningObjectives.Count; oi++)
        {
            var objective = room.learningObjectives[oi];
            foreach (var step in objective.tests ?? new List<TrainingMiniGameStepData>())
            {
                if (step == null || step.TaskId != selected.taskId) continue;
                string next = null;
                int si = objective.segments?.FindIndex(segment => segment?.testTaskIds?.Contains(step.TaskId) == true) ?? -1;
                if (si >= 0)
                    next = objective.segments.Skip(si + 1).Select(segment => segment?.teachingNode).FirstOrDefault(node => !string.IsNullOrWhiteSpace(node));
                if (next == null)
                    next = room.learningObjectives.Skip(oi + 1).SelectMany(value => TeachingNodes(value)).FirstOrDefault();
                if (string.IsNullOrWhiteSpace(next)) next = room.closingNode;
                Require(!string.IsNullOrWhiteSpace(next), "The selected task has no actual following teaching or closing node.");
                return new Candidate { objective = objective, step = step, nextNode = next };
            }
        }
        throw new InvalidOperationException("Planned " + type + " task " + selected.taskId + " is absent from " + room.roomId);
    }

    private static IEnumerable<string> TeachingNodes(LearningObjectiveData objective)
    {
        if (objective.segments != null && objective.segments.Count > 0)
            return objective.segments.Select(segment => segment?.teachingNode).Where(node => !string.IsNullOrWhiteSpace(node));
        return string.IsNullOrWhiteSpace(objective.teachingNode) ? Enumerable.Empty<string>() : new[] { objective.teachingNode };
    }

    private IEnumerator RunScenario(Candidate candidate, string mode, bool checkpointCase)
    {
        ConceptFeedbackPlayModeGuard.AssertIsolated();
        scenario = new Scenario { name = checkpointCase ? "submodule_handoff" : candidate.step.NormalizedType + "_" + mode,
            type = candidate.step.NormalizedType, taskId = candidate.step.TaskId, mode = mode,
            nextTeaching = candidate.nextNode, status = "RUNNING", expectedExplanation = Explanation(candidate.step) };
        report.scenarios.Add(scenario);
        currentNode = lastTextKey = null;
        checkpointObjective = null;
        lastAdvance = 0f;
        WriteReport();
        var single = new LearningObjectiveData
        {
            objectiveId = candidate.objective.objectiveId, title = candidate.objective.title,
            transitionText = candidate.objective.transitionText,
            tests = new List<TrainingMiniGameStepData> { candidate.step },
            segments = new List<LearningObjectiveSegmentData>
            {
                new LearningObjectiveSegmentData { segmentId = "probe_test", testTaskIds = new List<string> { candidate.step.TaskId } }
            }
        };
        IEnumerator production;
        if (checkpointCase)
        {
            var fixture = new TrainingRoomData { roomId = room.roomId, conceptName = room.conceptName,
                learningObjectives = new List<LearningObjectiveData> { single,
                    new LearningObjectiveData { objectiveId = "probe_next_teaching", title = "Following teaching", teachingNode = candidate.nextNode } } };
            checkpointRuntime = coordinator.GetComponent<ConceptRoomSessionRuntime>();
            if (checkpointRuntime == null) checkpointRuntime = coordinator.gameObject.AddComponent<ConceptRoomSessionRuntime>();
            checkpointRuntime.Configure(room.roomId, fixture, runner, "probe-results.json", "probe-sessions.json");
            checkpointRuntime.BeginOrResume(0);
            checkpointObjective = single;
            Set(coordinator, "sessionRuntime", checkpointRuntime);
            Set(coordinator, "roomData", fixture);
            production = (IEnumerator)Invoke(coordinator, "RunObjectiveBasedRoom");
        }
        else
        {
            practice = loader.BeginTargetedPractice(room.roomId);
            Set(coordinator, "sessionRuntime", null);
            single.segments.Add(new LearningObjectiveSegmentData { segmentId = "probe_next_teaching", teachingNode = candidate.nextNode });
            production = (IEnumerator)Invoke(coordinator, "RunObjectiveSegments", single, 0);
        }
        var operation = new Operation();
        productionCoroutine = StartCoroutine(Pump(production, operation));
        float deadline = Time.realtimeSinceStartup + 90f;
        MonoBehaviour controller = Controller(scenario.type);
        while (!controller.gameObject.activeInHierarchy && !operation.done && Time.realtimeSinceStartup < deadline) yield return null;
        Require(!operation.done, "Production coroutine completed before showing the selected mini-game.");
        int submissions = mode == "pass1" ? 1 : 3;
        for (int attempt = 1; attempt <= submissions; attempt++)
        {
            bool correct = mode == "pass1" || mode == "thirdpass" && attempt == 3;
            scenario.events.Add(ActualSubmissionHelpers.Submit(controller, correct));
            yield return null;
            if (!correct && attempt < 3)
            {
                Require(scenario.feedbackStarts == 0 && scenario.playerLines == 0 && scenario.mentorLines == 0 && !runner.IsDialogueRunning,
                    "A retry unexpectedly started player submission dialogue or terminal mentor feedback.");
                Require(controller.gameObject.activeInHierarchy, "A retry unexpectedly hid the game panel.");
            }
        }
        MiniGameResult result = loader.GetOrCreateResult(room.roomId, candidate.step.TaskId);
        if (candidate.nextNode == room.closingNode) Invoke(coordinator, "ApplyClosingDialogueVariables");
        scenario.attempts = result.attempts;
        scenario.score = loader.GetConceptScore(room.roomId);
        scenario.expectedScore = mode == "thirdfail" ? 0f : candidate.step.PointValue * (mode == "thirdpass" ? 0.5f : 1f);
        Require(result.attempts == submissions, "Attempt total is wrong.");
        Require(result.state == (mode == "thirdfail" ? MiniGameState.FailedLocked : MiniGameState.Passed), "Terminal state is wrong.");
        Require(mode == "thirdfail" || Mathf.Approximately(result.ScoreForCurrentPass(), scenario.expectedScore),
            "Recorded pass score differs from full/half-point rules.");
        Require(Mathf.Approximately(scenario.score, scenario.expectedScore), "Score changed outside normal submission rules.");
        Require(ConceptMiniGameFeedbackPresenter.TryBuild(candidate.step, room.roomId, result, 0, out var expectedFeedback),
            "The real terminal submission did not produce combined feedback.");
        scenario.expectedMentor = room.roomId == "iot" ? "Emily" : room.roomId == "cps" ? "Jim" : room.roomId == "big_data" ? "Chris" : "Mike";
        Require(expectedFeedback.MentorName == scenario.expectedMentor, "Feedback chose the wrong room mentor.");
        scenario.expectedFeedback = expectedFeedback.Line.Substring(expectedFeedback.MentorName.Length + 2);
        while (!operation.done && Time.realtimeSinceStartup < deadline)
        {
            if (operation.error != null) throw operation.error;
            PollRenderedDialogue();
            if (checkpointCase && coordinator.transitionPanel != null && coordinator.transitionPanel.activeInHierarchy)
            {
                Require(scenario.feedbackCompletes == 1, "Transition appeared before feedback completed.");
                Require(checkpointRuntime.IsObjectiveCheckpointComplete(single), "Transition appeared before the production checkpoint.");
                scenario.transitionObserved = true;
                scenario.checkpointObserved = true;
                scenario.events.Add("production checkpoint -> transition -> real Continue button");
                coordinator.continueButton.onClick.Invoke();
            }
            yield return null;
        }
        Require(operation.done, "Scenario timed out during dialogue or handoff.");
        if (operation.error != null) throw operation.error;
        Require(scenario.feedbackStarts == 1 && scenario.feedbackCompletes == 1, "Feedback must start and finish exactly once.");
        Require(scenario.panelsHiddenDuringFeedback, "A gameplay panel overlapped mentor feedback.");
        var terminalLines = scenario.visualEvidence.Where(value => value.node == ConceptMiniGameFeedbackPresenter.NodeName).ToList();
        Require(terminalLines.Count == 2 && scenario.playerLines == 1 && scenario.mentorLines == 1,
            "Terminal feedback must render exactly one player line followed by exactly one combined mentor line.");
        Require(terminalLines[0].role == "player-submission" && terminalLines[0].speaker == "You"
            && terminalLines[0].text == scenario.expectedSubmission && ExpectedSubmissionChoices[scenario.type].Contains(terminalLines[0].text),
            "The first rendered terminal line must be the selected natural player submission, spoken by You.");
        scenario.submissionText = terminalLines[0].text;
        Require(!lastSubmissionByType.TryGetValue(scenario.type, out string previousSubmission) || previousSubmission != scenario.submissionText,
            "Consecutive questions of the same type repeated the player submission line.");
        lastSubmissionByType[scenario.type] = scenario.submissionText;
        Require(terminalLines[1].role == "mentor-feedback" && terminalLines[1].text == scenario.expectedFeedback
            && terminalLines[1].speaker == scenario.expectedMentor
            && terminalLines[1].text.EndsWith(scenario.expectedExplanation, StringComparison.Ordinal),
            "The rendered mentor line must contain its outcome opening followed by the complete question explanation.");
        string[] openings = mode == "thirdfail"
            ? new[] { "Not quite.", "Not quite yet.", "Here's how it works:" }
            : new[] { "Correct!", "Good!", "Exactly!", "That's right." };
        Require(openings.Any(opening => terminalLines[1].text == opening + " " + scenario.expectedExplanation),
            "The rendered opening must match the terminal result and lead straight into the explanation.");
        int feedbackIndex = scenario.renderedLines.FindIndex(line => line.StartsWith(ConceptMiniGameFeedbackPresenter.NodeName + "|", StringComparison.Ordinal));
        Require(feedbackIndex >= 0 && feedbackIndex + 2 < scenario.renderedLines.Count
            && scenario.renderedLines[feedbackIndex + 1].StartsWith(ConceptMiniGameFeedbackPresenter.NodeName + "|", StringComparison.Ordinal)
            && scenario.renderedLines[feedbackIndex + 2].StartsWith(scenario.nextTeaching + "|", StringComparison.Ordinal),
            "The dialogue order must be player submission, combined mentor feedback, then the original following teaching node.");
        Require(scenario.nextTeachingAfterFeedback && scenario.nextTeachingTextCaptured,
            "The production loop did not visibly render the following teaching node after feedback.");
        if (checkpointCase) Require(scenario.transitionObserved && scenario.checkpointObserved, "Submodule checkpoint/transition was not observed.");
        Require(result.attempts == submissions && result.state == (mode == "thirdfail" ? MiniGameState.FailedLocked : MiniGameState.Passed),
            "Player speech, mentor feedback or following teaching changed the recorded attempts/state.");
        Require(Mathf.Approximately(loader.GetConceptScore(room.roomId), scenario.expectedScore), "Teaching or feedback changed the score.");
        bool overflow = terminalLines.Any(value => value.isTextOverflowing);
        bool outOfBounds = terminalLines.Any(value => !value.screenBoundsValid);
        scenario.visualStatus = overflow ? "FAILED_OVERFLOW" : outOfBounds ? "FAILED_SCREEN_BOUNDS" : "PASSED";
        scenario.status = overflow || outOfBounds ? "FAILED_VISUAL" : "PASSED";
        if (overflow || outOfBounds) scenario.error = "Rendered player/mentor dialogue overflowed its TMP rectangle or screen; see visualEvidence and screenshots. HUD overlap is recorded for information only.";
        WriteReport();
        practice?.Dispose();
        practice = null;
        productionCoroutine = null;
        Invoke(coordinator, "HideAllGameplayPanels");
        Invoke(coordinator, "EndOpeningTeaching");
        yield return null;
    }

    private void PollRenderedDialogue()
    {
        if (!runner.IsDialogueRunning) return;
        TMP_Text text = null;
        string speaker = null;
        if (coordinator.teachingPlayer != null)
        {
            var mirror = (TMP_Text)typeof(ConceptTeachingPlayer).GetField("fullScreenMentorText", Private).GetValue(coordinator.teachingPlayer);
            if (Visible(mirror))
            {
                text = mirror;
                var name = (TMP_Text)typeof(ConceptTeachingPlayer).GetField("fullScreenSpeakerNameText", Private).GetValue(coordinator.teachingPlayer);
                speaker = name == null ? null : name.text;
            }
        }
        if (text == null)
        {
            var presenter = linePresenters.FirstOrDefault(value => value != null && Visible(value.lineText));
            if (presenter == null) return;
            text = presenter.lineText;
            speaker = presenter.characterNameText == null ? null : presenter.characterNameText.text;
        }
        if (string.IsNullOrWhiteSpace(text.text)) return;
        text.ForceMeshUpdate();
        string key = currentNode + "|" + speaker + "|" + text.text;
        if (key != lastTextKey)
        {
            lastTextKey = key; textSince = Time.realtimeSinceStartup; hurried = false; capturedCurrentText = false;
        }
        if (!hurried && text.textInfo.characterCount > text.maxVisibleCharacters)
        {
            hurried = true;
            EnterToAdvanceDialogue.AdvanceCurrentDialogue();
            return;
        }
        if (Time.realtimeSinceStartup - textSince < 0.25f) return;
        // TMP.text contains the full source during typewriter playback; capture only
        // after the actual visible-character limit reaches the end of that source.
        if (text.maxVisibleCharacters < text.textInfo.characterCount) return;
        if (!capturedCurrentText)
        {
            capturedCurrentText = true;
            capturedAt = Time.realtimeSinceStartup;
            scenario.renderedLines.Add(key);
            text.ForceMeshUpdate();
            bool terminal = currentNode == ConceptMiniGameFeedbackPresenter.NodeName;
            bool next = currentNode == scenario.nextTeaching;
            string role = !terminal ? "following-teaching" : speaker == "You" ? "player-submission"
                : speaker == scenario.expectedMentor ? "mentor-feedback" : "unexpected-terminal";
            if (role == "player-submission") scenario.playerLines++;
            if (role == "mentor-feedback") scenario.mentorLines++;
            scenario.events.Add("rendered " + role + ": " + speaker + " | " + text.text);
            scenario.visualEvidence.Add(CaptureRenderedText(text, speaker, role));
            if (terminal)
            {
                Require(!Active(coordinator.hotspotPanel) && !Active(coordinator.sequencePanel)
                    && !Active(coordinator.assemblyPanel) && !Active(coordinator.choicePanel),
                    "A gameplay panel reopened while the player or mentor was speaking.");
                Require(scenario.feedbackCompletes == 0, "Feedback completed while its dialogue was still being displayed.");
                if (checkpointObjective != null)
                    Require(!checkpointRuntime.IsObjectiveCheckpointComplete(checkpointObjective), "Checkpoint advanced before player and mentor dialogue finished.");
                Require(Mathf.Approximately(loader.GetConceptScore(room.roomId), scenario.expectedScore), "Player or mentor speech changed the score.");
            }
            if (next && scenario.feedbackCompletes == 1) scenario.nextTeachingTextCaptured = true;
            if (terminal || (next && !scenario.screenshots.Any(path => path.Contains("next-teaching"))))
            {
                string suffix = terminal ? role : "next-teaching";
                string path = Path.Combine(outputDirectory, room.roomId + "-" + scenario.name + "-" + suffix + ".png");
                ScreenCapture.CaptureScreenshot(path);
                scenario.screenshots.Add(path);
            }
            WriteReport();
            // CaptureScreenshot completes at end of frame; keep the current line visible.
            return;
        }
        if (Time.realtimeSinceStartup - capturedAt >= 0.12f && Time.realtimeSinceStartup - lastAdvance >= 0.35f)
        {
            lastAdvance = Time.realtimeSinceStartup;
            EnterToAdvanceDialogue.AdvanceCurrentDialogueImmediately();
        }
    }

    private RenderedText CaptureRenderedText(TMP_Text text, string speaker, string role)
    {
        Rect bounds = ScreenBounds(text.rectTransform);
        var evidence = new RenderedText { node = currentNode, speaker = speaker, text = text.text, role = role,
            objectName = text.gameObject.name, preferredHeight = text.preferredHeight, rectHeight = text.rectTransform.rect.height,
            rectWidth = text.rectTransform.rect.width, fontSize = text.fontSize, isTextOverflowing = text.isTextOverflowing,
            characterCount = text.textInfo.characterCount, maxVisibleCharacters = text.maxVisibleCharacters,
            screenLeft = bounds.xMin, screenBottom = bounds.yMin, screenRight = bounds.xMax, screenTop = bounds.yMax,
            screenWidth = Screen.width, screenHeight = Screen.height,
            screenBoundsValid = Screen.width > 0 && Screen.height > 0 && bounds.width > 0f && bounds.height > 0f
                && bounds.xMin >= -1f && bounds.yMin >= -1f && bounds.xMax <= Screen.width + 1f && bounds.yMax <= Screen.height + 1f };
        // This task deliberately preserves the manually hideable HUD. Record overlaps
        // for review without moving it, hiding it or treating them as new failures.
        foreach (var hud in FindObjectsByType<ConceptRoomStatusHudView>(FindObjectsInactive.Exclude, FindObjectsSortMode.None))
            foreach (var graphic in hud.GetComponentsInChildren<Graphic>())
                if (graphic.color.a > 0.01f && VisibleObject(graphic.gameObject) && bounds.Overlaps(ScreenBounds(graphic.rectTransform)))
                    evidence.hudOverlapInformation.Add(graphic.gameObject.name);
        evidence.hudOverlapInformation = evidence.hudOverlapInformation.Distinct().ToList();
        return evidence;
    }

    private static Rect ScreenBounds(RectTransform transform)
    {
        var corners = new Vector3[4];
        transform.GetWorldCorners(corners);
        var canvas = transform.GetComponentInParent<Canvas>()?.rootCanvas;
        Camera camera = canvas == null || canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera;
        var points = corners.Select(corner => RectTransformUtility.WorldToScreenPoint(camera, corner)).ToArray();
        return Rect.MinMaxRect(points.Min(point => point.x), points.Min(point => point.y),
            points.Max(point => point.x), points.Max(point => point.y));
    }

    private static bool Visible(TMP_Text text)
    {
        return text != null && VisibleObject(text.gameObject);
    }

    private static bool VisibleObject(GameObject value)
    {
        if (value == null || !value.activeInHierarchy) return false;
        foreach (var group in value.GetComponentsInParent<CanvasGroup>())
        {
            if (group.alpha < 0.5f) return false;
            if (group.ignoreParentGroups) break;
        }
        return true;
    }

    private void NodeStarted(string node)
    {
        currentNode = node;
        lastTextKey = null;
        if (scenario == null) return;
        scenario.events.Add("node start: " + node);
        if (node == ConceptMiniGameFeedbackPresenter.NodeName)
        {
            scenario.feedbackStarts++;
            Require(runner.VariableStorage.TryGetValue<string>(ConceptMiniGameFeedbackPresenter.SubmissionVariable, out string submission)
                && !string.IsNullOrWhiteSpace(submission), "Player submission variable was not prepared before the feedback node.");
            scenario.expectedSubmission = submission;
            scenario.panelsHiddenDuringFeedback = !Active(coordinator.hotspotPanel) && !Active(coordinator.sequencePanel)
                && !Active(coordinator.assemblyPanel) && !Active(coordinator.choicePanel);
            if (checkpointObjective != null)
                Require(!checkpointRuntime.IsObjectiveCheckpointComplete(checkpointObjective), "Checkpoint advanced before feedback playback.");
        }
        if (node == scenario.nextTeaching)
            scenario.nextTeachingAfterFeedback = scenario.feedbackCompletes == 1;
    }
    private void NodeCompleted(string node) { scenario?.events.Add("node complete: " + node); }
    private void DialogueCompleted()
    {
        scenario?.events.Add("dialogue complete: " + currentNode);
        if (scenario != null && currentNode == ConceptMiniGameFeedbackPresenter.NodeName) scenario.feedbackCompletes++;
    }
    private MonoBehaviour Controller(string type) => type == "hotspot" ? coordinator.hotspotController
        : type == "sequence" ? coordinator.sequenceController : coordinator.assemblyController;
    private static string Explanation(TrainingMiniGameStepData step) => (step.NormalizedType == "hotspot" ? step.hotspotTask.explanation
        : step.NormalizedType == "sequence" ? step.sequenceTask.explanation : step.assemblyTask.explanation).Trim();
    private static bool Active(GameObject value) => value != null && value.activeInHierarchy;
    private static void Require(bool condition, string message) { if (!condition) throw new InvalidOperationException(message); }
    private static object Invoke(object target, string method, params object[] args) => target.GetType().GetMethod(method, Private).Invoke(target, args);
    private static void Set(object target, string field, object value) => target.GetType().GetField(field, Private).SetValue(target, value);

    private void WriteReport()
    {
        ConceptFeedbackPlayModeGuard.AssertIsolated();
        if (reportPath == null) return;
        Status = report.status + ": " + report.roomId + (scenario == null ? "" : "/" + scenario.name);
        File.WriteAllText(reportPath, JsonUtility.ToJson(report, true));
    }
    private static IEnumerator Pump(IEnumerator root, Operation state)
    {
        var stack = new Stack<IEnumerator>();
        stack.Push(root);
        try
        {
            while (stack.Count > 0)
            {
                IEnumerator iterator = stack.Peek();
                bool more = false;
                object current = null;
                try { more = iterator.MoveNext(); if (more) current = iterator.Current; }
                catch (Exception error) { state.error = error; break; }
                if (!more) { stack.Pop(); (iterator as IDisposable)?.Dispose(); continue; }
                if (current is IEnumerator nested) stack.Push(nested);
                else yield return current;
            }
        }
        finally
        {
            while (stack.Count > 0) (stack.Pop() as IDisposable)?.Dispose();
            state.done = true;
        }
    }
    private void Cleanup()
    {
        if (runner != null)
        {
            runner.onNodeStart.RemoveListener(NodeStarted);
            runner.onNodeComplete.RemoveListener(NodeCompleted);
            runner.onDialogueComplete.RemoveListener(DialogueCompleted);
            if (runner.IsDialogueRunning) runner.Stop();
        }
        if (productionCoroutine != null) StopCoroutine(productionCoroutine);
        productionCoroutine = null;
        if (coordinator != null) coordinator.StopAllCoroutines();
        practice?.Dispose();
        practice = null;
    }

    private IEnumerator CleanupAndWait()
    {
        // Stop the production waiters before cancellation invokes dialogue-complete
        // callbacks, so an old room cannot resume while the next scene is loading.
        if (productionCoroutine != null) StopCoroutine(productionCoroutine);
        productionCoroutine = null;
        if (coordinator != null) coordinator.StopAllCoroutines();
        if (runner != null)
        {
            runner.onNodeStart.RemoveListener(NodeStarted);
            runner.onNodeComplete.RemoveListener(NodeCompleted);
            runner.onDialogueComplete.RemoveListener(DialogueCompleted);
            var dialogueTask = runner.DialogueTask;
            if (runner.IsDialogueRunning)
            {
                var stopTask = runner.Stop();
                float deadline = Time.realtimeSinceStartup + 10f;
                while ((!stopTask.IsCompleted() || !dialogueTask.IsCompleted()) && Time.realtimeSinceStartup < deadline)
                    yield return null;
                Require(stopTask.IsCompleted() && dialogueTask.IsCompleted(), "Previous dialogue cancellation did not finish before scene handoff.");
            }
            else
            {
                float deadline = Time.realtimeSinceStartup + 10f;
                while (!dialogueTask.IsCompleted() && Time.realtimeSinceStartup < deadline) yield return null;
                Require(dialogueTask.IsCompleted(), "Previous dialogue presenters did not finish before scene handoff.");
            }
        }
        practice?.Dispose();
        practice = null;
        if (coordinator != null) Invoke(coordinator, "EndOpeningTeaching");
        yield return null;
    }
    private void OnDestroy() => Cleanup();
}
#endif
