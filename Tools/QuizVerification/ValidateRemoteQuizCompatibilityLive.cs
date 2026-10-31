// Run through Coplay execute_script in Edit Mode after deployment. Reads only;
// requests after=0 so verification never changes a player's completion cursor.
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

public static class ValidateRemoteQuizCompatibilityLive
{
    [Serializable] private class Report
    {
        public bool completed;
        public bool success;
        public bool offlineMode;
        public string startedAtUtc;
        public string finishedAtUtc;
        public string error;
        public List<RoomResult> rooms = new List<RoomResult>();
    }

    [Serializable] private class RoomResult
    {
        public string roomId;
        public string curriculumVersion;
        public string contentVersion;
        public bool compatibleLocalRoom;
        public bool acceptedRemotePack;
        public string setId;
        public int publishSequence;
        public int questionCount;
    }

    private static readonly string ReportPath = Path.GetFullPath(Path.Combine(
        Application.dataPath, "../Temp/QuizCompatibility-20261013/unity-live.json"));
    private static List<TrainingRoomData> rooms;
    private static RemoteQuizSettings settings;
    private static string trainingHash;
    private static IEnumerator request;
    private static AsyncOperation pending;
    private static Report report;
    private static int roomIndex;
    private static double startedAt;

    public static string Execute()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
            throw new InvalidOperationException("Run the read-only remote quiz check in Edit Mode.");
        if (report != null && !report.completed)
            return "Remote quiz check is already running: " + ReportPath;
        var training = Resources.Load<TextAsset>("Training/training");
        if (training == null) throw new InvalidOperationException("Bundled training JSON was not found.");
        rooms = JsonUtility.FromJson<TrainingRoomList>(training.text).rooms;
        settings = RemoteQuizSettings.Load();
        if (settings == null || rooms == null) throw new InvalidOperationException("Quiz configuration could not be read.");
        trainingHash = RemoteQuizClient.TrainingHash(training.text);
        roomIndex = 0;
        request = null;
        pending = null;
        startedAt = EditorApplication.timeSinceStartup;
        report = new Report { startedAtUtc = DateTime.UtcNow.ToString("o"), offlineMode = TtsModeSettings.OfflineMode };
        SaveReport();
        EditorApplication.update -= Tick;
        EditorApplication.update += Tick;
        return "Started read-only production quiz requests for " + rooms.Count + " rooms: " + ReportPath;
    }

    private static void Tick()
    {
        try
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
                throw new InvalidOperationException("Editor entered Play Mode during verification.");
            if (EditorApplication.timeSinceStartup - startedAt > 90)
                throw new TimeoutException("Remote quiz verification exceeded 90 seconds.");
            if (pending != null && !pending.isDone) return;
            pending = null;
            if (request == null)
            {
                if (roomIndex >= rooms.Count) { Finish(null); return; }
                var room = rooms[roomIndex++];
                var version = settings.RoomVersionFor(room.roomId);
                var result = new RoomResult
                {
                    roomId = room.roomId,
                    curriculumVersion = version?.curriculumVersion,
                    contentVersion = version?.contentVersion,
                    compatibleLocalRoom = settings.MatchesCourse(room, trainingHash)
                };
                report.rooms.Add(result);
                request = RemoteQuizClient.FetchNext(room, trainingHash, 0, pack =>
                {
                    result.acceptedRemotePack = pack != null;
                    result.setId = pack?.setId;
                    result.publishSequence = pack?.publishSequence ?? 0;
                    result.questionCount = pack?.steps?.Count ?? 0;
                    SaveReport();
                });
            }
            if (request.MoveNext())
                pending = request.Current as AsyncOperation;
            else
            {
                (request as IDisposable)?.Dispose();
                request = null;
            }
        }
        catch (Exception ex) { Finish(ex.ToString()); }
    }

    private static void Finish(string error)
    {
        EditorApplication.update -= Tick;
        (request as IDisposable)?.Dispose();
        request = null;
        pending = null;
        report.completed = true;
        report.error = error;
        report.finishedAtUtc = DateTime.UtcNow.ToString("o");
        report.success = error == null && report.rooms.Count == rooms.Count
            && report.rooms.TrueForAll(room => room.compatibleLocalRoom && room.acceptedRemotePack);
        SaveReport();
        Debug.Log("Remote quiz compatibility verification " + (report.success ? "passed" : "failed") + ": " + ReportPath);
    }

    private static void SaveReport()
    {
        Directory.CreateDirectory(Path.GetDirectoryName(ReportPath));
        // Coplay compiles this Tools-only verifier dynamically; serialize room
        // records individually if JsonUtility omits the nested dynamic list.
        string json = JsonUtility.ToJson(report, true);
        if (!json.Contains("\"rooms\""))
        {
            string items = string.Join(",\n", report.rooms.ConvertAll(room => JsonUtility.ToJson(room, true)));
            json = json.Substring(0, json.LastIndexOf('}')).TrimEnd() + ",\n\"rooms\": [" + items + "]\n}";
        }
        File.WriteAllText(ReportPath, json);
    }
}
