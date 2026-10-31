using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>Pure geometry router. It sees only rectangles and already visible routes, never assessment answers.</summary>
public static class FunctionModelingOrthogonalRouter
{
    public struct Segment
    {
        public Vector2 a, b;
        public Segment(Vector2 a, Vector2 b) { this.a = a; this.b = b; }
    }

    public sealed class Settings
    {
        public float laneSpacing = 18f;
        public float bendPenalty = 38f;
        public float overlapPenalty = 12f;
        public float crossingPenalty = 85f;
    }

    // Gate points are beyond their own module's clearance rectangle. The first and last
    // horizontal stubs intentionally pass through that module's port clearance only.
    public static List<Vector2> Route(Vector2 start, Vector2 startGate, Vector2 endGate, Vector2 end,
        IList<Rect> obstacles, IList<Segment> occupied, Settings settings)
    {
        var xs = new List<float> { startGate.x, endGate.x };
        var ys = new List<float> { startGate.y, endGate.y };
        float lane = Mathf.Max(8f, settings.laneSpacing);
        for (int i = 0; i < obstacles.Count; i++)
        {
            Rect r = obstacles[i];
            xs.Add(r.xMin); xs.Add(r.xMax);
            xs.Add(r.xMin - lane); xs.Add(r.xMax + lane);
            ys.Add(r.yMin); ys.Add(r.yMax);
            ys.Add(r.yMin - lane); ys.Add(r.yMax + lane);
        }
        AddMidpoints(xs, lane); AddMidpoints(ys, lane);
        // Most diagrams need at most one horizontal or vertical channel. Try those
        // first, including congestion cost, before constructing the full search grid.
        List<Vector2> simple = FindSimpleRoute(startGate, endGate, xs, ys, obstacles, occupied, settings);
        if (simple != null)
        {
            simple.Insert(0, start); simple.Add(end);
            return Simplify(simple);
        }
        int nx = xs.Count, ny = ys.Count;
        var nodes = new Vector2[nx * ny];
        var blocked = new bool[nodes.Length];
        for (int y = 0; y < ny; y++)
            for (int x = 0; x < nx; x++)
            {
                int id = y * nx + x;
                nodes[id] = new Vector2(xs[x], ys[y]);
                for (int k = 0; k < obstacles.Count; k++)
                    if (Inside(nodes[id], obstacles[k])) { blocked[id] = true; break; }
            }

        int begin = Nearest(xs, startGate.x) + nx * Nearest(ys, startGate.y);
        int goal = Nearest(xs, endGate.x) + nx * Nearest(ys, endGate.y);
        int stateCount = nodes.Length * 2;
        var costs = new float[stateCount];
        var previous = new int[stateCount];
        for (int i = 0; i < stateCount; i++) { costs[i] = float.PositiveInfinity; previous[i] = -1; }
        var open = new MinHeap();
        costs[begin * 2] = 0;
        open.Push(begin * 2, Manhattan(startGate, endGate));
        int finish = -1;
        while (open.Count > 0)
        {
            HeapItem item = open.Pop();
            int state = item.id, node = state / 2, direction = state % 2;
            if (item.cost > costs[state] + Manhattan(nodes[node], endGate) + .01f) continue;
            if (node == goal) { finish = state; break; }
            int x = node % nx, y = node / nx;
            for (int move = 0; move < 4; move++)
            {
                if (node == begin && move == 1) continue;
                int xx = x + (move == 0 ? 1 : move == 1 ? -1 : 0);
                int yy = y + (move == 2 ? 1 : move == 3 ? -1 : 0);
                if (xx < 0 || xx >= nx || yy < 0 || yy >= ny) continue;
                int next = yy * nx + xx, nextDir = move < 2 ? 0 : 1;
                if (next == goal && move == 1) continue;
                if (blocked[next] || !IsClear(nodes[node], nodes[next], obstacles)) continue;
                float cost = costs[state] + Manhattan(nodes[node], nodes[next]);
                if (nextDir != direction) cost += settings.bendPenalty;
                if (next == goal && nextDir != 0) cost += settings.bendPenalty;
                cost += Congestion(nodes[node], nodes[next], occupied, settings);
                int nextState = next * 2 + nextDir;
                if (cost + .001f >= costs[nextState]) continue;
                costs[nextState] = cost; previous[nextState] = state;
                open.Push(nextState, cost + Manhattan(nodes[next], endGate));
            }
        }
        if (finish < 0) return new List<Vector2>(); // Overlapping modules can make a port inaccessible.
        var reverse = new List<Vector2>();
        for (int s = finish; s >= 0; s = previous[s]) reverse.Add(nodes[s / 2]);
        reverse.Reverse();
        reverse.Insert(0, start); reverse.Add(end);
        return Simplify(reverse);
    }

    private static List<Vector2> FindSimpleRoute(Vector2 start, Vector2 end, List<float> xs, List<float> ys,
        IList<Rect> obstacles, IList<Segment> occupied, Settings settings)
    {
        List<Vector2> best = null;
        float bestCost = float.PositiveInfinity;
        foreach (float x in xs)
        {
            if (x < start.x - .01f || x > end.x + .01f) continue;
            Consider(new[] { start, new Vector2(x, start.y), new Vector2(x, end.y), end }, obstacles, occupied, settings, ref bestCost, ref best);
        }
        foreach (float y in ys)
            Consider(new[] { start, new Vector2(start.x, y), new Vector2(end.x, y), end }, obstacles, occupied, settings, ref bestCost, ref best);
        return best;
    }

    private static void Consider(IList<Vector2> candidate, IList<Rect> obstacles, IList<Segment> occupied,
        Settings settings, ref float bestCost, ref List<Vector2> best)
    {
        float cost = 0f;
        int previousDirection = 0;
        for (int i = 1; i < candidate.Count; i++)
        {
            if ((candidate[i] - candidate[i - 1]).sqrMagnitude < .01f) continue;
            if (!IsClear(candidate[i - 1], candidate[i], obstacles)) return;
            int direction = Mathf.Abs(candidate[i].y - candidate[i - 1].y) < .01f ? 0 : 1;
            if (direction != previousDirection) cost += settings.bendPenalty;
            previousDirection = direction;
            cost += Manhattan(candidate[i - 1], candidate[i]) + Congestion(candidate[i - 1], candidate[i], occupied, settings);
            if (cost >= bestCost) return;
        }
        if (previousDirection != 0) cost += settings.bendPenalty;
        if (cost >= bestCost) return;
        bestCost = cost; best = new List<Vector2>(candidate);
    }

    public static bool IsClear(Vector2 a, Vector2 b, IList<Rect> obstacles)
    {
        for (int i = 0; i < obstacles.Count; i++)
        {
            Rect r = obstacles[i];
            if (Mathf.Abs(a.y - b.y) < .01f)
            {
                if (a.y > r.yMin + .01f && a.y < r.yMax - .01f &&
                    Mathf.Max(a.x, b.x) > r.xMin + .01f && Mathf.Min(a.x, b.x) < r.xMax - .01f) return false;
            }
            else if (a.x > r.xMin + .01f && a.x < r.xMax - .01f &&
                     Mathf.Max(a.y, b.y) > r.yMin + .01f && Mathf.Min(a.y, b.y) < r.yMax - .01f) return false;
        }
        return true;
    }

    public static float DistanceToSegment(Vector2 point, Vector2 a, Vector2 b)
    {
        Vector2 d = b - a;
        float t = d.sqrMagnitude < .001f ? 0f : Mathf.Clamp01(Vector2.Dot(point - a, d) / d.sqrMagnitude);
        return Vector2.Distance(point, a + d * t);
    }

    public static List<Vector2> Simplify(IList<Vector2> source)
    {
        var result = new List<Vector2>();
        foreach (Vector2 p in source)
        {
            if (result.Count > 0 && (result[result.Count - 1] - p).sqrMagnitude < .01f) continue;
            while (result.Count > 1)
            {
                Vector2 a = result[result.Count - 2], b = result[result.Count - 1];
                if (Mathf.Abs((b.x - a.x) * (p.y - b.y) - (b.y - a.y) * (p.x - b.x)) > .01f ||
                    Vector2.Dot(b - a, p - b) < 0f) break;
                result.RemoveAt(result.Count - 1);
            }
            result.Add(p);
        }
        return result;
    }

    private static float Congestion(Vector2 a, Vector2 b, IList<Segment> occupied, Settings settings)
    {
        float cost = 0f;
        bool horizontal = Mathf.Abs(a.y - b.y) < .01f;
        for (int i = 0; i < occupied.Count; i++)
        {
            Segment s = occupied[i];
            bool otherHorizontal = Mathf.Abs(s.a.y - s.b.y) < .01f;
            if (horizontal == otherHorizontal)
            {
                float distance = horizontal ? Mathf.Abs(a.y - s.a.y) : Mathf.Abs(a.x - s.a.x);
                if (distance >= settings.laneSpacing - .1f) continue;
                float overlap = horizontal
                    ? Mathf.Min(Mathf.Max(a.x, b.x), Mathf.Max(s.a.x, s.b.x)) - Mathf.Max(Mathf.Min(a.x, b.x), Mathf.Min(s.a.x, s.b.x))
                    : Mathf.Min(Mathf.Max(a.y, b.y), Mathf.Max(s.a.y, s.b.y)) - Mathf.Max(Mathf.Min(a.y, b.y), Mathf.Min(s.a.y, s.b.y));
                if (overlap > 0f) cost += overlap * settings.overlapPenalty * (1f - distance / settings.laneSpacing);
            }
            else
            {
                Vector2 h1 = horizontal ? a : s.a, h2 = horizontal ? b : s.b;
                Vector2 v1 = horizontal ? s.a : a, v2 = horizontal ? s.b : b;
                if (v1.x > Mathf.Min(h1.x, h2.x) + .01f && v1.x < Mathf.Max(h1.x, h2.x) - .01f &&
                    h1.y > Mathf.Min(v1.y, v2.y) + .01f && h1.y < Mathf.Max(v1.y, v2.y) - .01f)
                    cost += settings.crossingPenalty;
            }
        }
        return cost;
    }

    private static bool Inside(Vector2 p, Rect r) => p.x > r.xMin + .01f && p.x < r.xMax - .01f && p.y > r.yMin + .01f && p.y < r.yMax - .01f;
    private static float Manhattan(Vector2 a, Vector2 b) => Mathf.Abs(a.x - b.x) + Mathf.Abs(a.y - b.y);
    private static int Nearest(List<float> values, float value) { for (int i = 0; i < values.Count; i++) if (Mathf.Abs(values[i] - value) < .01f) return i; return 0; }
    private static void AddMidpoints(List<float> values, float lane)
    {
        values.Sort();
        for (int i = values.Count - 1; i > 0; i--) if (Mathf.Abs(values[i] - values[i - 1]) < .01f) values.RemoveAt(i);
        int count = values.Count;
        for (int i = 1; i < count; i++) if (values[i] - values[i - 1] > lane * 2.1f) values.Add((values[i] + values[i - 1]) * .5f);
        values.Add(values[0] - lane * 2f); values.Add(values[count - 1] + lane * 2f);
        values.Sort();
    }

    private struct HeapItem { public int id; public float cost; public HeapItem(int id, float cost) { this.id = id; this.cost = cost; } }
    private sealed class MinHeap
    {
        private readonly List<HeapItem> items = new List<HeapItem>();
        public int Count => items.Count;
        public void Push(int id, float cost)
        {
            var value = new HeapItem(id, cost); int i = items.Count; items.Add(value);
            while (i > 0) { int p = (i - 1) / 2; if (items[p].cost <= cost) break; items[i] = items[p]; i = p; } items[i] = value;
        }
        public HeapItem Pop()
        {
            HeapItem result = items[0], last = items[items.Count - 1]; items.RemoveAt(items.Count - 1);
            int i = 0;
            while (i * 2 + 1 < items.Count)
            {
                int child = i * 2 + 1;
                if (child + 1 < items.Count && items[child + 1].cost < items[child].cost) child++;
                if (last.cost <= items[child].cost) break;
                items[i] = items[child]; i = child;
            }
            if (items.Count > 0) items[i] = last;
            return result;
        }
    }
}
