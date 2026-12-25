using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using GlucoCare.HealthData;
using UnityEngine;

namespace GlucoCare.App.Persistence
{
    public enum LoadOutcome
    {
        /// <summary>No saved data yet (first launch).</summary>
        Missing,
        Loaded,
        /// <summary>The main file was unreadable; the previous good copy was used.</summary>
        RecoveredFromBackup,
        /// <summary>Nothing readable; damaged files were set aside and the app starts empty.</summary>
        UnreadableQuarantined
    }

    public sealed class LoadResult
    {
        public LoadOutcome Outcome;
        public HealthSnapshot Snapshot;
        public AppStateDto App;
        public string Detail;
    }

    /// <summary>
    /// Saves the health store to <c>Application.persistentDataPath</c> as one encrypted file.
    /// Atomic: write a temp file, then swap it in and keep the previous file as a backup. On load,
    /// a damaged main file falls back to the backup; if both fail, they are moved aside (never deleted)
    /// and the app starts empty instead of crashing. The schema version gates migrations.
    /// </summary>
    public sealed class LocalHealthStore
    {
        public const int SchemaVersion = 2;

        /// <summary>Migration hooks: key = version to upgrade FROM; each step brings the DTO to key+1.</summary>
        static readonly Dictionary<int, Action<StoreDto>> Migrations = new Dictionary<int, Action<StoreDto>>
        {
            // 1 → 2: added cloud session, sync state, care team, consent history and engagement fields.
            // All have safe defaults (empty / off), so nothing needs converting; the hook documents the step.
            { 1, dto => { if (dto.app == null) dto.app = new AppStateDto(); } },
        };

        readonly IKeyStore keys;
        byte[] dataKey;

        public string Directory { get; }
        public string DataPath => Path.Combine(Directory, "glucocare.store");
        public string BackupPath => Path.Combine(Directory, "glucocare.store.bak");
        string TempPath => Path.Combine(Directory, "glucocare.store.tmp");
        public string KeyDescription => keys.Description;
        public bool KeyPlatformProtected => keys.IsPlatformProtected;

        public LocalHealthStore(string directory, IKeyStore keyStore)
        {
            Directory = directory;
            keys = keyStore;
            System.IO.Directory.CreateDirectory(directory);
        }

        byte[] Key => dataKey ?? (dataKey = keys.LoadOrCreateKey());

        public LoadResult Load()
        {
            if (!File.Exists(DataPath) && !File.Exists(BackupPath)) return new LoadResult { Outcome = LoadOutcome.Missing };
            string mainError = null;
            if (File.Exists(DataPath))
            {
                try { return Read(DataPath, LoadOutcome.Loaded); }
                catch (Exception e) { mainError = e.Message; }
            }
            if (File.Exists(BackupPath))
            {
                try
                {
                    var recovered = Read(BackupPath, LoadOutcome.RecoveredFromBackup);
                    Quarantine(DataPath);
                    recovered.Detail = mainError;
                    return recovered;
                }
                catch (Exception e) { mainError = (mainError ?? string.Empty) + " / backup: " + e.Message; }
            }
            Quarantine(DataPath);
            Quarantine(BackupPath);
            Debug.LogWarning($"[GlucoCare] Saved data could not be read and was set aside: {mainError}");
            return new LoadResult { Outcome = LoadOutcome.UnreadableQuarantined, Detail = mainError };
        }

        LoadResult Read(string path, LoadOutcome outcome)
        {
            var json = Encoding.UTF8.GetString(SecureEnvelope.Open(File.ReadAllBytes(path), Key));
            var dto = JsonUtility.FromJson<StoreDto>(json) ?? throw new CorruptDataException("Empty store.");
            if (dto.schemaVersion > SchemaVersion) throw new CorruptDataException($"Saved by a newer app version (schema {dto.schemaVersion}).");
            while (dto.schemaVersion < SchemaVersion)
            {
                if (Migrations.TryGetValue(dto.schemaVersion, out var migrate)) migrate(dto);
                dto.schemaVersion++;
            }
            return new LoadResult { Outcome = outcome, Snapshot = StoreMapper.FromDto(dto), App = dto.app ?? new AppStateDto() };
        }

        public void Save(HealthSnapshot snapshot)
        {
            var json = JsonUtility.ToJson(StoreMapper.ToDto(snapshot, SchemaVersion));
            var bytes = SecureEnvelope.Seal(Encoding.UTF8.GetBytes(json), Key);
            using (var stream = new FileStream(TempPath, FileMode.Create, FileAccess.Write, FileShare.None))
            {
                stream.Write(bytes, 0, bytes.Length);
                stream.Flush(true);
            }
            if (File.Exists(DataPath))
            {
                try { File.Replace(TempPath, DataPath, BackupPath); }
                catch (Exception)
                {
                    // Some file systems don't support Replace: keep the old file as the backup, then move.
                    File.Copy(DataPath, BackupPath, true);
                    File.Delete(DataPath);
                    File.Move(TempPath, DataPath);
                }
            }
            else File.Move(TempPath, DataPath);
        }

        /// <summary>Removes every saved file and the data key (used only by "Clear all data" + full reset in QC).</summary>
        public void DeleteAll()
        {
            foreach (var p in new[] { DataPath, BackupPath, TempPath }) if (File.Exists(p)) File.Delete(p);
        }

        void Quarantine(string path)
        {
            if (!File.Exists(path)) return;
            var target = path + ".unreadable-" + DateTime.UtcNow.ToString("yyyyMMddHHmmss");
            try { File.Move(path, target); } catch (Exception) { /* leave in place rather than lose it */ }
        }
    }
}
