using System;
using GlucoCare.App.Persistence;
using UnityEngine;

namespace GlucoCare.App.Onboarding
{
    /// <summary>
    /// Whether the welcome flow was completed and when the medical disclaimer was acknowledged.
    /// Kept in the encrypted app store (not PlayerPrefs, which holds display preferences only).
    /// Bump <see cref="DisclaimerVersion"/> when the wording changes so users acknowledge the new text.
    /// </summary>
    public static class OnboardingPreference
    {
        public const int DisclaimerVersion = 1;

        public static bool Completed =>
            AppState.Data.onboardingCompleted && AppState.Data.disclaimerVersion >= DisclaimerVersion;

        public static DateTime? DisclaimerAcknowledgedUtc =>
            AppState.Data.disclaimerAcknowledgedUtcTicks > 0
                ? new DateTime(AppState.Data.disclaimerAcknowledgedUtcTicks, DateTimeKind.Utc)
                : (DateTime?)null;

        public static void AcknowledgeDisclaimer(DateTime utcNow)
        {
            AppState.Data.disclaimerVersion = DisclaimerVersion;
            AppState.Data.disclaimerAcknowledgedUtcTicks = utcNow.Ticks;
            AppState.MarkChanged();
        }

        public static void Complete()
        {
            AppState.Data.onboardingCompleted = true;
            AppState.MarkChanged();
        }

        /// <summary>For "show the welcome screens again": the disclaimer acknowledgment is kept.</summary>
        public static void ResetCompleted()
        {
            AppState.Data.onboardingCompleted = false;
            AppState.MarkChanged();
        }

        /// <summary>
        /// Migration hook: builds before milestone 2 kept these flags in PlayerPrefs. Moves them into
        /// the encrypted store once, then deletes the old keys.
        /// </summary>
        public static void MigrateFromPlayerPrefs()
        {
            const string completed = "glucocare.onboarding.completed", version = "glucocare.disclaimer.version", date = "glucocare.disclaimer.acknowledged_utc";
            if (!PlayerPrefs.HasKey(completed) && !PlayerPrefs.HasKey(version)) return;
            AppState.Data.onboardingCompleted = PlayerPrefs.GetInt(completed, 0) == 1;
            AppState.Data.disclaimerVersion = PlayerPrefs.GetInt(version, 0);
            if (DateTime.TryParse(PlayerPrefs.GetString(date, string.Empty), System.Globalization.CultureInfo.InvariantCulture,
                    System.Globalization.DateTimeStyles.AdjustToUniversal | System.Globalization.DateTimeStyles.AssumeUniversal, out var d))
                AppState.Data.disclaimerAcknowledgedUtcTicks = d.Ticks;
            PlayerPrefs.DeleteKey(completed);
            PlayerPrefs.DeleteKey(version);
            PlayerPrefs.DeleteKey(date);
            PlayerPrefs.Save();
            AppState.MarkChanged();
        }
    }
}
