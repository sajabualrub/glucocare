using System;
using System.Collections;
using GlucoCare.App.Persistence;
using GlucoCare.Cloud;
using GlucoCare.HealthData;
using UnityEngine;

namespace GlucoCare.App.CloudSync
{
    /// <summary>Keeps the refresh token in the encrypted app store (key held by the platform keystore).</summary>
    public sealed class EncryptedSessionStore : ISessionStore
    {
        public CloudSession Load()
        {
            var a = AppState.Data;
            if (string.IsNullOrEmpty(a.cloudRefreshToken)) return null;
            // Access token is not stored: an expired session forces a refresh on first use.
            return new CloudSession { UserId = a.cloudUserId, Email = a.cloudEmail, RefreshToken = a.cloudRefreshToken, ExpiresAtUtc = DateTime.MinValue };
        }

        public void Save(CloudSession session)
        {
            var a = AppState.Data;
            a.cloudUserId = session?.UserId;
            a.cloudEmail = session?.Email;
            a.cloudRefreshToken = session?.RefreshToken;
            AppState.MarkChanged();
        }
    }

    /// <summary>
    /// Account + sync. Uses <see cref="SupabaseBackend"/> only when Resources/CloudConfig has a project
    /// URL and anon key; otherwise <see cref="NullCloudBackend"/> and no request is ever made.
    /// "Connected" is only reported after a request that actually succeeded.
    /// </summary>
    public sealed class CloudService : MonoBehaviour
    {
        ISyncAdapter adapter;
        SyncState state;

        public ICloudBackend Backend { get; private set; }
        public bool IsConfigured => Backend.IsConfigured;
        public bool IsSignedIn => Backend.Session != null;
        public string Email => Backend.Session?.Email;
        public bool Busy { get; private set; }
        public string LastError { get; private set; }
        public SyncReport LastReport { get; private set; }
        public DateTime? LastSyncedUtc => state?.LastSyncedUtc;
        public int PendingChanges => state?.PendingCount ?? 0;
        public int ConflictCount => state?.Conflicts.Count ?? 0;
        /// <summary>Set only when the server answered a request successfully (never assumed).</summary>
        public DateTime? LastSuccessUtc =>
            AppState.Data.lastSuccessfulCloudRequestUtcTicks > 0 ? new DateTime(AppState.Data.lastSuccessfulCloudRequestUtcTicks, DateTimeKind.Utc) : (DateTime?)null;
        public event Action Changed;

        public void Initialize(InMemoryHealthRepository repository, ICloudBackend backendOverride = null)
        {
            var config = CloudConfig.Load();
            Backend = backendOverride ?? (config != null && config.IsConfigured
                ? new SupabaseBackend(config, new EncryptedSessionStore())
                : (ICloudBackend)new NullCloudBackend());
            adapter = new HealthSyncAdapter(repository);
            state = SyncState.FromJson(AppState.Data.syncStateJson);
        }

        /// <summary>Tests and QC: swap the backend (e.g. a fake) at runtime.</summary>
        public void UseBackend(ICloudBackend backend) { Backend = backend; Changed?.Invoke(); }

        void OnApplicationPause(bool paused) { if (!paused) SyncNow(); }

        public void SignIn(string email, string password, Action<CloudResult> done) => Run(Backend.SignIn(email, password, r => Finish(r, done)));
        public void SignUp(string email, string password, Action<CloudResult> done) => Run(Backend.SignUp(email, password, r => Finish(r, done)));
        public void SignOut(Action<CloudResult> done = null) => Run(Backend.SignOut(r => Finish(r, done)));

        /// <summary>Manual "Sync now" (also on app resume). No-op when not configured or signed out.</summary>
        public void SyncNow(Action<SyncReport> done = null)
        {
            if (!IsConfigured || !IsSignedIn || Busy) { done?.Invoke(new SyncReport { Error = IsConfigured ? "signed_out" : "not_configured" }); return; }
            Run(SyncEngine.Run(Backend, adapter, state, () => DateTime.UtcNow, report =>
            {
                LastReport = report;
                LastError = report.Ok ? null : report.Error;
                if (report.Ok) MarkSuccess();
                AppState.Data.syncStateJson = state.ToJson();
                AppState.MarkChanged();
                done?.Invoke(report);
            }));
        }

        void Finish(CloudResult result, Action<CloudResult> done)
        {
            LastError = result.Ok ? null : result.Error;
            if (result.Ok && IsSignedIn) MarkSuccess();
            done?.Invoke(result);
        }

        static void MarkSuccess()
        {
            AppState.Data.lastSuccessfulCloudRequestUtcTicks = DateTime.UtcNow.Ticks;
            AppState.MarkChanged();
        }

        void Run(IEnumerator routine) => StartCoroutine(Wrap(routine));

        IEnumerator Wrap(IEnumerator routine)
        {
            Busy = true;
            Changed?.Invoke();
            yield return routine;
            Busy = false;
            Changed?.Invoke();
        }
    }
}
