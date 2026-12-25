using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace GlucoCare.UI.DesignSystem.Showcase
{
    /// <summary>Showcase row: token chip, name, live hex value and contrast against a reference token.</summary>
    [AddComponentMenu("GlucoCare/Showcase/Color Swatch View")]
    public sealed class ColorSwatchView : ThemedElement
    {
        [SerializeField] ColorToken token;
        [SerializeField] bool showContrast;
        [SerializeField] ColorToken contrastAgainst = ColorToken.Background;
        [SerializeField] float requiredRatio = Contrast.AANormalText;
        [SerializeField] Image chip;
        [SerializeField] TMP_Text nameLabel;
        [SerializeField] TMP_Text valueLabel;

        protected override void Apply(ThemeTokens tokens)
        {
            var color = tokens.Get(token);
            if (chip != null) chip.color = color;
            if (nameLabel != null) nameLabel.text = token.ToString();
            if (valueLabel == null) return;

            string hex = "#" + ColorUtility.ToHtmlStringRGB(color) + (color.a < 1f ? $" · {Mathf.RoundToInt(color.a * 100)}%" : "");
            if (!showContrast)
            {
                valueLabel.text = hex;
                return;
            }

            float ratio = Contrast.RatioOver(color, tokens.Get(contrastAgainst));
            string verdict = ratio >= requiredRatio ? "Pass" : "Below";
            valueLabel.text = $"{hex}   {ratio:0.0}:1 on {contrastAgainst} · {verdict} (min {requiredRatio:0.#})";
        }

#if UNITY_EDITOR
        public void EditorConfigure(ColorToken value, bool contrast, ColorToken against, float required, Image chipImage, TMP_Text nameText, TMP_Text valueText)
        {
            token = value;
            showContrast = contrast;
            contrastAgainst = against;
            requiredRatio = required;
            chip = chipImage;
            nameLabel = nameText;
            valueLabel = valueText;
        }
#endif
    }
}
