using System.IO;
using UnityEditor;

namespace GlucoCare.Editor.DesignSystem
{
    static class DesignSystemPaths
    {
        public const string Root = "Assets/GlucoCare";
        public const string DesignSystem = Root + "/DesignSystem";
        public const string Themes = DesignSystem + "/Themes";
        public const string Typography = DesignSystem + "/Typography";
        public const string Sprites = DesignSystem + "/Sprites";
        public const string Icons = Sprites + "/Icons";
        public const string Fonts = Root + "/Fonts";
        public const string Resources = Root + "/Resources";
        public const string Prefabs = Root + "/Prefabs/Components";
        public const string Scenes = Root + "/Scenes";

        public const string ShowcaseScene = Scenes + "/DesignSystemShowcase.unity";
        public const string ContrastReport = DesignSystem + "/ContrastReport.md";

        public static void Ensure(string assetFolder)
        {
            if (AssetDatabase.IsValidFolder(assetFolder)) return;
            string parent = Path.GetDirectoryName(assetFolder).Replace('\\', '/');
            Ensure(parent);
            AssetDatabase.CreateFolder(parent, Path.GetFileName(assetFolder));
        }
    }
}
