using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace GlucoCare.UI.DesignSystem
{
    /// <summary>
    /// Themes a TMP_InputField. Focus is shown by both colour (accent) and a thicker
    /// 2 dp border, so it does not rely on colour alone.
    /// </summary>
    [RequireComponent(typeof(TMP_InputField))]
    [AddComponentMenu("GlucoCare/Design System/Themed Input Field")]
    public sealed class ThemedInputField : ThemedElement
    {
        [SerializeField] Image border;
        [SerializeField] Sprite borderIdle;
        [SerializeField] Sprite borderFocused;

        TMP_InputField field;
        bool focused;

        protected override void OnEnable()
        {
            field = GetComponent<TMP_InputField>();
            field.onSelect.AddListener(OnFocus);
            field.onDeselect.AddListener(OnBlur);
            base.OnEnable();
        }

        protected override void OnDisable()
        {
            if (field != null)
            {
                field.onSelect.RemoveListener(OnFocus);
                field.onDeselect.RemoveListener(OnBlur);
            }
            focused = false;
            base.OnDisable();
        }

        void OnFocus(string _) { focused = true; Refresh(); }
        void OnBlur(string _) { focused = false; Refresh(); }

        protected override void Apply(ThemeTokens tokens)
        {
            if (field == null) field = GetComponent<TMP_InputField>();

            field.customCaretColor = true;
            field.caretColor = tokens.Get(ColorToken.TextPrimary);
            var selection = tokens.Get(ColorToken.Accent);
            selection.a = 0.35f;
            field.selectionColor = selection;

            if (border != null)
            {
                border.color = tokens.Get(focused ? ColorToken.Accent : ColorToken.BorderStrong);
                var sprite = focused ? borderFocused : borderIdle;
                if (sprite != null) border.sprite = sprite;
            }
        }
    }
}
