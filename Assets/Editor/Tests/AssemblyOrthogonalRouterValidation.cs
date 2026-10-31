using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

/// <summary>Pure routing checks, including comparison with a separate dense-grid shortest-path oracle.</summary>
public static class AssemblyOrthogonalRouterValidation
{
    [MenuItem("Tools/Training/Validate Assembly Orthogonal Router")]
    private static void FromMenu() => Debug.Log(Execute());

    public static string Execute()
    {
        int checks = 0;
        var bounds = new Rect(0, 0, 100, 100);
        var empty = new List<Rect>();
        var path = Validate("Straight horizontal", new Vector2(10, 50), new Vector2(90, 50), empty, bounds, 12, true, ref checks);
        Check(path.Count == 2 && Length(path) == 80, "A straight wire needs no turns.", ref checks);
        path = Validate("Straight vertical", new Vector2(50, 10), new Vector2(50, 90), empty, bounds, 12, true, ref checks);
        Check(path.Count == 2 && Length(path) == 80, "Vertical wires retain their direction.", ref checks);
        path = Validate("Diagonal endpoints", new Vector2(10, 20), new Vector2(80, 90), empty, bounds, 12, true, ref checks);
        Check(path.Count == 3 && Length(path) == 140, "Diagonal endpoints use one orthogonal turn.", ref checks);
        path = Validate("Coincident endpoints", new Vector2(10, 20), new Vector2(10, 20), empty, bounds, 12, true, ref checks);
        Check(path.Count == 1, "Coincident escape points yield a single point.", ref checks);

        var center = new List<Rect> { new Rect(40, 30, 20, 40) };
        path = Validate("Detour around a module", new Vector2(10, 50), new Vector2(90, 50), center, bounds, 12, true, ref checks);
        Check(path.Count == 4 && Length(path) == 120, "The module detour chooses the shortest two-turn path.", ref checks);
        Validate("Endpoint inside module", new Vector2(50, 50), new Vector2(90, 50), center, bounds, 12, false, ref checks);
        Validate("Endpoint at padded boundary", new Vector2(40, 50), new Vector2(90, 50), center, bounds, 12, true, ref checks);
        Validate("Full-height obstruction", new Vector2(10, 50), new Vector2(90, 50),
            new List<Rect> { new Rect(40, -1, 20, 102) }, bounds, 12, false, ref checks);
        Validate("Overlapping obstacles", new Vector2(10, 50), new Vector2(90, 50),
            new List<Rect> { new Rect(30, 20, 30, 40), new Rect(50, 40, 20, 40) }, bounds, 12, true, ref checks);
        path = Validate("Narrow open passage", new Vector2(10, 50), new Vector2(90, 50),
            new List<Rect> { new Rect(40, 0, 20, 49.75f), new Rect(40, 50.25f, 20, 49.75f) }, bounds, 12, true, ref checks);
        Check(path.Count == 2, "Subpixel coordinate compression keeps a real open passage.", ref checks);
        Validate("Outside workspace", new Vector2(-1, 50), new Vector2(90, 50), empty, bounds, 12, false, ref checks);
        Validate("Negative coordinate workspace", new Vector2(-90, -50), new Vector2(-10, -50),
            new List<Rect> { new Rect(-60, -70, 20, 40) }, new Rect(-100, -100, 100, 100), 12, true, ref checks);

        path.Add(Vector2.one);
        Check(!AssemblyOrthogonalRouter.TryRoute(Vector2.zero, Vector2.one, empty, bounds, float.NaN, path) && path.Count == 0,
            "Invalid penalties reject the request and clear any previous route.", ref checks);
        Check(!AssemblyOrthogonalRouter.TryRoute(Vector2.zero, Vector2.one,
                new List<Rect> { new Rect(float.NaN, 0, 1, 1) }, bounds, 0, path) && path.Count == 0,
            "Invalid obstacle geometry fails safely.", ref checks);

        // Integer-coordinate cases can be independently solved on a 1-unit grid.
        // This verifies path existence and weighted optimality, not just the router's own helpers.
        var random = new System.Random(851731);
        const int side = 12;
        for (int sample = 0; sample < 48; sample++)
        {
            var blockers = new List<Rect>();
            for (int i = 0; i < 5; i++)
                blockers.Add(new Rect(random.Next(1, side), random.Next(-1, side), random.Next(1, 4), random.Next(1, 6)));
            var start = new Vector2(0, random.Next(side + 1));
            var end = new Vector2(side, random.Next(side + 1));
            float bendPenalty = sample % 3 == 0 ? 0 : sample % 3 == 1 ? 2 : 7;
            double expectedCost = DenseMinimumCost(start, end, blockers, side, bendPenalty);
            path = Validate("Dense oracle sample " + sample, start, end, blockers, new Rect(0, 0, side, side),
                bendPenalty, !double.IsPositiveInfinity(expectedCost), ref checks);
            if (path.Count > 0)
            {
                double actualCost = Length(path) + Math.Max(0, path.Count - 2) * bendPenalty;
                Check(Math.Abs(actualCost - expectedCost) < 0.0001,
                    "Compressed search matches independent weighted shortest path in sample " + sample + ".", ref checks);
            }
        }
        return $"Assembly orthogonal router: {checks} checks passed, including 48 independent shortest-path comparisons. No scenes or saved data changed.";
    }

    private static List<Vector2> Validate(string label, Vector2 start, Vector2 end, List<Rect> blockers,
        Rect bounds, float penalty, bool expected, ref int checks)
    {
        var result = new List<Vector2> { new Vector2(-999, -999) };
        bool found = AssemblyOrthogonalRouter.TryRoute(start, end, blockers, bounds, penalty, result);
        Check(found == expected, label + ": route existence is correct.", ref checks);
        if (!found)
        {
            Check(result.Count == 0, label + ": impossible routes do not leave stale visible wires.", ref checks);
            return result;
        }
        Check(result.Count > 0 && Same(result[0], start) && Same(result[result.Count - 1], end),
            label + ": exact escape endpoints are preserved.", ref checks);
        foreach (Vector2 point in result)
            Check(point.x >= bounds.xMin && point.x <= bounds.xMax && point.y >= bounds.yMin && point.y <= bounds.yMax,
                label + ": every waypoint stays in the workspace.", ref checks);
        for (int i = 1; i < result.Count; i++)
        {
            Vector2 a = result[i - 1];
            Vector2 b = result[i];
            Check(!Same(a, b) && (a.x == b.x || a.y == b.y), label + ": segments are nonempty and axis aligned.", ref checks);
            foreach (Rect rect in blockers)
            {
                bool intersects = a.y == b.y
                    ? a.y > rect.yMin && a.y < rect.yMax && Math.Max(a.x, b.x) > rect.xMin && Math.Min(a.x, b.x) < rect.xMax
                    : a.x > rect.xMin && a.x < rect.xMax && Math.Max(a.y, b.y) > rect.yMin && Math.Min(a.y, b.y) < rect.yMax;
                Check(!intersects, label + ": no segment crosses an obstacle interior.", ref checks);
            }
            if (i >= 2)
                Check(!(result[i - 2].x == a.x && a.x == b.x) && !(result[i - 2].y == a.y && a.y == b.y),
                    label + ": redundant collinear waypoints are removed.", ref checks);
        }
        var repeated = new List<Vector2>();
        Check(AssemblyOrthogonalRouter.TryRoute(start, end, blockers, bounds, penalty, repeated)
            && result.Count == repeated.Count, label + ": repeated routing has stable length.", ref checks);
        for (int i = 0; i < result.Count; i++)
            Check(Same(result[i], repeated[i]), label + ": route tie-breaking is deterministic.", ref checks);
        return result;
    }

    private static double DenseMinimumCost(Vector2 start, Vector2 end, List<Rect> blockers, int side, float penalty)
    {
        int width = side + 1;
        int stateCount = width * width * 2;
        var distances = new double[stateCount];
        var settled = new bool[stateCount];
        for (int i = 0; i < stateCount; i++) distances[i] = double.PositiveInfinity;
        int first = ((int)start.y * width + (int)start.x) * 2;
        distances[first] = distances[first + 1] = 0;
        if (PointBlocked(start, blockers) || PointBlocked(end, blockers)) return double.PositiveInfinity;
        for (int iteration = 0; iteration < stateCount; iteration++)
        {
            int current = -1;
            for (int i = 0; i < stateCount; i++)
                if (!settled[i] && !double.IsPositiveInfinity(distances[i])
                    && (current < 0 || distances[i] < distances[current])) current = i;
            if (current < 0) break;
            settled[current] = true;
            int node = current / 2;
            var point = new Vector2(node % width, node / width);
            if (Same(point, end)) return distances[current];
            for (int direction = 0; direction < 4; direction++)
            {
                Vector2 next = point + (direction == 0 ? Vector2.left : direction == 1 ? Vector2.right
                    : direction == 2 ? Vector2.down : Vector2.up);
                if (next.x < 0 || next.x > side || next.y < 0 || next.y > side
                    || PointBlocked(next, blockers) || PointBlocked((point + next) * 0.5f, blockers)) continue;
                int axis = direction < 2 ? 0 : 1;
                int nextState = ((int)next.y * width + (int)next.x) * 2 + axis;
                double candidate = distances[current] + 1 + (current % 2 == axis ? 0 : penalty);
                if (candidate < distances[nextState]) distances[nextState] = candidate;
            }
        }
        return double.PositiveInfinity;
    }

    private static bool PointBlocked(Vector2 point, List<Rect> blockers)
    {
        foreach (Rect rect in blockers)
            if (point.x > rect.xMin && point.x < rect.xMax && point.y > rect.yMin && point.y < rect.yMax) return true;
        return false;
    }

    private static bool Same(Vector2 a, Vector2 b) => a.x == b.x && a.y == b.y;

    private static double Length(List<Vector2> path)
    {
        double length = 0;
        for (int i = 1; i < path.Count; i++)
            length += Math.Abs((double)path[i].x - path[i - 1].x) + Math.Abs((double)path[i].y - path[i - 1].y);
        return length;
    }

    private static void Check(bool condition, string message, ref int checks)
    {
        if (!condition) throw new InvalidOperationException("Assembly router validation failed: " + message);
        checks++;
    }
}
