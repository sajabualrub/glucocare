using GlucoCare.UI.DesignSystem;
using TMPro;
using UnityEngine;

namespace GlucoCare.App.Home
{
    /// <summary>Honest placeholder for actions that are not built yet. Nothing is saved.</summary>
    public sealed class ComingSoonSheet : MonoBehaviour
    {
        [SerializeField] ModalDialog dialog;
        [SerializeField] TMP_Text title;
        [SerializeField] TMP_Text body;

        public ModalDialog Dialog => dialog;

        /// <param name="titleKey">Strings key of the action, e.g. "action.add_reading".</param>
        public void Show(string titleKey)
        {
            title.text = GlucoCare.Core.Localization.Strings.Get(titleKey);
            body.text = GlucoCare.Core.Localization.Strings.Get("sheet.coming_next");
            dialog.Show();
        }
    }
}
