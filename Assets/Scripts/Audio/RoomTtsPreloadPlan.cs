using System;
using System.Collections.Generic;
using GameBasedLearning.Avatar;
using UnityEngine;
using Yarn.Unity;

[Serializable]
public sealed class RoomTtsPreloadProfile
{
    public string scene;
    public string[] priorityNodes = Array.Empty<string>();
    public string[] nodePrefixes = Array.Empty<string>();
    public string[] additionalNodes = Array.Empty<string>();
    public string[] bakedOpeningNodes = Array.Empty<string>();
    public bool bakeAllFixedLines;
    public string[] playerNameLineIds = Array.Empty<string>();

    public bool Includes(string node)
    {
        if (string.IsNullOrEmpty(node)) return false;
        foreach (string name in priorityNodes) if (node == name) return true;
        foreach (string name in additionalNodes) if (node == name) return true;
        foreach (string prefix in nodePrefixes)
            if (!string.IsNullOrEmpty(prefix) && node.StartsWith(prefix, StringComparison.Ordinal)) return true;
        return false;
    }
}

[Serializable]
public sealed class RoomTtsPreloadSettings
{
    public bool enabled = true;
    [Range(0, 12)] public int openingLineCount = 5;
    [Range(0, 100)] public int bakedRoomLineLimit;
    [Min(2)] public int bakedFrequentMinNodes = 3;
    [Min(0)] public int bakedFrequentLineLimit = 20;
    [Min(0.1f)] public float openingTimeoutSeconds = 60f;
    public float initialDelaySeconds = 1f;
    public float betweenRequestsSeconds = 0.1f;
    public bool logProgress;
    public RoomTtsPreloadProfile[] rooms = Array.Empty<RoomTtsPreloadProfile>();

    public static RoomTtsPreloadSettings Load()
    {
        var asset = Resources.Load<TextAsset>("Audio/RoomTtsPreload");
        return asset == null ? new RoomTtsPreloadSettings() : JsonUtility.FromJson<RoomTtsPreloadSettings>(asset.text);
    }
}

public static class RoomTtsPreloadPlan
{
    public sealed class Line
    {
        public string LineId;
        public string Speaker;
        public string Text;
    }

    public static IEnumerable<Line> FixedLines(YarnProject project, RoomTtsPreloadProfile profile, bool priorityOnly)
    {
        if (project == null) yield break;
        Localization localization = project.GetLocalization("en");
        if (localization == null) yield break;
        var priority = new HashSet<string>(profile.priorityNodes, StringComparer.Ordinal);
        var available = new HashSet<string>(project.NodeNames, StringComparer.Ordinal);
        var nodes = priorityOnly ? profile.priorityNodes : project.NodeNames;
        var ids = new HashSet<string>(StringComparer.Ordinal);
        var parser = new Yarn.Markup.LineParser();
        foreach (string node in nodes)
        {
            if (!available.Contains(node) || !profile.Includes(node) || (!priorityOnly && priority.Contains(node))) continue;
            foreach (string id in project.GetLineIDsForNodes(new[] { node }))
            {
                if (!ids.Add(id)) continue;
                string raw = localization.GetLocalizedString(id);
                // Never speak unresolved substitutions or execute Yarn commands to discover branches.
                if (string.IsNullOrWhiteSpace(raw) || raw.Contains("{") || raw.Contains("[")) continue;
                var line = new LocalizedLine { TextID = id, Text = parser.ParseString(raw, "en") };
                string text = line.TextWithoutCharacterName.Text.Trim();
                if (text.Length > 0) yield return new Line { LineId = id, Speaker = line.CharacterName ?? string.Empty, Text = text };
            }
        }
    }

    public static KokoroVoiceCatalog.Voice VoiceFor(string speaker)
        => KokoroVoiceCatalog.Resolve(string.Equals(speaker, "You", StringComparison.OrdinalIgnoreCase)
            ? PlayerAvatarProfile.SelectedAvatarVoiceName : speaker);

    public static IEnumerable<Line> OpeningLines(YarnProject project, string node, int count)
    {
        if (string.IsNullOrEmpty(node) || count <= 0) yield break;
        var profile = new RoomTtsPreloadProfile { priorityNodes = new[] { node } };
        var keys = new HashSet<string>(StringComparer.Ordinal);
        int emitted = 0;
        foreach (var line in FixedLines(project, profile, true))
        {
            var voice = VoiceFor(line.Speaker);
            if (!keys.Add(KokoroCacheKey.Compute(line.Text, voice.speakerId, voice.speed))) continue;
            yield return line;
            if (++emitted >= count) yield break;
        }
    }

    public static IEnumerable<Line> AssessmentLines(YarnProject project, TrainingRoomData room, int variant)
    {
        if (room?.learningObjectives == null) yield break;
        foreach (var objective in room.learningObjectives)
        {
            if (objective?.tests == null) continue;
            foreach (var step in objective.tests)
            {
                var resolved = TrainingDataLoader.Instance != null
                    ? TrainingDataLoader.Instance.ResolveAssessmentStep(room.roomId, step, variant)
                    : step?.ResolveVariant(variant);
                if (resolved?.NormalizedType == "multiple_choice" && resolved.choiceTask != null)
                {
                    foreach (var line in MultipleChoiceMinigameController.GetRoomPreloadLines(project, resolved.choiceTask, room.roomId))
                        yield return line;
                }
                else
                {
                    foreach (var line in ConceptMiniGameFeedbackPresenter.GetRoomPreloadLines(project, resolved, room.roomId))
                        yield return line;
                }
            }
        }
    }
}
