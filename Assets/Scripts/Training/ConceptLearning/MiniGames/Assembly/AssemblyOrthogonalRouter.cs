using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>Routes axis-aligned UI wires around padded module rectangles in one shared coordinate space.</summary>
public static class AssemblyOrthogonalRouter
{
    /// <summary>
    /// Finds a deterministic route minimizing Manhattan length plus bendPenalty per turn.
    /// Start/end must already be outside module interiors; callers own the port escape stubs.
    /// Bounds and obstacle boundaries are usable, so include stroke clearance in obstacle padding.
    /// Output includes the exact endpoints and no redundant collinear points. Failure clears output.
    /// </summary>
    public static bool TryRoute(Vector2 start, Vector2 end, IList<Rect> obstacles, Rect bounds,
        float bendPenalty, List<Vector2> output)
    {
        if (output == null) throw new ArgumentNullException(nameof(output));
        output.Clear();
        if (!Finite(start.x) || !Finite(start.y) || !Finite(end.x) || !Finite(end.y)
            || !Finite(bendPenalty) || bendPenalty < 0f || !TryNormalize(bounds, out bounds)
            || bounds.width <= 0f || bounds.height <= 0f || !InsideBounds(start, bounds) || !InsideBounds(end, bounds))
            return false;

        var blockers = new List<Rect>(obstacles == null ? 0 : obstacles.Count);
        var xs = new List<float> { bounds.xMin, bounds.xMax, start.x, end.x };
        var ys = new List<float> { bounds.yMin, bounds.yMax, start.y, end.y };
        if (obstacles != null)
        {
            foreach (Rect obstacle in obstacles)
            {
                if (!TryNormalize(obstacle, out Rect rect)) return false;
                if (rect.width <= 0f || rect.height <= 0f || rect.xMax < bounds.xMin || rect.xMin > bounds.xMax
                    || rect.yMax < bounds.yMin || rect.yMin > bounds.yMax) continue;
                blockers.Add(rect);
                xs.Add(Mathf.Clamp(rect.xMin, bounds.xMin, bounds.xMax));
                xs.Add(Mathf.Clamp(rect.xMax, bounds.xMin, bounds.xMax));
                ys.Add(Mathf.Clamp(rect.yMin, bounds.yMin, bounds.yMax));
                ys.Add(Mathf.Clamp(rect.yMax, bounds.yMin, bounds.yMax));
            }
        }

        if (!PointIsClear(start, blockers) || !PointIsClear(end, blockers)) return false;
        if (start.x == end.x && start.y == end.y)
        {
            output.Add(start);
            return true;
        }

        SortUnique(xs);
        SortUnique(ys);
        int columns = xs.Count;
        int nodeCount = columns * ys.Count;
        var free = new bool[nodeCount];
        for (int y = 0; y < ys.Count; y++)
            for (int x = 0; x < columns; x++)
                free[y * columns + x] = PointIsClear(new Vector2(xs[x], ys[y]), blockers);

        // Each point has horizontal and vertical arrival states: keeping direction in the
        // search state is necessary to optimize bends rather than just distance.
        var costs = new double[nodeCount * 2];
        var turns = new int[costs.Length];
        var parents = new int[costs.Length];
        var closed = new bool[costs.Length];
        for (int i = 0; i < costs.Length; i++)
        {
            costs[i] = double.PositiveInfinity;
            turns[i] = int.MaxValue;
            parents[i] = -1;
        }
        int first = ys.BinarySearch(start.y) * columns + xs.BinarySearch(start.x);
        int last = ys.BinarySearch(end.y) * columns + xs.BinarySearch(end.x);
        var queue = new MinHeap();
        for (int axis = 0; axis < 2; axis++)
        {
            int state = first * 2 + axis;
            costs[state] = 0d;
            turns[state] = 0;
            queue.Push(new Entry(state, 0d, Distance(start, end), 0));
        }

        while (queue.Count > 0)
        {
            Entry current = queue.Pop();
            int state = current.State;
            if (closed[state] || current.Cost != costs[state] || current.Turns != turns[state]) continue;
            int node = state / 2;
            if (node == last)
            {
                WriteRoute(state, parents, xs, ys, output);
                return true;
            }
            closed[state] = true;
            int x = node % columns;
            int y = node / columns;
            Vector2 point = new Vector2(xs[x], ys[y]);

            // Stable neighbor order and heap ties make symmetrical routes reproducible.
            for (int direction = 0; direction < 4; direction++)
            {
                int nextX = x + (direction == 0 ? -1 : direction == 1 ? 1 : 0);
                int nextY = y + (direction == 2 ? -1 : direction == 3 ? 1 : 0);
                if (nextX < 0 || nextX >= columns || nextY < 0 || nextY >= ys.Count) continue;
                int nextNode = nextY * columns + nextX;
                int axis = direction < 2 ? 0 : 1;
                int nextState = nextNode * 2 + axis;
                if (!free[nextNode] || closed[nextState]) continue;
                Vector2 next = new Vector2(xs[nextX], ys[nextY]);
                if (!SegmentIsClear(point, next, blockers)) continue;
                int addedTurn = axis == state % 2 ? 0 : 1;
                int nextTurns = turns[state] + addedTurn;
                double nextCost = costs[state] + Distance(point, next) + addedTurn * (double)bendPenalty;
                if (nextCost > costs[nextState] || (nextCost == costs[nextState] && nextTurns >= turns[nextState])) continue;
                costs[nextState] = nextCost;
                turns[nextState] = nextTurns;
                parents[nextState] = state;
                queue.Push(new Entry(nextState, nextCost, nextCost + Distance(next, end), nextTurns));
            }
        }
        return false;
    }

    private static bool Finite(float value) => !float.IsNaN(value) && !float.IsInfinity(value);

    private static bool TryNormalize(Rect value, out Rect normalized)
    {
        float oppositeX = value.x + value.width;
        float oppositeY = value.y + value.height;
        normalized = Rect.MinMaxRect(Mathf.Min(value.x, oppositeX), Mathf.Min(value.y, oppositeY),
            Mathf.Max(value.x, oppositeX), Mathf.Max(value.y, oppositeY));
        return Finite(value.x) && Finite(value.y) && Finite(oppositeX) && Finite(oppositeY)
            && Finite(normalized.width) && Finite(normalized.height);
    }

    private static bool InsideBounds(Vector2 point, Rect bounds) => point.x >= bounds.xMin && point.x <= bounds.xMax
        && point.y >= bounds.yMin && point.y <= bounds.yMax;

    private static bool PointIsClear(Vector2 point, List<Rect> blockers)
    {
        foreach (Rect rect in blockers)
            if (point.x > rect.xMin && point.x < rect.xMax && point.y > rect.yMin && point.y < rect.yMax) return false;
        return true;
    }

    private static bool SegmentIsClear(Vector2 a, Vector2 b, List<Rect> blockers)
    {
        foreach (Rect rect in blockers)
        {
            if (a.y == b.y)
            {
                if (a.y > rect.yMin && a.y < rect.yMax && Mathf.Max(a.x, b.x) > rect.xMin
                    && Mathf.Min(a.x, b.x) < rect.xMax) return false;
            }
            else if (a.x > rect.xMin && a.x < rect.xMax && Mathf.Max(a.y, b.y) > rect.yMin
                && Mathf.Min(a.y, b.y) < rect.yMax) return false;
        }
        return true;
    }

    private static double Distance(Vector2 a, Vector2 b) => Math.Abs((double)a.x - b.x) + Math.Abs((double)a.y - b.y);

    private static void SortUnique(List<float> coordinates)
    {
        coordinates.Sort();
        int write = 1;
        for (int read = 1; read < coordinates.Count; read++)
            if (coordinates[read] != coordinates[write - 1]) coordinates[write++] = coordinates[read];
        coordinates.RemoveRange(write, coordinates.Count - write);
    }

    private static void WriteRoute(int state, int[] parents, List<float> xs, List<float> ys, List<Vector2> output)
    {
        while (state >= 0)
        {
            int node = state / 2;
            output.Add(new Vector2(xs[node % xs.Count], ys[node / xs.Count]));
            state = parents[state];
        }
        output.Reverse();
        int write = 0;
        for (int read = 0; read < output.Count; read++)
        {
            Vector2 point = output[read];
            if (write >= 2)
            {
                Vector2 a = output[write - 2];
                Vector2 b = output[write - 1];
                if ((a.x == b.x && b.x == point.x) || (a.y == b.y && b.y == point.y))
                {
                    output[write - 1] = point;
                    continue;
                }
            }
            output[write++] = point;
        }
        output.RemoveRange(write, output.Count - write);
    }

    private struct Entry
    {
        public readonly int State;
        public readonly double Cost;
        public readonly double Estimate;
        public readonly int Turns;
        public Entry(int state, double cost, double estimate, int turns)
        {
            State = state;
            Cost = cost;
            Estimate = estimate;
            Turns = turns;
        }
    }

    private sealed class MinHeap
    {
        private readonly List<Entry> entries = new List<Entry>();
        public int Count => entries.Count;

        private static bool Before(Entry a, Entry b)
        {
            int cost = a.Estimate.CompareTo(b.Estimate);
            if (cost != 0) return cost < 0;
            int turns = a.Turns.CompareTo(b.Turns);
            if (turns != 0) return turns < 0;
            return a.State < b.State;
        }

        public void Push(Entry value)
        {
            int index = entries.Count;
            entries.Add(value);
            while (index > 0)
            {
                int parent = (index - 1) / 2;
                if (!Before(value, entries[parent])) break;
                entries[index] = entries[parent];
                index = parent;
            }
            entries[index] = value;
        }

        public Entry Pop()
        {
            Entry result = entries[0];
            Entry last = entries[entries.Count - 1];
            entries.RemoveAt(entries.Count - 1);
            if (entries.Count == 0) return result;
            int index = 0;
            while (index * 2 + 1 < entries.Count)
            {
                int child = index * 2 + 1;
                if (child + 1 < entries.Count && Before(entries[child + 1], entries[child])) child++;
                if (!Before(entries[child], last)) break;
                entries[index] = entries[child];
                index = child;
            }
            entries[index] = last;
            return result;
        }
    }
}
