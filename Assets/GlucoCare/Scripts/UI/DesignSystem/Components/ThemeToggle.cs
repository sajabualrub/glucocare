using GlucoCare.Core.Settings;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace GlucoCare.UI.DesignSystem
{
    /// <summary>
    /// Settings switch bound to Dark mode (<see cref="ThemeManager"/>) or Reduce motion
    /// (<see cref="MotionPreference"/>). The state is also written as text ("On"/"Off") and shown by
    /// knob position, not only by track colour.
    /// </summary>
    [RequireComponent(typeof(Toggle))]
    [AddComponentMenu("GlucoCare/Design System/Theme Toggle")]
    public sealed class ThemeToggle : ThemedElement
    {
        [SerializeField] Image track;
        [SerializeField] Image trackBorder;
        [SerializeField] RectTransform knob;
        [SerializeField] Image knobImage;
        [SerializeField] TMP_Text stateLabel;
        [SerializeField] float knobTravel = 60f;
        [SerializeField] SwitchBinding binding = SwitchBinding.DarkMode;

        public enum SwitchBinding
        {
            DarkMode = 0,
            ReduceMotion = 1
        }

        Toggle toggle;
        GlucoCare.UI.Motion.TweenFloat knobTween;

        bool BoundValue => binding == SwitchBinding.DarkMode ? ThemeManager.CurrentMode == ThemeMode.Dark : MotionPreference.ReduceMotion;

        protected override void OnEnable()
        {
            toggle = GetComponent<Toggle>();
            toggle.SetIsOnWithoutNotify(BoundValue);
            toggle.onValueChanged.AddListener(OnToggled);
            MotionPreference.Changed += Refresh;
            base.OnEnable();
        }

        protected override void OnDisable()
        {
            if (toggle != null) toggle.onValueChanged.RemoveListener(OnToggled);
            MotionPreference.Changed -= Refresh;
            base.OnDisable();
        }

        void OnToggled(bool isOn)
        {
            if (binding == SwitchBinding.ReduceMotion) MotionPreference.ReduceMotion = isOn;
            else if (ThemeManager.Instance != null) ThemeManager.Instance.SetDark(isOn);
            else Refresh();
        }

        protected override void Apply(ThemeTokens tokens)
        {
            if (toggle == null) toggle = GetComponent<Toggle>();
            if (Application.isPlaying) toggle.SetIsOnWithoutNotify(BoundValue);

            bool on = toggle.isOn;
            if (track != null) track.color = tokens.Get(on ? ColorToken.Accent : ColorToken.SurfaceSunken);
            if (trackBorder != null) trackBorder.color = tokens.Get(on ? ColorToken.Accent : ColorToken.BorderStrong);
            if (knobImage != null) knobImage.color = tokens.Get(on ? ColorToken.TextOnAccent : ColorToken.BorderStrong);
            // "On" is the trailing end of the track: right in LTR, left in RTL.
            float trailing = GlucoCare.Core.Localization.Strings.IsRightToLeft ? -1f : 1f;
            if (knob != null)
            {
                float x = (on ? 0.5f : -0.5f) * knobTravel * trailing;
                knobTween ??= new GlucoCare.UI.Motion.TweenFloat(v => knob.anchoredPosition = new Vector2(v, 0f));
                knobTween.To(knob.anchoredPosition.x, x, GlucoCare.UI.Motion.MotionTokens.Fast);
            }
            if (stateLabel != null)
            {
                stateLabel.text = GlucoCare.Core.Localization.Strings.Get(on ? "common.on" : "common.off");
                stateLabel.color = tokens.Get(ColorToken.TextSecondary);
            }
        }
    }
}
