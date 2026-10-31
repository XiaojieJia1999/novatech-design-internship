using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>Validates the existing main office and captures its camera preview.</summary>
public static class PolishGameSceneMainOffice
{
    const string ScenePath = "Assets/Scenes/GameScene.unity";
    const string RootName = "NovaTechMainOfficeArt";
    const string ReportPath = "DesignReferences/GameScene/";

    [MenuItem("Tools/GameScene/Validate Warm Main Office Art")]
    public static void ValidateMenu() { Debug.Log(Validate()); }
    public static string Validate()
    {
        var scene = SceneManager.GetActiveScene();
        if (scene.path != ScenePath) throw new InvalidOperationException("GameScene must be active.");
        ValidateEntries(scene);
        var all = scene.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<Transform>(true)).ToArray();
        var art = scene.GetRootGameObjects().Single(g => g.name == RootName);
        if (art.GetComponentsInChildren<Collider2D>(true).Length != 0) throw new Exception("Unexpected decorative collider.");
        if (all.Sum(t => GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(t.gameObject)) != 0) throw new Exception("Missing script detected.");
        foreach (var entry in all.Where(t => t.GetComponent<SceneControl>() != null))
        {
            var visual = entry.Find("MainOfficeGuidanceVisual");
            var so = new SerializedObject(entry.GetComponent<ObjectBlinker>());
            if (visual == null || so.FindProperty("visualTarget").objectReferenceValue != visual.GetComponent<SpriteRenderer>())
                throw new Exception("Missing guidance binding: " + entry.name);
        }
        var printer = all.Single(t => PathOf(t) == "Arrangement/Liberary/printer");
        if (printer.GetComponent<Animator>().runtimeAnimatorController == null || printer.GetComponent<ConceptTranscriptPrinterTrigger>() == null)
            throw new Exception("Printer binding missing.");
        return "PASS: four entries, four guidance bindings, printer animation, no missing scripts.";
    }

    static void ValidateEntries(Scene scene)
    {
        var entries = scene.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<SceneControl>(true)).ToArray();
        var targets = new Dictionary<string, string> {
            {"EnterRoom1Trigger", "Room1"}, {"EnterRoom2Trigger", "GameScene2"},
            {"EnterProjectRoomTrigger", "GameSceneProject"}, {"EnterHRDepartmentTrigger", "HRDepartment"}
        };
        if (entries.Length != 4) throw new Exception("Expected exactly four scene entries.");
        foreach (var pair in targets)
        {
            var entry = entries.Single(e => e.name == pair.Key);
            if (entry.sceneName != pair.Value || entry.GetComponent<Collider2D>() == null || entry.GetComponent<ObjectBlinker>() == null)
                throw new Exception("Protected entry contract failed: " + pair.Key);
        }
    }

    [MenuItem("Tools/GameScene/Capture Warm Main Office Preview")]
    public static void CaptureMenu() { Debug.Log(Capture()); }
    public static string Capture()
    {
        if (SceneManager.GetActiveScene().path != ScenePath) throw new Exception("GameScene must be active.");
        Directory.CreateDirectory(ReportPath);
        var camera = Camera.main; var previous = camera.targetTexture; var active = RenderTexture.active;
        var rt = new RenderTexture(1920,1080,24,RenderTextureFormat.ARGB32);
        try
        {
            camera.targetTexture=rt; camera.Render(); RenderTexture.active=rt;
            var image=new Texture2D(1920,1080,TextureFormat.RGBA32,false);
            image.ReadPixels(new Rect(0,0,1920,1080),0,0); image.Apply();
            File.WriteAllBytes(ReportPath+"GameScene_MainOffice_FinalCamera.png",image.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(image);
        }
        finally {camera.targetTexture=previous; RenderTexture.active=active; rt.Release(); UnityEngine.Object.DestroyImmediate(rt);}
        return ReportPath+"GameScene_MainOffice_FinalCamera.png";
    }
    static string PathOf(Transform t) => t.parent == null ? t.name : PathOf(t.parent)+"/"+t.name;
}
