using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Yarn.Unity;

// Read authored scene bindings and detached bundled data. Exporting must never consult
// TrainingDataLoader.Instance, persistent overrides, question packs, or player progress.
public static class ConceptAssessmentSpeechCatalog
{
    private static readonly HashSet<string> Scenes = new HashSet<string>(StringComparer.Ordinal)
    {
        "RoomMechantronics", "RoomIoT", "RoomCPS", "RoomBigData"
    };

    public sealed class Entry
    {
        public YarnProject project;
        public string scene, projectPath, dataSource, roomId, objectiveId, taskId;
        public int variantIndex;
        public RoomTtsPreloadPlan.Line line;
    }

    private static Entry[] ReadConceptRoom(Scene scene, string scenePath)
    {
        var roots = scene.GetRootGameObjects();
        var coordinators = roots.SelectMany(root => root.GetComponentsInChildren<RoomSessionCoordinator>(true)).ToArray();
        if (coordinators.Length == 0 && !Scenes.Contains(Path.GetFileNameWithoutExtension(scenePath))) return Array.Empty<Entry>();
        var loaders = roots.SelectMany(root => root.GetComponentsInChildren<TrainingDataLoader>(true)).ToArray();
        if (coordinators.Length != 1 || loaders.Length != 1)
            throw new InvalidOperationException("Expected one assessment coordinator and training data loader: " + scenePath);
        var coordinator = coordinators[0];
        YarnProject project = coordinator.dialogueRunner?.YarnProject;
        if (project == null || string.IsNullOrWhiteSpace(coordinator.roomId))
            throw new InvalidOperationException("Missing assessment room/Yarn binding: " + scenePath);
        string resourcePath = loaders[0].jsonResourcePath;
        TextAsset data = string.IsNullOrWhiteSpace(resourcePath) ? null : Resources.Load<TextAsset>(resourcePath);
        if (data == null)
            throw new InvalidOperationException("Missing bundled assessment data: " + scenePath + ": " + resourcePath);
        string dataSource = AssetDatabase.GetAssetPath(data);
        TrainingRoomList training = JsonUtility.FromJson<TrainingRoomList>(data.text);
        var matchingRooms = training?.rooms?.Where(room => room != null && room.roomId == coordinator.roomId).ToArray();
        if (matchingRooms == null || matchingRooms.Length != 1)
            throw new InvalidOperationException("Expected one bundled assessment room: " + dataSource + ": " + coordinator.roomId);
        TrainingRoomData roomData = matchingRooms[0];
        if (roomData.learningObjectives == null || roomData.learningObjectives.Count == 0)
            throw new InvalidOperationException("Missing assessment objectives: " + scenePath);

        var entries = new List<Entry>();
        foreach (var objective in roomData.learningObjectives)
        {
            if (objective == null || objective.tests == null)
                throw new InvalidOperationException("Missing assessment objective/tests: " + scenePath);
            foreach (var baseStep in objective.tests)
            {
                if (baseStep == null || string.IsNullOrWhiteSpace(baseStep.TaskId))
                    throw new InvalidOperationException("Missing assessment task ID: " + scenePath + ": " + objective.objectiveId);
                var variants = Enumerable.Range(0, TrainingMiniGameStepData.VariantCycleLength)
                    .Concat((baseStep.variants ?? new List<TrainingMiniGameVariantData>())
                        .Where(variant => variant != null && variant.variantIndex > 0).Select(variant => variant.variantIndex))
                    .Distinct().OrderBy(index => index);
                foreach (int variantIndex in variants)
                {
                    // ResolveVariant applies base task identity to variant task objects. Clone each
                    // input so this export cannot mutate another variant or runtime-owned room data.
                    var step = JsonUtility.FromJson<TrainingMiniGameStepData>(JsonUtility.ToJson(baseStep))
                        .ResolveVariant(variantIndex);
                    string context = scenePath + ": " + baseStep.TaskId + ": variant " + variantIndex;
                    IEnumerable<RoomTtsPreloadPlan.Line> candidates;
                    if (step.NormalizedType == "multiple_choice")
                        candidates = MultipleChoiceMinigameController.GetRoomPreloadLines(project, step.choiceTask, roomData.roomId);
                    else if (ConceptMiniGameFeedbackPresenter.Supports(step))
                        candidates = ConceptMiniGameFeedbackPresenter.GetRoomPreloadLines(project, step, roomData.roomId);
                    else
                        throw new InvalidOperationException("Unsupported assessment speech task: " + context);
                    var lines = candidates.ToArray();
                    if (lines.Length == 0)
                        throw new InvalidOperationException("Missing assessment speech data: " + context);
                    foreach (var line in lines)
                    {
                        if (line == null || string.IsNullOrWhiteSpace(line.LineId) || string.IsNullOrWhiteSpace(line.Text)
                            || line.Text.Contains("{"))
                            throw new InvalidOperationException("Unresolved assessment speech template: " + context);
                        entries.Add(new Entry { project = project, projectPath = AssetDatabase.GetAssetPath(project),
                            scene = scenePath, dataSource = dataSource, roomId = roomData.roomId,
                            objectiveId = objective.objectiveId, taskId = step.TaskId, variantIndex = variantIndex, line = line });
                    }
                }
            }
        }
        if (entries.Count == 0) throw new InvalidOperationException("No assessment speech found: " + scenePath);
        return entries.ToArray();
    }

    private static IEnumerable<Entry> ReadOnboarding(YarnJsonLoader loader, string scenePath)
    {
        var project = loader.dialogueRunner?.YarnProject;
        var asset = Resources.Load<TextAsset>(loader.jsonResourcePath);
        if (project == null || asset == null)
            throw new InvalidOperationException("Missing onboarding Yarn project or bundled question bank: " + scenePath);
        var questions = JsonUtility.FromJson<YarnQuestionList>(asset.text)?.questions;
        if (questions == null || questions.Count == 0)
            throw new InvalidOperationException("Empty onboarding question bank: " + loader.jsonResourcePath);
        string dataSource = AssetDatabase.GetAssetPath(asset);
        string projectPath = AssetDatabase.GetAssetPath(project);
        foreach (var question in questions)
        {
            if (question == null || string.IsNullOrWhiteSpace(question.questionText))
                throw new InvalidOperationException("Missing onboarding question text: " + dataSource);
            bool foundQuestion = false;
            foreach (var line in YarnJsonLoader.GetQuestionPreloadLines(project, question))
            {
                // An optional empty feedback field has no spoken line.
                if (line == null) continue;
                foundQuestion |= line.LineId == "line:tts_onboarding_question";
                yield return new Entry { project = project, projectPath = projectPath, dataSource = dataSource,
                    scene = scenePath, roomId = Path.GetFileNameWithoutExtension(scenePath), objectiveId = question.concept,
                    taskId = question.id.ToString(System.Globalization.CultureInfo.InvariantCulture), line = line };
            }
            if (!foundQuestion) throw new InvalidOperationException("Unresolved onboarding question " + question.id + ": " + dataSource);
        }
    }

    public static Entry[] ReadScene(Scene scene, string scenePath)
    {
        var onboarding = scene.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<YarnJsonLoader>(true))
            .SelectMany(loader => ReadOnboarding(loader, scenePath));
        return ReadConceptRoom(scene, scenePath).Concat(onboarding).ToArray();
    }

    public static Entry[] ReadScene(string scenePath)
    {
        var scene = EditorSceneManager.OpenPreviewScene(scenePath);
        try { return ReadScene(scene, scenePath); }
        finally { EditorSceneManager.ClosePreviewScene(scene); }
    }

    public static Entry[] ReadLocalQuestions()
    {
        // Question banks belong to their saved scenes, independently of room-opening limits.
        return AssetDatabase.FindAssets("t:Scene", new[] { "Assets/Scenes" }).Select(AssetDatabase.GUIDToAssetPath)
            .OrderBy(path => path, StringComparer.Ordinal).SelectMany(ReadScene).ToArray();
    }
}
