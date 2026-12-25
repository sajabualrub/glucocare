using UnityEngine;
using UnityEngine.UI;

namespace GlucoCare.UI.DesignSystem
{
    /// <summary>
    /// Drives a Selectable's colour-tint states from tokens. The target graphic is set to
    /// white so the ColorBlock values are the final on-screen colours.
    /// </summary>
    [RequireComponent(typeof(Selectable))]
    [AddComponentMenu("GlucoCare/Design System/Themed Selectable")]
    public sealed class ThemedSelectable : ThemedElement
    {
        [SerializeField] ColorToken normal = ColorToken.Accent;
        [SerializeField] ColorToken pressed = ColorToken.AccentPressed;
        [SerializeField] ColorToken disabled = ColorToken.FillDisabled;
        [Tooltip("Normal state is fully transparent (text buttons); pressed still shows a fill.")]
        [SerializeField] bool transparentWhenIdle;

        Selectable selectable;

        protected override void Apply(ThemeTokens tokens)
        {
            if (selectable == null) selectable = GetComponent<Selectable>();

            var normalColor = tokens.Get(normal);
            if (transparentWhenIdle) normalColor.a = 0f;

            var block = selectable.colors;
            block.normalColor = normalColor;
            block.highlightedColor = normalColor; // touch-first: no hover state
            block.selectedColor = normalColor;
            block.pressedColor = tokens.Get(pressed);
            block.disabledColor = tokens.Get(disabled);
            block.colorMultiplier = 1f;
            block.fadeDuration = 0.08f;

            selectable.transition = Selectable.Transition.ColorTint;
            selectable.colors = block;
            if (selectable.targetGraphic != null) selectable.targetGraphic.color = Color.white;

            // Re-evaluate the current state instantly so a theme switch does not fade.
            if (Application.isPlaying && selectable.isActiveAndEnabled)
            {
                selectable.enabled = false;
                selectable.enabled = true;
            }
        }
    }
}
