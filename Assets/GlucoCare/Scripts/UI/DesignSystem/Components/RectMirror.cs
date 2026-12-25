using GlucoCare.Core.Localization;
using UnityEngine;

namespace GlucoCare.UI.DesignSystem
{
    /// <summary>
    /// For the few rects that must be anchored to one side (inset dividers, chart axes): stores the
    /// left-to-right layout and mirrors anchors, pivot and offsets horizontally in RTL languages.
    /// Prefer layout groups; use this only where a layout group cannot express the geometry.
    /// </summary>
    [ExecuteAlways]
    [RequireComponent(typeof(RectTransform))]
    [AddComponentMenu("GlucoCare/Localization/Rect Mirror")]
    public sealed class RectMirror : MonoBehaviour
    {
        [SerializeField, HideInInspector] bool captured;
        [SerializeField, HideInInspector] Vector2 anchorMin, anchorMax, pivot, offsetMin, offsetMax;

        bool mirrored;

        void OnEnable()
        {
            Capture();
            Strings.LanguageChanged += Apply;
            Apply();
        }

        void OnDisable() => Strings.LanguageChanged -= Apply;

        /// <summary>Records the current (left-to-right) geometry as the source layout.</summary>
        public void Capture(bool force = false)
        {
            if (captured && !force) return;
            var rt = (RectTransform)transform;
            anchorMin = rt.anchorMin;
            anchorMax = rt.anchorMax;
            pivot = rt.pivot;
            offsetMin = rt.offsetMin;
            offsetMax = rt.offsetMax;
            captured = true;
            mirrored = false;
        }

        void Apply()
        {
            bool rtl = Strings.IsRightToLeft;
            if (rtl == mirrored) return;
            var rt = (RectTransform)transform;
            if (!rtl)
            {
                rt.anchorMin = anchorMin;
                rt.anchorMax = anchorMax;
                rt.pivot = pivot;
                rt.offsetMin = offsetMin;
                rt.offsetMax = offsetMax;
            }
            else
            {
                rt.anchorMin = new Vector2(1f - anchorMax.x, anchorMin.y);
                rt.anchorMax = new Vector2(1f - anchorMin.x, anchorMax.y);
                rt.pivot = new Vector2(1f - pivot.x, pivot.y);
                rt.offsetMin = new Vector2(-offsetMax.x, offsetMin.y);
                rt.offsetMax = new Vector2(-offsetMin.x, offsetMax.y);
            }
            mirrored = rtl;
        }
    }
}
