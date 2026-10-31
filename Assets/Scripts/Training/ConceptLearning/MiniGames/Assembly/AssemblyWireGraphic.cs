using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

/// <summary>A UI polyline whose click target follows the wire, not its bounding box.</summary>
[RequireComponent(typeof(CanvasRenderer))]
public sealed class AssemblyWireGraphic : MaskableGraphic
{
    private readonly List<Vector2> points = new List<Vector2>();
    private float thickness = 4f;
    private float hitWidth = 12f;

    public void SetPath(IList<Vector2> path, float lineThickness, float clickWidth)
    {
        points.Clear();
        if (path != null) points.AddRange(path);
        thickness = Mathf.Max(1f, lineThickness);
        hitWidth = Mathf.Max(thickness, clickWidth);
        SetVerticesDirty();
    }

    public Vector2 BadgePosition
    {
        get
        {
            // Longest exterior segment provides a stable, uncluttered delete target.
            float longest = -1f;
            Vector2 position = points.Count > 1 ? (points[0] + points[points.Count - 1]) * .5f : Vector2.zero;
            for (int i = 2; i < points.Count - 1; i++)
            {
                float length = (points[i] - points[i - 1]).sqrMagnitude;
                if (length <= longest) continue;
                longest = length;
                position = (points[i] + points[i - 1]) * .5f;
            }
            return position;
        }
    }

    protected override void OnPopulateMesh(VertexHelper helper)
    {
        helper.Clear();
        for (int i = 1; i < points.Count; i++)
        {
            Vector2 delta = points[i] - points[i - 1];
            if (delta.sqrMagnitude < .0001f) continue;
            Vector2 normal = new Vector2(-delta.y, delta.x).normalized * (thickness * .5f);
            // Square joins overlap by half a stroke and leave no cracks at corners.
            Vector2 extension = delta.normalized * (thickness * .5f);
            Vector2 a = points[i - 1] - (i > 1 ? extension : Vector2.zero);
            Vector2 b = points[i] + (i < points.Count - 1 ? extension : Vector2.zero);
            int vertex = helper.currentVertCount;
            helper.AddVert(a - normal, color, Vector2.zero);
            helper.AddVert(a + normal, color, Vector2.zero);
            helper.AddVert(b + normal, color, Vector2.zero);
            helper.AddVert(b - normal, color, Vector2.zero);
            helper.AddTriangle(vertex, vertex + 1, vertex + 2);
            helper.AddTriangle(vertex, vertex + 2, vertex + 3);
        }
    }

    public override bool Raycast(Vector2 screenPoint, Camera eventCamera)
    {
        if (points.Count < 2 || !base.Raycast(screenPoint, eventCamera)
            || !RectTransformUtility.ScreenPointToLocalPointInRectangle(rectTransform, screenPoint, eventCamera, out var point))
            return false;
        // Do not let the deletion target cover either endpoint's port button.
        if (Vector2.Distance(point, points[0]) < hitWidth * .5f
            || Vector2.Distance(point, points[points.Count - 1]) < hitWidth * .5f)
            return false;
        float threshold = hitWidth * hitWidth * .25f;
        for (int i = 1; i < points.Count; i++)
        {
            Vector2 delta = points[i] - points[i - 1];
            float t = delta.sqrMagnitude > .0001f
                ? Mathf.Clamp01(Vector2.Dot(point - points[i - 1], delta) / delta.sqrMagnitude) : 0f;
            if ((point - points[i - 1] - delta * t).sqrMagnitude <= threshold) return true;
        }
        return false;
    }
}
