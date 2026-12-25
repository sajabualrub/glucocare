using UnityEngine;

namespace GlucoCare.UI.DesignSystem
{
    /// <summary>
    /// Root of the design system. Lives in Resources so themed components can
    /// preview correctly in edit mode, before any ThemeManager exists.
    /// </summary>
    [CreateAssetMenu(menuName = "GlucoCare/Design System/Settings", fileName = ResourceName)]
    public sealed class DesignSystemSettings : ScriptableObject
    {
        public const string ResourceName = "GlucoCareDesignSystem";

        [SerializeField] ThemeTokens light;
        [SerializeField] ThemeTokens dark;
        [SerializeField] TypographyTokens typography;
        [SerializeField] ShapeLibrary shapes;

        public ThemeTokens Light => light;
        public ThemeTokens Dark => dark;
        public TypographyTokens Typography => typography;
        public ShapeLibrary Shapes => shapes;

        static DesignSystemSettings s_instance;

        public static DesignSystemSettings Instance
        {
            get
            {
                if (s_instance == null)
                    s_instance = Resources.Load<DesignSystemSettings>(ResourceName);
                return s_instance;
            }
        }

#if UNITY_EDITOR
        public void EditorAssign(ThemeTokens lightTokens, ThemeTokens darkTokens, TypographyTokens type, ShapeLibrary shapeLibrary)
        {
            light = lightTokens;
            dark = darkTokens;
            typography = type;
            shapes = shapeLibrary;
        }
#endif
    }
}
