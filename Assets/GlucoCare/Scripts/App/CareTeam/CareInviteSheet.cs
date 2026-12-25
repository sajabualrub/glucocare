using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using GlucoCare.App.Common;
using GlucoCare.App.Persistence;
using GlucoCare.Core.Localization;
using GlucoCare.UI.DesignSystem;
using GlucoCare.UI.Localization;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace GlucoCare.App.CareTeam
{
    /// <summary>Invite by code or e-mail, choose what to share and for how long, read and accept the consent.</summary>
    public sealed class CareInviteSheet : MonoBehaviour
    {
        [SerializeField] ModalDialog sheet;
        [SerializeField] Button close;
        [SerializeField] SegmentedControl method;     // 0 = code, 1 = e-mail
        [SerializeField] TMP_InputField value;
        [SerializeField] TMP_Text valueLabel;
        [SerializeField] ChoiceChips scopes;          // multi, CareTeamStore.AllScopes order
        [SerializeField] ChoiceChips duration;        // CareTeamStore.DurationDays order
        [SerializeField] TMP_Text consentText;
        [SerializeField] ChoiceChips agree;           // single multi-select chip
        [SerializeField] GameObject errorRow;
        [SerializeField] TMP_Text errorText;
        [SerializeField] Button save;
        [SerializeField] Button cancel;
        [SerializeField] ScrollRect scroll;

        Snackbar snackbar;
        public string LastError { get; private set; }
        public bool IsOpen => sheet.IsOpen;
        public SegmentedControl Method => method;
        public TMP_InputField Value => value;
        public ChoiceChips Scopes => scopes;
        public ChoiceChips Duration => duration;
        public ChoiceChips Agree => agree;
        public Button SaveButton => save;
        public string ConsentTextShown => consentText.text;

        public void Initialize(Snackbar bar)
        {
            snackbar = bar;
            close.onClick.AddListener(sheet.Hide);
            cancel.onClick.AddListener(sheet.Hide);
            save.onClick.AddListener(OnSave);
            method.SelectionChanged += _ => RenderMethod();
            // Any change to what is shared resets the agreement: consent always matches the text on screen.
            scopes.MaskChanged += _ => { agree.SetMask(0); RenderConsent(); };
            duration.SelectionChanged += _ => { agree.SetMask(0); RenderConsent(); };
            agree.MaskChanged += _ => ClearError();
            Strings.LanguageChanged += () => { if (sheet.IsOpen) { RenderMethod(); RenderConsent(); } };
        }

        public void Open()
        {
            method.Select(0, notify: false);
            value.SetTextWithoutNotify(string.Empty);
            scopes.SetMask(1);   // glucose pre-selected; the user decides the rest
            duration.Select(1, notify: false); // 90 days
            agree.SetMask(0);
            ClearError();
            RenderMethod();
            RenderConsent();
            if (scroll != null) scroll.verticalNormalizedPosition = 1f;
            sheet.Show();
        }

        string[] SelectedScopes() =>
            CareTeamStore.AllScopes.Where((s, i) => (scopes.SelectedMask & (1 << i)) != 0).ToArray();

        int SelectedDays() => CareTeamStore.DurationDays[Mathf.Clamp(duration.SelectedIndex, 0, CareTeamStore.DurationDays.Length - 1)];

        void RenderMethod()
        {
            bool email = method.SelectedIndex == 1;
            valueLabel.text = Strings.Get(email ? "care.invite.email" : "care.invite.code");
            value.contentType = email ? TMP_InputField.ContentType.EmailAddress : TMP_InputField.ContentType.Alphanumeric;
        }

        void RenderConsent() => consentText.text = CareTeamStore.ConsentText(SelectedScopes(), SelectedDays());

        void ClearError() { LastError = null; errorRow.SetActive(false); }

        void ShowError(string key)
        {
            LastError = key;
            errorText.text = Strings.Get(key);
            errorRow.SetActive(true);
        }

        void OnSave()
        {
            string v = value.text?.Trim() ?? "";
            bool email = method.SelectedIndex == 1;
            if (email ? (v.IndexOf('@') <= 0 || v.IndexOf('.') < 0) : v.Length < 6) { ShowError(email ? "care.error.email" : "care.error.code"); return; }
            var chosen = SelectedScopes();
            if (chosen.Length == 0) { ShowError("care.error.scopes"); return; }
            if ((agree.SelectedMask & 1) == 0) { ShowError("care.error.agree"); return; }
            ClearError();
            CareTeamStore.Invite(email ? "email" : "code", email ? v : v.ToUpperInvariant(), chosen, SelectedDays(), DateTime.UtcNow);
            sheet.Hide();
            snackbar.Show(Strings.Get("care.invite.saved"));
        }
    }
}
