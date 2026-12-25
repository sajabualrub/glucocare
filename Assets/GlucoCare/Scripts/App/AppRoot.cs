using GlucoCare.App.Home;
using GlucoCare.App.Navigation;
using GlucoCare.Core.Localization;
using GlucoCare.Core.Time;
using GlucoCare.HealthData;
using UnityEngine;

namespace GlucoCare.App
{
    /// <summary>
    /// Composition root: creates services and hands them to the screens. Health data lives in an
    /// in-memory repository that is saved to an encrypted file on this device; no backend or account
    /// is connected. Sample data is an explicit option (offered on first launch, and in Profile).
    /// </summary>
    [DefaultExecutionOrder(-500)]
    public sealed class AppRoot : MonoBehaviour
    {
        [SerializeField] ScreenNavigator navigator;
        [SerializeField] HomeDashboardController home;
        [SerializeField] GlucoCare.App.Glucose.GlucoseScreenController glucose;
        [SerializeField] GlucoCare.App.Glucose.ReadingEditorSheet readingEditor;
        [SerializeField] GlucoCare.App.Common.ConfirmDialog confirmDialog;
        [SerializeField] GlucoCare.App.Common.Snackbar snackbar;
        [SerializeField] GlucoCare.App.Meds.MedsScreenController meds;
        [SerializeField] GlucoCare.App.Meds.DoseSheet doseSheet;
        [SerializeField] GlucoCare.App.Meds.MedicationEditorSheet medicationEditor;
        [SerializeField] GlucoCare.App.Nutrition.NutritionScreenController nutrition;
        [SerializeField] GlucoCare.App.Nutrition.LogFoodSheet logFoodSheet;
        [SerializeField] GlucoCare.App.Onboarding.OnboardingFlow onboarding;
        [SerializeField] GlucoCare.App.Account.AccountSheet accountSheet;
        [SerializeField] GlucoCare.App.Profile.ProfileScreenController profile;
        [SerializeField] GlucoCare.App.Activity.ActivityScreen activity;
        [SerializeField] GlucoCare.App.Activity.ActivityEditorSheet activityEditor;
        [SerializeField] GlucoCare.App.Reports.ReportsScreen reports;
        [SerializeField] GlucoCare.App.CareTeam.CareTeamScreen careTeam;
        [SerializeField] GlucoCare.App.CareTeam.CareInviteSheet careInvite;
        [Tooltip("Bundled read-only food dataset (USDA FoodData Central values).")]
        [SerializeField] TextAsset foodDatabase;

        public IHealthRepository Repository { get; private set; }
        public DisplayPreferences Preferences { get; private set; }
        public IClock Clock { get; private set; }
        public ScreenNavigator Navigator => navigator;
        public IFoodDatabase Foods { get; private set; }
        public GlucoCare.App.Persistence.PersistenceController Persistence { get; private set; }
        public GlucoCare.App.Persistence.LoadResult LoadResult { get; private set; }
        InMemoryHealthRepository store;

        void Awake()
        {
            // Language first, so every component renders in it from its first frame.
            Strings.SetLanguage(LanguagePreference.Load());
            Clock = new SystemClock();
            Foods = GlucoCare.App.Nutrition.FoodDatabaseLoader.Load(foodDatabase);

            // The user's own data, from the encrypted file (empty on first launch).
            store = new InMemoryHealthRepository(new UserProfile(string.Empty, GlucoseUnit.MgPerDl), DataSource.LocalDevice);
            Repository = store;
            var dir = System.IO.Path.Combine(Application.persistentDataPath, "store");
            var local = new GlucoCare.App.Persistence.LocalHealthStore(dir, GlucoCare.App.Persistence.KeyStoreFactory.Create(dir));
            LoadResult = local.Load();
            if (LoadResult.Snapshot != null)
            {
                GlucoCare.App.Persistence.AppState.Replace(LoadResult.App);
                store.ImportSnapshot(LoadResult.Snapshot);
            }
            else GlucoCare.App.Persistence.AppState.Replace(new GlucoCare.App.Persistence.AppStateDto());
            GlucoCare.App.Onboarding.OnboardingPreference.MigrateFromPlayerPrefs();
            Persistence = gameObject.AddComponent<GlucoCare.App.Persistence.PersistenceController>();
            Persistence.Initialize(local, store);
            Cloud = gameObject.AddComponent<GlucoCare.App.CloudSync.CloudService>();
            Cloud.Initialize(store);
            Preferences = DisplayPreferences.Load(Repository.Profile.PreferredUnit);
        }

        public GlucoCare.App.Glucose.ReadingEditorSheet ReadingEditor => readingEditor;
        public GlucoCare.App.Glucose.GlucoseScreenController Glucose => glucose;
        public GlucoCare.App.Common.ConfirmDialog Confirm => confirmDialog;
        public GlucoCare.App.Common.Snackbar Snackbar => snackbar;
        public GlucoCare.App.Meds.MedsScreenController Meds => meds;
        public GlucoCare.App.Meds.DoseSheet DoseSheet => doseSheet;
        public GlucoCare.App.Meds.MedicationEditorSheet MedicationEditor => medicationEditor;
        public HomeDashboardController Home => home;
        public GlucoCare.App.Nutrition.NutritionScreenController Nutrition => nutrition;
        public GlucoCare.App.Nutrition.LogFoodSheet LogFood => logFoodSheet;
        public GlucoCare.App.Onboarding.OnboardingFlow Onboarding => onboarding;
        public GlucoCare.App.Account.AccountSheet AccountSheet => accountSheet;
        public GlucoCare.App.Profile.ProfileScreenController Profile => profile;
        public GlucoCare.App.Activity.ActivityScreen Activity => activity;
        public GlucoCare.App.Activity.ActivityEditorSheet ActivityEditor => activityEditor;
        public GlucoCare.App.Reports.ReportsScreen Reports => reports;
        public GlucoCare.App.Reminders.NotificationService Notifications { get; private set; }
        public GlucoCare.App.CloudSync.CloudService Cloud { get; private set; }
        public GlucoCare.App.CareTeam.CareTeamScreen CareTeam => careTeam;
        public GlucoCare.App.CareTeam.CareInviteSheet CareInvite => careInvite;

        void Start()
        {
            readingEditor.Initialize(Repository, Preferences, Clock, confirmDialog, snackbar);
            activityEditor.Initialize(Repository, Clock, confirmDialog, snackbar);
            activity.Initialize(Repository, Clock, activityEditor);
            reports.Initialize(Repository, Preferences, Clock, snackbar);
            home.Initialize(Repository, Preferences, Clock);
            glucose.Initialize(Repository, Preferences, Clock, readingEditor);
            doseSheet.Initialize(Repository, Clock, snackbar);
            medicationEditor.Initialize(Repository, Clock, confirmDialog, snackbar);
            meds.Initialize(Repository, Clock, doseSheet, medicationEditor);
            logFoodSheet.Initialize(Repository, Foods, Clock, snackbar);
            nutrition.Initialize(Repository, Foods, Clock, logFoodSheet);
            onboarding.Initialize(() => accountSheet.Open());
            accountSheet.Initialize(Cloud);
            careInvite.Initialize(snackbar);
            careTeam.Initialize(confirmDialog, snackbar, careInvite);
            Notifications = gameObject.AddComponent<GlucoCare.App.Reminders.NotificationService>();
            Notifications.Initialize(Repository, Clock);
            profile.Initialize(Repository, Preferences, confirmDialog, accountSheet, onboarding, LoadSampleData, ClearAllData, Notifications);
            profile.ConnectMilestone3(Cloud, careTeam);
            onboarding.Completed += OfferSampleDataIfNew;
            // First launch (or a new disclaimer version): nothing behind the flow is reachable until it is finished.
            if (!GlucoCare.App.Onboarding.OnboardingPreference.Completed) onboarding.Begin();
            else OfferSampleDataIfNew();
            ShowLoadNotice();
        }

        /// <summary>First launch with no data: offer sample data once (clearly labelled and clearable).</summary>
        void OfferSampleDataIfNew()
        {
            var app = GlucoCare.App.Persistence.AppState.Data;
            if (app.demoOffered || !GlucoCare.App.Persistence.DemoData.IsEmpty(Repository, Clock.Now)) return;
            app.demoOffered = true;
            GlucoCare.App.Persistence.AppState.MarkChanged();
            confirmDialog.Show(Strings.Get("data.demo_offer.title"), Strings.Get("data.demo_offer.body"),
                Strings.Get("data.demo.load"), LoadSampleData, Strings.Get("data.demo_offer.empty"), null);
        }

        void ShowLoadNotice()
        {
            if (LoadResult == null) return;
            if (LoadResult.Outcome == GlucoCare.App.Persistence.LoadOutcome.RecoveredFromBackup)
                confirmDialog.Show(Strings.Get("data.recovered.title"), Strings.Get("data.recovered.body"), Strings.Get("common.got_it"), null);
            else if (LoadResult.Outcome == GlucoCare.App.Persistence.LoadOutcome.UnreadableQuarantined)
                confirmDialog.Show(Strings.Get("data.unreadable.title"), Strings.Get("data.unreadable.body"), Strings.Get("common.got_it"), null);
        }

        /// <summary>Replaces everything with generated sample data (the caller confirms first).</summary>
        public void LoadSampleData()
        {
            var keep = string.IsNullOrEmpty(Repository.Profile.DisplayName) ? null : Repository.Profile;
            store.ImportSnapshot(GlucoCare.App.Persistence.DemoData.Build(Clock.Now, Foods, Strings.IsRightToLeft, keep));
            Persistence.SaveNow();
        }

        /// <summary>Deletes all health records on this device, keeping the display name and app state (the caller confirms first).</summary>
        public void ClearAllData()
        {
            store.ImportSnapshot(HealthSnapshot.Empty(Repository.Profile.DisplayName));
            Persistence.SaveNow();
        }
    }
}
