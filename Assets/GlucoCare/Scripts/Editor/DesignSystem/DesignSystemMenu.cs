using GlucoCare.Core.Settings;
using GlucoCare.UI.DesignSystem;
using UnityEditor;
using UnityEngine;

namespace GlucoCare.Editor.DesignSystem
{
    /// <summary>
    /// Entry points that (re)generate the whole design system from code. Every step is
    /// idempotent: existing assets are updated in place, so GUIDs and references survive.
    /// </summary>
    static class DesignSystemMenu
    {
        const string Menu = "GlucoCare/Design System/";
        const string Latin = "ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz0123456789 .,:;!?'\"()[]{}<>/\\|-–—_+=*&%#@$·°×…’“”";

        [MenuItem(Menu + "1. Import TMP Essential Resources")]
        public static void ImportEssentials()
        {
            if (FontAssetBuilder.EssentialsImported)
            {
                Debug.Log("[GlucoCare] TMP Essential Resources already present.");
                return;
            }
            FontAssetBuilder.ImportEssentials();
            Debug.Log("[GlucoCare] Importing TMP Essential Resources…");
        }

        [MenuItem(Menu + "2. Build Tokens, Fonts and Sprites")]
        public static void BuildAssets()
        {
            if (!FontAssetBuilder.EssentialsImported)
            {
                Debug.LogError("[GlucoCare] Import TMP Essential Resources first (step 1).");
                return;
            }

            string inter = DesignSystemPaths.Fonts + "/Inter/Inter-";
            string plex = DesignSystemPaths.Fonts + "/IBMPlexSansArabic/IBMPlexSansArabic-";
            var regular = FontAssetBuilder.GetOrCreate(inter + "Regular.ttf", Latin);
            var medium = FontAssetBuilder.GetOrCreate(inter + "Medium.ttf", Latin);
            var semiBold = FontAssetBuilder.GetOrCreate(inter + "SemiBold.ttf", Latin);
            var arRegular = FontAssetBuilder.GetOrCreate(plex + "Regular.ttf", null);
            var arMedium = FontAssetBuilder.GetOrCreate(plex + "Medium.ttf", null);
            var arSemiBold = FontAssetBuilder.GetOrCreate(plex + "SemiBold.ttf", null);
            FontAssetBuilder.SetProjectDefault(regular);
            // Arabic words (e.g. the language name) can appear in the English UI; Inter has no Arabic glyphs.
            FontAssetBuilder.AddFallback(regular, arRegular);
            FontAssetBuilder.AddFallback(medium, arMedium);
            FontAssetBuilder.AddFallback(semiBold, arSemiBold);

            var light = TokenAssetBuilder.BuildTheme("Light", ThemeMode.Light);
            var dark = TokenAssetBuilder.BuildTheme("Dark", ThemeMode.Dark);
            var typography = TokenAssetBuilder.BuildTypography(regular, medium, semiBold, arRegular, arMedium, arSemiBold);
            var shapes = ShapeSpriteGenerator.BuildLibrary(TokenAssetBuilder.GetOrCreateShapeLibrary());
            TokenAssetBuilder.BuildSettings(light, dark, typography, shapes);
            AssetDatabase.SaveAssets();

            int failures = TokenAssetBuilder.WriteContrastReport(light, dark);
            if (failures > 0) Debug.LogError($"[GlucoCare] Contrast report: {failures} pair(s) below WCAG AA. See {DesignSystemPaths.ContrastReport}");
            else Debug.Log($"[GlucoCare] Tokens, fonts and sprites built. All contrast pairs pass AA ({DesignSystemPaths.ContrastReport}).");
        }

        [MenuItem(Menu + "3. Build Component Prefabs and Showcase Scene")]
        public static void BuildPrefabsAndScene()
        {
            if (DesignSystemSettings.Instance == null || DesignSystemSettings.Instance.Shapes == null)
            {
                Debug.LogError("[GlucoCare] Build tokens, fonts and sprites first (step 2).");
                return;
            }
            // The showcase is fully generated, so regenerating it needs no save prompt; any other open scene does.
            bool showcaseOpen = UnityEngine.SceneManagement.SceneManager.GetActiveScene().path == DesignSystemPaths.ShowcaseScene;
            if (!showcaseOpen && !UnityEditor.SceneManagement.EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

            // Start in the new scene so temporary build objects never touch an existing one.
            UnityEditor.SceneManagement.EditorSceneManager.NewScene(UnityEditor.SceneManagement.NewSceneSetup.EmptyScene);
            var lib = ComponentPrefabBuilder.BuildAll();
            ShowcaseSceneBuilder.Build(lib);
            AssetDatabase.SaveAssets();
            Debug.Log($"[GlucoCare] Prefabs built in {DesignSystemPaths.Prefabs}; scene saved to {DesignSystemPaths.ShowcaseScene}.");
        }

        [MenuItem(Menu + "Write Contrast Report")]
        public static void WriteContrastReport()
        {
            var settings = DesignSystemSettings.Instance;
            if (settings == null) return;
            int failures = TokenAssetBuilder.WriteContrastReport(settings.Light, settings.Dark);
            Debug.Log($"[GlucoCare] Contrast report written ({failures} failing pair(s)).");
        }
    }
}
