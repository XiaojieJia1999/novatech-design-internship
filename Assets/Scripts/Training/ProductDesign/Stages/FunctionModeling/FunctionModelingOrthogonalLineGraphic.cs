using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>One retained mesh per connection, including dashes and arrow; hit testing follows the route.</summary>
[RequireComponent(typeof(CanvasRenderer))]
public class FunctionModelingOrthogonalLineGraphic : MaskableGraphic, IPointerClickHandler
{
    [Min(2f)] public float lineWidth = 4f;
    [Min(4f)] public float hitRadius = 12f;
    public string flowType = "signal";
    public bool emphasized;
    public bool routingObstructed;
    private readonly List<Vector2> points = new List<Vector2>();
    public IReadOnlyList<Vector2> Points => points;
    public Action LeftClicked;
    public Action RightClicked;

    public void SetRoute(IList<Vector2> route, string type)
    {
        points.Clear(); if (route != null) points.AddRange(route);
        flowType = string.IsNullOrEmpty(type) ? "signal" : type.ToLowerInvariant();
        SetVerticesDirty();
    }

    public bool ContainsLocalPoint(Vector2 point)
    {
        float radius = hitRadius / Mathf.Max(.3f, transform.lossyScale.x);
        for (int i = 1; i < points.Count; i++)
            if (FunctionModelingOrthogonalRouter.DistanceToSegment(point, points[i - 1], points[i]) <= radius) return true;
        return false;
    }

    public override bool Raycast(Vector2 screenPoint, Camera eventCamera)
    {
        if (!base.Raycast(screenPoint, eventCamera)) return false;
        return RectTransformUtility.ScreenPointToLocalPointInRectangle(rectTransform, screenPoint, eventCamera, out Vector2 p) && ContainsLocalPoint(p);
    }

    public void OnPointerClick(PointerEventData eventData)
    {
        if (ConceptRoomPauseController.IsGameplayInputBlocked) return;
        if (eventData.button == PointerEventData.InputButton.Right) RightClicked?.Invoke();
        else if (eventData.button == PointerEventData.InputButton.Left) LeftClicked?.Invoke();
    }

    protected override void OnPopulateMesh(VertexHelper vh)
    {
        vh.Clear(); if (points.Count < 2) return;
        var body = new List<Vector2>(points);
        Vector2 end = points[points.Count - 1];
        Vector2 direction = (end - points[points.Count - 2]).normalized;
        float trim = Mathf.Min(20f, Vector2.Distance(end, points[points.Count - 2]) * .75f);
        body[body.Count - 1] -= direction * trim;
        if (emphasized)
            DrawPath(vh, body, lineWidth + 10f, new Color(1f, .78f, .12f, .65f), false);
        if (flowType == "material")
        {
            DrawPath(vh, Offset(body, 5f), lineWidth, color, false);
            DrawPath(vh, Offset(body, -5f), lineWidth, color, false);
        }
        else DrawPath(vh, body, lineWidth, color, flowType == "signal");
        Vector2 normal = new Vector2(-direction.y, direction.x);
        Vector2 tip = end, tail = end - direction * 25f;
        Triangle(vh, tip, tail + normal * 12f, tail - normal * 12f, color);
        if (flowType == "material")
            Triangle(vh, tip - direction * 7f, tail + direction * 4f + normal * 6f, tail + direction * 4f - normal * 6f, Color.white);
        if (routingObstructed)
        {
            int longest = 1;
            for (int i = 2; i < points.Count; i++)
                if ((points[i] - points[i - 1]).sqrMagnitude > (points[longest] - points[longest - 1]).sqrMagnitude) longest = i;
            Vector2 center = (points[longest] + points[longest - 1]) * .5f;
            Triangle(vh, center + Vector2.up * 14f, center + new Vector2(-14f, -10f), center + new Vector2(14f, -10f), new Color(1f, .64f, .04f));
            Quad(vh, center + Vector2.up * 5f, center - Vector2.up * 2f, 3f, Color.black);
        }
    }

    private static List<Vector2> Offset(IList<Vector2> path, float offset)
    {
        var result = new List<Vector2>();
        for (int i = 0; i < path.Count; i++)
        {
            Vector2 incoming = i == 0 ? (path[1] - path[0]).normalized : (path[i] - path[i - 1]).normalized;
            Vector2 outgoing = i == path.Count - 1 ? incoming : (path[i + 1] - path[i]).normalized;
            Vector2 n1 = new Vector2(-incoming.y, incoming.x), n2 = new Vector2(-outgoing.y, outgoing.x);
            Vector2 miter = n1 + n2;
            float divisor = Vector2.Dot(miter, n1);
            result.Add(path[i] + (Mathf.Abs(divisor) < .01f ? n1 : miter / divisor) * offset);
        }
        return result;
    }

    private static void DrawPath(VertexHelper vh, IList<Vector2> path, float width, Color tint, bool dashed)
    {
        float phase = 0f;
        for (int i = 1; i < path.Count; i++)
        {
            Vector2 delta = path[i] - path[i - 1]; float length = delta.magnitude;
            if (length < .01f) continue;
            Vector2 direction = delta / length;
            if (!dashed) Quad(vh, path[i - 1], path[i], width, tint);
            else
            {
                float at = 0f;
                while (at < length)
                {
                    float cycle = phase % 30f;
                    float step = Mathf.Min(length - at, (cycle < 18f ? 18f : 30f) - cycle);
                    if (step < .001f) step = .001f;
                    if (cycle < 18f) Quad(vh, path[i - 1] + direction * at, path[i - 1] + direction * (at + step), width, tint);
                    at += step; phase += step;
                }
            }
        }
    }

    private static void Quad(VertexHelper vh, Vector2 a, Vector2 b, float width, Color tint)
    {
        Vector2 d = (b - a).normalized, n = new Vector2(-d.y, d.x) * width * .5f;
        int index = vh.currentVertCount;
        vh.AddVert(a - n, tint, Vector2.zero); vh.AddVert(a + n, tint, Vector2.zero);
        vh.AddVert(b + n, tint, Vector2.zero); vh.AddVert(b - n, tint, Vector2.zero);
        vh.AddTriangle(index, index + 1, index + 2); vh.AddTriangle(index, index + 2, index + 3);
    }
    private static void Triangle(VertexHelper vh, Vector2 a, Vector2 b, Vector2 c, Color tint)
    {
        int index = vh.currentVertCount;
        vh.AddVert(a, tint, Vector2.zero); vh.AddVert(b, tint, Vector2.zero); vh.AddVert(c, tint, Vector2.zero);
        vh.AddTriangle(index, index + 1, index + 2);
    }
}
