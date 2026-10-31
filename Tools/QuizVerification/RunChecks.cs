// Copied into an isolated minimal Unity project by prepare_checks.py. Never operates on player saves.
using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

public static class TtsModeSettings { public static bool OfflineMode = false; }
public static class GameSaveService { public static void SaveCurrentGame() { } }
public static class TrainingReviewFlow { public static bool IsAnyPracticeActive => false; }
public static class TrainingRoomVisitReset { public static bool IsRestoring => false; }
public class GameManager
{
    public static GameManager Instance => null;
    public void ApplyConceptRoomResults(ConceptRoomResultsSnapshot snapshot) { }
}
public static class LearningPrerequisiteGuard
{
    public static bool HasBadgeOrLocalResult(int badge) => false;
    public static bool TryGetSavedOfficialScore(int badge, out float score) { score = 0; return false; }
}
public static class SaveSlotManager
{
    private static readonly string CheckId = Guid.NewGuid().ToString("N");
    public static string GetActiveSlotFilePath(string file)
    {
        string dir = Path.Combine(Application.dataPath, "../TestSaves/" + CheckId);
        Directory.CreateDirectory(dir);
        return Path.Combine(dir, file);
    }
}

public static class RunChecks
{
    [Serializable] public class Catalog { public List<RemoteQuizPack> rooms; }
    private static int assertions;
    private static void Check(bool condition, string message)
    {
        assertions++;
        if (!condition) throw new Exception(message);
    }
    private static RemoteQuizPack Clone(RemoteQuizPack pack) => JsonUtility.FromJson<RemoteQuizPack>(JsonUtility.ToJson(pack));
    public static void Run()
    {
        try
        {
            var rooms = JsonUtility.FromJson<TrainingRoomList>(Resources.Load<TextAsset>("Training/training").text);
            var catalog = JsonUtility.FromJson<Catalog>(File.ReadAllText(Path.Combine(Application.dataPath, "../quiz_curriculum.json")));
            var settings = RemoteQuizSettings.Load();
            Check(settings.trainingSha256 == RemoteQuizClient.TrainingHash(Resources.Load<TextAsset>("Training/training").text), "Exported training hash differs in Unity");
            foreach (var room in rooms.rooms)
            {
                CheckCompatibilityGuard(room, settings);
                Check(ConceptRoomResultsPersistence.GetRoomCompletionCount(room.roomId) == 0, "Cloud-first check needs a fresh save");
                CheckCloudRequest(room, settings, 0);
                var pack = catalog.rooms.Find(p => p.roomId == room.roomId);
                pack.schemaVersion = 3; pack.setId = "test-pack-" + room.roomId; pack.publishSequence = 5;
                File.WriteAllText(Path.Combine(Application.dataPath,"../parsed-pack.json"),JsonUtility.ToJson(pack,true));
                File.WriteAllText(Path.Combine(Application.dataPath,"../parsed-room.json"),JsonUtility.ToJson(room,true));
                Check(RemoteQuizValidation.IsValid(pack, room, settings.VersionFor(room.roomId)), room.roomId + " valid public JSON rejected");
                CheckRetiredStepTransition(pack, room, settings);
                var invalid = Clone(pack); invalid.steps.RemoveAt(0);
                Check(!RemoteQuizValidation.IsValid(invalid, room, pack.curriculumVersion), "Incomplete set accepted");
                invalid = Clone(pack);
                invalid.steps.Find(s => s.NormalizedType == "multiple_choice").choiceTask.correctOptionId = "missing";
                Check(!RemoteQuizValidation.IsValid(invalid, room, pack.curriculumVersion), "Broken choice answer accepted");
                invalid = Clone(pack);
                invalid.steps.Find(s => s.NormalizedType == "sequence").sequenceTask.cards[0].correctIndex = -1;
                Check(!RemoteQuizValidation.IsValid(invalid, room, pack.curriculumVersion), "Broken sequence accepted");
                invalid = Clone(pack);
                invalid.steps.Find(s => s.NormalizedType == "assembly").assemblyTask.requiredEdges[0].toModuleId = "bad";
                Check(!RemoteQuizValidation.IsValid(invalid, room, pack.curriculumVersion), "Changed graph accepted");
                invalid = Clone(pack);
                invalid.steps.Find(s => s.NormalizedType == "multiple_choice").choiceTask.pointValue = 99;
                Check(!RemoteQuizValidation.IsValid(invalid, room, pack.curriculumVersion), "Changed points accepted");
                Check(!RemoteQuizValidation.IsValid(pack, room, "old-course"), "Old curriculum accepted");
                var trustedVersion = JsonUtility.FromJson<RemoteQuizRoomVersion>(JsonUtility.ToJson(settings.RoomVersionFor(room.roomId)));
                trustedVersion.compatibleVersions = new List<string> { "verified-old-course" };
                var oldPack = Clone(pack); oldPack.curriculumVersion = "verified-old-course";
                Check(RemoteQuizValidation.IsValid(oldPack, room, trustedVersion), "Trusted equivalent saved pack was rejected");
                object oldPayload = TestPayload(oldPack.steps[0]);
                oldPayload.GetType().GetField("pointValue").SetValue(oldPayload, 99f);
                Check(!RemoteQuizValidation.IsValid(oldPack, room, trustedVersion), "Alias bypassed scoring validation");
                oldPack = Clone(pack); oldPack.curriculumVersion = "unverified-old-course";
                Check(!RemoteQuizValidation.IsValid(oldPack, room, trustedVersion), "Unverified saved version was accepted");
                trustedVersion.compatibilityContract = null;
                oldPack.curriculumVersion = "verified-old-course";
                Check(!RemoteQuizValidation.IsValid(oldPack, room, trustedVersion), "Legacy settings enabled untrusted aliases");

                var session = ConceptRoomSessionPersistence.CreateRoomSession(room.roomId, "revision", 0, 10);
                session.status = ConceptRoomSessionStatus.InProgress; session.assessmentSourceResolved = true; session.questionPack = pack;
                Check(ConceptRoomSessionPersistence.SaveRoomSession(session), "Failed to save full pack");
                Check(ConceptRoomSessionPersistence.TryGetRoomSession(room.roomId, out var restored), "Failed to restore full pack");
                Check(restored.questionPack?.setId == pack.setId && RemoteQuizValidation.IsValid(restored.questionPack, room, pack.curriculumVersion), "Saved pack changed");
                Check(ConceptRoomResultsPersistence.GetLastRemoteSequence(room.roomId) == 0, "Starting a round advanced cursor");
                for (int i = 0; i < 3; i++)
                    Check(ConceptRoomResultsPersistence.SaveLatestResult(new ConceptRoomResultEntry {roomId=room.roomId, lastCompletedRunId="local-"+i, score=6,maxScore=10}), "Local completion failed");
                Check(ConceptRoomResultsPersistence.GetRoomCompletionCount(room.roomId) == 3, "Local rounds not counted");
                var result = new ConceptRoomResultEntry {roomId=room.roomId, lastCompletedRunId=session.runId, latestQuestionSetId=pack.setId, latestQuestionSetSequence=5, score=5,maxScore=10};
                Check(ConceptRoomResultsPersistence.SaveLatestResult(result), "Remote completion failed");
                Check(ConceptRoomResultsPersistence.GetLastRemoteSequence(room.roomId) == 5, "Remote cursor not persisted");
                Check(ConceptRoomResultsPersistence.SaveLatestResult(result), "Repeat completion should be idempotent");
                Check(ConceptRoomResultsPersistence.GetRoomCompletionCount(room.roomId) == 4, "Repeat completion consumed another round");
                Check(ConceptRoomResultsPersistence.SaveLatestResult(new ConceptRoomResultEntry {roomId=room.roomId,lastCompletedRunId="fallback",score=1,maxScore=10}), "Fallback completion failed");
                Check(ConceptRoomResultsPersistence.GetLastRemoteSequence(room.roomId) == 5, "Offline fallback reset cursor");

                int callbacks=0;
                CheckCloudRequest(room, settings, 5);
                CheckCloudRequest(room, settings, 0, "prose-only-new-source-hash");
                var changedRoom = JsonUtility.FromJson<TrainingRoomData>(JsonUtility.ToJson(room));
                changedRoom.compatibilityRevision++;
                var fetch = RemoteQuizClient.FetchNext(changedRoom, settings.trainingSha256, 0, value=>{Check(value==null,"Changed curriculum must use local");callbacks++;});
                Check(!fetch.MoveNext() && callbacks==1, "Incompatible curriculum attempted network");
                TtsModeSettings.OfflineMode=true; callbacks=0;
                fetch=RemoteQuizClient.FetchNext(room, settings.trainingSha256, 5, value=>{Check(value==null,"Offline must use local");callbacks++;});
                Check(!fetch.MoveNext() && callbacks==1, "Offline attempted network");
                TtsModeSettings.OfflineMode=false;
            }
            var flexible = JsonUtility.FromJson<Catalog>(File.ReadAllText(Path.Combine(Application.dataPath, "../flexible-packs.json")));
            foreach (var pack in flexible.rooms)
            {
                var room = rooms.rooms.Find(r => r.roomId == pack.roomId);
                Check(RemoteQuizValidation.IsValid(pack, room, pack.curriculumVersion), pack.setId + " rejected");
                Check(RemoteQuizValidation.IsValid(Clone(pack), room, pack.curriculumVersion), "Flexible pack JSON round-trip failed");
                var invalid = Clone(pack); invalid.schemaVersion = 1;
                Check(!RemoteQuizValidation.IsValid(invalid, room, pack.curriculumVersion), "Flexible pack incorrectly accepted as legacy");
                invalid = Clone(pack); invalid.schemaVersion = 2;
                Check(!RemoteQuizValidation.IsValid(invalid, room, pack.curriculumVersion), "Version 2 without the explanation contract accepted");
                invalid = Clone(pack); invalid.schemaVersion = 99;
                Check(!RemoteQuizValidation.IsValid(invalid, room, pack.curriculumVersion), "Unknown schema accepted");
                invalid = Clone(pack); invalid.steps[0].type = "essay";
                Check(!RemoteQuizValidation.IsValid(invalid, room, pack.curriculumVersion), "Unknown type accepted");
                invalid = Clone(pack); invalid.steps[0] = null;
                Check(!RemoteQuizValidation.IsValid(invalid, room, pack.curriculumVersion), "Null step accepted");
                invalid = Clone(pack); invalid.steps.RemoveAt(0);
                Check(!RemoteQuizValidation.IsValid(invalid, room, pack.curriculumVersion), "Missing slot accepted");
                invalid = Clone(pack);
                object payload = TestPayload(invalid.steps[0]);
                payload.GetType().GetField("taskId").SetValue(payload, "wrong-slot");
                Check(!RemoteQuizValidation.IsValid(invalid, room, pack.curriculumVersion), "Moved task identity accepted");
                invalid = Clone(pack); payload = TestPayload(invalid.steps[0]);
                payload.GetType().GetField("pointValue").SetValue(payload, 99f);
                Check(!RemoteQuizValidation.IsValid(invalid, room, pack.curriculumVersion), "Changed scoring accepted");
                invalid = Clone(pack); payload = TestPayload(invalid.steps[0]);
                payload.GetType().GetField("coachYarnNode").SetValue(payload, "OtherNode");
                Check(!RemoteQuizValidation.IsValid(invalid, room, pack.curriculumVersion), "Changed teaching accepted");
                invalid = Clone(pack); payload = TestPayload(invalid.steps[0]);
                payload.GetType().GetField("instruction").SetValue(payload, "<b>markup</b>");
                Check(!RemoteQuizValidation.IsValid(invalid, room, pack.curriculumVersion), "Markup accepted");
                if (pack.steps[0].type != "multiple_choice")
                {
                    foreach (string explanation in new[] { "", "   ", new string('x', RemoteQuizValidation.ExplanationMaxLength + 1), "<b>answer</b>" })
                    {
                        invalid = Clone(pack); payload = TestPayload(invalid.steps[0]);
                        payload.GetType().GetField("explanation").SetValue(payload, explanation);
                        Check(!RemoteQuizValidation.IsValid(invalid, room, pack.curriculumVersion), "Invalid terminal explanation accepted");
                    }
                    Check(RemoteQuizValidation.ExplanationMaxLength == 150, "Explanation contract cap differs from the backend");
                    foreach (string explanation in new[] {
                        new string('x', RemoteQuizValidation.ExplanationMaxLength),
                        new string('x', RemoteQuizValidation.ExplanationMaxLength - 4) + ". \t!",
                        new string('x', RemoteQuizValidation.ExplanationMaxLength - 2) + "\U0001F600" })
                    {
                        var boundary = Clone(pack); payload = TestPayload(boundary.steps[0]);
                        var field = payload.GetType().GetField("explanation");
                        field.SetValue(payload, explanation);
                        Check(explanation.Length == 150 && RemoteQuizValidation.IsValid(boundary, room, pack.curriculumVersion), "Exactly 150 UTF-16 units rejected");
                        Check(RemoteQuizValidation.IsValid(Clone(boundary), room, pack.curriculumVersion), "Boundary explanation JSON round-trip changed acceptance");
                        field.SetValue(payload, explanation + " ");
                        Check(!RemoteQuizValidation.IsValid(boundary, room, pack.curriculumVersion), "A trailing space beyond the cap was ignored");
                    }
                    invalid = Clone(pack); payload = TestPayload(invalid.steps[0]);
                    payload.GetType().GetField("explanation").SetValue(payload, new string('x', RemoteQuizValidation.ExplanationMaxLength - 1) + "\U0001F600");
                    Check(!RemoteQuizValidation.IsValid(invalid, room, pack.curriculumVersion), "An astral character was incorrectly counted as one UTF-16 unit");
                }
                invalid = Clone(pack);
                switch (invalid.steps[0].type)
                {
                    case "multiple_choice": invalid.steps[0].choiceTask.options.RemoveAt(0); break;
                    case "sequence": invalid.steps[0].sequenceTask.cards[1].correctIndex = invalid.steps[0].sequenceTask.cards[0].correctIndex; break;
                    case "hotspot": invalid.steps[0].hotspotTask.systemFunctions[0].correctDataFunctionId = "missing"; break;
                    case "assembly": invalid.steps[0].assemblyTask.requiredEdges[0].fromPortId = "missing"; break;
                }
                Check(!RemoteQuizValidation.IsValid(invalid, room, pack.curriculumVersion), "Broken flexible answer accepted");
                invalid = Clone(pack);
                if (invalid.steps[0].type == "assembly")
                {
                    var data = invalid.steps[0].assemblyTask;
                    var edge = JsonUtility.FromJson<AssemblyEdgeRule>(JsonUtility.ToJson(data.requiredEdges[0]));
                    edge.fromPortId = ""; data.forbiddenEdges.Add(edge);
                    Check(!RemoteQuizValidation.IsValid(invalid, room, pack.curriculumVersion), "Wildcard conflict accepted");
                }
                var session = ConceptRoomSessionPersistence.CreateRoomSession(room.roomId, "revision", 0, 10);
                session.status = ConceptRoomSessionStatus.InProgress; session.assessmentSourceResolved = true; session.questionPack = pack;
                Check(ConceptRoomSessionPersistence.SaveRoomSession(session), "Flexible pack save failed");
                Check(ConceptRoomSessionPersistence.TryGetRoomSession(room.roomId, out var restored), "Flexible pack restore failed");
                Check(restored.questionPack?.setId == pack.setId && RemoteQuizValidation.IsValid(restored.questionPack, room, pack.curriculumVersion), "Frozen flexible pack changed");
                Check(restored.questionPack.steps[0].type == pack.steps[0].type, "Restoring switched a question type");
                if (pack.steps[0].type != "multiple_choice")
                {
                    object before = TestPayload(pack.steps[0]), after = TestPayload(restored.questionPack.steps[0]);
                    Check((string)before.GetType().GetField("explanation").GetValue(before)
                        == (string)after.GetType().GetField("explanation").GetValue(after), "Frozen explanation changed on restore");
                }
            }
            string blocked=SaveSlotManager.GetActiveSlotFilePath("blocked.json");Directory.CreateDirectory(blocked);
            Check(!ConceptRoomResultsPersistence.SaveLatestResult(new ConceptRoomResultEntry {roomId="iot",latestQuestionSetSequence=99},"blocked.json"), "Disk failure incorrectly reported success");
            File.WriteAllText(SaveSlotManager.GetActiveSlotFilePath("legacy.json"),"{\"rooms\":[{\"roomId\":\"iot\",\"assessmentVariantIndex\":2,\"status\":\"paused\"}]}");
            Check(ConceptRoomSessionPersistence.TryGetRoomSession("iot",out var legacy,"legacy.json"),"Legacy session not found");
            Check(legacy.questionPack==null&&!legacy.assessmentSourceResolved&&legacy.assessmentVariantIndex==2,"Legacy checkpoint migration changed questions");
            Debug.Log("QUIZ_CHECKS_PASSED assertions="+assertions);
            EditorApplication.Exit(0);
        }
        catch(Exception ex) {Debug.LogException(ex);EditorApplication.Exit(1);}
    }

    private static void CheckCompatibilityGuard(TrainingRoomData room, RemoteQuizSettings settings)
    {
        Check(room.compatibilityRevision >= 1, "Missing room revision did not default to 1 in JsonUtility");
        Check(settings.MatchesCourse(room, settings.trainingSha256), "Exported compatibility contract differs from runtime room");
        var changed = JsonUtility.FromJson<TrainingRoomData>(JsonUtility.ToJson(room));
        changed.conceptName = "Rephrased room title";
        changed.learningObjectives[0].title = "Rephrased objective title";
        changed.learningObjectives[0].learningObjective = "Rephrased objective description";
        changed.learningObjectives[0].transitionText = "Rephrased local transition";
        TestPayload(changed.learningObjectives[0].tests[0]).GetType().GetField("instruction")
            .SetValue(TestPayload(changed.learningObjectives[0].tests[0]), "Rephrased question instruction");
        Check(settings.MatchesCourse(changed, "edited-source-hash"), "Prose-only edits disabled structurally compatible cloud questions");
        changed = JsonUtility.FromJson<TrainingRoomData>(JsonUtility.ToJson(changed));
        Check(changed.learningObjectives[0].transitionText == "Rephrased local transition",
            "Teaching objective transition was lost during serialization");
        var segment = JsonUtility.FromJson<LearningObjectiveSegmentData>("{\"transitionText\":\"Teaching segment bridge\"}");
        Check(JsonUtility.FromJson<LearningObjectiveSegmentData>(JsonUtility.ToJson(segment)).transitionText == "Teaching segment bridge",
            "Teaching segment transition was lost during serialization");
        foreach (string field in new[] { "taskId", "coachYarnNode", "pointValue" })
        {
            changed = JsonUtility.FromJson<TrainingRoomData>(JsonUtility.ToJson(room));
            object payload = TestPayload(changed.learningObjectives[0].tests[0]);
            payload.GetType().GetField(field).SetValue(payload, field == "pointValue" ? (object)99f : "changed-binding");
            Check(!settings.MatchesCourse(changed, settings.trainingSha256), "Changed " + field + " passed compatibility guard");
        }
        changed = JsonUtility.FromJson<TrainingRoomData>(JsonUtility.ToJson(room));
        changed.learningObjectives[0].tests[0] = JsonUtility.FromJson<TrainingMiniGameStepData>(
            AddRetiredTransition(JsonUtility.ToJson(changed.learningObjectives[0].tests[0])));
        Check(settings.MatchesCourse(changed, "edited-source-hash"), "Unused legacy step text blocked compatible questions");
        changed = JsonUtility.FromJson<TrainingRoomData>(JsonUtility.ToJson(room));
        changed.learningObjectives[0].objectiveId = "different-objective";
        Check(!settings.MatchesCourse(changed, settings.trainingSha256), "Changed objective binding passed compatibility guard");
        changed = JsonUtility.FromJson<TrainingRoomData>(JsonUtility.ToJson(room));
        var firstObjective = changed.learningObjectives[0];
        changed.learningObjectives[0] = changed.learningObjectives[1];
        changed.learningObjectives[1] = firstObjective;
        Check(!settings.MatchesCourse(changed, settings.trainingSha256), "Reordered objectives passed compatibility guard");
        changed = JsonUtility.FromJson<TrainingRoomData>(JsonUtility.ToJson(room));
        changed.learningObjectives[0].tests.RemoveAt(0);
        Check(!settings.MatchesCourse(changed, settings.trainingSha256), "Removed task passed compatibility guard");
        changed = JsonUtility.FromJson<TrainingRoomData>(JsonUtility.ToJson(room));
        if (changed.learningObjectives[0].segments != null && changed.learningObjectives[0].segments.Count > 0)
            changed.learningObjectives[0].segments[0].teachingNode = "DifferentTeaching";
        else changed.learningObjectives[0].teachingNode = "DifferentTeaching";
        Check(!settings.MatchesCourse(changed, settings.trainingSha256), "Changed teaching order binding passed compatibility guard");
        changed = JsonUtility.FromJson<TrainingRoomData>(JsonUtility.ToJson(room));
        changed.compatibilityRevision++;
        Check(!settings.MatchesCourse(changed, settings.trainingSha256), "Changed knowledge revision passed compatibility guard");
        var badSettings = JsonUtility.FromJson<RemoteQuizSettings>(JsonUtility.ToJson(settings));
        badSettings.RoomVersionFor(room.roomId).compatibilityContract.schemaVersion = 99;
        Check(!badSettings.MatchesCourse(room, settings.trainingSha256), "Unknown contract schema used legacy hash fallback");
        var legacySettings = JsonUtility.FromJson<RemoteQuizSettings>("{\"trainingSha256\":\"old-hash\",\"rooms\":[{\"roomId\":\""
            + room.roomId + "\",\"curriculumVersion\":\"old-version\"}]}");
        Check(legacySettings.MatchesCourse(room, "old-hash"), "Legacy settings no longer accept their exact source");
        Check(!legacySettings.MatchesCourse(room, "new-hash"), "Legacy settings bypassed source freshness guard");
    }

    private static string AddRetiredTransition(string json) => "{\"transitionText\":\"Unused legacy question bridge\"," + json.Substring(1);

    private static void CheckRetiredStepTransition(RemoteQuizPack pack, TrainingRoomData room, RemoteQuizSettings settings)
    {
        // Old downloaded sets and saves may still contain the removed field. Unity
        // must ignore it while retaining all task identities and teaching transitions.
        var oldPack = Clone(pack);
        oldPack.steps[0] = JsonUtility.FromJson<TrainingMiniGameStepData>(AddRetiredTransition(JsonUtility.ToJson(pack.steps[0])));
        Check(RemoteQuizValidation.IsValid(oldPack, room, pack.curriculumVersion), "Unused legacy pack text blocked download validation");
        Check(!JsonUtility.ToJson(oldPack.steps[0]).Contains("transitionText"), "Retired step text was serialized again");
        var variant = JsonUtility.FromJson<TrainingMiniGameVariantData>(AddRetiredTransition(JsonUtility.ToJson(pack.steps[0])));
        oldPack.steps[0] = variant.ToStep(pack.steps[0]);
        Check(!JsonUtility.ToJson(oldPack.steps[0]).Contains("transitionText")
            && RemoteQuizValidation.IsValid(oldPack, room, pack.curriculumVersion), "Legacy variant text changed its resolved question");
        var version = JsonUtility.FromJson<RemoteQuizRoomVersion>(JsonUtility.ToJson(settings.RoomVersionFor(room.roomId)));
        version.compatibilityContract.tasks[0] = JsonUtility.FromJson<RemoteQuizCompatibilityTask>(
            AddRetiredTransition(JsonUtility.ToJson(version.compatibilityContract.tasks[0])));
        version.compatibleVersions = new List<string> { "verified-retired-text-course" };
        oldPack.curriculumVersion = "verified-retired-text-course";
        Check(RemoteQuizValidation.IsValid(oldPack, room, version), "Retired contract text blocked a verified saved-pack alias");
    }

    private static void CheckCloudRequest(TrainingRoomData room, RemoteQuizSettings settings, int cursor, string loadedTrainingHash = null)
    {
        int callbacks = 0;
        var fetch = RemoteQuizClient.FetchNext(room, loadedTrainingHash ?? settings.trainingSha256, cursor, _ => callbacks++);
        UnityEngine.Networking.UnityWebRequest request = null;
        try
        {
            Check(fetch.MoveNext() && callbacks == 0, "Online round fell back before requesting cloud questions");
            var operation = fetch.Current as UnityEngine.Networking.UnityWebRequestAsyncOperation;
            Check(operation != null, "Cloud request was not started");
            request = operation.webRequest;
            Check(request.url.StartsWith("https://127.0.0.1:1/quiz/v1/rooms/" + room.roomId + "/next?after=" + cursor + "&")
                && request.url.EndsWith("&schemaVersion=3"), "Cloud request lost its completion cursor or schema version");
            Check(request.url.Contains("&curriculumVersion=" + settings.VersionFor(room.roomId) + "&"),
                "Cloud request does not use the configured compatibility version");
        }
        finally
        {
            request?.Abort();
            (fetch as IDisposable)?.Dispose();
        }
    }

    private static object TestPayload(TrainingMiniGameStepData step)
    {
        switch (step.type)
        {
            case "multiple_choice": return step.choiceTask;
            case "sequence": return step.sequenceTask;
            case "hotspot": return step.hotspotTask;
            default: return step.assemblyTask;
        }
    }
}
