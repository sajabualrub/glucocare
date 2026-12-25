using System.Collections.Generic;
using GlucoCare.Core.Localization;
using UnityEngine;
using UnityEngine.UI;

namespace GlucoCare.UI.Localization
{
    /// <summary>
    /// The one place that mirrors layout for right-to-left languages. Put it on a canvas root; on
    /// language change it updates every layout group below it:
    /// - HorizontalLayoutGroup: reverses child order (reverseArrangement)
    /// - all layout groups: swaps left/right padding and mirrors child alignment
    /// Left-to-right values are captured the first time a group is seen, so switching back restores
    /// the authored layout exactly. Text alignment is mirrored by ThemedText; side-anchored rects by
    /// RectMirror; directional icons by DirectionalIcon.
    /// </summary>
    [DisallowMultipleComponent]
    [AddComponentMenu("GlucoCare/Localization/RTL Layout Mirror")]
    public sealed class RtlLayoutMirror : MonoBehaviour
    {
        struct Authored
        {
            public bool reverse;
            public int left, right;
            public TextAnchor alignment;
        }

        readonly Dictionary<HorizontalOrVerticalLayoutGroup, Authored> authored = new Dictionary<HorizontalOrVerticalLayoutGroup, Authored>();

        void OnEnable()
        {
            Strings.LanguageChanged += Apply;
            Apply();
        }

        void OnDisable() => Strings.LanguageChanged -= Apply;

        public void Apply()
        {
            bool rtl = Strings.IsRightToLeft;
            foreach (var group in GetComponentsInChildren<HorizontalOrVerticalLayoutGroup>(true))
            {
                if (!authored.TryGetValue(group, out var a))
                {
                    a = new Authored
                    {
                        reverse = group.reverseArrangement,
                        left = group.padding.left,
                        right = group.padding.right,
                        alignment = group.childAlignment
                    };
                    authored[group] = a;
                }

                var padding = group.padding;
                padding.left = rtl ? a.right : a.left;
                padding.right = rtl ? a.left : a.right;
                group.padding = padding;
                group.childAlignment = rtl ? Mirror(a.alignment) : a.alignment;
                if (group is HorizontalLayoutGroup) group.reverseArrangement = rtl ? !a.reverse : a.reverse;
                LayoutRebuilder.MarkLayoutForRebuild((RectTransform)group.transform);
            }
        }

        static TextAnchor Mirror(TextAnchor a)
        {
            switch (a)
            {
                case TextAnchor.UpperLeft: return TextAnchor.UpperRight;
                case TextAnchor.UpperRight: return TextAnchor.UpperLeft;
                case TextAnchor.MiddleLeft: return TextAnchor.MiddleRight;
                case TextAnchor.MiddleRight: return TextAnchor.MiddleLeft;
                case TextAnchor.LowerLeft: return TextAnchor.LowerRight;
                case TextAnchor.LowerRight: return TextAnchor.LowerLeft;
                default: return a;
            }
        }
    }
}
