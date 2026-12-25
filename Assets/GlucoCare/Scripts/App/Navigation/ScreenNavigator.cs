using System;
using GlucoCare.UI.DesignSystem;
using UnityEngine;

namespace GlucoCare.App.Navigation
{
    public enum ScreenId
    {
        Home = 0,
        Glucose = 1,
        Meds = 2,
        Nutrition = 3,
        Profile = 4
    }

    /// <summary>
    /// Shows one top-level screen at a time and keeps the bottom navigation in sync.
    /// Other modules listen to <see cref="ScreenChanged"/> rather than polling.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class ScreenNavigator : MonoBehaviour
    {
        [Serializable]
        public struct Entry
        {
            public ScreenId id;
            public GameObject root;
        }

        [Tooltip("Order must match the bottom navigation items.")]
        [SerializeField] Entry[] screens = Array.Empty<Entry>();
        [SerializeField] BottomNavBar bottomNav;
        [SerializeField] ScreenId initial = ScreenId.Home;

        public event Action<ScreenId> ScreenChanged;

        public ScreenId Current { get; private set; }

        void Awake() => Apply(initial);

        void OnEnable()
        {
            if (bottomNav != null) bottomNav.SelectionChanged += OnNavSelected;
        }

        void OnDisable()
        {
            if (bottomNav != null) bottomNav.SelectionChanged -= OnNavSelected;
        }

        void OnNavSelected(int index)
        {
            if (index >= 0 && index < screens.Length) Show(screens[index].id);
        }

        public void Show(ScreenId id)
        {
            if (id == Current) return;
            Apply(id);
            ScreenChanged?.Invoke(id);
        }

        void Apply(ScreenId id)
        {
            Current = id;
            for (int i = 0; i < screens.Length; i++)
            {
                bool active = screens[i].id == id;
                if (screens[i].root != null) screens[i].root.SetActive(active);
                if (active && bottomNav != null) bottomNav.Select(i);
            }
        }

#if UNITY_EDITOR
        public void EditorConfigure(Entry[] value, BottomNavBar nav)
        {
            screens = value;
            bottomNav = nav;
        }
#endif
    }
}
