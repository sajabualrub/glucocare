using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace GlucoCare.UI.Charts
{
    /// <summary>Geometry helpers for uGUI charts. All methods write into caller-owned lists (no allocation).</summary>
    public static class ChartMesh
    {
        static readonly List<float> s_slopes = new List<float>(64);
        static readonly List<float> s_tangents = new List<float>(64);

        /// <summary>
        /// Monotone cubic interpolation (Fritsch–Carlson). Smooth through every reading, and between two
        /// readings the curve stays within their values: it can never overshoot or invent a peak/dip
        /// that was not measured. Points must be sorted by x (time).
        /// </summary>
        public static void MonotoneCubic(List<Vector2> points, List<Vector2> output, int segmentsPerSpan)
        {
            output.Clear();
            int n = points.Count;
            if (n == 0) return;
            if (n == 1) { output.Add(points[0]); return; }

            s_slopes.Clear();
            for (int i = 0; i < n - 1; i++)
            {
                float dx = points[i + 1].x - points[i].x;
                s_slopes.Add(dx > 1e-4f ? (points[i + 1].y - points[i].y) / dx : 0f);
            }

            s_tangents.Clear();
            s_tangents.Add(s_slopes[0]);
            for (int i = 1; i < n - 1; i++)
            {
                float a = s_slopes[i - 1], b = s_slopes[i];
                s_tangents.Add(a * b <= 0f ? 0f : (a + b) * 0.5f); // flat at local extrema
            }
            s_tangents.Add(s_slopes[n - 2]);

            // Fritsch–Carlson limiter keeps each span monotone.
            for (int i = 0; i < n - 1; i++)
            {
                float d = s_slopes[i];
                if (Mathf.Abs(d) < 1e-6f) { s_tangents[i] = 0f; s_tangents[i + 1] = 0f; continue; }
                float alpha = s_tangents[i] / d, beta = s_tangents[i + 1] / d;
                float h = alpha * alpha + beta * beta;
                if (h > 9f)
                {
                    float tau = 3f / Mathf.Sqrt(h);
                    s_tangents[i] = tau * alpha * d;
                    s_tangents[i + 1] = tau * beta * d;
                }
            }

            for (int i = 0; i < n - 1; i++)
            {
                Vector2 p1 = points[i], p2 = points[i + 1];
                float dx = p2.x - p1.x;
                for (int s = 0; s < segmentsPerSpan; s++)
                {
                    float t = s / (float)segmentsPerSpan, t2 = t * t, t3 = t2 * t;
                    float h00 = 2f * t3 - 3f * t2 + 1f, h10 = t3 - 2f * t2 + t, h01 = -2f * t3 + 3f * t2, h11 = t3 - t2;
                    float y = h00 * p1.y + h10 * dx * s_tangents[i] + h01 * p2.y + h11 * dx * s_tangents[i + 1];
                    output.Add(new Vector2(p1.x + dx * t, y));
                }
            }
            output.Add(points[n - 1]);
        }

        /// <summary>Thick polyline with mitred joins (joins capped to avoid spikes on sharp turns).</summary>
        public static void Polyline(VertexHelper vh, List<Vector2> pts, int count, float halfWidth, Color color)
        {
            if (count < 2) return;
            int start = vh.currentVertCount;
            for (int i = 0; i < count; i++)
            {
                Vector2 dirIn = i > 0 ? (pts[i] - pts[i - 1]).normalized : (pts[1] - pts[0]).normalized;
                Vector2 dirOut = i < count - 1 ? (pts[i + 1] - pts[i]).normalized : dirIn;
                Vector2 tangent = (dirIn + dirOut).normalized;
                if (tangent.sqrMagnitude < 1e-6f) tangent = dirOut;
                var normal = new Vector2(-tangent.y, tangent.x);
                float miter = 1f / Mathf.Max(0.5f, Vector2.Dot(normal, new Vector2(-dirOut.y, dirOut.x)));
                var offset = normal * halfWidth * Mathf.Min(miter, 2f);
                vh.AddVert(pts[i] - offset, color, Vector2.zero);
                vh.AddVert(pts[i] + offset, color, Vector2.zero);
            }
            for (int i = 0; i < count - 1; i++)
            {
                int a = start + i * 2;
                vh.AddTriangle(a, a + 1, a + 3);
                vh.AddTriangle(a, a + 3, a + 2);
            }
        }

        /// <summary>Filled area between the polyline and a baseline, fading to transparent at the baseline.</summary>
        public static void Area(VertexHelper vh, List<Vector2> pts, int count, float baselineY, Color color)
        {
            if (count < 2) return;
            int start = vh.currentVertCount;
            var faded = new Color(color.r, color.g, color.b, 0f);
            for (int i = 0; i < count; i++)
            {
                vh.AddVert(new Vector2(pts[i].x, baselineY), faded, Vector2.zero);
                vh.AddVert(pts[i], color, Vector2.zero);
            }
            for (int i = 0; i < count - 1; i++)
            {
                int a = start + i * 2;
                vh.AddTriangle(a, a + 1, a + 3);
                vh.AddTriangle(a, a + 3, a + 2);
            }
        }

        public static void Quad(VertexHelper vh, Vector2 min, Vector2 max, Color color)
        {
            int i = vh.currentVertCount;
            vh.AddVert(new Vector3(min.x, min.y), color, Vector2.zero);
            vh.AddVert(new Vector3(min.x, max.y), color, Vector2.zero);
            vh.AddVert(new Vector3(max.x, max.y), color, Vector2.zero);
            vh.AddVert(new Vector3(max.x, min.y), color, Vector2.zero);
            vh.AddTriangle(i, i + 1, i + 2);
            vh.AddTriangle(i, i + 2, i + 3);
        }

        public static void Disc(VertexHelper vh, Vector2 c, float radius, Color color, int segments = 24)
        {
            int center = vh.currentVertCount;
            vh.AddVert(c, color, Vector2.zero);
            for (int s = 0; s <= segments; s++)
            {
                float a = s * Mathf.PI * 2f / segments;
                vh.AddVert(c + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * radius, color, Vector2.zero);
                if (s > 0) vh.AddTriangle(center, center + s, center + s + 1);
            }
        }

        /// <summary>Number of spline samples whose x is within the revealed fraction (plus an interpolated end point).</summary>
        public static int Reveal(List<Vector2> pts, float revealX)
        {
            int count = 0;
            while (count < pts.Count && pts[count].x <= revealX) count++;
            if (count > 0 && count < pts.Count)
            {
                var a = pts[count - 1];
                var b = pts[count];
                float t = Mathf.InverseLerp(a.x, b.x, revealX);
                pts[count] = Vector2.Lerp(a, b, t); // temporary end point; the list is rebuilt every populate
                count++;
            }
            return count;
        }
    }
}
