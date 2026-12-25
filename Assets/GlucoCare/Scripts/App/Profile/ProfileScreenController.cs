using GlucoCare.App.Account;
using GlucoCare.App.Common;
using GlucoCare.App.Onboarding;
using GlucoCare.Core.Localization;
using GlucoCare.HealthData;
using GlucoCare.UI.DesignSystem;
using GlucoCare.UI.Localization;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace GlucoCare.App.Profile
{
    /// <summary>
    /// Profile tab: display name, display settings (theme, reduce motion, units, language), the target
    /// range shown on charts (read-only: set with the care team), account status (local-only),
    /// the medical disclaimer and about. No health data is stored in preferences.
    /// </summary>
    public sealed class ProfileScreenController : MonoBehaviour
    {
        [SerializeField] TMP_InputField nameInput;
        [SerializeField] SegmentedControl unitControl;
        [SerializeField] SegmentedControl languageControl;
        [SerializeField] TMP_Text targetValue;
        [SerializeField] Button accountButton;
        [SerializeField] TMP_Text disclaimerStatus;
        [SerializeField] Button disclaimerButton;
        [SerializeField] TMP_Text version;
        [SerializeField] Button replayWelcome;

        [SerializeField] Button openReports;
        [SerializeField] GlucoCare.App.Reports.ReportsScreen reportsScreen;

        [Header("Reminders")]
        [SerializeField] SegmentedControl medicationReminders;   // Off / On
        [SerializeField] SegmentedControl glucoseReminders;      // Off / On
        [SerializeField] GameObject glucoseTimesBlock;
        [SerializeField] ChoiceChips glucoseTimes;               // multi-select, GlucoCheckTimes order
        [SerializeField] TMP_Text notifyStatus;
        [SerializeField] Button allowNotifications;
        [SerializeField] TMP_Text nextReminder;

        [Header("Milestone 3")]
        [SerializeField] TMP_Text accountStatus;
        [SerializeField] TMP_Text careSummary;
        [SerializeField] Button openCareTeam;
        [SerializeField] SegmentedControl weeklySummary;   // Off / On
        [SerializeField] TMP_InputField readingsGoal;

        [Header("Data on this device")]
        [SerializeField] TMP_Text dataStatus;
        [SerializeField] Button loadSampleData;
        [SerializeField] Button clearAllData;

        IHealthRepository repository;
        DisplayPreferences preferences;
        ConfirmDialog confirm;
        AccountSheet accountSheet;
        OnboardingFlow onboarding;
        System.Action loadSample, clearAll;
        GlucoCare.App.Reminders.NotificationService notifications;
        /// <summary>Glucose-check time options (minutes after midnight): 07:00, 13:00, 18:30, 22:00.</summary>
        public static readonly int[] GlucoseCheckTimes = { 7 * 60, 13 * 60, 18 * 60 + 30, 22 * 60 };
        bool initialized;

        public TMP_InputField NameInput => nameInput;
        public Button AccountButton => accountButton;
        public Button DisclaimerButton => disclaimerButton;
        public Button ReplayWelcomeButton => replayWelcome;
        public Button LoadSampleDataButton => loadSampleData;
        public Button ClearAllDataButton => clearAllData;
        public string DataStatusText => dataStatus.text;
        public SegmentedControl MedicationReminders => medicationReminders;
        public SegmentedControl GlucoseReminders => glucoseReminders;
        public ChoiceChips GlucoseTimes => glucoseTimes;
        public Button AllowNotifications => allowNotifications;
        public string NotifyStatusText => notifyStatus.text;
        public string NextReminderText => nextReminder.text;
        public SegmentedControl UnitControl => unitControl;
        public SegmentedControl LanguageControl => languageControl;
        public string TargetText => targetValue.text;

        public void Initialize(IHealthRepository repo, DisplayPreferences prefs, ConfirmDialog dialog, AccountSheet account, OnboardingFlow flow,
            System.Action loadSampleData, System.Action clearAllData, GlucoCare.App.Reminders.NotificationService notificationService)
        {
            notifications = notificationService;
            notifications.Changed += Render;
            medicationReminders.SelectionChanged += OnMedicationRemindersChanged;
            glucoseReminders.SelectionChanged += OnGlucoseRemindersChanged;
            glucoseTimes.MaskChanged += OnGlucoseTimesChanged;
            allowNotifications.onClick.AddListener(AskForPermission);
            loadSample = loadSampleData;
            clearAll = clearAllData;
            repository = repo;
            preferences = prefs;
            confirm = dialog;
            accountSheet = account;
            onboarding = flow;

            nameInput.onEndEdit.AddListener(OnNameEdited);
            unitControl.SelectionChanged += i => preferences.Unit = i == 0 ? GlucoseUnit.MgPerDl : GlucoseUnit.MmolPerL;
            languageControl.SelectionChanged += OnLanguageSelected;
            accountButton.onClick.AddListener(() => accountSheet.Open());
            disclaimerButton.onClick.AddListener(ShowDisclaimer);
            replayWelcome.onClick.AddListener(onboarding.Begin);
            if (openReports != null) openReports.onClick.AddListener(reportsScreen.Open);
            this.loadSampleData.onClick.AddListener(() => confirm.Show(Strings.Get("data.demo.confirm.title"), Strings.Get("data.demo.confirm.body"),
                Strings.Get("data.demo.load"), loadSample, Strings.Get("common.cancel"), null));
            this.clearAllData.onClick.AddListener(() => confirm.Show(Strings.Get("data.clear.confirm.title"), Strings.Get("data.clear.confirm.body"),
                Strings.Get("data.clear"), clearAll, Strings.Get("common.cancel"), null));

            preferences.UnitChanged += _ => Render();
            repository.Changed += OnDataChanged;
            Strings.LanguageChanged += Render;
            onboarding.Completed += Render;
            initialized = true;
            Render();
        }

        void OnEnable() { if (initialized) Render(); }

        void OnDestroy()
        {
            if (!initialized) return;
            repository.Changed -= OnDataChanged;
            Strings.LanguageChanged -= Render;
        }

        void OnDataChanged(HealthDataChange change) => Render(); // data source or name may change

        void OnNameEdited(string text)
        {
            string name = text?.Trim();
            if (string.IsNullOrEmpty(name)) { nameInput.SetTextWithoutNotify(repository.Profile.DisplayName); return; }
            repository.SetDisplayName(name);
        }

        void OnLanguageSelected(int index)
        {
            var info = index == 1 ? Languages.Arabic : Languages.English;
            LanguagePreference.Save(info.Code);
            Strings.SetLanguage(info);
        }

        public void Render()
        {
            if (!initialized || !isActiveAndEnabled) return;
            if (!nameInput.isFocused) nameInput.SetTextWithoutNotify(repository.Profile.DisplayName);
            unitControl.Select(preferences.Unit == GlucoseUnit.MgPerDl ? 0 : 1, notify: false);
            languageControl.Select(Strings.Language == Languages.Arabic.Code ? 1 : 0, notify: false);
            targetValue.text = AppFormat.TargetBand(preferences.Unit);
            var acknowledged = OnboardingPreference.DisclaimerAcknowledgedUtc;
            disclaimerStatus.text = acknowledged.HasValue
                ? Strings.Format("profile.disclaimer.accepted", AppFormat.LongDate(acknowledged.Value.ToLocalTime()))
                : Strings.Get("profile.disclaimer.pending");
            version.text = Strings.Format("profile.about.version", Application.version);
            dataStatus.text = Strings.Get(repository.Source == DataSource.SyntheticInMemory ? "data.status.sample" : "data.status.local");
            RenderReminders();
            RenderMilestone3();
            var mirror = GetComponentInParent<RtlLayoutMirror>();
            if (mirror != null && Strings.IsRightToLeft) mirror.Apply();
        }

        // ---------------- Reminders ----------------

        void RenderReminders()
        {
            var s = repository.GetReminderSettings();
            medicationReminders.Select(s.MedicationRemindersEnabled ? 1 : 0, notify: false);
            glucoseReminders.Select(s.GlucoseRemindersEnabled ? 1 : 0, notify: false);
            glucoseTimesBlock.SetActive(s.GlucoseRemindersEnabled);
            int mask = 0;
            for (int i = 0; i < GlucoseCheckTimes.Length; i++) if (s.GlucoseCheckMinutes.Contains(GlucoseCheckTimes[i])) mask |= 1 << i;
            glucoseTimes.SetMask(mask);
            var buttons = glucoseTimes.GetComponentsInChildren<Button>(true);
            for (int i = 0; i < GlucoseCheckTimes.Length && i < buttons.Length; i++)
                buttons[i].GetComponentInChildren<TMP_Text>(true).text = AppFormat.ClockTime(GlucoseCheckTimes[i] / 60, GlucoseCheckTimes[i] % 60);

            bool canDeliver = notifications.Backend.CanDeliver;
            notifyStatus.text = Strings.Get(!canDeliver ? "notify.status.editor"
                : notifications.PermissionAllowed ? "notify.status.allowed"
                : notifications.PermissionAsked ? "notify.status.denied" : "notify.status.not_asked");
            allowNotifications.gameObject.SetActive(!notifications.PermissionAllowed);
            var plan = notifications.LastPlan;
            if (plan.Count == 0) nextReminder.text = Strings.Get("notify.next.none");
            else
            {
                var r = plan[0];
                string what = r.Kind == PlannedReminderKind.Medication ? r.MedicationName : Strings.Get("reminder.glucose_check");
                nextReminder.text = Strings.Format("notify.next", what, AppFormat.DayTime(r.FireAt, System.DateTime.Now));
            }
        }

        void OnMedicationRemindersChanged(int index)
        {
            var s = repository.GetReminderSettings();
            s.MedicationRemindersEnabled = index == 1;
            repository.SetReminderSettings(s);
            if (index == 1) AskIfNeeded();
        }

        void OnGlucoseRemindersChanged(int index)
        {
            var s = repository.GetReminderSettings();
            s.GlucoseRemindersEnabled = index == 1;
            // Convenience default when first switched on: 07:00. The user picks the times they want.
            if (s.GlucoseRemindersEnabled && s.GlucoseCheckMinutes.Count == 0) s.GlucoseCheckMinutes.Add(GlucoseCheckTimes[0]);
            repository.SetReminderSettings(s);
            if (index == 1) AskIfNeeded();
        }

        void OnGlucoseTimesChanged(int mask)
        {
            var s = repository.GetReminderSettings();
            s.GlucoseCheckMinutes.Clear();
            for (int i = 0; i < GlucoseCheckTimes.Length; i++) if ((mask & (1 << i)) != 0) s.GlucoseCheckMinutes.Add(GlucoseCheckTimes[i]);
            repository.SetReminderSettings(s);
        }

        void AskIfNeeded() { if (!notifications.PermissionAsked) AskForPermission(); }

        /// <summary>Explains first, then asks the OS only if the user agrees.</summary>
        void AskForPermission() =>
            confirm.Show(Strings.Get("notify.ask.title"), Strings.Get("notify.ask.body"),
                Strings.Get("notify.ask.allow"), () => notifications.RequestPermission(), Strings.Get("notify.ask.later"), null);

        GlucoCare.App.CloudSync.CloudService cloud;

        public Button OpenCareTeamButton => openCareTeam;
        public SegmentedControl WeeklySummaryToggle => weeklySummary;
        public TMP_InputField ReadingsGoal => readingsGoal;
        public string AccountStatusText => accountStatus.text;

        public void ConnectMilestone3(GlucoCare.App.CloudSync.CloudService cloudService, GlucoCare.App.CareTeam.CareTeamScreen careTeam)
        {
            cloud = cloudService;
            cloud.Changed += Render;
            GlucoCare.App.Persistence.AppState.Changed += Render;
            openCareTeam.onClick.AddListener(careTeam.Open);
            weeklySummary.SelectionChanged += i => GlucoCare.App.Engagement.WeeklySummary.SetEnabled(i == 1);
            readingsGoal.onEndEdit.AddListener(t =>
                GlucoCare.App.Engagement.WeeklySummary.SetReadingsGoal(AppFormat.TryParseValue(t, out var v) && v >= 1 && v <= 20 ? (int?)(int)v : null));
            Render();
        }

        void RenderMilestone3()
        {
            if (cloud == null) return;
            // Honest status: "signed in" only when a session exists; "last synced" only after a real sync.
            accountStatus.text = !cloud.IsConfigured ? Strings.Get("account.status.not_configured")
                : !cloud.IsSignedIn ? Strings.Get("profile.account.status")
                : cloud.LastSyncedUtc.HasValue
                    ? Strings.Format("account.status.signed_in_synced", cloud.Email, AppFormat.DayTime(cloud.LastSyncedUtc.Value.ToLocalTime(), System.DateTime.Now))
                    : Strings.Format("account.signed_in", cloud.Email);
            var shares = GlucoCare.App.CareTeam.CareTeamStore.Shares;
            int open = 0;
            foreach (var s in shares)
            {
                var st = GlucoCare.App.CareTeam.CareTeamStore.EffectiveStatus(s, System.DateTime.UtcNow);
                if (st == "pending" || st == "active") open++;
            }
            careSummary.text = open == 0 ? Strings.Get("care.summary.none") : Strings.Format("care.summary.count", open);
            weeklySummary.Select(GlucoCare.App.Engagement.WeeklySummary.Enabled ? 1 : 0, notify: false);
            if (!readingsGoal.isFocused)
                readingsGoal.SetTextWithoutNotify(GlucoCare.App.Engagement.WeeklySummary.ReadingsPerDayGoal?.ToString(Strings.Culture) ?? string.Empty);
        }

        void ShowDisclaimer() =>
            confirm.Show(Strings.Get("disclaimer.title"), Strings.Get("disclaimer.body"), Strings.Get("common.got_it"), null);
    }
}
