using System;
using System.Collections.Generic;
using GlucoCare.HealthData;
using GlucoCare.UI.Charts;
using GlucoCare.UI.DesignSystem;
using GlucoCare.UI.Motion;
using UnityEngine;
using UnityEngine.UI;

namespace GlucoCare.App.Home
{
    /// <summary>
    /// Glucose trend drawn as real uGUI geometry: target band, guide lines, a smoothed line with a soft
    /// area fill, and points. In-range points are small status-green discs; out-of-range points are
    /// larger hollow rings in their status colour (shape cue), and their position above/below the band
    /// carries the direction. Values are plotted in mg/dL; axis labels handle unit conversion.
    /// Time always runs left to right (also in Arabic).
    /// </summary>
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class TrendChartGraphic : MaskableGraphic
    {
        public struct Point
        {
            public float x;          // 0..1 across the time window
            public float mgDl;
            public GlucoseRangeStatus status;
        }

        [SerializeField] float minMgDl = 40f;
        [SerializeField] float maxMgDl = 270f;
        [SerializeField] float lineWidth = 6f;
        [SerializeField] float pointRadius = 12f;
        [SerializeField] float outlierRadius = 17f;
        [SerializeField] float guideWidth = 3f;

        readonly List<Point> points = new List<Point>();
        readonly List<Vector2> raw = new List<Vector2>();
        readonly List<Vector2> smooth = new List<Vector2>(256);
        ThemeTokens tokens;
        float reveal = 1f;
        TweenFloat revealTween;

        public float MinMgDl => minMgDl;
        public float MaxMgDl => maxMgDl;

        public float Normalize(float mgDl) => Mathf.InverseLerp(minMgDl, maxMgDl, Mathf.Clamp(mgDl, minMgDl, maxMgDl));

        /// <summary>Sets the plotted range (keeps less empty space above the data).</summary>
        public void SetRange(float min, float max)
        {
            minMgDl = min;
            maxMgDl = Mathf.Max(min + 1f, max);
            SetVerticesDirty();
        }

        public void SetPoints(IEnumerable<Point> values)
        {
            points.Clear();
            points.AddRange(values);
            SetVerticesDirty();
        }

        /// <summary>Draws the line in from the left.</summary>
        public void PlayReveal()
        {
            revealTween ??= new TweenFloat(v => { reveal = v; SetVerticesDirty(); });
            revealTween.To(0f, 1f, MotionTokens.Emphasis * 1.6f);
        }

        protected override void OnEnable()
        {
            base.OnEnable();
            ThemeManager.ThemeChanged += OnThemeChanged;
            tokens = ThemeManager.Current;
            SetVerticesDirty();
        }

        protected override void OnDisable()
        {
            ThemeManager.ThemeChanged -= OnThemeChanged;
            revealTween?.Stop();
            reveal = 1f;
            base.OnDisable();
        }

        void OnThemeChanged(ThemeTokens value)
        {
            tokens = value;
            SetVerticesDirty();
        }

        Color Token(ColorToken token) => tokens != null ? tokens.Get(token) : Color.gray;

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            if (tokens == null) tokens = ThemeManager.Current;
            var r = GetPixelAdjustedRect();
            float Y(float mgDl) => r.yMin + Normalize(mgDl) * r.height;

            // Target band (placeholder thresholds, see GlucoseRange).
            float bandLow = Y((float)GlucoseRange.TargetLowMgDl);
            float bandHigh = Y((float)GlucoseRange.TargetHighMgDl);
            ChartMesh.Quad(vh, new Vector2(r.xMin, bandLow), new Vector2(r.xMax, bandHigh), Token(ColorToken.StatusInRangeSubtle));
            var guide = Token(ColorToken.Border);
            HLine(vh, r, bandLow, guide);
            HLine(vh, r, bandHigh, guide);
            HLine(vh, r, r.yMin + guideWidth * 0.5f, Token(ColorToken.BorderStrong));

            if (points.Count == 0) return;

            raw.Clear();
            foreach (var p in points) raw.Add(new Vector2(Mathf.Lerp(r.xMin, r.xMax, p.x), Y(p.mgDl)));
            ChartMesh.MonotoneCubic(raw, smooth, 16);

            float revealX = Mathf.Lerp(r.xMin, r.xMax, reveal);
            int count = ChartMesh.Reveal(smooth, revealX);
            ChartMesh.Area(vh, smooth, count, r.yMin, Token(ColorToken.ChartArea));
            ChartMesh.Polyline(vh, smooth, count, lineWidth * 0.5f, Token(ColorToken.Accent));

            var surface = Token(ColorToken.Surface);
            for (int i = 0; i < points.Count; i++)
            {
                var c = raw[i];
                if (c.x > revealX + 0.5f) break;
                var p = points[i];
                if (p.status == GlucoseRangeStatus.InRange)
                {
                    ChartMesh.Disc(vh, c, pointRadius + 3f, surface);
                    ChartMesh.Disc(vh, c, pointRadius, Token(ColorToken.StatusInRange));
                }
                else
                {
                    ChartMesh.Disc(vh, c, outlierRadius, Token(AppFormat.TextToken(p.status)));
                    ChartMesh.Disc(vh, c, outlierRadius - lineWidth, surface);
                }
            }
        }

        void HLine(VertexHelper vh, Rect r, float y, Color color) =>
            ChartMesh.Quad(vh, new Vector2(r.xMin, y - guideWidth * 0.5f), new Vector2(r.xMax, y + guideWidth * 0.5f), color);
    }
}
