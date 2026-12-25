using System.IO;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.TextCore.LowLevel;

namespace GlucoCare.Editor.DesignSystem
{
    /// <summary>Creates dynamic SDF TMP font assets next to the bundled OFL font files.</summary>
    static class FontAssetBuilder
    {
        const string EssentialsPackage = "Packages/com.unity.ugui/Package Resources/TMP Essential Resources.unitypackage";
        const string TmpSettingsPath = "Assets/TextMesh Pro/Resources/TMP Settings.asset";

        public static bool EssentialsImported => AssetDatabase.LoadAssetAtPath<TMP_Settings>(TmpSettingsPath) != null;

        /// <summary>Imports TMP Essential Resources (Unity's own package). Completes asynchronously.</summary>
        public static void ImportEssentials()
        {
            if (EssentialsImported) return;
            AssetDatabase.ImportPackage(Path.GetFullPath(EssentialsPackage), false);
        }

        public static TMP_FontAsset GetOrCreate(string ttfPath, string preloadCharacters)
        {
            string assetPath = Path.ChangeExtension(ttfPath, null) + " SDF.asset";
            var existing = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(assetPath);
            if (existing != null) return existing;

            var font = AssetDatabase.LoadAssetAtPath<Font>(ttfPath);
            if (font == null)
            {
                Debug.LogError($"[GlucoCare] Font file missing: {ttfPath}");
                return null;
            }

            var asset = TMP_FontAsset.CreateFontAsset(font, 90, 9, GlyphRenderMode.SDFAA, 1024, 1024, AtlasPopulationMode.Dynamic, true);
            string assetName = Path.GetFileNameWithoutExtension(assetPath);
            asset.name = assetName;
            AssetDatabase.CreateAsset(asset, assetPath);

            asset.atlasTextures[0].name = assetName + " Atlas";
            AssetDatabase.AddObjectToAsset(asset.atlasTextures[0], asset);
            asset.material.name = assetName + " Material";
            AssetDatabase.AddObjectToAsset(asset.material, asset);

            if (!string.IsNullOrEmpty(preloadCharacters))
                asset.TryAddCharacters(preloadCharacters, out _);

            EditorUtility.SetDirty(asset);
            AssetDatabase.SaveAssets();
            return asset;
        }

        /// <summary>Adds <paramref name="fallback"/> to the font's fallback list (e.g. Arabic glyphs for Inter).</summary>
        public static void AddFallback(TMP_FontAsset font, TMP_FontAsset fallback)
        {
            if (font == null || fallback == null) return;
            font.fallbackFontAssetTable ??= new System.Collections.Generic.List<TMP_FontAsset>();
            if (!font.fallbackFontAssetTable.Contains(fallback)) font.fallbackFontAssetTable.Add(fallback);
            EditorUtility.SetDirty(font);
        }

        /// <summary>Makes Inter the TMP default so any new text starts on-brand.</summary>
        public static void SetProjectDefault(TMP_FontAsset font)
        {
            var settings = AssetDatabase.LoadAssetAtPath<TMP_Settings>(TmpSettingsPath);
            if (settings == null || font == null) return;
            var so = new SerializedObject(settings);
            var prop = so.FindProperty("m_defaultFontAsset");
            if (prop == null) return;
            prop.objectReferenceValue = font;
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(settings);
        }
    }
}
