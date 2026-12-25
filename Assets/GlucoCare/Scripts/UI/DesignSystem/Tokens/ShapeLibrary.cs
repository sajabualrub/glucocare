using System;
using System.Collections.Generic;
using UnityEngine;

namespace GlucoCare.UI.DesignSystem
{
    public enum IconId
    {
        ArrowDown = 0,
        ArrowUp = 1,
        Check = 2,
        Alert = 3,
        /// <summary>"Next / open". Drawn pointing right; add DirectionalIcon so RTL mirrors it.</summary>
        ChevronForward = 4,
        Close = 5,
        Home = 6,
        List = 7,
        Chart = 8,
        Person = 9,
        Plus = 10,
        Clock = 11,
        Droplet = 12,
        Pill = 13,
        Bowl = 14,
        Bell = 15,
        Activity = 16,
        Calendar = 17,
        // Food categories (Phase 7): consistent 2-unit stroke line icons.
        Grains = 18,
        Fruit = 19,
        Dairy = 20,
        Protein = 21,
        Vegetables = 22,
        Drink = 23,
        Sweets = 24,
        Dish = 25,
        Star = 26,
        Search = 27
    }

    [Serializable]
    public struct IconEntry
    {
        public IconId id;
        public Sprite sprite;
    }

    /// <summary>
    /// Procedurally generated, 9-sliced shape sprites (rounded rects, strokes, shadow)
    /// and geometric line icons. All are white so they are tinted by colour tokens.
    /// </summary>
    [CreateAssetMenu(menuName = "GlucoCare/Design System/Shape Library", fileName = "ShapeLibrary")]
    public sealed class ShapeLibrary : ScriptableObject
    {
        [Header("Fills")]
        public Sprite fillSm;
        public Sprite fillMd;
        public Sprite fillLg;
        public Sprite fillXl;
        public Sprite fillPill;
        public Sprite circle;

        [Header("Strokes")]
        public Sprite strokeMd;
        public Sprite strokeMdFocus;
        public Sprite strokeLg;
        public Sprite strokeXl;
        public Sprite strokePill;

        [Header("Elevation")]
        public Sprite shadow;

        [Header("Icons")]
        [SerializeField] List<IconEntry> icons = new List<IconEntry>();

        public Sprite GetIcon(IconId id)
        {
            foreach (var entry in icons)
                if (entry.id == id) return entry.sprite;
            return null;
        }

#if UNITY_EDITOR
        public void EditorSetIcons(List<IconEntry> value) => icons = value;
#endif
    }
}
