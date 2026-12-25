using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using GlucoCare.App.Persistence;
using GlucoCare.Core.Localization;

namespace GlucoCare.App.CareTeam
{
    /// <summary>
    /// Sharing with a clinician (local model, cloud-ready: fields match public.care_links and
    /// public.consents). Until an online service is configured, invites stay on this device as
    /// "pending" and nothing is shared. Consent text is versioned and hashed; history is never deleted.
    /// CONSENT WORDING REQUIRES LEGAL REVIEW.
    /// </summary>
    public static class CareTeamStore
    {
        public const string ConsentVersion = "1";
        public static readonly string[] AllScopes = { "glucose", "meds", "meals", "activity", "reports" };
        /// <summary>Duration options in days; 0 = until I revoke it.</summary>
        public static readonly int[] DurationDays = { 30, 90, 365, 0 };

        public static IReadOnlyList<CareShareDto> Shares => AppState.Data.careShares ?? Array.Empty<CareShareDto>();
        public static IReadOnlyList<ConsentEventDto> History => AppState.Data.consentEvents ?? Array.Empty<ConsentEventDto>();

        public static string ScopeName(string scope) => Strings.Get("care.scope." + scope);

        /// <summary>The exact consent text shown to the user (localized); its hash is recorded with the consent.</summary>
        public static string ConsentText(IEnumerable<string> scopes, int durationDays)
        {
            string list = string.Join(Strings.Get("list.separator"), scopes.Select(ScopeName));
            string duration = durationDays > 0 ? Strings.Format("care.consent.duration_days", durationDays) : Strings.Get("care.consent.duration_open");
            return Strings.Format("care.consent.body", list, duration);
        }

        public static string Sha256(string text)
        {
            using (var sha = SHA256.Create())
                return BitConverter.ToString(sha.ComputeHash(Encoding.UTF8.GetBytes(text))).Replace("-", "").ToLowerInvariant();
        }

        public static CareShareDto Invite(string inviteType, string inviteValue, string[] scopes, int durationDays, DateTime utcNow)
        {
            var share = new CareShareDto
            {
                id = Guid.NewGuid().ToString("N"),
                inviteType = inviteType,
                inviteValue = inviteValue.Trim(),
                status = "pending",
                consentVersion = ConsentVersion,
                scopes = scopes,
                createdUtcTicks = utcNow.Ticks,
                expiresUtcTicks = durationDays > 0 ? utcNow.AddDays(durationDays).Ticks : 0
            };
            AppState.Data.careShares = Shares.Append(share).ToArray();
            AddEvent(share, "granted", ConsentText(scopes, durationDays), utcNow);
            return share;
        }

        public static bool Revoke(string shareId, DateTime utcNow)
        {
            var share = Shares.FirstOrDefault(s => s.id == shareId);
            if (share == null || share.status == "revoked") return false;
            share.status = "revoked";
            share.revokedUtcTicks = utcNow.Ticks;
            AddEvent(share, "revoked", null, utcNow);
            return true;
        }

        static void AddEvent(CareShareDto share, string action, string text, DateTime utcNow)
        {
            var ev = new ConsentEventDto
            {
                shareId = share.id, action = action, consentVersion = share.consentVersion,
                textSha256 = text != null ? Sha256(text) : null, scopes = share.scopes,
                atUtcTicks = utcNow.Ticks, expiresUtcTicks = share.expiresUtcTicks
            };
            AppState.Data.consentEvents = History.Append(ev).ToArray();
            AppState.MarkChanged();
        }

        /// <summary>pending / active / revoked / expired (expired is derived from the end date).</summary>
        public static string EffectiveStatus(CareShareDto share, DateTime utcNow)
        {
            if (share.status == "revoked") return "revoked";
            if (share.expiresUtcTicks > 0 && utcNow.Ticks > share.expiresUtcTicks) return "expired";
            return share.status;
        }
    }
}
