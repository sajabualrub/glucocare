using System;
using System.Collections;
using UnityEngine;

namespace GlucoCare.UI.Motion
{
    /// <summary>
    /// Fades and rises a screen's sections in, one after another, each time the screen is shown.
    /// Items need a CanvasGroup. The rise is applied on top of the layout-computed position, which is
    /// read once after layout settles.
    /// </summary>
    [AddComponentMenu("GlucoCare/Motion/Staggered Reveal")]
    public sealed class StaggeredReveal : MonoBehaviour
    {
        [SerializeField] RectTransform[] items = Array.Empty<RectTransform>();
        [SerializeField] float rise = 48f; // canvas units (16 dp)
        [SerializeField] int maxStaggered = 8; // later items share the last delay

        CanvasGroup[] groups;
        Vector2[] basePositions;
        Action<float>[] appliers;
        int[] handles;

        void Awake()
        {
            int n = items.Length;
            groups = new CanvasGroup[n];
            basePositions = new Vector2[n];
            appliers = new Action<float>[n];
            handles = new int[n];
            for (int i = 0; i < n; i++)
            {
                int index = i;
                groups[i] = items[i] != null ? items[i].GetComponent<CanvasGroup>() : null;
                appliers[i] = p =>
                {
                    var g = groups[index];
                    if (g != null) g.alpha = p;
                    if (p >= 1f)
                    {
                        // Hand the position back to the layout group (content may have changed size meanwhile).
                        UnityEngine.UI.LayoutRebuilder.MarkLayoutForRebuild((RectTransform)items[index].parent);
                        return;
                    }
                    items[index].anchoredPosition = basePositions[index] - new Vector2(0f, rise * (1f - p));
                };
                handles[i] = -1;
            }
        }

        void OnEnable()
        {
            if (!Tweener.Animating) return;
            for (int i = 0; i < groups.Length; i++)
                if (groups[i] != null) groups[i].alpha = 0f;
            StartCoroutine(Play());
        }

        void OnDisable()
        {
            for (int i = 0; i < handles.Length; i++) Tweener.Stop(handles[i]);
            for (int i = 0; i < groups.Length; i++)
                if (groups[i] != null) groups[i].alpha = 1f;
        }

        IEnumerator Play()
        {
            yield return null; // let layout settle (content may have been rebuilt this frame)
            if (!isActiveAndEnabled || appliers == null) yield break; // torn down meanwhile (e.g. leaving Play mode)
            Canvas.ForceUpdateCanvases();
            for (int i = 0; i < items.Length; i++)
            {
                if (items[i] == null || appliers[i] == null) continue;
                basePositions[i] = items[i].anchoredPosition;
                float delay = Mathf.Min(i, maxStaggered) * MotionTokens.Stagger;
                handles[i] = Tweener.Play(appliers[i], MotionTokens.Standard, delay);
            }
        }

#if UNITY_EDITOR
        public void EditorSetItems(RectTransform[] value) => items = value;
#endif
    }
}
