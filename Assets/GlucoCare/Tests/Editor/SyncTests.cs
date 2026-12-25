using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using GlucoCare.Cloud;
using NUnit.Framework;

namespace GlucoCare.Tests
{
    /// <summary>In-memory server with its own clock: upserts stamp updated_at like the Postgres trigger.</summary>
    sealed class FakeCloudBackend : ICloudBackend
    {
        public readonly Dictionary<string, RemoteRecord> Rows = new Dictionary<string, RemoteRecord>();
        public DateTime ServerNow = new DateTime(2026, 11, 1, 10, 0, 0, DateTimeKind.Utc);
        public bool Offline;
        public int PushCalls;

        public bool IsConfigured => true;
        public CloudSession Session { get; set; } = new CloudSession { UserId = "u1", Email = "a@b.c", AccessToken = "t", ExpiresAtUtc = DateTime.MaxValue };

        public IEnumerator SignIn(string e, string p, Action<CloudResult> done) { done(CloudResult.Success()); yield break; }
        public IEnumerator SignUp(string e, string p, Action<CloudResult> done) { done(CloudResult.Success()); yield break; }
        public IEnumerator SignOut(Action<CloudResult> done) { Session = null; done(CloudResult.Success()); yield break; }
        public IEnumerator EnsureFreshSession(Action<CloudResult> done) { done(CloudResult.Success()); yield break; }

        public IEnumerator Pull(string table, DateTime sinceUtc, Action<CloudResult, List<RemoteRecord>> done)
        {
            if (Offline) { done(CloudResult.Fail("offline"), null); yield break; }
            done(CloudResult.Success(), Rows.Values.Where(r => r.Table == table && r.UpdatedAtUtc > sinceUtc).OrderBy(r => r.UpdatedAtUtc).Select(Copy).ToList());
        }

        public IEnumerator Push(string table, List<RemoteRecord> records, Action<CloudResult, List<RemoteRecord>> done)
        {
            if (Offline) { done(CloudResult.Fail("offline"), null); yield break; }
            PushCalls++;
            var stored = new List<RemoteRecord>();
            foreach (var r in records)
            {
                ServerNow = ServerNow.AddSeconds(1);
                var row = Copy(r);
                row.UpdatedAtUtc = ServerNow;
                Rows[row.Key] = row;
                stored.Add(Copy(row));
            }
            done(CloudResult.Success(), stored);
        }

        /// <summary>Simulates another device writing directly to the server.</summary>
        public void ServerWrite(string table, string id, string value, bool deleted = false)
        {
            ServerNow = ServerNow.AddSeconds(1);
            Rows[table + ":" + id] = new RemoteRecord
            {
                Table = table, ClientId = id, UpdatedAtUtc = ServerNow, Deleted = deleted,
                Fields = new Dictionary<string, object> { ["value"] = value }
            };
        }

        static RemoteRecord Copy(RemoteRecord r) => new RemoteRecord
        {
            Table = r.Table, ClientId = r.ClientId, UpdatedAtUtc = r.UpdatedAtUtc, Deleted = r.Deleted,
            Fields = new Dictionary<string, object>(r.Fields)
        };
    }

    /// <summary>Local store: table "items", value per id.</summary>
    sealed class FakeAdapter : ISyncAdapter
    {
        public readonly Dictionary<string, string> Items = new Dictionary<string, string>();
        public IReadOnlyList<string> Tables { get; } = new[] { "items" };

        public List<LocalRecord> CollectLocal() => Items.Select(kv => new LocalRecord
        {
            Table = "items", ClientId = kv.Key, Fields = new Dictionary<string, object> { ["value"] = kv.Value }
        }).ToList();

        public void ApplyRemote(IReadOnlyList<RemoteRecord> records)
        {
            foreach (var r in records)
            {
                if (r.Deleted) Items.Remove(r.ClientId);
                else Items[r.ClientId] = (string)r.Fields["value"];
            }
        }
    }

    public sealed class SyncTests
    {
        FakeCloudBackend server;
        FakeAdapter device;
        SyncState state;
        DateTime deviceNow;

        [SetUp]
        public void SetUp()
        {
            server = new FakeCloudBackend();
            device = new FakeAdapter();
            state = new SyncState();
            deviceNow = new DateTime(2026, 11, 1, 10, 0, 30, DateTimeKind.Utc);
        }

        SyncReport Sync()
        {
            SyncReport report = null;
            Drive(SyncEngine.Run(server, device, state, () => deviceNow, r => report = r));
            return report;
        }

        static void Drive(IEnumerator e)
        {
            var stack = new Stack<IEnumerator>();
            stack.Push(e);
            while (stack.Count > 0)
            {
                var top = stack.Peek();
                if (!top.MoveNext()) { stack.Pop(); continue; }
                if (top.Current is IEnumerator nested) stack.Push(nested);
            }
        }

        [Test]
        public void NewLocalRecord_IsPushed_AndNotPushedAgain()
        {
            device.Items["r1"] = "112";
            var first = Sync();
            Assert.IsTrue(first.Ok);
            Assert.AreEqual(1, first.Pushed);
            Assert.AreEqual("112", server.Rows["items:r1"].Fields["value"]);

            var second = Sync();
            Assert.IsTrue(second.Ok);
            Assert.AreEqual(0, second.Pushed, "no echo: unchanged records are not pushed again");
            Assert.AreEqual(0, second.Pulled, "own pushed rows are not re-applied");
            Assert.AreEqual(0, state.PendingCount);
        }

        [Test]
        public void RemoteRecord_IsPulledIntoLocal()
        {
            server.ServerWrite("items", "r9", "140");
            var report = Sync();
            Assert.IsTrue(report.Ok);
            Assert.AreEqual("140", device.Items["r9"]);
            Assert.AreEqual(0, Sync().Pushed, "pulled record is not queued back to the server");
        }

        [Test]
        public void Conflict_RemoteNewer_Wins_AndIsLogged()
        {
            device.Items["r1"] = "100";
            Sync();
            deviceNow = deviceNow.AddMinutes(1);
            device.Items["r1"] = "local-edit";           // local change at device time T
            SyncMerge.TrackLocalChanges(state, device.CollectLocal(), deviceNow);
            server.ServerNow = deviceNow.AddMinutes(5);
            server.ServerWrite("items", "r1", "remote-edit");  // later edit on another device
            var report = Sync();
            Assert.IsTrue(report.Ok);
            Assert.AreEqual("remote-edit", device.Items["r1"]);
            Assert.AreEqual("remote-edit", server.Rows["items:r1"].Fields["value"]);
            Assert.AreEqual(1, state.Conflicts.Count);
            Assert.AreEqual("remote", state.Conflicts[0].Kept);
        }

        [Test]
        public void Conflict_LocalNewer_Wins_AndOverwritesServer()
        {
            device.Items["r1"] = "100";
            Sync();
            server.ServerWrite("items", "r1", "remote-edit");   // earlier remote edit
            deviceNow = server.ServerNow.AddMinutes(10);
            device.Items["r1"] = "local-edit";                  // newer local edit
            var report = Sync();
            Assert.IsTrue(report.Ok);
            Assert.AreEqual("local-edit", device.Items["r1"]);
            Assert.AreEqual("local-edit", server.Rows["items:r1"].Fields["value"]);
            Assert.AreEqual("local", state.Conflicts.Single().Kept);
        }

        [Test]
        public void Deletions_PropagateBothWays()
        {
            device.Items["a"] = "1";
            device.Items["b"] = "2";
            Sync();
            device.Items.Remove("a");
            deviceNow = deviceNow.AddMinutes(1);
            Sync();
            Assert.IsTrue(server.Rows["items:a"].Deleted, "local delete is pushed as a tombstone");
            Assert.AreEqual("1", server.Rows["items:a"].Fields["value"], "tombstone keeps last fields (NOT NULL columns)");

            server.ServerNow = deviceNow.AddMinutes(5);
            server.ServerWrite("items", "b", "2", deleted: true);
            Sync();
            Assert.IsFalse(device.Items.ContainsKey("b"), "remote delete removes the local record");
        }

        [Test]
        public void Offline_KeepsOutbox_AndRetries()
        {
            device.Items["r1"] = "112";
            server.Offline = true;
            var failed = Sync();
            Assert.IsFalse(failed.Ok);
            Assert.AreEqual("offline", failed.Error);
            Assert.AreEqual(1, state.PendingCount, "change stays in the outbox");
            Assert.IsNull(state.LastSyncedUtc, "never reported as synced");

            server.Offline = false;
            Assert.IsTrue(Sync().Ok);
            Assert.AreEqual(0, state.PendingCount);
            Assert.IsNotNull(state.LastSyncedUtc);
        }

        [Test]
        public void NotSignedIn_DoesNothing()
        {
            server.Session = null;
            device.Items["r1"] = "112";
            var report = Sync();
            Assert.IsFalse(report.Ok);
            Assert.AreEqual("signed_out", report.Error);
            Assert.AreEqual(0, server.PushCalls);
        }

        [Test]
        public void State_RoundTripsThroughJson()
        {
            device.Items["r1"] = "112";
            Sync();
            server.ServerWrite("items", "r1", "x");
            device.Items["r1"] = "y";
            deviceNow = deviceNow.AddHours(1);
            Sync();
            var copy = SyncState.FromJson(state.ToJson());
            Assert.AreEqual(state.Records.Count, copy.Records.Count);
            Assert.AreEqual(state.Conflicts.Count, copy.Conflicts.Count);
            Assert.AreEqual(state.LastSyncedUtc, copy.LastSyncedUtc);
            Assert.AreEqual(state.LastPulledUtc["items"], copy.LastPulledUtc["items"]);
        }

        [Test]
        public void NullBackend_NeverClaimsSuccess()
        {
            var nb = new NullCloudBackend();
            CloudResult r = null;
            Drive(nb.SignIn("a@b.c", "password1", x => r = x));
            Assert.IsFalse(r.Ok);
            Assert.AreEqual("not_configured", r.Error);
            Assert.IsNull(nb.Session);
        }
    }
}
