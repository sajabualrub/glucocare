using GlucoCare.Core.Localization;
using UnityEngine;
using UnityEngine.UI;

namespace GlucoCare.UI.DesignSystem
{
    /// <summary>
    /// Simple horizontal bar with round caps at any size: the 9-sliced pill sprite's border is scaled
    /// to half the bar height, and a non-zero value is never drawn narrower than a round dot.
    /// Fills from the leading edge (right in RTL). Purely visual: always pair it with the number as text.
    /// </summary>
    [ExecuteAlways]
    [RequireComponent(typeof(RectTransform))]
    [AddComponentMenu("GlucoCare/Design System/Pill Bar")]
    public sealed class PillBar : MonoBehaviour
    {
        [SerializeField] Image track;
        [SerializeField] Image fill;
        [SerializeField, Range(0f, 1f)] float value;

        public float Value
        {
            get => value;
            set { this.value = Mathf.Clamp01(value); Layout(); }
        }

        void OnEnable()
        {
            Strings.LanguageChanged += Layout;
            Layout();
        }

        void OnDisable() => Strings.LanguageChanged -= Layout;
        void OnRectTransformDimensionsChange() => Layout();

#if UNITY_EDITOR
        // RectTransforms can't be changed inside OnValidate; lay out on the next editor tick instead.
        void OnValidate() => UnityEditor.EditorApplication.delayCall += () => { if (this != null) Layout(); };
#endif

        void Layout()
        {
            if (fill == null) return;
            var rt = (RectTransform)transform;
            float height = rt.rect.height;
            float width = rt.rect.width;
            if (height <= 0f || width <= 0f) return;

            FitCaps(track, height);
            FitCaps(fill, height);

            fill.enabled = value > 0f;
            // Round dot minimum so tiny values still read as a bar end, not a sliver.
            float fillWidth = value > 0f ? Mathf.Max(height, width * value) : 0f;
            var f = fill.rectTransform;
            bool rtl = Strings.IsRightToLeft;
            f.anchorMin = new Vector2(rtl ? 1f : 0f, 0f);
            f.anchorMax = new Vector2(rtl ? 1f : 0f, 1f);
            f.pivot = new Vector2(rtl ? 1f : 0f, 0.5f);
            f.sizeDelta = new Vector2(fillWidth, 0f);
            f.anchoredPosition = Vector2.zero;
        }

        /// <summary>Scales the sliced border so the corner radius equals half the height (true pill caps).</summary>
        static void FitCaps(Image image, float height)
        {
            if (image == null || image.sprite == null) return;
            float borderPx = image.sprite.border.x;
            if (borderPx <= 0f) return;
            var canvas = image.canvas;
            float referencePpu = canvas != null ? canvas.referencePixelsPerUnit : 100f;
            // Border in canvas units = borderPx / (spritePPU * multiplier) * referencePPU.
            image.type = Image.Type.Sliced;
            image.pixelsPerUnitMultiplier = borderPx * referencePpu / (image.sprite.pixelsPerUnit * (height * 0.5f));
        }

#if UNITY_EDITOR
        public void EditorSet(Image trackImage, Image fillImage)
        {
            track = trackImage;
            fill = fillImage;
        }
#endif
    }
}
