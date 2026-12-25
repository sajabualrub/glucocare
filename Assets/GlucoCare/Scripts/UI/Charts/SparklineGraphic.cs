using System.Collections.Generic;
using GlucoCare.UI.DesignSystem;
using GlucoCare.UI.Motion;
using UnityEngine;
using UnityEngine.UI;

namespace GlucoCare.UI.Charts
{
    /// <summary>
    /// Small smoothed line of recent values (e.g. inside the hero card), oldest on the left, with a
    /// dot on the latest value. Decorative context only: no axes, the exact value is shown as text.
    /// </summary>
    [RequireComponent(typeof(CanvasRenderer))]
    [AddComponentMenu("GlucoCare/Charts/Sparkline")]
    public sealed class SparklineGraphic : MaskableGraphic
    {
        [SerializeField] ColorToken lineToken = ColorToken.HeroLine;
        [SerializeField] float lineWidth = 6f;
        [SerializeField] float dotRadius = 10f;
        [SerializeField] float padding = 12f;

        readonly List<float> values = new List<float>();
        readonly List<Vector2> raw = new List<Vector2>();
        readonly List<Vector2> smooth = new List<Vector2>(128);
        ThemeTokens tokens;
        float reveal = 1f;
        TweenFloat revealTween;

        public void SetValues(IReadOnlyList<float> source)
        {
            values.Clear();
            for (int i = 0; i < source.Count; i++) values.Add(source[i]);
            SetVerticesDirty();
        }

        public void PlayReveal()
        {
            revealTween ??= new TweenFloat(v => { reveal = v; SetVerticesDirty(); });
            revealTween.To(0f, 1f, MotionTokens.Emphasis * 1.4f, MotionTokens.Fast);
        }

        protected override void OnEnable()
        {
            base.OnEnable();
            ThemeManager.ThemeChanged += OnThemeChanged;
            tokens = ThemeManager.Current;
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

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            if (tokens == null) tokens = ThemeManager.Current;
            if (tokens == null || values.Count < 2) return;

            var r = GetPixelAdjustedRect();
            float min = float.MaxValue, max = float.MinValue;
            foreach (var v in values) { min = Mathf.Min(min, v); max = Mathf.Max(max, v); }
            if (max - min < 20f) { float mid = (max + min) * 0.5f; min = mid - 10f; max = mid + 10f; }

            raw.Clear();
            for (int i = 0; i < values.Count; i++)
            {
                float x = Mathf.Lerp(r.xMin + padding, r.xMax - padding, i / (float)(values.Count - 1));
                float y = Mathf.Lerp(r.yMin + padding, r.yMax - padding, Mathf.InverseLerp(min, max, values[i]));
                raw.Add(new Vector2(x, y));
            }
            ChartMesh.MonotoneCubic(raw, smooth, 16);

            var color = tokens.Get(lineToken);
            float revealX = Mathf.Lerp(r.xMin + padding, r.xMax - padding, reveal);
            int count = ChartMesh.Reveal(smooth, revealX);
            ChartMesh.Polyline(vh, smooth, count, lineWidth * 0.5f, color);
            if (reveal >= 1f) ChartMesh.Disc(vh, raw[raw.Count - 1], dotRadius, color);
        }
    }
}
