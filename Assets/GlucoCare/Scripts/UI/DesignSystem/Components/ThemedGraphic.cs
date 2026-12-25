using UnityEngine;
using UnityEngine.UI;

namespace GlucoCare.UI.DesignSystem
{
    /// <summary>Colours any uGUI Graphic (Image, RawImage, …) from a token.</summary>
    [RequireComponent(typeof(Graphic))]
    [AddComponentMenu("GlucoCare/Design System/Themed Graphic")]
    public sealed class ThemedGraphic : ThemedElement
    {
        [SerializeField] ColorToken token = ColorToken.Surface;
        [SerializeField, Range(0f, 1f)] float opacity = 1f;

        Graphic graphic;

        public ColorToken Token
        {
            get => token;
            set { token = value; Refresh(); }
        }

        protected override void Apply(ThemeTokens tokens)
        {
            if (graphic == null) graphic = GetComponent<Graphic>();
            var color = tokens.Get(token);
            color.a *= opacity;
            graphic.color = color;
        }
    }
}
