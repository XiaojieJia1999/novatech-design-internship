using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Unity.Plastic.Newtonsoft.Json;

public static class ValidateFiniteSpeech
{
    [Serializable] private sealed class CloudSource { public string lineId, dataSource; }
    [Serializable] private sealed class CloudEntry { public string text, speaker; public CloudSource[] sources; }
    [Serializable] private sealed class CloudManifest { public CloudEntry[] entries; }

    public static string Execute()
    {
        if (EditorApplication.isPlaying || EditorApplication.isCompiling) throw new Exception("Editor is busy.");
        var bundle = JsonUtility.FromJson<ExportRoomKokoroPrebake.Manifest>(File.ReadAllText(ExportRoomKokoroPrebake.ManifestPath));
        var cloud = JsonConvert.DeserializeObject<CloudManifest>(File.ReadAllText("Tools/CloudTts/CloudDialogueManifest.json"));
        var certificates = HRCertificateSpeechCatalog.ReadConfiguredRooms();
        if (certificates.Length == 0) throw new Exception("No certificate candidates.");
        foreach (var candidate in certificates)
            CheckBoth(candidate.line, candidate.line.Speaker, candidate.scene, bundle, cloud);

        foreach (string scenePath in certificates.Select(entry => entry.scene).Distinct())
        {
            var scene = EditorSceneManager.OpenPreviewScene(scenePath);
            try
            {
                foreach (var controller in scene.GetRootGameObjects()
                    .SelectMany(root => root.GetComponentsInChildren<HREndingCertificateController>(true)))
                {
                    var before = HRCertificateSpeechCatalog.Read(controller, scenePath);
                    if (before.Length == 0) continue;
                    var module = controller.moduleCertificates[0];
                    string original = module.displayName;
                    try
                    {
                        module.displayName = original + " renamed";
                        var changed = HRCertificateSpeechCatalog.Read(controller, scenePath);
                        if (changed.Length != before.Length || changed[0].line.Text == before[0].line.Text
                            || !changed[0].line.Text.Contains(module.displayName)
                            || changed.Skip(1).Where((entry, index) => entry.line.Text != before[index + 1].line.Text).Any())
                            throw new Exception("Certificate names are not read from current scene data.");
                        var voice = KokoroVoiceCatalog.Resolve(before[0].line.Speaker);
                        if (KokoroCacheKey.Compute(before[0].line.Text, voice.speakerId, voice.speed)
                            == KokoroCacheKey.Compute(changed[0].line.Text, voice.speakerId, voice.speed))
                            throw new Exception("Renamed certificate reused its old key.");
                        module.displayName = " ";
                        bool rejected = false;
                        try { HRCertificateSpeechCatalog.Read(controller, scenePath); }
                        catch (InvalidOperationException) { rejected = true; }
                        if (!rejected) throw new Exception("Empty certificate name was silently accepted.");
                    }
                    finally { module.displayName = original; }
                }
            }
            finally { EditorSceneManager.ClosePreviewScene(scene); }
        }

        var rotation = (Dictionary<string, int>)typeof(ConceptMiniGameFeedbackPresenter)
            .GetField("NextSubmissionLineByType", BindingFlags.NonPublic | BindingFlags.Static).GetValue(null);
        var initialRotation = new Dictionary<string, int>(rotation);
        var submissionKeys = new HashSet<string>(StringComparer.Ordinal);
        foreach (var room in bundle.rooms.Where(item => RoomTtsPreloadSettings.Load().rooms
            .Single(profile => profile.scene == item.scene).Includes(ConceptMiniGameFeedbackPresenter.NodeName)))
        {
            var project = AssetDatabase.LoadAssetAtPath<Yarn.Unity.YarnProject>(room.project);
            var lines = ConceptMiniGameFeedbackPresenter.GetSubmissionPreloadLines(project).ToArray();
            if (lines.Length == 0) throw new Exception("No submission candidates: " + room.scene);
            foreach (var line in lines)
                foreach (string role in new[] { "Alex", "Ben", "Mia", "Noah", "Emma" })
                {
                    string key = CheckBoth(line, role, ExportKokoroPrebake.SubmissionDataSource, bundle, cloud);
                    if (!room.finiteKeys.Contains(key)) throw new Exception("Missing room submission: " + room.scene);
                    submissionKeys.Add(key);
                }
        }
        if (rotation.Count != initialRotation.Count || rotation.Any(pair => !initialRotation.TryGetValue(pair.Key, out int value) || value != pair.Value))
            throw new Exception("Export consumed the player's submission rotation.");
        if (submissionKeys.Count == 0) throw new Exception("No bundled submission voices.");
        return "FINITE_SPEECH_PASS certificates=" + certificates.Length + " submissionVoicePairs=" + submissionKeys.Count
            + " bothModes=true renameInvalidatesKey=true emptyNameRejected=true rotationUnchanged=true";
    }

    private static string CheckBoth(RoomTtsPreloadPlan.Line line, string role, string source,
        ExportRoomKokoroPrebake.Manifest bundle, CloudManifest cloud)
    {
        if (line == null || line.Text.Contains("{")) throw new Exception("Unresolved finite candidate.");
        var voice = KokoroVoiceCatalog.Resolve(role);
        string key = KokoroCacheKey.Compute(line.Text, voice.speakerId, voice.speed);
        if (!bundle.entries.Any(entry => entry.key == key && entry.text == line.Text && entry.speaker == role
            && entry.dataSource == source && entry.lineId == line.LineId))
            throw new Exception("Missing offline finite candidate: " + role + ": " + line.Text);
        if (!cloud.entries.Any(entry => entry.text == line.Text && entry.speaker == role
            && entry.sources.Any(item => item.lineId == line.LineId && !string.IsNullOrEmpty(item.dataSource))))
            throw new Exception("Missing cloud finite candidate: " + role + ": " + line.Text);
        return key;
    }
}
