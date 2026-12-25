using System;
using System.Collections.Generic;
using GlucoCare.Core.Settings;
using UnityEngine;

namespace GlucoCare.UI.DesignSystem
{
    [Serializable]
    public struct ColorEntry
    {
        public ColorToken token;
        public Color color;
    }

    /// <summary>One complete colour theme (Light or Dark).</summary>
    [CreateAssetMenu(menuName = "GlucoCare/Design System/Theme Tokens", fileName = "ThemeTokens")]
    public sealed class ThemeTokens : ScriptableObject
    {
        [SerializeField] ThemeMode mode = ThemeMode.Light;
        [SerializeField] List<ColorEntry> colors = new List<ColorEntry>();

        Dictionary<ColorToken, Color> lookup;

        public ThemeMode Mode => mode;
        public IReadOnlyList<ColorEntry> Colors => colors;

        public Color Get(ColorToken token)
        {
            EnsureLookup();
            if (lookup.TryGetValue(token, out var color))
                return color;

            Debug.LogWarning($"[ThemeTokens] '{name}' has no value for {token}.", this);
            return Color.magenta;
        }

        public bool TryGet(ColorToken token, out Color color)
        {
            EnsureLookup();
            return lookup.TryGetValue(token, out color);
        }

#if UNITY_EDITOR
        public void EditorSetMode(ThemeMode value) => mode = value;

        public void EditorSet(ColorToken token, Color color)
        {
            int index = colors.FindIndex(c => c.token == token);
            var entry = new ColorEntry { token = token, color = color };
            if (index >= 0) colors[index] = entry;
            else colors.Add(entry);
            lookup = null;
        }
#endif

        void OnEnable() => lookup = null;
        void OnValidate() => lookup = null;

        void EnsureLookup()
        {
            if (lookup != null) return;
            lookup = new Dictionary<ColorToken, Color>(colors.Count);
            foreach (var entry in colors)
                lookup[entry.token] = entry.color;
        }
    }
}
