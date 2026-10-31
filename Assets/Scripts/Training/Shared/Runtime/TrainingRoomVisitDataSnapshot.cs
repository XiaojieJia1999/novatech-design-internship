using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEngine;

/// <summary>Immutable, room-scoped entry records. Does not select slots or touch runtime state.</summary>
public sealed class TrainingRoomVisitDataSnapshot
{
    private readonly List<IRecord> records = new List<IRecord>();
    private IRecord sessionRecord;

    public static TrainingRoomVisitDataSnapshot Capture(string directory, string roomKey,
        string sessionFileName, string resultFileName)
    {
        if (string.IsNullOrWhiteSpace(roomKey)) throw new ArgumentException("A room key is required.");
        var snapshot = new TrainingRoomVisitDataSnapshot();
        if (roomKey.StartsWith("concept:", StringComparison.Ordinal))
        {
            string id = ConceptRoomResultsPersistence.NormalizeRoomId(roomKey.Substring(8));
            if (string.IsNullOrWhiteSpace(id)) throw new ArgumentException("A concept room is required.");
            snapshot.sessionRecord = new Record<ConceptRoomSessionsSnapshot, ConceptRoomSessionEntry>(
                SafePath(directory, sessionFileName), id, s => s.rooms, e => ConceptRoomResultsPersistence.NormalizeRoomId(e.roomId),
                s => s.lastUpdatedRoomId, (s, v) => s.lastUpdatedRoomId = v,
                s => s.schemaVersion > 0 && s.schemaVersion <= ConceptRoomSessionPersistence.CurrentSchemaVersion);
            snapshot.records.Add(new Record<ConceptRoomResultsSnapshot, ConceptRoomResultEntry>(
                SafePath(directory, resultFileName), id, s => s.rooms, e => ConceptRoomResultsPersistence.NormalizeRoomId(e.roomId),
                s => s.latestRoomId, (s, v) => s.latestRoomId = v));
        }
        else if (roomKey.StartsWith("product:", StringComparison.Ordinal))
        {
            string id = roomKey.Substring(8);
            if (string.IsNullOrWhiteSpace(id)) throw new ArgumentException("A product level is required.");
            snapshot.sessionRecord = new Record<ProductDesignRoomSessionsSnapshot, ProductDesignRoomSessionEntry>(
                SafePath(directory, sessionFileName), id, s => s.levels, e => e.levelId,
                s => s.lastUpdatedLevelId, (s, v) => s.lastUpdatedLevelId = v,
                s => s.schemaVersion > 0 && s.schemaVersion <= ProductDesignRoomSessionPersistence.CurrentSchemaVersion);
            snapshot.records.Add(new Record<ProductDesignResultsSnapshot, ProductDesignLevelResultEntry>(
                SafePath(directory, resultFileName), id, s => s.levels, e => e.levelId,
                s => s.latestLevelId, (s, v) => s.latestLevelId = v));
        }
        else throw new ArgumentException("Unsupported room key: " + roomKey);

        snapshot.records.Add(snapshot.sessionRecord);
        snapshot.records.Add(new Record<TrainingReviewSnapshot, TrainingReviewRoomRecord>(
            SafePath(directory, TrainingReviewPersistence.FileName), roomKey, s => s.rooms, e => e.key,
            valid: s => s.schemaVersion == 1 && s.rooms.TrueForAll(r => r != null && r.results != null)));
        return snapshot;
    }

    // Called once after initialization has committed the original run/step and frozen question pack.
    public void RefreshSessionBaseline()
    {
        sessionRecord.Capture();
        if (!sessionRecord.HasEntry)
            throw new InvalidDataException("The initial room checkpoint was not saved; reset remains unavailable.");
    }

    public Dictionary<string, string> BuildRestoreFiles()
    {
        var result = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        foreach (IRecord record in records) result.Add(record.Path, record.BuildRestore());
        return result;
    }

    private static string SafePath(string directory, string fileName)
    {
        if (string.IsNullOrWhiteSpace(directory) || string.IsNullOrWhiteSpace(fileName)
            || Path.IsPathRooted(fileName) || fileName != Path.GetFileName(fileName)
            || fileName.IndexOfAny(new[] { '/', '\\' }) >= 0 || !fileName.EndsWith(".json", StringComparison.OrdinalIgnoreCase))
            throw new ArgumentException("Visit records must be JSON files directly inside the active slot.");
        return Path.Combine(Path.GetFullPath(directory), fileName);
    }

    private interface IRecord
    {
        string Path { get; }
        bool HasEntry { get; }
        void Capture();
        string BuildRestore();
    }

    private sealed class Record<TSnapshot, TEntry> : IRecord
        where TSnapshot : class, new() where TEntry : class
    {
        public string Path { get; }
        public bool HasEntry => entryJson != null;
        private readonly string key;
        private readonly Func<TSnapshot, List<TEntry>> entries;
        private readonly Func<TEntry, string> entryKey;
        private readonly Func<TSnapshot, string> pointer;
        private readonly Action<TSnapshot, string> setPointer;
        private readonly Func<TSnapshot, bool> valid;
        private string baselineJson;
        private string entryJson;
        private string baselinePointer;
        private int entryIndex;

        public Record(string path, string key, Func<TSnapshot, List<TEntry>> entries,
            Func<TEntry, string> entryKey, Func<TSnapshot, string> pointer = null,
            Action<TSnapshot, string> setPointer = null, Func<TSnapshot, bool> valid = null)
        {
            Path = path; this.key = key; this.entries = entries; this.entryKey = entryKey;
            this.pointer = pointer; this.setPointer = setPointer; this.valid = valid;
            Capture();
        }

        public void Capture()
        {
            baselineJson = File.Exists(Path) ? File.ReadAllText(Path) : null;
            TSnapshot source = Parse(baselineJson);
            entryIndex = entries(source).FindIndex(e => Matches(entryKey(e)));
            entryJson = entryIndex < 0 ? null : JsonUtility.ToJson(entries(source)[entryIndex]);
            baselinePointer = pointer?.Invoke(source);
        }

        public string BuildRestore()
        {
            TSnapshot current = Parse(File.Exists(Path) ? File.ReadAllText(Path) : null);
            List<TEntry> list = entries(current);
            int currentIndex = list.FindIndex(e => Matches(entryKey(e)));
            list.RemoveAll(e => Matches(entryKey(e)));
            if (entryJson != null)
                list.Insert(Math.Min(Math.Max(0, currentIndex >= 0 ? currentIndex : entryIndex), list.Count),
                    JsonUtility.FromJson<TEntry>(entryJson));
            if (pointer != null && (Matches(pointer(current)) || string.IsNullOrEmpty(pointer(current))))
                setPointer(current, baselinePointer);
            return baselineJson == null && list.Count == 0 ? null : JsonUtility.ToJson(current, true);
        }

        private bool Matches(string candidate) => string.Equals(candidate, key, StringComparison.OrdinalIgnoreCase);

        private TSnapshot Parse(string json)
        {
            if (json != null && (!json.TrimStart().StartsWith("{", StringComparison.Ordinal)
                || !json.TrimEnd().EndsWith("}", StringComparison.Ordinal)))
                throw new InvalidDataException("Invalid visit record: " + Path);
            TSnapshot value = json == null ? new TSnapshot() : JsonUtility.FromJson<TSnapshot>(json);
            if (value == null || entries(value) == null || (valid != null && !valid(value))
                || entries(value).Exists(e => e == null || string.IsNullOrWhiteSpace(entryKey(e))))
                throw new InvalidDataException("Unsupported or invalid visit record: " + Path);
            return value;
        }
    }

    /// <summary>Stage every write first; roll back committed files if any replacement fails.</summary>
    public static void WriteTransaction(Dictionary<string, string> replacements)
    {
        var originals = new Dictionary<string, byte[]>();
        var staged = new Dictionary<string, string>();
        var committed = new List<string>();
        try
        {
            foreach (KeyValuePair<string, string> pair in replacements)
            {
                originals.Add(pair.Key, File.Exists(pair.Key) ? File.ReadAllBytes(pair.Key) : null);
                if (pair.Value == null) continue;
                string temp = pair.Key + ".visit-reset-" + Guid.NewGuid().ToString("N") + ".tmp";
                staged.Add(pair.Key, temp);
                byte[] bytes = Encoding.UTF8.GetBytes(pair.Value);
                using (var stream = new FileStream(temp, FileMode.CreateNew, FileAccess.Write, FileShare.None))
                { stream.Write(bytes, 0, bytes.Length); stream.Flush(true); }
            }
            foreach (KeyValuePair<string, string> pair in replacements)
            {
                if (pair.Value == null) File.Delete(pair.Key);
                else if (File.Exists(pair.Key)) File.Replace(staged[pair.Key], pair.Key, null);
                else File.Move(staged[pair.Key], pair.Key);
                committed.Add(pair.Key);
            }
        }
        catch (Exception failure)
        {
            var failures = new List<Exception> { failure };
            for (int i = committed.Count - 1; i >= 0; --i)
            {
                string path = committed[i];
                try
                {
                    if (originals[path] == null) File.Delete(path);
                    else File.WriteAllBytes(path, originals[path]);
                }
                catch (Exception rollbackFailure) { failures.Add(rollbackFailure); }
            }
            throw new AggregateException("Room reset could not commit its save records.", failures);
        }
        finally
        {
            foreach (string path in staged.Values)
                try { if (File.Exists(path)) File.Delete(path); } catch (IOException) { }
        }
    }
}
