// Read-only Coplay helper. Recovers in-memory room evidence from all compiled probe runs.
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using UnityEngine;

public static class ReadAlexCloudQuizProbeState
{
    public static string Execute()
    {
        var runs = new List<string>();
        foreach (var assembly in AppDomain.CurrentDomain.GetAssemblies())
        {
            var type = assembly.GetType("RunAlexCloudQuizUiProbe", false);
            if (type == null) continue;
            var summary = type.GetField("summary", BindingFlags.Static | BindingFlags.NonPublic)?.GetValue(null);
            if (summary == null) continue;
            var rows = new List<string>();
            var rooms = summary.GetType().GetField("rooms")?.GetValue(summary) as IEnumerable;
            if (rooms != null) foreach (var room in rooms) rows.Add(JsonUtility.ToJson(room));
            string json = JsonUtility.ToJson(summary);
            int close = json.LastIndexOf('}');
            // The list is omitted by dynamic Unity serialization (and explicitly
            // NonSerialized in the corrected probe); each root record is valid.
            json = json.Substring(0, close) + ",\"rooms\":[" + string.Join(",", rows) + "]}";
            runs.Add(json);
            string directory = (string)type.GetField("runDirectory", BindingFlags.Static | BindingFlags.NonPublic)?.GetValue(null);
            if (!string.IsNullOrEmpty(directory) && Directory.Exists(directory))
                File.WriteAllText(Path.Combine(directory, "recovered-summary.json"), json);
        }
        return "{\"runs\":[" + string.Join(",", runs) + "],\"ttsCloudRequestsNow\":" + DialogueTtsController.CloudRequestsStarted + "}";
    }
}
