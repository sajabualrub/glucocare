using GlucoCare.Core.Localization;
using UnityEngine;

namespace GlucoCare.UI.DesignSystem
{
    /// <summary>
    /// Marks an icon whose meaning is horizontal ("next", "back", chevrons). It is mirrored when the
    /// active language is right-to-left. Do not use on icons whose direction is semantic in both
    /// scripts (up/down status arrows, clock hands, brand marks).
    /// </summary>
    [ExecuteAlways]
    [AddComponentMenu("GlucoCare/Localization/Directional Icon")]
    public sealed class DirectionalIcon : MonoBehaviour
    {
        [Tooltip("The icon means 'back/previous' (drawn mirrored from the forward chevron in left-to-right languages).")]
        [SerializeField] bool backward;

        void OnEnable()
        {
            Strings.LanguageChanged += Apply;
            Apply();
        }

        void OnDisable() => Strings.LanguageChanged -= Apply;

        void Apply()
        {
            var scale = transform.localScale;
            scale.x = Mathf.Abs(scale.x) * (Strings.IsRightToLeft != backward ? -1f : 1f);
            transform.localScale = scale;
        }
    }
}
