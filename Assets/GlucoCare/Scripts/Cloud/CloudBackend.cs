using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using UnityEngine;
using UnityEngine.Networking;

namespace GlucoCare.Cloud
{
    /// <summary>
    /// Project URL + anon (public) key only. The asset lives in a Resources folder that is git-ignored
    /// and is blank by default. NEVER put the service_role key here or anywhere in the client.
    /// </summary>
    [CreateAssetMenu(menuName = "GlucoCare/Cloud Config", fileName = "CloudConfig")]
    public sealed class CloudConfig : ScriptableObject
    {
        [Tooltip("e.g. https://abcdefgh.supabase.co")]
        public string projectUrl = string.Empty;
        [Tooltip("Project Settings → API → anon public key. Never the service_role key.")]
        public string anonKey = string.Empty;

        public bool IsConfigured =>
            !string.IsNullOrWhiteSpace(projectUrl) && projectUrl.StartsWith("https://", StringComparison.OrdinalIgnoreCase) &&
            !string.IsNullOrWhiteSpace(anonKey);

        /// <summary>Loads Resources/CloudConfig if present; null when the build has no configuration.</summary>
        public static CloudConfig Load() => Resources.Load<CloudConfig>("CloudConfig");
    }

    public sealed class CloudSession
    {
        public string UserId;
        public string Email;
        public string AccessToken;
        public string RefreshToken;
        public DateTime ExpiresAtUtc;
    }

    public sealed class CloudResult
    {
        public bool Ok;
        /// <summary>Short, user-safe reason (never contains tokens).</summary>
        public string Error;
        public long Status;
        public static CloudResult Success() => new CloudResult { Ok = true };
        public static CloudResult Fail(string error, long status = 0) => new CloudResult { Ok = false, Error = error, Status = status };
    }

    /// <summary>One row as exchanged with the server: table, sync key, server timestamp and fields.</summary>
    public sealed class RemoteRecord
    {
        public string Table;
        public string ClientId;
        public DateTime UpdatedAtUtc;
        public bool Deleted;
        public Dictionary<string, object> Fields = new Dictionary<string, object>();
        public string Key => Table + ":" + ClientId;
    }

    /// <summary>Holds the refresh token between launches (implemented in the App on top of the encrypted store).</summary>
    public interface ISessionStore
    {
        CloudSession Load();
        void Save(CloudSession session);   // null clears
    }

    public interface ICloudBackend
    {
        /// <summary>False in builds without a project URL + anon key (no requests are ever made).</summary>
        bool IsConfigured { get; }
        CloudSession Session { get; }
        IEnumerator SignIn(string email, string password, Action<CloudResult> done);
        IEnumerator SignUp(string email, string password, Action<CloudResult> done);
        IEnumerator SignOut(Action<CloudResult> done);
        IEnumerator EnsureFreshSession(Action<CloudResult> done);
        /// <summary>Rows of <paramref name="table"/> changed after <paramref name="sinceUtc"/> (including soft-deleted ones).</summary>
        IEnumerator Pull(string table, DateTime sinceUtc, Action<CloudResult, List<RemoteRecord>> done);
        /// <summary>Upserts rows (sync key user_id + client_id); returns the server's stored rows.</summary>
        IEnumerator Push(string table, List<RemoteRecord> records, Action<CloudResult, List<RemoteRecord>> done);
    }

    /// <summary>Used when no configuration is present: every call reports "not configured" without any network access.</summary>
    public sealed class NullCloudBackend : ICloudBackend
    {
        public bool IsConfigured => false;
        public CloudSession Session => null;
        static CloudResult NotConfigured => CloudResult.Fail("not_configured");
        public IEnumerator SignIn(string email, string password, Action<CloudResult> done) { done(NotConfigured); yield break; }
        public IEnumerator SignUp(string email, string password, Action<CloudResult> done) { done(NotConfigured); yield break; }
        public IEnumerator SignOut(Action<CloudResult> done) { done(CloudResult.Success()); yield break; }
        public IEnumerator EnsureFreshSession(Action<CloudResult> done) { done(NotConfigured); yield break; }
        public IEnumerator Pull(string table, DateTime sinceUtc, Action<CloudResult, List<RemoteRecord>> done) { done(NotConfigured, null); yield break; }
        public IEnumerator Push(string table, List<RemoteRecord> records, Action<CloudResult, List<RemoteRecord>> done) { done(NotConfigured, null); yield break; }
    }

    /// <summary>
    /// Supabase over plain HTTPS (UnityWebRequest): GoTrue for email + password auth, PostgREST for
    /// rows. Row Level Security on the server decides what this user can read or write.
    /// NOT VERIFIED against a live project yet (none exists).
    /// </summary>
    public sealed class SupabaseBackend : ICloudBackend
    {
        readonly string baseUrl;
        readonly string anonKey;
        readonly ISessionStore sessions;
        const int TimeoutSeconds = 20;

        public SupabaseBackend(CloudConfig config, ISessionStore sessionStore)
        {
            baseUrl = config.projectUrl.TrimEnd('/');
            anonKey = config.anonKey.Trim();
            sessions = sessionStore;
            Session = sessions?.Load();
        }

        public bool IsConfigured => true;
        public CloudSession Session { get; private set; }

        public IEnumerator SignIn(string email, string password, Action<CloudResult> done) =>
            Auth("/auth/v1/token?grant_type=password", new Dictionary<string, object> { { "email", email }, { "password", password } }, done);

        public IEnumerator SignUp(string email, string password, Action<CloudResult> done) =>
            Auth("/auth/v1/signup", new Dictionary<string, object> { { "email", email }, { "password", password } }, done);

        public IEnumerator EnsureFreshSession(Action<CloudResult> done)
        {
            if (Session == null) { done(CloudResult.Fail("signed_out")); yield break; }
            if (DateTime.UtcNow < Session.ExpiresAtUtc.AddSeconds(-60)) { done(CloudResult.Success()); yield break; }
            yield return Auth("/auth/v1/token?grant_type=refresh_token",
                new Dictionary<string, object> { { "refresh_token", Session.RefreshToken } }, done);
        }

        public IEnumerator SignOut(Action<CloudResult> done)
        {
            if (Session != null)
            {
                using (var req = Request("POST", "/auth/v1/logout", null, Session.AccessToken))
                    yield return req.SendWebRequest(); // best effort; local sign-out happens regardless
            }
            Session = null;
            sessions?.Save(null);
            done(CloudResult.Success());
        }

        IEnumerator Auth(string path, Dictionary<string, object> body, Action<CloudResult> done)
        {
            using (var req = Request("POST", path, MiniJson.Serialize(body), null))
            {
                yield return req.SendWebRequest();
                if (req.result != UnityWebRequest.Result.Success)
                {
                    done(CloudResult.Fail(ErrorCode(req), req.responseCode));
                    yield break;
                }
                var json = MiniJson.Parse(req.downloadHandler.text) as Dictionary<string, object>;
                if (json == null || !json.TryGetValue("access_token", out var access) || access == null)
                {
                    // Sign-up with e-mail confirmation returns a user but no session yet.
                    done(CloudResult.Fail("confirm_email", req.responseCode));
                    yield break;
                }
                var user = json.TryGetValue("user", out var u) ? u as Dictionary<string, object> : null;
                double expiresIn = json.TryGetValue("expires_in", out var e) && e is double d ? d : 3600;
                Session = new CloudSession
                {
                    AccessToken = (string)access,
                    RefreshToken = json.TryGetValue("refresh_token", out var r) ? r as string : null,
                    UserId = user != null && user.TryGetValue("id", out var id) ? id as string : Session?.UserId,
                    Email = user != null && user.TryGetValue("email", out var em) ? em as string : Session?.Email,
                    ExpiresAtUtc = DateTime.UtcNow.AddSeconds(expiresIn)
                };
                sessions?.Save(Session);
                done(CloudResult.Success());
            }
        }

        public IEnumerator Pull(string table, DateTime sinceUtc, Action<CloudResult, List<RemoteRecord>> done)
        {
            CloudResult fresh = null;
            yield return EnsureFreshSession(r => fresh = r);
            if (!fresh.Ok) { done(fresh, null); yield break; }
            string since = Uri.EscapeDataString(sinceUtc.ToString("yyyy-MM-ddTHH:mm:ss.fffZ", CultureInfo.InvariantCulture));
            using (var req = Request("GET", $"/rest/v1/{table}?select=*&updated_at=gt.{since}&order=updated_at.asc", null, Session.AccessToken))
            {
                yield return req.SendWebRequest();
                if (req.result != UnityWebRequest.Result.Success) { done(CloudResult.Fail(ErrorCode(req), req.responseCode), null); yield break; }
                done(CloudResult.Success(), ToRecords(table, req.downloadHandler.text));
            }
        }

        public IEnumerator Push(string table, List<RemoteRecord> records, Action<CloudResult, List<RemoteRecord>> done)
        {
            CloudResult fresh = null;
            yield return EnsureFreshSession(r => fresh = r);
            if (!fresh.Ok) { done(fresh, null); yield break; }
            var rows = new List<object>(records.Count);
            foreach (var rec in records)
            {
                var row = new Dictionary<string, object>(rec.Fields)
                {
                    ["user_id"] = Session.UserId,
                    ["client_id"] = rec.ClientId,
                    ["deleted_at"] = rec.Deleted ? (object)DateTime.UtcNow : null
                };
                rows.Add(row);
            }
            using (var req = Request("POST", $"/rest/v1/{table}?on_conflict=user_id,client_id", MiniJson.Serialize(rows), Session.AccessToken))
            {
                req.SetRequestHeader("Prefer", "resolution=merge-duplicates,return=representation");
                yield return req.SendWebRequest();
                if (req.result != UnityWebRequest.Result.Success) { done(CloudResult.Fail(ErrorCode(req), req.responseCode), null); yield break; }
                done(CloudResult.Success(), ToRecords(table, req.downloadHandler.text));
            }
        }

        static List<RemoteRecord> ToRecords(string table, string json)
        {
            var list = new List<RemoteRecord>();
            if (!(MiniJson.Parse(json) is List<object> rows)) return list;
            foreach (var o in rows)
            {
                if (!(o is Dictionary<string, object> row)) continue;
                var rec = new RemoteRecord { Table = table, ClientId = row.TryGetValue("client_id", out var c) ? c as string : null, Fields = row };
                if (row.TryGetValue("updated_at", out var u) && u is string us)
                    rec.UpdatedAtUtc = DateTime.Parse(us, CultureInfo.InvariantCulture, DateTimeStyles.AdjustToUniversal | DateTimeStyles.AssumeUniversal);
                rec.Deleted = row.TryGetValue("deleted_at", out var d) && d != null;
                if (rec.ClientId != null) list.Add(rec);
            }
            return list;
        }

        UnityWebRequest Request(string method, string path, string body, string bearer)
        {
            var req = new UnityWebRequest(baseUrl + path, method) { downloadHandler = new DownloadHandlerBuffer(), timeout = TimeoutSeconds };
            if (body != null) req.uploadHandler = new UploadHandlerRaw(Encoding.UTF8.GetBytes(body));
            req.SetRequestHeader("Content-Type", "application/json");
            req.SetRequestHeader("apikey", anonKey);
            req.SetRequestHeader("Authorization", "Bearer " + (bearer ?? anonKey));
            return req;
        }

        static string ErrorCode(UnityWebRequest req)
        {
            if (req.result == UnityWebRequest.Result.ConnectionError) return "offline";
            if (req.responseCode == 400 || req.responseCode == 401) return "credentials";
            if (req.responseCode == 403) return "forbidden";
            if (req.responseCode == 422) return "invalid";
            if (req.responseCode == 429) return "rate_limited";
            return "server";
        }
    }
}
