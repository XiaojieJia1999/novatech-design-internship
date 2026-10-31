using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>Fits existing decorative floors and wall strips to their current room boundaries.</summary>
public static class AlignGameSceneMainOfficeSurfaces
{
    const string Root = "NovaTechMainOfficeArt";
    static Transform partitions, background;
    static readonly Dictionary<string, Bounds> original = new Dictionary<string, Bounds>();

    [MenuItem("Tools/GameScene/Align Existing Office Walls and Floors")]
    public static void Menu() { Debug.Log(Align()); }

    public static string Align()
    {
        var scene = SceneManager.GetActiveScene();
        if (scene.path != "Assets/Scenes/GameScene.unity" || EditorApplication.isPlayingOrWillChangePlaymode)
            throw new InvalidOperationException("Open GameScene in Edit Mode.");
        var root = scene.GetRootGameObjects().Single(g => g.name == Root).transform;
        partitions = root.Find("EditablePartitions");
        background = root.Find("Background");
        if (partitions == null || background == null) throw new Exception("Existing office surfaces are required.");

        Directory.CreateDirectory("DesignReferences/GameScene/AlignmentFix");
        string backup = "DesignReferences/GameScene/AlignmentFix/BeforeAlignment_" + DateTime.Now.ToString("yyyyMMdd_HHmmss") + ".unity";
        if (!EditorSceneManager.SaveScene(scene, backup, true)) throw new IOException("Could not back up the current editor scene.");
        original.Clear();
        foreach (Transform wall in partitions)
        {
            var frame = wall.Find("TimberFrame");
            if (frame != null) original[wall.name] = frame.GetComponent<SpriteRenderer>().bounds;
        }
        // Settle existing layout-driven UI before taking the protection snapshot.
        Canvas.ForceUpdateCanvases();
        var protectedState = new Dictionary<UnityEngine.Object, string>();
        foreach (var go in scene.GetRootGameObjects())
        foreach (var t in go.GetComponentsInChildren<Transform>(true))
        foreach (var c in t.GetComponents<Component>())
        {
            if (c == null) continue;
            bool editable = t.IsChildOf(background) || t.IsChildOf(partitions);
            if (editable && (c is Transform || c is SpriteRenderer)) continue;
            protectedState[c] = EditorJsonUtility.ToJson(c);
        }
        Undo.IncrementCurrentGroup();
        int undo = Undo.GetCurrentGroup();
        Undo.SetCurrentGroupName("Align office wall and floor edges");
        try
        {
            float left = B("Wall_WallLeft").center.x, right = B("Wall_WallRight").center.x;
            float top = B("Wall_WallUp").center.y, bottom = B("Wall_WallDown").center.y;
            Wall("Wall_WallLeft", false, left, bottom, top, true, true);
            Wall("Wall_WallRight", false, right, bottom, top, true, true);
            Wall("Wall_WallUp", true, top, left, right, true, true);
            Wall("Wall_WallDown", true, bottom, left, right, true, true);
            Fit(background.Find("WarmOakFloor").GetComponent<SpriteRenderer>(), Rect.MinMaxRect(left, bottom, right, top));
            EnsureOutsideBackdrop(left, right, bottom, top);

            string p = "Arrangement_Wall_Mechantronics_Square";
            float l = B(p + " (8)").center.x, r = B(p + " (9)").center.x, b = B(p + " (10)").center.y;
            Wall(p + " (8)", false, l, b, top, true, true);
            Wall(p + " (9)", false, r, b, top, true, true);
            Wall(p + " (10)", true, b, l, B(p + " (10)").max.x, true, false);
            Wall(p + " (11)", true, b, B(p + " (11)").min.x, r, false, true);
            Floor("ConceptLearning", l, r, b, top);

            p = "Arrangement_Wall_ProjectArea_Square";
            r = B(p + " (9)").center.x; b = B(p + " (10)").center.y;
            float tY = B(p + " (8)").center.y;
            Wall(p + " (8)", true, tY, left, r, true, true);
            Wall(p + " (9)", false, r, b, tY, true, true);
            Wall(p + " (10)", true, b, left, B(p + " (10)").max.x, true, false);
            Wall(p + " (11)", true, b, B(p + " (11)").min.x, r, false, true);
            Floor("ProductDesign", left, r, b, tY);

            p = "Arrangement_Wall_Liberary_Square";
            r = (B(p + " (13)").center.x + B(p + " (14)").center.x) * 0.5f;
            b = B(p + " (12)").center.y;
            Wall(p + " (12)", true, b, left, r, true, true);
            Wall(p + " (13)", false, r, b, B(p + " (13)").max.y, true, false);
            Wall(p + " (14)", false, r, B(p + " (14)").min.y, top, false, true);
            Floor("Library", left, r, b, top);

            p = "Arrangement_Wall_Livingroom_Square";
            l = B(p + " (7)").center.x;
            b = (B(p + " (5)").center.y + B(p + " (6)").center.y) * 0.5f;
            Wall(p + " (7)", false, l, b, top, true, true);
            Wall(p + " (5)", true, b, l, B(p + " (5)").max.x, true, false);
            Wall(p + " (6)", true, b, B(p + " (6)").min.x, right, false, true);
            Floor("Lounge", l, right, b, top);

            p = "Arrangement_Wall_Classroom_Square";
            l = (B(p + " (2)").center.x + B(p + " (3)").center.x) * 0.5f;
            b = B(p + " (1)").center.y; tY = B(p).center.y;
            Wall(p, true, tY, l, right, true, true);
            Wall(p + " (1)", true, b, l, right, true, true);
            Wall(p + " (2)", false, l, b, B(p + " (2)").max.y, true, false);
            Wall(p + " (3)", false, l, B(p + " (3)").min.y, tY, false, true);
            // This room shares the perimeter wall. Retain the redundant visual objects, but hide them.
            foreach (var renderer in partitions.Find(p + " (4)").GetComponentsInChildren<SpriteRenderer>(true))
            { Undo.RecordObject(renderer, "Use shared perimeter wall"); renderer.enabled = false; EditorUtility.SetDirty(renderer); }
            Floor("Onboarding", l, right, b, tY);

            p = "Arrangement_Wall_Konference_Square";
            r = B(p + " (11)").center.x; b = B(p + " (10)").center.y; tY = B(p + " (8)").center.y;
            Wall(p + " (8)", true, tY, left, B(p + " (8)").max.x, true, false);
            Wall(p + " (9)", true, tY, B(p + " (9)").min.x, r, false, true);
            Wall(p + " (10)", true, b, left, r, true, true);
            Wall(p + " (11)", false, r, b, tY, true, true);
            Floor("Meeting", left, r, b, tY);

            p = "Arrangement_Wall_Kitchen_Square";
            l = B(p + " (10)").center.x; b = B(p + " (9)").center.y; tY = B(p + " (8)").center.y;
            Wall(p + " (8)", true, tY, l, right, true, true);
            Wall(p + " (9)", true, b, l, right, true, true);
            Wall(p + " (10)", false, l, b, B(p + " (10)").max.y, true, false);
            Wall(p + " (11)", false, l, B(p + " (11)").min.y, tY, false, true);
            Floor("Kitchen", l, right, b, tY);

            foreach (var pair in protectedState)
                if (pair.Key == null || EditorJsonUtility.ToJson(pair.Key) != pair.Value)
                    throw new Exception("An unrelated component changed: " + pair.Key);
            string validation = PolishGameSceneMainOffice.Validate();
            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene)) throw new IOException("Could not save aligned scene.");
            Undo.CollapseUndoOperations(undo);
            string report = "Aligned seven room floors, perimeter floor boundary and existing decorative wall joints.\n" +
                "PASS: " + protectedState.Count + " unrelated original components unchanged, including colliders, entries, furniture, labels, player and UI.\n" + validation;
            File.WriteAllText("DesignReferences/GameScene/AlignmentFix/Validation.txt", report);
            return report;
        }
        catch { Undo.RevertAllDownToGroup(undo); throw; }
    }

    static Bounds B(string name) => original[name];

    static void Wall(string name, bool horizontal, float axis, float start, float end, bool joinStart, bool joinEnd)
    {
        var wall = partitions.Find(name);
        var bounds = B(name);
        float thickness = horizontal ? bounds.size.y : bounds.size.x;
        float half = thickness * 0.5f;
        float min = start - (joinStart ? half : 0), max = end + (joinEnd ? half : 0);
        var center = horizontal ? new Vector2((min + max) * 0.5f, axis) : new Vector2(axis, (min + max) * 0.5f);
        var size = horizontal ? new Vector2(max - min, thickness) : new Vector2(thickness, max - min);
        Fit(wall.Find("TimberFrame").GetComponent<SpriteRenderer>(), Box(center, size));
        Fit(wall.Find("CreamInfill").GetComponent<SpriteRenderer>(), Box(center, size - Vector2.one * 0.075f));
        Fit(wall.Find("Shadow").GetComponent<SpriteRenderer>(), Box(center + new Vector2(0.025f, -0.045f), size + Vector2.one * 0.035f));
        // Stop the cap highlight at joined corners so it does not protrude into the perpendicular wall.
        float capStart = joinStart ? start + half : start + 0.02f;
        float capEnd = joinEnd ? end - half : end - 0.02f;
        var capCenter = horizontal ? new Vector2((capStart + capEnd) * 0.5f, axis + 0.065f) : new Vector2(axis - 0.06f, (capStart + capEnd) * 0.5f);
        var capSize = horizontal ? new Vector2(capEnd - capStart, 0.023f) : new Vector2(0.023f, capEnd - capStart);
        Fit(wall.Find("CapHighlight").GetComponent<SpriteRenderer>(), Box(capCenter, capSize));
    }

    static void Floor(string name, float left, float right, float bottom, float top)
    {
        var floor = background.Find(name + "AreaRug");
        // Extend beneath the wall face instead of leaving strips of corridor flooring inside rooms.
        Fit(floor.Find("Border").GetComponent<SpriteRenderer>(), Rect.MinMaxRect(left, bottom, right, top));
        Fit(floor.Find("Surface").GetComponent<SpriteRenderer>(), Rect.MinMaxRect(left + 0.035f, bottom + 0.035f, right - 0.035f, top - 0.035f));
    }

    static void EnsureOutsideBackdrop(float left, float right, float bottom, float top)
    {
        var existing = background.Find("OutsidePerimeterBackdrop");
        if (existing != null) return;
        var go = new GameObject("OutsidePerimeterBackdrop");
        Undo.RegisterCreatedObjectUndo(go, "Add neutral outside-office background");
        go.transform.SetParent(background, false);
        var renderer = go.AddComponent<SpriteRenderer>();
        renderer.sprite = partitions.Find("Wall_WallLeft/TimberFrame").GetComponent<SpriteRenderer>().sprite;
        ColorUtility.TryParseHtmlString("#B2A58D", out Color color);
        renderer.color = color; renderer.sortingOrder = -21;
        Fit(renderer, Rect.MinMaxRect(left - 2, bottom - 2, right + 2, top + 2));
    }

    static Rect Box(Vector2 center, Vector2 size) => new Rect(center - size * 0.5f, size);
    static void Fit(SpriteRenderer renderer, Rect rect)
    {
        if (rect.width <= 0 || rect.height <= 0) throw new Exception("Invalid aligned surface: " + renderer.name);
        var t = renderer.transform;
        var b = renderer.bounds;
        if (Quaternion.Angle(t.rotation, Quaternion.identity) > 0.01f) throw new Exception("Rotated surface needs manual alignment: " + renderer.name);
        Undo.RecordObject(t, "Align decorative surface");
        t.position += new Vector3(rect.center.x - b.center.x, rect.center.y - b.center.y, 0);
        t.localScale = new Vector3(t.localScale.x * rect.width / b.size.x, t.localScale.y * rect.height / b.size.y, t.localScale.z);
        EditorUtility.SetDirty(t);
    }
}
