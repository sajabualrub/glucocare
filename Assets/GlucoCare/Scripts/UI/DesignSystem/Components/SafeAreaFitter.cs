using UnityEngine;

namespace GlucoCare.UI.DesignSystem
{
    /// <summary>
    /// Fits a full-screen RectTransform to <see cref="Screen.safeArea"/>, or sizes it to
    /// one of the unsafe insets (so a bar's background can extend under the home indicator).
    /// </summary>
    [ExecuteAlways]
    [RequireComponent(typeof(RectTransform))]
    [AddComponentMenu("GlucoCare/Design System/Safe Area Fitter")]
    public sealed class SafeAreaFitter : MonoBehaviour
    {
        public enum FitMode
        {
            SafeArea = 0,
            BottomInset = 1,
            TopInset = 2
        }

        [SerializeField] FitMode mode = FitMode.SafeArea;

        Rect lastSafeArea;
        Vector2Int lastScreen;
        FitMode lastMode;

        void OnEnable() => Apply(force: true);

        void Update() => Apply(force: false);

        void Apply(bool force)
        {
            var safe = Screen.safeArea;
            var screen = new Vector2Int(Screen.width, Screen.height);
            if (!force && safe == lastSafeArea && screen == lastScreen && mode == lastMode) return;
            if (screen.x <= 0 || screen.y <= 0) return;

            lastSafeArea = safe;
            lastScreen = screen;
            lastMode = mode;

            var rt = (RectTransform)transform;
            Vector2 min, max;
            switch (mode)
            {
                case FitMode.BottomInset:
                    min = Vector2.zero;
                    max = new Vector2(1f, safe.yMin / screen.y);
                    break;
                case FitMode.TopInset:
                    min = new Vector2(0f, safe.yMax / screen.y);
                    max = Vector2.one;
                    break;
                default:
                    min = new Vector2(safe.xMin / screen.x, safe.yMin / screen.y);
                    max = new Vector2(safe.xMax / screen.x, safe.yMax / screen.y);
                    break;
            }

            rt.anchorMin = min;
            rt.anchorMax = max;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
        }
    }
}
