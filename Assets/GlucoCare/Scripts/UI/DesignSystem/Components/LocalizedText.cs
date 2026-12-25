using GlucoCare.Core.Localization;
using TMPro;
using UnityEngine;

namespace GlucoCare.UI.DesignSystem
{
    /// <summary>Static text bound to a <see cref="Strings"/> key; updates when the language changes.</summary>
    [ExecuteAlways]
    [RequireComponent(typeof(TMP_Text))]
    [AddComponentMenu("GlucoCare/Localization/Localized Text")]
    public sealed class LocalizedText : MonoBehaviour
    {
        [SerializeField] string key;

        public string Key
        {
            get => key;
            set { key = value; Apply(); }
        }

        void OnEnable()
        {
            Strings.LanguageChanged += Apply;
            Apply();
        }

        void OnDisable() => Strings.LanguageChanged -= Apply;

        void Apply()
        {
            if (string.IsNullOrEmpty(key)) return;
            GetComponent<TMP_Text>().text = Strings.Get(key);
        }
    }
}
