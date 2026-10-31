using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using UnityEngine;
using UnityEngine.Networking;

[Serializable]
public class RemoteQuizPack
{
    public int schemaVersion;
    public string roomId;
    public string setId;
    public string title;
    public string curriculumVersion;
    public int publishSequence;
    public List<TrainingMiniGameStepData> steps;
}

[Serializable]
public class RemoteQuizRoomVersion
{
    public string roomId;
    public string curriculumVersion;
    public string contentVersion;
    public List<string> compatibleVersions;
    public RemoteQuizCompatibilityContract compatibilityContract;

    public bool AcceptsVersion(string version)
    {
        if (string.IsNullOrEmpty(version)) return false;
        if (version == curriculumVersion) return true;
        // Aliases are exported only after a trusted old contract is proven equivalent.
        return compatibilityContract != null && compatibilityContract.schemaVersion == 1
            && compatibleVersions != null && compatibleVersions.Contains(version);
    }
}

[Serializable]
public class RemoteQuizCompatibilityTask
{
    public string taskId;
    public float pointValue;
    public string coachYarnNode;
}

[Serializable]
public class RemoteQuizCompatibilitySegment
{
    public string teachingNode;
    public List<string> testTaskIds;
}

[Serializable]
public class RemoteQuizCompatibilityObjective
{
    public string objectiveId;
    public List<RemoteQuizCompatibilitySegment> segments;
}

/// <summary>Mirrors export_quiz_curriculum.compatibility_contract without hashing editable prose.</summary>
[Serializable]
public class RemoteQuizCompatibilityContract
{
    public int schemaVersion;
    public string roomId;
    public int compatibilityRevision;
    public List<RemoteQuizCompatibilityTask> tasks;
    public List<RemoteQuizCompatibilityObjective> objectives;

    // JsonUtility can create an empty inline object for an absent old settings field.
    public bool IsAbsent => schemaVersion == 0 && string.IsNullOrEmpty(roomId)
        && compatibilityRevision == 0 && (tasks == null || tasks.Count == 0)
        && (objectives == null || objectives.Count == 0);

    public bool Matches(TrainingRoomData room)
    {
        try { return MatchesCore(room); }
        catch (Exception) { return false; }
    }

    private bool MatchesCore(TrainingRoomData room)
    {
        if (schemaVersion != 1 || room == null || room.roomId != roomId || compatibilityRevision < 1
            || room.compatibilityRevision != compatibilityRevision || tasks == null || objectives == null
            || room.learningObjectives == null || objectives.Count != room.learningObjectives.Count) return false;
        int taskIndex = 0;
        var allTaskIds = new HashSet<string>(StringComparer.Ordinal);
        var taughtTaskIds = new HashSet<string>(StringComparer.Ordinal);
        for (int i = 0; i < objectives.Count; i++)
        {
            var objective = room.learningObjectives[i];
            var expected = objectives[i];
            if (objective == null || expected == null || expected.segments == null
                || (objective.objectiveId ?? "") != (expected.objectiveId ?? "")) return false;
            var objectiveTaskIds = new List<string>();
            foreach (var step in objective.tests ?? new List<TrainingMiniGameStepData>())
            {
                if (step == null || taskIndex >= tasks.Count) return false;
                var task = tasks[taskIndex++];
                if (task == null || string.IsNullOrWhiteSpace(step.TaskId) || !allTaskIds.Add(step.TaskId)
                    || task.taskId != step.TaskId || task.pointValue != step.PointValue || step.PointValue <= 0
                    || float.IsNaN(step.PointValue) || float.IsInfinity(step.PointValue)) return false;
                object payload = RemoteQuizValidation.Payload(step);
                if (payload == null || (task.coachYarnNode ?? "")
                    != (payload.GetType().GetField("coachYarnNode").GetValue(payload) as string ?? "")) return false;
                objectiveTaskIds.Add(step.TaskId);
            }
            var segments = new List<LearningObjectiveSegmentData>();
            if (objective.segments != null && objective.segments.Count > 0)
                segments.AddRange(objective.segments.FindAll(segment => segment != null));
            else
                segments.Add(new LearningObjectiveSegmentData { teachingNode = objective.teachingNode, testTaskIds = objectiveTaskIds });
            if (segments.Count != expected.segments.Count) return false;
            for (int j = 0; j < segments.Count; j++)
            {
                var segment = segments[j];
                var expectedSegment = expected.segments[j];
                var ids = segment.testTaskIds ?? new List<string>();
                if (expectedSegment == null || expectedSegment.testTaskIds == null
                    || (segment.teachingNode ?? "") != (expectedSegment.teachingNode ?? "")
                    || ids.Count != expectedSegment.testTaskIds.Count) return false;
                for (int k = 0; k < ids.Count; k++)
                    if (ids[k] != expectedSegment.testTaskIds[k] || !objectiveTaskIds.Contains(ids[k])
                        || !taughtTaskIds.Add(ids[k])) return false;
            }
        }
        return taskIndex == tasks.Count && allTaskIds.SetEquals(taughtTaskIds);
    }
}

[Serializable]
public class RemoteQuizSettings
{
    public bool enabled;
    public string baseUrl;
    public int timeoutSeconds = 8;
    public string trainingSha256;
    public List<RemoteQuizRoomVersion> rooms;

    public static RemoteQuizSettings Load()
    {
        TextAsset asset = Resources.Load<TextAsset>("Training/RemoteQuizSettings");
        try { return asset == null ? null : JsonUtility.FromJson<RemoteQuizSettings>(asset.text); }
        catch (Exception) { return null; }
    }

    public string VersionFor(string roomId)
    {
        return RoomVersionFor(roomId)?.curriculumVersion;
    }

    public RemoteQuizRoomVersion RoomVersionFor(string roomId)
    {
        return rooms?.Find(r => r != null && r.roomId == roomId);
    }

    public bool MatchesCourse(TrainingRoomData room, string loadedTrainingHash)
    {
        var version = room == null ? null : RoomVersionFor(room.roomId);
        if (version == null || string.IsNullOrEmpty(version.curriculumVersion)) return false;
        var contract = version.compatibilityContract;
        // Old settings keep the previous exact-source guard. New settings compare
        // the actual runtime room so harmless prose edits do not disable downloads.
        return contract == null || contract.IsAbsent
            ? !string.IsNullOrEmpty(trainingSha256) && trainingSha256 == loadedTrainingHash
            : contract.Matches(room);
    }
}

/// <summary>Prefers published complete sets from the first round. This endpoint never invokes AI.</summary>
public static class RemoteQuizClient
{
    public static string TrainingHash(string text)
    {
        using (SHA256 sha = SHA256.Create())
        {
            byte[] bytes = sha.ComputeHash(Encoding.UTF8.GetBytes(text.TrimStart('\uFEFF').Replace("\r\n", "\n")));
            return BitConverter.ToString(bytes).Replace("-", "").ToLowerInvariant();
        }
    }

    public static IEnumerator FetchNext(TrainingRoomData room, string loadedTrainingHash,
        int afterSequence, Action<RemoteQuizPack> receive)
    {
        RemoteQuizSettings settings = RemoteQuizSettings.Load();
        if (TtsModeSettings.OfflineMode
            || settings == null || !settings.enabled || !settings.MatchesCourse(room, loadedTrainingHash)
            || string.IsNullOrEmpty(settings.VersionFor(room.roomId))
            || !Uri.TryCreate(settings.baseUrl, UriKind.Absolute, out Uri server) || server.Scheme != "https")
        {
            receive(null);
            yield break;
        }

        string url = settings.baseUrl.TrimEnd('/') + "/quiz/v1/rooms/" + UnityWebRequest.EscapeURL(room.roomId)
            + "/next?after=" + Math.Max(0, afterSequence)
            + "&curriculumVersion=" + UnityWebRequest.EscapeURL(settings.VersionFor(room.roomId)) + "&schemaVersion=3";
        using (UnityWebRequest request = UnityWebRequest.Get(url))
        {
            request.timeout = Mathf.Clamp(settings.timeoutSeconds, 2, 15);
            request.redirectLimit = 0;
            request.SetRequestHeader("Accept", "application/json");
            yield return request.SendWebRequest();
            RemoteQuizPack pack = null;
            if (request.result == UnityWebRequest.Result.Success && request.responseCode == 200
                && request.downloadedBytes <= 1024 * 1024)
            {
                try
                {
                    var candidate = JsonUtility.FromJson<RemoteQuizPack>(request.downloadHandler.text);
                    if (RemoteQuizValidation.IsValid(candidate, room, settings.VersionFor(room.roomId))
                        && candidate.publishSequence > afterSequence)
                        pack = candidate;
                }
                catch (Exception) { /* A malformed download uses the local variant for this entire round. */ }
            }
            if (pack == null)
                Debug.Log("RemoteQuiz: No compatible new set available; using the local set for this round.");
            receive(pack);
        }
    }
}

/// <summary>Validates saved/downloaded data before any task is presented or scoring is restored.</summary>
public static class RemoteQuizValidation
{
    // UTF-16 units, including spaces/punctuation; the runtime mentor prefix is not part of this field.
    public const int ExplanationMaxLength = 150;
    private static readonly HashSet<string> TextFields = new HashSet<string>
    {
        "instruction", "question", "label", "description", "prompt", "correctFeedback", "wrongFeedback",
        "feedback", "wrongPosFeedback", "missingFeedback", "missingModuleFeedback", "extraModuleFeedback", "portLabel", "explanation"
    };

    public static bool IsValid(RemoteQuizPack pack, TrainingRoomData room, string version)
    {
        try { return IsValidCore(pack, room, version); }
        catch (Exception) { return false; } // Malformed downloads/checkpoints must fail closed.
    }

    public static bool IsValid(RemoteQuizPack pack, TrainingRoomData room, RemoteQuizRoomVersion version)
    {
        return pack != null && version != null && room != null && version.roomId == room.roomId
            && version.AcceptsVersion(pack.curriculumVersion)
            && (version.compatibilityContract == null || version.compatibilityContract.IsAbsent
                || version.compatibilityContract.Matches(room))
            && IsValid(pack, room, pack.curriculumVersion);
    }

    private static bool IsValidCore(RemoteQuizPack pack, TrainingRoomData room, string version)
    {
        if (pack == null || room == null || pack.schemaVersion != 3 || pack.roomId != room.roomId
            || string.IsNullOrWhiteSpace(pack.setId) || pack.setId.Length > 80 || string.IsNullOrEmpty(version)
            || pack.curriculumVersion != version || pack.publishSequence <= 0 || pack.steps == null)
            return false;
        var templates = new List<TrainingMiniGameStepData>();
        foreach (var objective in room.learningObjectives)
            if (objective?.tests != null) templates.AddRange(objective.tests);
        if (templates.Count != pack.steps.Count) return false;
        for (int i = 0; i < templates.Count; i++)
        {
            if (!ValidFlexibleStep(pack.steps[i], templates[i])) return false;
        }
        return true;
    }

    private static bool IsId(string value) => value != null && Regex.IsMatch(value, @"\A[A-Za-z0-9_-]{1,80}\z");

    private static bool Items<T>(List<T> values, int minimum = 2, int maximum = 8) where T : class
        => values != null && values.Count >= minimum && values.Count <= maximum && values.TrueForAll(v => v != null);

    private static bool Unique<T>(List<T> values, Func<T, string> field, bool identifiers = true)
    {
        var seen = new HashSet<string>(identifiers ? StringComparer.Ordinal : StringComparer.OrdinalIgnoreCase);
        foreach (var item in values)
        {
            string value = field(item);
            if (identifiers ? !IsId(value) : string.IsNullOrWhiteSpace(value)) return false;
            if (!seen.Add(identifiers ? value : value.Trim())) return false;
        }
        return true;
    }

    private static bool ValidProse(object value, string fieldName = "")
    {
        if (TextFields.Contains(fieldName))
        {
            string text = value as string ?? "";
            bool required = fieldName == "instruction" || fieldName == "question" || fieldName == "label"
                || fieldName == "prompt" || fieldName == "portLabel" || fieldName == "explanation";
            if (required && string.IsNullOrWhiteSpace(text)) return false;
            if (text.Length > (fieldName == "explanation" ? ExplanationMaxLength : 1500)
                || Regex.IsMatch(text, @"<\s*/?\s*[a-zA-Z][^>]*>")) return false;
            foreach (char c in text) if (c < 32 && c != '\n' && c != '\r' && c != '\t') return false;
            return true;
        }
        if (value == null || value is string || value.GetType().IsValueType) return true;
        if (value is IList list)
        {
            foreach (var item in list) if (item == null || !ValidProse(item)) return false;
            return true;
        }
        foreach (FieldInfo field in value.GetType().GetFields(BindingFlags.Public | BindingFlags.Instance))
            if (!ValidProse(field.GetValue(value), field.Name)) return false;
        return true;
    }

    private static bool ValidFlexibleStep(TrainingMiniGameStepData step, TrainingMiniGameStepData template)
    {
        if (step == null || (step.variants != null && step.variants.Count != 0)
            || step.type != step.NormalizedType || step.TaskId != template.TaskId
            || step.PointValue != template.PointValue || step.PointValue <= 0 || float.IsNaN(step.PointValue)
            || float.IsInfinity(step.PointValue)) return false;
        object data = Payload(step), original = Payload(template);
        if (data == null || original == null || !ValidProse(data)) return false;
        var coach = data.GetType().GetField("coachYarnNode").GetValue(data) as string;
        var originalCoach = original.GetType().GetField("coachYarnNode").GetValue(original) as string;
        if ((coach ?? "") != (originalCoach ?? "")) return false;
        // JsonUtility can materialize empty inactive payloads. Reject only populated ones.
        if (step.type != "multiple_choice" && !string.IsNullOrEmpty(step.choiceTask?.taskId)
            || step.type != "sequence" && !string.IsNullOrEmpty(step.sequenceTask?.taskId)
            || step.type != "hotspot" && !string.IsNullOrEmpty(step.hotspotTask?.taskId)
            || step.type != "assembly" && !string.IsNullOrEmpty(step.assemblyTask?.taskId)) return false;
        switch (step.type)
        {
            case "multiple_choice":
                var choice = step.choiceTask;
                return Items(choice.options, 4, 4) && Unique(choice.options, o => o.optionId)
                    && Unique(choice.options, o => o.label, false) && choice.options.Exists(o => o.optionId == choice.correctOptionId);
            case "sequence":
                var sequence = step.sequenceTask;
                if (!Items(sequence.cards) || !Unique(sequence.cards, c => c.cardId) || !Unique(sequence.cards, c => c.label, false)) return false;
                var positions = new HashSet<int>();
                return sequence.cards.TrueForAll(c => c.correctIndex >= 0 && c.correctIndex < sequence.cards.Count && positions.Add(c.correctIndex));
            case "hotspot":
                var match = step.hotspotTask;
                return Items(match.dataFunctions) && Items(match.systemFunctions)
                    && Unique(match.dataFunctions, f => f.functionId) && Unique(match.dataFunctions, f => f.label, false)
                    && Unique(match.systemFunctions, f => f.functionId) && Unique(match.systemFunctions, f => f.prompt, false)
                    && match.dataFunctions.TrueForAll(f => string.IsNullOrEmpty(f.spritePath))
                    && match.systemFunctions.TrueForAll(f => match.dataFunctions.Exists(d => d.functionId == f.correctDataFunctionId));
            case "assembly": return ValidAssembly(step.assemblyTask);
            default: return false;
        }
    }

    private static bool ValidAssembly(AssemblyTaskData data)
    {
        if (!Items(data.modules) || !Unique(data.modules, m => m.moduleId) || !Unique(data.modules, m => m.label, false)
            || !data.modules.Exists(m => m.isRequired) || !Items(data.requiredEdges, 1, 18) || !Items(data.forbiddenEdges, 0, 18)) return false;
        foreach (var m in data.modules)
            if (!Items(m.outputPorts, 0, 3) || !Items(m.inputPorts, 0, 3)
                || !Unique(m.outputPorts, p => p.portId) || !Unique(m.inputPorts, p => p.portId)) return false;
        var seen = new HashSet<string>();
        foreach (var edges in new[] { data.requiredEdges, data.forbiddenEdges })
        {
            bool required = ReferenceEquals(edges, data.requiredEdges);
            foreach (var edge in edges)
            {
                var from = data.modules.Find(m => m.moduleId == edge.fromModuleId);
                var to = data.modules.Find(m => m.moduleId == edge.toModuleId);
                if (from == null || to == null || from == to
                    || !seen.Add(edge.fromModuleId + "/" + edge.fromPortId + "/" + edge.toModuleId + "/" + edge.toPortId)
                    || (required || !string.IsNullOrEmpty(edge.fromPortId)) && !from.outputPorts.Exists(p => p.portId == edge.fromPortId)
                    || (required || !string.IsNullOrEmpty(edge.toPortId)) && !to.inputPorts.Exists(p => p.portId == edge.toPortId)
                    || required && (!from.isRequired || !to.isRequired)) return false;
            }
        }
        foreach (var required in data.requiredEdges)
            foreach (var forbidden in data.forbiddenEdges)
                if (required.fromModuleId == forbidden.fromModuleId && required.toModuleId == forbidden.toModuleId
                    && (string.IsNullOrEmpty(forbidden.fromPortId) || required.fromPortId == forbidden.fromPortId)
                    && (string.IsNullOrEmpty(forbidden.toPortId) || required.toPortId == forbidden.toPortId)) return false;
        return true;
    }

    internal static object Payload(TrainingMiniGameStepData step)
    {
        switch (step.NormalizedType)
        {
            case "multiple_choice": return step.choiceTask;
            case "hotspot": return step.hotspotTask;
            case "sequence": return step.sequenceTask;
            case "assembly": return step.assemblyTask;
            default: return null;
        }
    }

    private static bool SameStructure(object actual, object expected, string fieldName)
    {
        if (fieldName == "variants") return true;
        // Unity can materialize empty inactive task payloads when deserializing inline serializable classes.
        if (actual == null && expected == null) return true;
        if (TextFields.Contains(fieldName))
        {
            string text = actual as string;
            if (!string.IsNullOrWhiteSpace(expected as string) && string.IsNullOrWhiteSpace(text)) return false;
            if (text == null) return true;
            if (text.Length > 1500 || Regex.IsMatch(text, @"<\s*/?\s*[a-zA-Z][^>]*>")) return false;
            foreach (char c in text) if (c < 32 && c != '\n' && c != '\r' && c != '\t') return false;
            return true;
        }
        if (fieldName == "correctOptionId" || fieldName == "correctDataFunctionId") return actual is string;
        if (fieldName == "correctIndex") return actual is int;
        if (expected is string || actual is string) return (actual as string ?? "") == (expected as string ?? "");
        if (expected == null) return actual == null;
        if (actual == null || actual.GetType() != expected.GetType()) return false;
        if (expected is string || expected.GetType().IsValueType) return actual.Equals(expected);
        if (expected is IList expectedList)
        {
            var actualList = (IList)actual;
            if (actualList.Count != expectedList.Count) return false;
            for (int i = 0; i < expectedList.Count; i++)
                if (!SameStructure(actualList[i], expectedList[i], fieldName)) return false;
            return true;
        }
        foreach (FieldInfo field in expected.GetType().GetFields(BindingFlags.Public | BindingFlags.Instance))
            if (!SameStructure(field.GetValue(actual), field.GetValue(expected), field.Name)) return false;
        return true;
    }
}
