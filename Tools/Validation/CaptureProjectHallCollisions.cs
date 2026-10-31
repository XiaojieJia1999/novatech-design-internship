using System.IO;
using System.Linq;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class CaptureProjectHallCollisions
{
    private const string Output = "DesignReferences/GameSceneProject/WallCollisions";

    public static string Capture()
    {
        Scene scene = SceneManager.GetSceneByPath("Assets/Scenes/GameSceneProject.unity");
        var roots = scene.GetRootGameObjects();
        Camera camera = roots.SelectMany(g => g.GetComponentsInChildren<Camera>(true)).First(c => c.orthographic);
        var colliders = roots.SelectMany(g => g.GetComponentsInChildren<BoxCollider2D>(true))
            .Where(c => c.transform.IsChildOf(roots.Single(g => g.name == "NovaTechProjectPracticeArt").transform) && !c.isTrigger).ToArray();
        var target = new RenderTexture(1672, 941, 24); var oldTarget = camera.targetTexture; var oldActive = RenderTexture.active;
        var texture = new Texture2D(1672, 941, TextureFormat.RGB24, false);
        var material = new Material(Shader.Find("Hidden/Internal-Colored"));
        try
        {
            camera.targetTexture = target; camera.Render(); RenderTexture.active = target;
            material.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
            material.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            material.SetInt("_Cull", 0); material.SetInt("_ZWrite", 0); material.SetInt("_ZTest", 8);
            material.SetPass(0); GL.PushMatrix(); GL.LoadPixelMatrix(0, 1672, 0, 941);
            foreach (var collider in colliders)
            {
                Bounds b = collider.bounds; bool added = collider.transform.parent.name == "Walls";
                Vector3[] corners = {new Vector3(b.min.x,b.min.y),new Vector3(b.max.x,b.min.y),new Vector3(b.max.x,b.max.y),new Vector3(b.min.x,b.max.y)};
                var points = corners.Select(v => camera.WorldToViewportPoint(v)).Select(v => new Vector3(v.x*1672,v.y*941,0)).ToArray();
                Color color = added ? Color.green : Color.cyan;
                GL.Begin(GL.QUADS); GL.Color(new Color(color.r,color.g,color.b,.18f)); foreach(var p in points)GL.Vertex(p);GL.End();
                GL.Begin(GL.LINES); GL.Color(color);for(int i=0;i<4;i++){GL.Vertex(points[i]);GL.Vertex(points[(i+1)%4]);}GL.End();
            }
            GL.PopMatrix(); texture.ReadPixels(new Rect(0,0,1672,941),0,0);texture.Apply();
            Directory.CreateDirectory(Output);File.WriteAllBytes(Output+"/CollisionOverlay.png",texture.EncodeToPNG());
        }
        finally
        {
            camera.targetTexture=oldTarget;RenderTexture.active=oldActive;
            UnityEngine.Object.DestroyImmediate(target);UnityEngine.Object.DestroyImmediate(texture);UnityEngine.Object.DestroyImmediate(material);
        }
        return Output+"/CollisionOverlay.png";
    }
}
