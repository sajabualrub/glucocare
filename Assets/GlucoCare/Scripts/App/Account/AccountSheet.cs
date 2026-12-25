using GlucoCare.App.CloudSync;
using GlucoCare.Cloud;
using GlucoCare.Core.Localization;
using GlucoCare.UI.DesignSystem;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace GlucoCare.App.Account
{
    /// <summary>
    /// Sign in / create account / sign out and sync. Without a cloud configuration the form stays
    /// disabled with an honest notice and nothing is sent. "Signed in" and "Last synced" are shown only
    /// after the server actually answered.
    /// </summary>
    public sealed class AccountSheet : MonoBehaviour
    {
        [SerializeField] ModalDialog sheet;
        [SerializeField] Button close;
        [SerializeField] TMP_Text notice;
        [SerializeField] GameObject formBlock;
        [SerializeField] SegmentedControl modeControl;    // 0 = Sign in, 1 = Create account
        [SerializeField] CanvasGroup fieldsGroup;
        [SerializeField] GameObject nameField;            // only for "Create account"
        [SerializeField] TMP_InputField nameInput;
        [SerializeField] TMP_InputField emailInput;
        [SerializeField] TMP_InputField passwordInput;
        [SerializeField] Button submit;
        [SerializeField] TMP_Text submitLabel;
        [SerializeField] TMP_Text status;
        [SerializeField] GameObject signedInBlock;
        [SerializeField] TMP_Text signedInText;
        [SerializeField] TMP_Text syncStatus;
        [SerializeField] Button syncNow;
        [SerializeField] Button signOut;
        [SerializeField] Button continueLocal;

        CloudService cloud;
        string statusKey;

        public bool IsOpen => sheet.IsOpen;
        public Button SubmitButton => submit;
        public Button ContinueLocalButton => continueLocal;
        public Button SyncNowButton => syncNow;
        public Button SignOutButton => signOut;
        public SegmentedControl ModeControl => modeControl;
        public TMP_InputField EmailInput => emailInput;
        public TMP_InputField PasswordInput => passwordInput;
        public string StatusText => status.text;
        public string SignedInText => signedInText.text;
        public bool AnyFieldInteractable => fieldsGroup.interactable && emailInput.interactable;

        public void Initialize(CloudService cloudService)
        {
            cloud = cloudService;
            close.onClick.AddListener(sheet.Hide);
            continueLocal.onClick.AddListener(sheet.Hide);
            modeControl.SelectionChanged += _ => Render();
            submit.onClick.AddListener(OnSubmit);
            syncNow.onClick.AddListener(() => { SetStatus("account.status.working"); cloud.SyncNow(OnSynced); });
            signOut.onClick.AddListener(() => cloud.SignOut(_ => { SetStatus(null); Render(); }));
            cloud.Changed += () => { if (sheet.IsOpen) Render(); };
            Strings.LanguageChanged += () => { if (sheet.IsOpen) Render(); };
            passwordInput.contentType = TMP_InputField.ContentType.Password;
        }

        public void Open(bool createAccount = false)
        {
            modeControl.Select(createAccount ? 1 : 0, notify: false);
            statusKey = null;
            Render();
            sheet.Show();
        }

        void Render()
        {
            bool configured = cloud.IsConfigured;
            bool signedIn = configured && cloud.IsSignedIn;
            notice.text = Strings.Get(configured ? "account.cloud.notice" : "account.notice");

            formBlock.SetActive(!signedIn);
            nameField.SetActive(modeControl.SelectedIndex == 1);
            // No configuration: shown for layout only, dimmed and not editable; nothing can be sent.
            fieldsGroup.alpha = configured ? 1f : 0.5f;
            fieldsGroup.interactable = configured && !cloud.Busy;
            foreach (var f in new[] { nameInput, emailInput, passwordInput }) f.interactable = configured;
            submit.interactable = configured && !cloud.Busy;
            submitLabel.text = Strings.Get(!configured ? "account.unavailable" : modeControl.SelectedIndex == 1 ? "account.create" : "account.sign_in");

            signedInBlock.SetActive(signedIn);
            if (signedIn)
            {
                signedInText.text = Strings.Format("account.signed_in", cloud.Email);
                string last = cloud.LastSyncedUtc.HasValue
                    ? Strings.Format("account.sync.last", AppFormat.DayTime(cloud.LastSyncedUtc.Value.ToLocalTime(), System.DateTime.Now))
                    : Strings.Get("account.sync.never");
                string pending = cloud.PendingChanges > 0 ? "\n" + Strings.Format("account.sync.pending", cloud.PendingChanges) : "";
                string conflicts = cloud.ConflictCount > 0 ? "\n" + Strings.Format("account.sync.conflicts", cloud.ConflictCount) : "";
                syncStatus.text = last + pending + conflicts;
                syncNow.interactable = !cloud.Busy;
            }
            status.gameObject.SetActive(statusKey != null);
            if (statusKey != null) status.text = statusKey.StartsWith("!") ? statusKey.Substring(1) : Strings.Get(statusKey);
        }

        void SetStatus(string key)
        {
            statusKey = key;
            Render();
        }

        void OnSubmit()
        {
            if (!cloud.IsConfigured) return;
            string email = emailInput.text?.Trim() ?? "";
            string password = passwordInput.text ?? "";
            if (email.IndexOf('@') <= 0 || password.Length < 8) { SetStatus("account.error.invalid"); return; }
            SetStatus("account.status.working");
            if (modeControl.SelectedIndex == 1) cloud.SignUp(email, password, OnAuth);
            else cloud.SignIn(email, password, OnAuth);
        }

        void OnAuth(CloudResult result)
        {
            passwordInput.SetTextWithoutNotify(string.Empty); // never keep the password around
            if (!result.Ok) { SetStatus("account.error." + result.Error); return; }
            SetStatus(null);
            cloud.SyncNow(OnSynced);
        }

        void OnSynced(SyncReport report)
        {
            if (report.Ok) SetStatus("account.sync.done");
            else SetStatus("!" + Strings.Format("account.sync.failed", Strings.Get("account.error." + report.Error)));
        }
    }
}
