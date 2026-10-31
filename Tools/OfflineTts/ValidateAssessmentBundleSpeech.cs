using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEngine;

// Exports the assessment keys consumed by the priority and budgeted Kokoro bake.
public static class ValidateAssessmentBundleSpeech
{
    private sealed class Target
    {
        public string roomId, taskId;
        public bool question;
    }

    [Serializable] private sealed class SpeechCase
    {
        public string identity, text, speaker, key;
        public int speakerId;
        public float speed;
    }

    public static int ExportRegressionCases()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling)
            throw new InvalidOperationException("Export regression cases in idle Edit Mode.");
        KokoroVoiceCatalog.Reload();
        var cases = BuildCases();
        if (cases.Length < 21) throw new InvalidOperationException("Expected at least 21 regression cases.");
        string output = ExportRoomKokoroPrebake.RegressionCasesPath;
        Directory.CreateDirectory(Path.GetDirectoryName(output));
        // JsonUtility omits arrays of custom types from a dynamically compiled
        // Coplay assembly. Write these scalar audit rows without that restriction.
        string json = "{\n  \"caseCount\": " + cases.Length + ",\n  \"cases\": [\n"
            + string.Join(",\n", cases.Select(item => "    {\"identity\":" + JsonString(item.identity)
                + ",\"key\":" + JsonString(item.key) + ",\"text\":" + JsonString(item.text)
                + ",\"speaker\":" + JsonString(item.speaker) + ",\"speakerId\":" + item.speakerId
                + ",\"speed\":" + item.speed.ToString("R", System.Globalization.CultureInfo.InvariantCulture) + "}"))
            + "\n  ]\n}\n";
        File.WriteAllText(output, json);
        return cases.Length;
    }

    private static string JsonString(string value)
    {
        if (value == null) return "null";
        var result = new System.Text.StringBuilder("\"");
        foreach (char item in value)
        {
            if (item == '"') result.Append("\\\"");
            else if (item == '\\') result.Append("\\\\");
            else if (item < 32) result.Append("\\u").Append(((int)item).ToString("x4"));
            else result.Append(item);
        }
        return result.Append('"').ToString();
    }

    private static SpeechCase[] BuildCases()
    {
        var targets = new[]
        {
            new Target { roomId = "mechatronics", taskId = "choice_mech_requirements_operating_conditions", question = true },
            new Target { roomId = "big_data", taskId = "choice_bigdata_explainability", question = true },
            new Target { roomId = "big_data", taskId = "choice_bigdata_imbalance", question = false }
        };
        var catalog = ConceptAssessmentSpeechCatalog.ReadConfiguredRooms();
        var manifest = JsonUtility.FromJson<ExportRoomKokoroPrebake.Manifest>(File.ReadAllText(ExportRoomKokoroPrebake.ManifestPath));
        var recordings = manifest.entries.ToDictionary(entry => entry.key, StringComparer.Ordinal);
        var cases = new List<SpeechCase>();
        MethodInfo mentorBuilder = Builder("GetMentorName");
        MethodInfo questionBuilder = Builder("BuildQuestionSpeech");
        MethodInfo feedbackBuilder = Builder("GetPassedSpeechFeedback");
        foreach (var target in targets)
        {
            var contexts = catalog.Where(entry => entry.roomId == target.roomId && entry.taskId == target.taskId)
                .GroupBy(entry => entry.scene + "\n" + entry.projectPath + "\n" + entry.dataSource, StringComparer.Ordinal)
                .Select(group => group.First()).ToArray();
            if (contexts.Length == 0) throw new InvalidOperationException("Missing configured regression task: " + target.taskId);
            foreach (var context in contexts)
            {
                // Use a private copy of bundled authored data, never the live loader,
                // saved variant selection, remote packs, or a player's progress.
                var asset = AssetDatabase.LoadAssetAtPath<TextAsset>(context.dataSource);
                if (asset == null) throw new InvalidOperationException("Missing assessment JSON: " + context.dataSource);
                var data = JsonUtility.FromJson<TrainingRoomList>(asset.text);
                var room = data.rooms.Single(item => item.roomId == target.roomId);
                var original = room.learningObjectives.SelectMany(objective => objective.tests)
                    .Single(step => step.TaskId == target.taskId);
                int[] variants = Enumerable.Range(0, TrainingMiniGameStepData.VariantCycleLength)
                    .Concat((original.variants ?? new List<TrainingMiniGameVariantData>())
                        .Where(variant => variant != null && variant.variantIndex > 0).Select(variant => variant.variantIndex))
                    .Distinct().OrderBy(index => index).ToArray();
                var coverage = manifest.rooms.Single(item => item.scene == Path.GetFileNameWithoutExtension(context.scene)
                    && item.project == context.projectPath);
                foreach (int variant in variants)
                {
                    var step = JsonUtility.FromJson<TrainingMiniGameStepData>(JsonUtility.ToJson(original)).ResolveVariant(variant);
                    if (step.choiceTask == null) throw new InvalidOperationException("Regression task is not multiple choice: " + target.taskId);
                    string mentor = (string)mentorBuilder.Invoke(null, new object[] { room.roomId });
                    for (int attempt = 0; attempt < (target.question ? MiniGameResult.MaxAttempts : 1); attempt++)
                    {
                        string speech = target.question
                            ? (string)questionBuilder.Invoke(null, new object[] { step.choiceTask, attempt })
                            : (string)feedbackBuilder.Invoke(null, new object[] { step.choiceTask });
                        string lineId = target.question ? "line:tts_choice_question" : "line:tts_choice_feedback";
                        var line = YarnTtsText.Resolve(context.project, lineId, mentor + ": " + speech);
                        if (line == null || string.IsNullOrWhiteSpace(line.Text))
                            throw new InvalidOperationException("Runtime Yarn substitution failed: " + target.taskId);
                        if (!catalog.Any(entry => entry.scene == context.scene && entry.projectPath == context.projectPath
                            && entry.dataSource == context.dataSource && entry.taskId == target.taskId && entry.variantIndex == variant
                            && entry.line.LineId == lineId && entry.line.Speaker == line.Speaker && entry.line.Text == line.Text))
                            throw new InvalidOperationException("Preload catalog differs from production builder: " + target.taskId + " variant=" + variant);
                        var voice = KokoroVoiceCatalog.Resolve(line.Speaker);
                        string key = KokoroCacheKey.Compute(line.Text, voice.speakerId, voice.speed);
                        if (!recordings.TryGetValue(key, out var recording) || recording.text != line.Text
                            || recording.speakerId != voice.speakerId || recording.speed != voice.speed
                            || coverage.assessmentKeys == null || !coverage.assessmentKeys.Contains(key))
                            throw new InvalidOperationException("Runtime-final speech is absent from room bundle: " + target.taskId + " variant=" + variant);
                        cases.Add(new SpeechCase { identity = target.taskId + " variant=" + variant + " attempt=" + attempt,
                            text = line.Text, speaker = line.Speaker, key = key, speakerId = voice.speakerId, speed = voice.speed });
                    }
                }
            }
        }
        return cases.ToArray();
    }

    private static MethodInfo Builder(string name)
        => typeof(MultipleChoiceMinigameController).GetMethod(name, BindingFlags.Static | BindingFlags.NonPublic)
            ?? throw new MissingMethodException(typeof(MultipleChoiceMinigameController).FullName, name);
}
