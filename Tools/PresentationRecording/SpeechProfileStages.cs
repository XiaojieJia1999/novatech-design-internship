// External Coplay helper: fresh genuine progress for the speech-complete retakes.
using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

public static class SpeechProfileStages
{
    static string Root => Path.GetFullPath(Path.Combine(Application.dataPath, "..", "output", "recordings", "presentation-20261027-unified"));
    static string Registry => Path.Combine(Root, "profile-stages.tsv");
    public static string Prepare()
    {
        if (Application.isPlaying) throw new InvalidOperationException("Create isolated retake slots in Edit Mode.");
        string prior = SaveSlotManager.ActiveSlotId;
        try
        {
            Clone("speech_intro", "slot_20261026_214807_054");
            Clone("speech_concept", "slot_20261019_171915_290");
        }
        finally { SaveSlotManager.SetActiveSlot(prior); }
        return string.Join("\n", File.ReadAllLines(Registry).Where(l => l.StartsWith("speech_")));
    }
    static void Clone(string stage, string source)
    {
        if (File.ReadAllLines(Registry).Any(l => l.StartsWith(stage + "\t"))) return;
        string sourcePath = SaveSlotManager.GetSlotPath(source);
        if (!Directory.Exists(sourcePath)) throw new InvalidOperationException("Missing original " + source);
        string id = SaveSlotManager.CreateNewSlot("Presentation Alex - " + stage);
        string dest = SaveSlotManager.GetSlotPath(id);
        foreach (string path in Directory.GetFiles(sourcePath))
        {
            string name = Path.GetFileName(path);
            if (name == SaveSlotManager.MetaFileName) continue;
            if (name.EndsWith(".json", StringComparison.OrdinalIgnoreCase) || name.EndsWith(".json.bak", StringComparison.OrdinalIgnoreCase))
                File.WriteAllText(Path.Combine(dest, name), File.ReadAllText(path).Replace(source, id));
            else File.Copy(path, Path.Combine(dest, name));
        }
        string gamePath = SaveSlotManager.GetSlotFilePath(id, SaveSlotManager.GameSaveFileName);
        var game = JsonUtility.FromJson<GameSaveData>(File.ReadAllText(gamePath));
        game.avatarId = "InternEngineer_01"; game.avatarPresetName = "Alex"; game.playerDisplayName = "Alex";
        File.WriteAllText(gamePath, JsonUtility.ToJson(game, true));
        string metaPath = SaveSlotManager.GetSlotFilePath(id, SaveSlotManager.MetaFileName);
        var meta = JsonUtility.FromJson<SaveSlotMeta>(File.ReadAllText(metaPath));
        meta.avatarId = game.avatarId; meta.avatarPresetName = game.avatarPresetName; meta.playerDisplayName = game.playerDisplayName;
        meta.sceneName = game.sceneName; meta.currentTask = game.currentModuleName; meta.nextInstruction = game.nextInstruction;
        File.WriteAllText(metaPath, JsonUtility.ToJson(meta, true));
        File.AppendAllText(Registry, stage + "\t" + id + "\t" + source + "\tAlex / InternEngineer_01\tgenuine original progress; identity only changed for speech-complete retake\n");
        File.AppendAllText(Path.Combine(Root, "stage-provenance.txt"), stage + " clones genuine " + source + " into " + id + "; no grade, attempt, review, or badge is manufactured.\n");
    }
    public static string LoadIntro() => Load("speech_intro");
    public static string LoadConcept() => Load("speech_concept");
    public static string PrepareGuide()
    {
        if (Application.isPlaying) throw new InvalidOperationException("Create the isolated guide retake slot in Edit Mode.");
        string prior = SaveSlotManager.ActiveSlotId;
        try { Clone("guide_intro", "slot_20261026_214807_054"); }
        finally { SaveSlotManager.SetActiveSlot(prior); }
        return File.ReadAllLines(Registry).Single(l => l.StartsWith("guide_intro\t"));
    }
    public static string LoadGuide() => Load("guide_intro");
    public static string PrepareNavigation()
    {
        if (Application.isPlaying) throw new InvalidOperationException("Create the isolated navigation retake slot in Edit Mode.");
        string prior = SaveSlotManager.ActiveSlotId;
        try { Clone("navigation_intro", "slot_20261026_214807_054"); }
        finally { SaveSlotManager.SetActiveSlot(prior); }
        return File.ReadAllLines(Registry).Single(l => l.StartsWith("navigation_intro\t"));
    }
    public static string LoadNavigation() => Load("navigation_intro");
    public static string PrepareNavigationConcept()
    {
        if (Application.isPlaying) throw new InvalidOperationException("Create the isolated navigation concept slot in Edit Mode.");
        string prior = SaveSlotManager.ActiveSlotId;
        try { Clone("navigation_concept", "slot_20261019_171915_290"); }
        finally { SaveSlotManager.SetActiveSlot(prior); }
        return File.ReadAllLines(Registry).Single(l => l.StartsWith("navigation_concept\t"));
    }
    public static string LoadNavigationConcept() => Load("navigation_concept");
    static string Load(string stage)
    {
        if (!Application.isPlaying) throw new InvalidOperationException("Enter Play Mode first.");
        string id = File.ReadAllLines(Registry).Select(l => l.Split('\t')).Single(p => p[0] == stage)[1];
        if (!GameSaveRuntime.BeginLoadSlot(id)) throw new InvalidOperationException("Native loader is busy.");
        SessionState.SetString("NovaTech.PresentationRecording.Unified.slot", id);
        SessionState.SetString("NovaTech.PresentationRecording.Final.armedSlot", id);
        SessionState.SetString("NovaTech.PresentationRecording.Learning.slot", id);
        return "Loading genuine isolated speech retake stage " + stage + " / " + id;
    }
}
