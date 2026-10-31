using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using UnityEngine;

public enum DialogueHistoryLoadStatus
{
    Missing,
    Loaded,
    RecoveredBackup,
    Corrupt
}

public static class DialogueHistoryPersistence
{
    public const string FileName = "dialogue_history.json";

    public static bool SaveForActiveSlot(IEnumerable<string> entries, bool createSlotIfMissing = true)
    {
        if (!SaveSlotManager.HasActiveSlot)
        {
            if (!createSlotIfMissing)
                return false;

            SaveSlotManager.EnsureActiveSlot();
        }

        return SaveForSlot(SaveSlotManager.ActiveSlotId, entries);
    }

    // Keep the previous string API for callers that import/export a formatted transcript.
    public static bool SaveForSlot(string slotId, IEnumerable<string> entries)
    {
        var records = new List<DialogueHistoryEntry>();
        if (entries != null)
            foreach (string entry in entries)
                if (!string.IsNullOrWhiteSpace(entry))
                    records.Add(DialogueHistoryEntry.FromLegacy(entry));
        return SaveEntriesForSlot(slotId, records);
    }

    public static bool SaveEntriesForSlot(string slotId, IEnumerable<DialogueHistoryEntry> entries)
    {
        if (!IsValidSlotId(slotId))
            return false;

        return SaveEntriesAtPath(SaveSlotManager.GetSlotPath(slotId.Trim()), slotId.Trim(), entries);
    }

    // Explicit path seam for isolated editor validation; production callers always use slot IDs.
    internal static bool SaveEntriesAtPath(string slotPath, string slotId, IEnumerable<DialogueHistoryEntry> entries)
    {
        if (!IsValidSlotId(slotId) || string.IsNullOrWhiteSpace(slotPath))
            return false;

        slotId = slotId.Trim();
        string temporaryPath = null;
        try
        {
            string path = Path.Combine(slotPath, FileName);
            string backupPath = path + ".bak";
            bool hasCurrent = File.Exists(path);
            bool currentIsValid = hasCurrent && TryReadFile(path, slotId, out _, out _);
            if ((hasCurrent || File.Exists(backupPath)) && !currentIsValid
                && !TryReadFile(backupPath, slotId, out _, out _))
            {
                Debug.LogWarning($"DialogueHistoryPersistence: Refused to overwrite unreadable history for slot '{slotId}'. The original and backup files were preserved.");
                return false;
            }

            var data = new DialogueHistorySaveData
            {
                slotId = slotId,
                // Diagnostic save metadata only. The timeline uses each record's storyDay.
                savedAtUtc = DateTime.UtcNow.ToString("o", CultureInfo.InvariantCulture),
                records = CopyRecords(entries)
            };
            Directory.CreateDirectory(slotPath);
            temporaryPath = path + "." + Guid.NewGuid().ToString("N") + ".tmp";
            using (var stream = new FileStream(temporaryPath, FileMode.CreateNew, FileAccess.Write, FileShare.None))
            {
                using (var writer = new StreamWriter(stream, new UTF8Encoding(false), 4096, true))
                {
                    writer.Write(JsonUtility.ToJson(data, true));
                    writer.Flush();
                }
                stream.Flush(true);
            }

            if (hasCurrent)
            {
                // Do not rotate a damaged primary over the last readable backup.
                // ACL/metadata merging may be restricted even when the save directory is writable.
                File.Replace(temporaryPath, path, currentIsValid ? backupPath : null, true);
            }
            else
            {
                File.Move(temporaryPath, path);
            }
            return true;
        }
        catch (Exception ex)
        {
            Debug.LogWarning($"DialogueHistoryPersistence: Failed to save dialogue history for slot '{slotId}': {ex.Message}");
            return false;
        }
        finally
        {
            if (temporaryPath != null && File.Exists(temporaryPath))
            {
                try { File.Delete(temporaryPath); }
                catch (Exception ex) { Debug.LogWarning($"DialogueHistoryPersistence: Could not remove temporary history file: {ex.Message}"); }
            }
        }
    }

    public static bool TryLoad(string slotId, out List<string> entries)
    {
        entries = new List<string>();
        if (!TryLoadEntries(slotId, out List<DialogueHistoryEntry> records))
            return false;
        foreach (DialogueHistoryEntry record in records)
            entries.Add(record.ToRichText());
        return true;
    }

    public static bool TryLoadEntries(string slotId, out List<DialogueHistoryEntry> entries)
    {
        DialogueHistoryLoadStatus status = LoadEntries(slotId, out entries);
        return status == DialogueHistoryLoadStatus.Loaded || status == DialogueHistoryLoadStatus.RecoveredBackup;
    }

    public static DialogueHistoryLoadStatus LoadEntries(string slotId, out List<DialogueHistoryEntry> entries)
    {
        entries = new List<DialogueHistoryEntry>();
        if (!IsValidSlotId(slotId))
            return string.IsNullOrWhiteSpace(slotId) ? DialogueHistoryLoadStatus.Missing : DialogueHistoryLoadStatus.Corrupt;

        return LoadEntriesAtPath(SaveSlotManager.GetSlotPath(slotId.Trim()), slotId.Trim(), out entries);
    }

    internal static DialogueHistoryLoadStatus LoadEntriesAtPath(string slotPath, string slotId, out List<DialogueHistoryEntry> entries)
    {
        entries = new List<DialogueHistoryEntry>();
        if (!IsValidSlotId(slotId) || string.IsNullOrWhiteSpace(slotPath))
            return DialogueHistoryLoadStatus.Corrupt;

        slotId = slotId.Trim();
        string path = Path.Combine(slotPath, FileName);
        string backupPath = path + ".bak";
        if (!File.Exists(path) && !File.Exists(backupPath))
            return DialogueHistoryLoadStatus.Missing;
        if (TryReadFile(path, slotId, out entries, out string error))
            return DialogueHistoryLoadStatus.Loaded;
        if (TryReadFile(backupPath, slotId, out entries, out _))
        {
            Debug.LogWarning($"DialogueHistoryPersistence: Recovered history for slot '{slotId}' from its backup. Primary file: {error}");
            return DialogueHistoryLoadStatus.RecoveredBackup;
        }

        entries = new List<DialogueHistoryEntry>();
        Debug.LogWarning($"DialogueHistoryPersistence: History for slot '{slotId}' is unreadable and must not be replaced with an empty history. {error}");
        return DialogueHistoryLoadStatus.Corrupt;
    }

    private static bool TryReadFile(string path, string slotId, out List<DialogueHistoryEntry> entries, out string error)
    {
        entries = new List<DialogueHistoryEntry>();
        error = null;
        if (!File.Exists(path))
        {
            error = "File missing.";
            return false;
        }

        try
        {
            // FromJson can synthesize empty collections for absent fields. Overwrite a
            // sentinel instead so a missing required array cannot masquerade as empty history.
            string missingArrayMarker = Guid.NewGuid().ToString("N");
            var data = new ReadData
            {
                version = -1,
                entries = new List<string> { missingArrayMarker },
                records = new List<DialogueHistoryEntry> { new DialogueHistoryEntry { kind = "__missing_array" } }
            };
            JsonUtility.FromJsonOverwrite(File.ReadAllText(path), data);
            if (data.version < 1 || data.version > 2)
                throw new InvalidDataException("Unsupported or missing dialogue history version.");
            if (!string.IsNullOrWhiteSpace(data.slotId) && !string.Equals(data.slotId, slotId, StringComparison.Ordinal))
                throw new InvalidDataException("Dialogue history belongs to a different save slot.");

            if (data.version == 1)
            {
                if (data.entries == null || (data.entries.Count == 1 && data.entries[0] == missingArrayMarker))
                    throw new InvalidDataException("Legacy history has no entries array.");
                foreach (string entry in data.entries)
                    if (!string.IsNullOrWhiteSpace(entry))
                        entries.Add(DialogueHistoryEntry.FromLegacy(entry));
            }
            else
            {
                if (data.records == null)
                    throw new InvalidDataException("History has no records array.");
                foreach (DialogueHistoryEntry entry in data.records)
                {
                    if (entry == null || !IsKnownKind(entry.kind))
                        throw new InvalidDataException("History contains an invalid record.");
                }
                entries = CopyRecords(data.records);
            }
            return true;
        }
        catch (Exception ex)
        {
            error = ex.Message;
            entries = new List<DialogueHistoryEntry>();
            return false;
        }
    }

    private static List<DialogueHistoryEntry> CopyRecords(IEnumerable<DialogueHistoryEntry> records)
    {
        var copy = new List<DialogueHistoryEntry>();
        if (records == null)
            return copy;
        foreach (DialogueHistoryEntry entry in records)
        {
            if (entry == null)
                throw new InvalidDataException("Cannot save a null history record.");
            DialogueHistoryEntry record = entry.Clone();
            if (string.IsNullOrWhiteSpace(record.id))
                record.id = Guid.NewGuid().ToString("N");
            if (!IsKnownKind(record.kind))
                throw new InvalidDataException("Cannot save a history record of unknown kind.");
            record.storyDay = Math.Max(0, record.storyDay);
            copy.Add(record);
        }
        return copy;
    }

    private static bool IsKnownKind(string kind) => kind == "line" || kind == "options" || kind == "legacy";

    private static bool IsValidSlotId(string slotId)
    {
        if (string.IsNullOrWhiteSpace(slotId))
            return false;
        string value = slotId.Trim();
        return value != "." && value != ".." && value.IndexOfAny(Path.GetInvalidFileNameChars()) < 0
            && value.IndexOf('/') < 0 && value.IndexOf('\\') < 0;
    }

    // Populated with sentinels before FromJsonOverwrite so absent arrays fail validation.
    [Serializable]
    private sealed class ReadData
    {
        public int version;
        public string slotId;
        public List<string> entries;
        public List<DialogueHistoryEntry> records;
    }
}

[Serializable]
public class DialogueHistorySaveData
{
    public int version = 2;
    public string slotId;
    public string savedAtUtc;
    public List<DialogueHistoryEntry> records = new List<DialogueHistoryEntry>();
}
