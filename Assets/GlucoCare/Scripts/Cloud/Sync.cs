using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Security.Cryptography;
using System.Text;

namespace GlucoCare.Cloud
{
    /// <summary>A local record in sync form (built by the app from its own data).</summary>
    public sealed class LocalRecord
    {
        public string Table;
        public string ClientId;
        public Dictionary<string, object> Fields = new Dictionary<string, object>();
        public string Key => Table + ":" + ClientId;
        public string Hash() => SyncState.HashOf(Fields);
    }

    /// <summary>What the engine knows about one record (outbox flag, last change time, last fields for tombstones).</summary>
    public sealed class RecordState
    {
        public string Table, ClientId, Hash, FieldsJson;
        public DateTime UpdatedAtUtc;
        public bool Pending;   // in the outbox: changed locally, not yet accepted by the server
        public bool Deleted;
    }

    public sealed class ConflictEntry
    {
        public string Key;
        public DateTime AtUtc;
        public DateTime LocalUpdatedUtc, RemoteUpdatedUtc;
        /// <summary>"remote" or "local": which version was kept (last write wins).</summary>
        public string Kept;
    }

    /// <summary>Persistent sync bookkeeping (serialized into the app's encrypted store).</summary>
    public sealed class SyncState
    {
        public readonly Dictionary<string, RecordState> Records = new Dictionary<string, RecordState>();
        public readonly Dictionary<string, DateTime> LastPulledUtc = new Dictionary<string, DateTime>();
        public readonly List<ConflictEntry> Conflicts = new List<ConflictEntry>();
        public DateTime? LastSyncedUtc;
        public const int MaxConflicts = 200;

        public int PendingCount => Records.Values.Count(r => r.Pending);

        public static string HashOf(Dictionary<string, object> fields)
        {
            var json = MiniJson.Serialize(new SortedDictionary<string, object>(fields, StringComparer.Ordinal).ToDictionary(k => k.Key, v => v.Value));
            using (var sha = SHA1.Create())
                return BitConverter.ToString(sha.ComputeHash(Encoding.UTF8.GetBytes(json))).Replace("-", "");
        }

        public string ToJson()
        {
            string T(DateTime d) => d.ToString("o", CultureInfo.InvariantCulture);
            var obj = new Dictionary<string, object>
            {
                ["records"] = Records.Values.Select(r => (object)new Dictionary<string, object>
                {
                    ["t"] = r.Table, ["c"] = r.ClientId, ["h"] = r.Hash, ["f"] = r.FieldsJson,
                    ["u"] = T(r.UpdatedAtUtc), ["p"] = r.Pending, ["d"] = r.Deleted
                }).ToList(),
                ["pulled"] = LastPulledUtc.ToDictionary(k => k.Key, v => (object)T(v.Value)),
                ["conflicts"] = Conflicts.Select(c => (object)new Dictionary<string, object>
                {
                    ["k"] = c.Key, ["a"] = T(c.AtUtc), ["l"] = T(c.LocalUpdatedUtc), ["r"] = T(c.RemoteUpdatedUtc), ["kept"] = c.Kept
                }).ToList(),
                ["synced"] = LastSyncedUtc.HasValue ? T(LastSyncedUtc.Value) : null
            };
            return MiniJson.Serialize(obj);
        }

        public static SyncState FromJson(string json)
        {
            var s = new SyncState();
            if (string.IsNullOrEmpty(json)) return s;
            DateTime D(object o) => DateTime.Parse((string)o, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind);
            var obj = (Dictionary<string, object>)MiniJson.Parse(json);
            foreach (Dictionary<string, object> r in (List<object>)obj["records"])
            {
                var rs = new RecordState
                {
                    Table = (string)r["t"], ClientId = (string)r["c"], Hash = r["h"] as string, FieldsJson = r["f"] as string,
                    UpdatedAtUtc = D(r["u"]), Pending = (bool)r["p"], Deleted = (bool)r["d"]
                };
                s.Records[rs.Table + ":" + rs.ClientId] = rs;
            }
            foreach (var kv in (Dictionary<string, object>)obj["pulled"]) s.LastPulledUtc[kv.Key] = D(kv.Value);
            foreach (Dictionary<string, object> c in (List<object>)obj["conflicts"])
                s.Conflicts.Add(new ConflictEntry { Key = (string)c["k"], AtUtc = D(c["a"]), LocalUpdatedUtc = D(c["l"]), RemoteUpdatedUtc = D(c["r"]), Kept = (string)c["kept"] });
            if (obj["synced"] is string synced) s.LastSyncedUtc = D(synced);
            return s;
        }
    }

    public sealed class MergeResult
    {
        /// <summary>Remote versions to write into local data (upserts and deletions).</summary>
        public readonly List<RemoteRecord> ApplyLocally = new List<RemoteRecord>();
        public int ConflictsResolved;
    }

    /// <summary>Pure merge rules (no I/O), unit-tested.</summary>
    public static class SyncMerge
    {
        /// <summary>
        /// Outbox: compares current local records with what was last known. New or changed records and
        /// records that disappeared (deleted locally) become pending with <paramref name="nowUtc"/> as their change time.
        /// </summary>
        public static void TrackLocalChanges(SyncState state, IReadOnlyCollection<LocalRecord> current, DateTime nowUtc)
        {
            var seen = new HashSet<string>();
            foreach (var rec in current)
            {
                seen.Add(rec.Key);
                string hash = rec.Hash();
                if (state.Records.TryGetValue(rec.Key, out var known) && known.Hash == hash && !known.Deleted) continue;
                state.Records[rec.Key] = new RecordState
                {
                    Table = rec.Table, ClientId = rec.ClientId, Hash = hash, FieldsJson = MiniJson.Serialize(rec.Fields),
                    UpdatedAtUtc = nowUtc, Pending = true, Deleted = false
                };
            }
            foreach (var known in state.Records.Values)
            {
                if (known.Deleted || seen.Contains(known.Table + ":" + known.ClientId)) continue;
                known.Deleted = true;
                known.Pending = true;
                known.UpdatedAtUtc = nowUtc;
            }
        }

        /// <summary>Last write wins per record. A pending local change older than the server's version loses (logged).</summary>
        public static MergeResult Merge(SyncState state, IEnumerable<RemoteRecord> remote, DateTime nowUtc)
        {
            var result = new MergeResult();
            foreach (var r in remote)
            {
                state.Records.TryGetValue(r.Key, out var local);
                if (local != null && local.Pending)
                {
                    bool remoteWins = r.UpdatedAtUtc > local.UpdatedAtUtc;
                    state.Conflicts.Add(new ConflictEntry
                    {
                        Key = r.Key, AtUtc = nowUtc, LocalUpdatedUtc = local.UpdatedAtUtc, RemoteUpdatedUtc = r.UpdatedAtUtc,
                        Kept = remoteWins ? "remote" : "local"
                    });
                    if (state.Conflicts.Count > SyncState.MaxConflicts) state.Conflicts.RemoveAt(0);
                    result.ConflictsResolved++;
                    if (!remoteWins) continue; // local stays in the outbox and will overwrite the server
                }
                else if (local != null && r.UpdatedAtUtc <= local.UpdatedAtUtc) continue; // already have this (or newer)

                result.ApplyLocally.Add(r);
                state.Records[r.Key] = new RecordState
                {
                    Table = r.Table, ClientId = r.ClientId, Hash = null, FieldsJson = MiniJson.Serialize(r.Fields),
                    UpdatedAtUtc = r.UpdatedAtUtc, Pending = false, Deleted = r.Deleted
                };
            }
            return result;
        }
    }

    /// <summary>App side of a sync: turns local data into records and applies remote changes.</summary>
    public interface ISyncAdapter
    {
        IReadOnlyList<string> Tables { get; }
        List<LocalRecord> CollectLocal();
        void ApplyRemote(IReadOnlyList<RemoteRecord> records);
    }

    public sealed class SyncReport
    {
        public bool Ok;
        public string Error;
        public int Pulled, Pushed, Conflicts;
    }

    /// <summary>Pull → merge → apply → push, per table. Safe to re-run; nothing is lost when offline (the outbox stays).</summary>
    public static class SyncEngine
    {
        public static IEnumerator Run(ICloudBackend backend, ISyncAdapter adapter, SyncState state, Func<DateTime> utcNow, Action<SyncReport> done)
        {
            var report = new SyncReport();
            if (!backend.IsConfigured || backend.Session == null)
            {
                report.Error = backend.IsConfigured ? "signed_out" : "not_configured";
                done(report);
                yield break;
            }

            SyncMerge.TrackLocalChanges(state, adapter.CollectLocal(), utcNow());

            foreach (var table in adapter.Tables)
            {
                state.LastPulledUtc.TryGetValue(table, out var since);
                CloudResult pullResult = null;
                List<RemoteRecord> remote = null;
                yield return backend.Pull(table, since, (r, rows) => { pullResult = r; remote = rows; });
                if (!pullResult.Ok) { report.Error = pullResult.Error; done(report); yield break; }
                var merge = SyncMerge.Merge(state, remote, utcNow());
                report.Pulled += merge.ApplyLocally.Count;
                report.Conflicts += merge.ConflictsResolved;
                if (merge.ApplyLocally.Count > 0) adapter.ApplyRemote(merge.ApplyLocally);
                if (remote.Count > 0) state.LastPulledUtc[table] = remote.Max(x => x.UpdatedAtUtc);
            }

            // Local data changed by the applied remote rows: record the new hashes without queuing them.
            foreach (var rec in adapter.CollectLocal())
                if (state.Records.TryGetValue(rec.Key, out var known) && !known.Pending && known.Hash == null)
                {
                    known.Hash = rec.Hash();
                    known.FieldsJson = MiniJson.Serialize(rec.Fields);
                }

            foreach (var table in adapter.Tables)
            {
                var pending = state.Records.Values.Where(r => r.Pending && r.Table == table).ToList();
                if (pending.Count == 0) continue;
                var batch = pending.Select(p => new RemoteRecord
                {
                    Table = p.Table, ClientId = p.ClientId, Deleted = p.Deleted, UpdatedAtUtc = p.UpdatedAtUtc,
                    Fields = string.IsNullOrEmpty(p.FieldsJson) ? new Dictionary<string, object>() : (Dictionary<string, object>)MiniJson.Parse(p.FieldsJson)
                }).ToList();
                CloudResult pushResult = null;
                List<RemoteRecord> stored = null;
                yield return backend.Push(table, batch, (r, rows) => { pushResult = r; stored = rows; });
                if (!pushResult.Ok) { report.Error = pushResult.Error; done(report); yield break; }
                foreach (var s in stored)
                    if (state.Records.TryGetValue(s.Key, out var known))
                    {
                        known.Pending = false;
                        known.UpdatedAtUtc = s.UpdatedAtUtc; // server time from now on
                    }
                report.Pushed += stored.Count;
            }

            state.LastSyncedUtc = utcNow();
            report.Ok = true;
            done(report);
        }
    }
}
