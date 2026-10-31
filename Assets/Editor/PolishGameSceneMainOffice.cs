using System;
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>Captures the camera preview of the saved main office.</summary>
public static class PolishGameSceneMainOffice
{
    const string ScenePath = "Assets/Scenes/GameScene.unity";
    const string ReportPath = "DesignReferences/GameScene/";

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
}
