using System.Collections.Generic;
using UnityEngine;

namespace UnityStandardAssets._2D
{
    // A valid viewport can touch the outline at a screen corner or a polygon vertex.
    internal sealed class CameraBounds
    {
        private const float Epsilon = 0.00001f;
        private readonly Vector2[] outline;
        private readonly Vector2 half;
        private readonly List<Edge> contacts = new List<Edge>();
        private readonly List<Vector2> corners = new List<Vector2>();
        public bool Fits => corners.Count > 0;

        private readonly struct Edge
        {
            public readonly Vector2 a, delta;
            public Edge(Vector2 start, Vector2 end)
            {
                a = start;
                delta = end - start;
            }

            public Vector2 Closest(Vector2 p) =>
                a + delta * Mathf.Clamp01(Vector2.Dot(p - a, delta) / delta.sqrMagnitude);
        }

        public CameraBounds(Vector2[] points, Vector2 halfSize)
        {
            outline = points;
            half = halfSize;
            Vector2[] offsets = { half, new Vector2(-half.x, half.y), -half, new Vector2(half.x, -half.y) };
            Vector2 previous = points[points.Length - 1];
            foreach (Vector2 p in points)
            {
                for (int i = 0; i < 4; i++)
                {
                    AddEdge(previous + offsets[i], p + offsets[i]);
                    AddEdge(p + offsets[i], p + offsets[(i + 1) % 4]);
                }
                previous = p;
            }

            // Intersections are the remaining possible endpoints of legal contact segments.
            for (int i = 0; i < contacts.Count; i++)
            {
                Edge e = contacts[i];
                if (Contains(e.a)) corners.Add(e.a);
                for (int j = 0; j < i; j++)
                {
                    Edge f = contacts[j];
                    float det = Cross(e.delta, f.delta);
                    if (Mathf.Abs(det) < Epsilon) continue;
                    float t = Cross(f.a - e.a, f.delta) / det;
                    float u = Cross(f.a - e.a, e.delta) / det;
                    if (t < 0 || t > 1 || u < 0 || u > 1) continue;
                    Vector2 hit = e.a + e.delta * t;
                    if (Contains(hit)) corners.Add(hit);
                }
            }
        }

        private void AddEdge(Vector2 a, Vector2 b)
        {
            if ((b - a).sqrMagnitude > Epsilon * Epsilon)
                contacts.Add(new Edge(a, b));
        }

        private static float Cross(Vector2 a, Vector2 b) => a.x * b.y - a.y * b.x;

        public Vector2 Confine(Vector2 p)
        {
            if (!Fits || Contains(p)) return p;
            Vector2 nearest = corners[0];
            float best = (nearest - p).sqrMagnitude;
            foreach (Vector2 corner in corners)
            {
                float distance = (corner - p).sqrMagnitude;
                if (distance >= best) continue;
                best = distance;
                nearest = corner;
            }
            foreach (Edge edge in contacts)
            {
                Vector2 candidate = edge.Closest(p);
                float distance = (candidate - p).sqrMagnitude;
                if (distance >= best || !Contains(candidate)) continue;
                best = distance;
                nearest = candidate;
            }
            return nearest;
        }

        private bool Contains(Vector2 center)
        {
            // Center inside and no boundary crossing the open rectangle, including notches.
            bool inside = false;
            Vector2 a = outline[outline.Length - 1] - center;
            foreach (Vector2 vertex in outline)
            {
                Vector2 b = vertex - center;
                Vector2 d = b - a;
                float enter = 0f, exit = 1f;
                if (Clip(a.x, d.x, half.x - Epsilon, ref enter, ref exit) &&
                    Clip(a.y, d.y, half.y - Epsilon, ref enter, ref exit))
                    return false;
                if ((a.y > 0f) != (b.y > 0f) && a.x - a.y * d.x / d.y > 0f)
                    inside = !inside;
                a = b;
            }
            return inside;
        }

        private static bool Clip(float start, float delta, float extent, ref float enter, ref float exit)
        {
            if (Mathf.Abs(delta) < Epsilon) return Mathf.Abs(start) < extent;
            float t0 = (-extent - start) / delta;
            float t1 = (extent - start) / delta;
            enter = Mathf.Max(enter, Mathf.Min(t0, t1));
            exit = Mathf.Min(exit, Mathf.Max(t0, t1));
            return enter < exit;
        }
    }
}
