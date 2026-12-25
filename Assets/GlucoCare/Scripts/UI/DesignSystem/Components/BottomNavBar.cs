using System;
using GlucoCare.UI.Motion;
using UnityEngine;

namespace GlucoCare.UI.DesignSystem
{
    /// <summary>
    /// Single-selection group for <see cref="BottomNavItem"/> children. With a slider assigned, one
    /// shared indicator pill slides between tabs instead of each item showing its own.
    /// </summary>
    [AddComponentMenu("GlucoCare/Design System/Bottom Nav Bar")]
    public sealed class BottomNavBar : MonoBehaviour
    {
        [SerializeField] BottomNavItem[] items = Array.Empty<BottomNavItem>();
        [SerializeField] int selectedIndex;
        [Tooltip("Optional shared indicator (ignore-layout child placed before the items).")]
        [SerializeField] RectTransform slider;

        public event Action<int> SelectionChanged;

        public int SelectedIndex => selectedIndex;

        UnityEngine.Events.UnityAction[] handlers;
        Action<float> slide;
        float slideFromX;
        int slideHandle = -1;
        bool sliding;

        void Awake()
        {
            slide = p =>
            {
                sliding = p < 1f;
                var target = TargetPosition();
                slider.position = new Vector3(Mathf.LerpUnclamped(slideFromX, target.x, p), target.y, target.z);
            };
        }

        void OnEnable()
        {
            handlers = new UnityEngine.Events.UnityAction[items.Length];
            for (int i = 0; i < items.Length; i++)
            {
                int index = i;
                handlers[i] = () => Select(index);
                if (items[i] != null)
                {
                    items[i].Button.onClick.AddListener(handlers[i]);
                    items[i].UseSharedIndicator = slider != null;
                }
            }
            ApplySelection();
        }

        void OnDisable()
        {
            Tweener.Stop(slideHandle);
            sliding = false;
            if (handlers == null) return;
            for (int i = 0; i < items.Length && i < handlers.Length; i++)
                if (items[i] != null) items[i].Button.onClick.RemoveListener(handlers[i]);
            handlers = null;
        }

        void LateUpdate()
        {
            // Keep the pill on the selected tab after layout changes (resize, RTL mirroring).
            if (slider != null && !sliding) slider.position = TargetPosition();
        }

        public void Select(int index)
        {
            if (index < 0 || index >= items.Length || index == selectedIndex) return;
            selectedIndex = index;
            ApplySelection();
            if (slider != null && Application.isPlaying)
            {
                Tweener.Stop(slideHandle);
                slideFromX = slider.position.x;
                slideHandle = Tweener.Play(slide, MotionTokens.Standard);
            }
            SelectionChanged?.Invoke(index);
        }

        Vector3 TargetPosition()
        {
            var item = items[Mathf.Clamp(selectedIndex, 0, items.Length - 1)];
            return item != null ? item.IndicatorRect.position : slider.position;
        }

        void ApplySelection()
        {
            for (int i = 0; i < items.Length; i++)
                if (items[i] != null) items[i].Selected = i == selectedIndex;
        }

#if UNITY_EDITOR
        public void EditorSetItems(BottomNavItem[] value) => items = value;
        public void EditorSetSlider(RectTransform value) => slider = value;
#endif
    }
}
