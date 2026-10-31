using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;
public static class PresentationRecordingSession
{
    static string Root => Path.GetFullPath(Path.Combine(Application.dataPath,"..","output","recordings","presentation-20261026"));
    static readonly string[] Prefs = {"GameSave.ActiveSlotId", "PlayerAvatar.SelectedAvatarId", "PlayerAvatar.SelectedAvatarName", "PlayerAvatar.PlayerDisplayName", "PlayerAvatar.SelectedAvatarGender"};
    public static string Execute() { return Prepare(); }
    public static string Prepare() {
        if(EditorApplication.isPlaying) throw new InvalidOperationException("Prepare in Edit Mode.");
        Directory.CreateDirectory(Root);
        string path=Path.Combine(Root,"original-preferences.txt");
        if(!File.Exists(path)) File.WriteAllLines(path,Prefs.Select(p=>p+"\t"+(PlayerPrefs.HasKey(p)?"1":"0")+"\t"+PlayerPrefs.GetString(p,"")));
        return File.ReadAllText(path);
    }
    public static string LoadConcept() { return Load("slot_20261026_222908_686"); }
    public static string LoadFinal() { return Load("slot_20261026_222908_468"); }
    public static string LoadMid() { return Load("slot_20261026_222908_584"); }
    public static string LoadIntro() { return Load("slot_20261026_222908_719"); }
    static string Load(string id) {
        if(!EditorApplication.isPlaying) throw new InvalidOperationException("Enter Play Mode first.");
        if(!GameSaveRuntime.BeginLoadSlot(id)) throw new InvalidOperationException("Slot loading is busy.");
        return "Loading recording clone: "+id;
    }
    public static string Snapshot() {
        string path=Path.Combine(Root,"current.png");
        ScreenCapture.CaptureScreenshot(path); return path;
    }
    public static string Inspect() {
        return SceneManager.GetActiveScene().name+" / "+SaveSlotManager.ActiveSlotId+" / restore="+GameSaveService.RestoreState+"\n"+
            string.Join("\n",UnityEngine.Object.FindObjectsByType<TMPro.TMP_Text>(FindObjectsInactive.Exclude,FindObjectsSortMode.None)
            .Where(t=>!string.IsNullOrWhiteSpace(t.text)).Select(t=>t.name+": "+t.text).Take(40));
    }
    public static string RestorePreferences() {
        if(EditorApplication.isPlaying) throw new InvalidOperationException("Exit Play Mode before restoring original preferences.");
        foreach(string line in File.ReadAllLines(Path.Combine(Root,"original-preferences.txt"))) {
            var p=line.Split('\t');
            if(p[1]=="1") PlayerPrefs.SetString(p[0],p[2]); else PlayerPrefs.DeleteKey(p[0]);
            if(p[0]=="GameSave.ActiveSlotId") SaveSlotManager.SetActiveSlot(p[2]);
        }
        PlayerPrefs.Save(); return "Original preferences restored.";
    }
}
