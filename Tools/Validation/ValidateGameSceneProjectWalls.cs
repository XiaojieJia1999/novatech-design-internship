using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

// Coplay editor check: isolated 2D physics simulation, with no gameplay scripts or player saves.
public static class ValidateGameSceneProjectWalls
{
    private const string Output = "DesignReferences/GameSceneProject/WallCollisions";

    public static string Execute()
    {
        Scene source = SceneManager.GetSceneByPath("Assets/Scenes/GameSceneProject.unity");
        if (!source.isLoaded || Application.isPlaying) throw new InvalidOperationException("Open GameSceneProject in Edit Mode.");
        var transforms = source.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<Transform>(true)).ToArray();
        Transform navigation = transforms.Single(t => t.name == "NavigationColliders");
        var originals = navigation.GetComponentsInChildren<BoxCollider2D>(true);
        var player = transforms.Single(t => t.name == "Engineer").GetComponent<CapsuleCollider2D>();
        Vector2 playerSize = Vector2.Scale(player.size, player.transform.lossyScale);
        if (Physics2D.GetIgnoreLayerCollision(player.gameObject.layer, 0)) throw new Exception("Player layer ignores walls.");
        if (originals.Length != 17 || originals.Any(c => !c.enabled || c.isTrigger || !c.gameObject.activeInHierarchy))
            throw new Exception("Expected 12 active wall segments and the 5 preserved navigation colliders.");
        Scene test = EditorSceneManager.NewPreviewScene();
        var report = new StringBuilder();
        try
        {
            PhysicsScene2D physics = test.GetPhysicsScene2D();
            var walls = new Dictionary<string, BoxCollider2D>();
            foreach (var original in originals)
            {
                var go = new GameObject(original.name, typeof(BoxCollider2D));
                SceneManager.MoveGameObjectToScene(go, test);
                go.transform.position = original.bounds.center;
                var copy = go.GetComponent<BoxCollider2D>(); copy.size = original.bounds.size;
                walls.Add(go.name, copy);
            }
            var probeObject = new GameObject("Player capsule probe", typeof(Rigidbody2D), typeof(CapsuleCollider2D));
            SceneManager.MoveGameObjectToScene(probeObject, test);
            var body = probeObject.GetComponent<Rigidbody2D>();
            body.gravityScale = 0; body.constraints = RigidbodyConstraints2D.FreezeRotation;
            body.collisionDetectionMode = player.attachedRigidbody.collisionDetectionMode;
            var capsule = probeObject.GetComponent<CapsuleCollider2D>(); capsule.size = playerSize; capsule.direction = player.direction;
            Physics2D.SyncTransforms();

            foreach (var pair in walls)
            {
                string name = pair.Key; Bounds bounds = pair.Value.bounds;
                Vector2 target = bounds.center; Vector2 direction;
                if (name.StartsWith("NorthWall") || name == "Boundary_Top") direction = Vector2.up;
                else if (name.Contains("TopWall") || name.StartsWith("SouthWall") || name == "Boundary_Bottom") direction = Vector2.down;
                else if (name.StartsWith("TestReview_Inner") || name == "Boundary_Left") direction = Vector2.left;
                else if (name.StartsWith("ConceptDevelopment_Inner") || name == "Boundary_Right") direction = Vector2.right;
                else direction = Vector2.right;
                if (name.StartsWith("SouthWall")) target.x = name.Contains("West") ? -2.8f : 2.8f;
                if (name.Contains("InnerWall_Lower")) target.y = -3.4f;
                if (name == "Boundary_Left" || name == "Boundary_Right") target.y = 1.5f;
                float extent = direction.x != 0 ? bounds.extents.x + playerSize.x / 2 : bounds.extents.y + playerSize.y / 2;
                Vector2 start = target - direction * (extent + 0.35f);
                body.position = start; body.linearVelocity = Vector2.zero; Physics2D.SyncTransforms();
                if (walls.Values.Any(w => capsule.Distance(w).isOverlapped)) throw new Exception("Probe starts inside a wall: " + name);
                for (int frame = 0; frame < 45; frame++) { body.linearVelocity = direction * 5f; physics.Simulate(0.02f); }
                float travel = Vector2.Dot(body.position - start, direction);
                float separation = capsule.Distance(pair.Value).distance;
                if (travel < 0.1f || travel > 0.65f || separation > 0.04f || separation < -0.03f)
                    throw new Exception($"Wall failed to stop player: {name}, travel={travel:F3}, separation={separation:F3}");
                report.AppendLine($"PASS: {name} blocks a player-sized capsule at 5 units/s (travel {travel:F3}).");
            }

            var doors = new (string name, Vector2 start, Vector2 end)[]
            {
                ("Project Introduction", new Vector2(-5.05f,1.8f), new Vector2(-5.05f,3.2f)),
                ("Requirements", new Vector2(0,1.8f), new Vector2(0,3.2f)),
                ("Function Modeling", new Vector2(5.05f,1.8f), new Vector2(5.05f,3.2f)),
                ("Test & Review", new Vector2(-3.8f,-2.13f), new Vector2(-5.4f,-2.13f)),
                ("Concept Development", new Vector2(3.8f,-2.13f), new Vector2(5.4f,-2.13f)),
                ("Main Office", new Vector2(0,-3.3f), new Vector2(0,-4.0f)),
            };
            foreach (var door in doors)
            {
                body.position = door.start; body.linearVelocity = Vector2.zero; Physics2D.SyncTransforms();
                Vector2 direction = (door.end - door.start).normalized;
                int frames = Mathf.RoundToInt(Vector2.Distance(door.start, door.end) / 0.1f);
                for (int frame = 0; frame < frames; frame++) { body.linearVelocity = direction * 5f; physics.Simulate(0.02f); }
                if (Vector2.Distance(body.position, door.end) > 0.08f) throw new Exception("Door capsule passage blocked: " + door.name);
                report.AppendLine("PASS: Player capsule traverses the " + door.name + " doorway.");
            }

            // Connectivity uses the real capsule, rather than a point that can fit through narrow cracks.
            capsule.enabled = false; Physics2D.SyncTransforms();
            const float step = 0.16f, minX = -8.5f, minY = -4.55f;
            const int columns = 107, rows = 60;
            var clear = new bool[columns * rows]; var visited = new bool[clear.Length];
            Vector2 Point(int index) => new Vector2(minX + index % columns * step, minY + index / columns * step);
            int nearest = -1; float best = float.PositiveInfinity;
            for (int i = 0; i < clear.Length; i++)
            {
                Vector2 point = Point(i);
                clear[i] = physics.OverlapCapsule(point, playerSize, player.direction, 0, 1) == null;
                float distance = (point - (Vector2)player.bounds.center).sqrMagnitude;
                if (clear[i] && distance < best) { nearest = i; best = distance; }
            }
            if (nearest < 0 || best > step * step) throw new Exception("Player spawn is obstructed.");
            var queue = new Queue<int>(); queue.Enqueue(nearest); visited[nearest] = true;
            while (queue.Count > 0)
            {
                int at = queue.Dequeue(); int x = at % columns, y = at / columns;
                foreach (var delta in new[] { Vector2Int.left, Vector2Int.right, Vector2Int.up, Vector2Int.down })
                {
                    int nx = x + delta.x, ny = y + delta.y;
                    if (nx < 0 || nx >= columns || ny < 0 || ny >= rows) continue;
                    int next = ny * columns + nx;
                    if (!clear[next] || visited[next]) continue;
                    visited[next] = true; queue.Enqueue(next);
                }
            }
            float radius = playerSize.x / 2, lineHalf = Mathf.Max(0, (playerSize.y - playerSize.x) / 2);
            var triggers = transforms.Where(t => (t.name.StartsWith("Enter") && t.name.EndsWith("Trigger")) ||
                t.name == "ExitTrigger" || t.name == "ResultTrigger" || t.name == "ProjectStatusDisplay")
                .Select(t => t.GetComponent<Collider2D>()).Where(c => c != null && c.isTrigger).ToArray();
            if (triggers.Length != 8) throw new Exception("Expected five rooms, exit, Marry and report terminal.");
            foreach (Collider2D trigger in triggers)
            {
                bool reachable = false;
                for (int i = 0; i < visited.Length && !reachable; i++)
                {
                    if (!visited[i]) continue;
                    Vector2 point = Point(i); Bounds goal = trigger.bounds;
                    Vector2 segment = new Vector2(point.x, Mathf.Clamp(goal.center.y, point.y - lineHalf, point.y + lineHalf));
                    if (trigger is CircleCollider2D)
                        reachable = Vector2.Distance(segment, goal.center) < radius + goal.extents.x - 0.02f;
                    else
                        reachable = Vector2.Distance(segment, goal.ClosestPoint(segment)) < radius - 0.02f;
                }
                if (!reachable) throw new Exception("Blocked interaction route: " + trigger.name);
                report.AppendLine("PASS: Player can reach " + trigger.name + " from the saved spawn.");
            }
            report.AppendLine($"PASS: {visited.Count(v => v)} capsule-clear navigation samples connected; all six doorways and both interactions accessible.");
            report.AppendLine("Validation uses an isolated Unity PhysicsScene2D in Edit Mode; no gameplay callbacks or player saves executed.");
        }
        finally { EditorSceneManager.ClosePreviewScene(test); }
        Directory.CreateDirectory(Output); File.WriteAllText(Output + "/PhysicsValidation.txt", report.ToString());
        return report.ToString();
    }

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
