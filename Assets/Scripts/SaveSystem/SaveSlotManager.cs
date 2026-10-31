using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using UnityEngine;

public static class SaveSlotManager
{
    public const string SavesFolderName = "Saves";
    public const string GameSaveFileName = "game_save.json";
    public const string MetaFileName = "save_meta.json";

    private const string ActiveSlotIdKey = "GameSave.ActiveSlotId";
    private const string SlotIdPrefix = "slot_";

    private static readonly string[] ProgressFileNames =
    {
        "concept_stats.json",
        ConceptRoomResultsPersistence.DefaultFileName,
        ConceptRoomSessionPersistence.DefaultFileName,
        ProductDesignResultsPersistence.DefaultFileName,
        ProductDesignRoomSessionPersistence.DefaultFileName,
        TrainingReviewPersistence.FileName,
        ModuleCertificateClaimsPersistence.FileName
    };

    private static string activeSlotId;

    public static string SavesRootPath => Path.Combine(Application.persistentDataPath, SavesFolderName);

    public static string ActiveSlotId
    {
        get
        {
            if (string.IsNullOrWhiteSpace(activeSlotId))
                activeSlotId = PlayerPrefs.GetString(ActiveSlotIdKey, string.Empty);

            return activeSlotId;
        }
    }

    public static bool HasActiveSlot => !string.IsNullOrWhiteSpace(ActiveSlotId) && SlotExists(ActiveSlotId);

    public static string EnsureActiveSlot()
    {
        if (HasActiveSlot)
            return ActiveSlotId;

        string latestSlotId = GetLatestSlotId();
        if (!string.IsNullOrWhiteSpace(latestSlotId))
        {
            SetActiveSlot(latestSlotId);
            return latestSlotId;
        }

        if (HasLegacyProgressFiles())
            return CreateSlotFromLegacyProgress();

        return CreateNewSlot("Autosave");
    }

    public static string CreateNewSlot(string displayName = null)
    {
        Directory.CreateDirectory(SavesRootPath);

        string slotId = GenerateSlotId();
        Directory.CreateDirectory(GetSlotPath(slotId));

        string now = DateTime.UtcNow.ToString("o", CultureInfo.InvariantCulture);
        var meta = new SaveSlotMeta
        {
            slotId = slotId,
            displayName = string.IsNullOrWhiteSpace(displayName) ? BuildDefaultDisplayName() : displayName.Trim(),
            createdAtUtc = now,
            savedAtUtc = now,
            sceneName = "GameScene",
            currentTask = "New Internship",
            nextInstruction = "Start a new NovaTech internship.",
            internshipDay = 1
        };

        WriteSlotMeta(meta);
        WriteInitialGameSave(slotId, now);
        SetActiveSlot(slotId);
        return slotId;
    }

    public static void SetActiveSlot(string slotId)
    {
        activeSlotId = string.IsNullOrWhiteSpace(slotId) ? string.Empty : slotId.Trim();

        if (string.IsNullOrWhiteSpace(activeSlotId))
            PlayerPrefs.DeleteKey(ActiveSlotIdKey);
        else
            PlayerPrefs.SetString(ActiveSlotIdKey, activeSlotId);

        PlayerPrefs.Save();
    }

    public static string GetActiveSlotPath()
    {
        return GetSlotPath(EnsureActiveSlot());
    }

    public static string GetActiveSlotFilePath(string fileName)
    {
        string slotPath = GetActiveSlotPath();
        Directory.CreateDirectory(slotPath);
        return Path.Combine(slotPath, fileName);
    }

    public static string GetSlotPath(string slotId)
    {
        return Path.Combine(SavesRootPath, slotId ?? string.Empty);
    }

    public static string GetSlotFilePath(string slotId, string fileName)
    {
        return Path.Combine(GetSlotPath(slotId), fileName);
    }

    public static bool SlotExists(string slotId)
    {
        return !string.IsNullOrWhiteSpace(slotId) && Directory.Exists(GetSlotPath(slotId));
    }

    public static bool DeleteSaveSlot(string slotId)
    {
        string normalizedSlotId = string.IsNullOrWhiteSpace(slotId) ? string.Empty : slotId.Trim();
        if (string.IsNullOrEmpty(normalizedSlotId)
            || !string.Equals(Path.GetFileName(normalizedSlotId), normalizedSlotId, StringComparison.Ordinal))
        {
            Debug.LogWarning($"SaveSlotManager: Refused to delete invalid save slot id '{slotId}'.");
            return false;
        }

        string savesRoot = Path.GetFullPath(SavesRootPath);
        string slotPath = Path.GetFullPath(Path.Combine(savesRoot, normalizedSlotId));
        string savesRootPrefix = savesRoot.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar)
            + Path.DirectorySeparatorChar;

        if (!slotPath.StartsWith(savesRootPrefix, StringComparison.OrdinalIgnoreCase))
        {
            Debug.LogWarning($"SaveSlotManager: Refused to delete a path outside the saves folder: {slotPath}");
            return false;
        }

        if (!Directory.Exists(slotPath))
            return false;

        bool deletedActiveSlot = string.Equals(ActiveSlotId, normalizedSlotId, StringComparison.OrdinalIgnoreCase);
        try
        {
            Directory.Delete(slotPath, true);
        }
        catch (Exception ex)
        {
            Debug.LogError($"SaveSlotManager: Failed to delete save slot '{normalizedSlotId}': {ex.Message}");
            return false;
        }

        if (deletedActiveSlot)
            SetActiveSlot(GetLatestSlotId());

        Debug.Log($"SaveSlotManager: Deleted save slot '{normalizedSlotId}'.");
        return true;
    }

    public static List<SaveSlotMeta> ListSaveSlots()
    {
        var slots = new List<SaveSlotMeta>();
        if (!Directory.Exists(SavesRootPath))
            return slots;

        foreach (string directory in Directory.GetDirectories(SavesRootPath))
        {
            string slotId = Path.GetFileName(directory);
            if (string.IsNullOrWhiteSpace(slotId))
                continue;

            if (TryReadSlotMeta(slotId, out SaveSlotMeta meta))
            {
                slots.Add(meta);
                continue;
            }

            slots.Add(new SaveSlotMeta
            {
                slotId = slotId,
                displayName = slotId,
                sceneName = "GameScene"
            });
        }

        slots.Sort(CompareBySavedTimeDescending);
        return slots;
    }

    public static bool TryGetLatestSlot(out SaveSlotMeta meta)
    {
        List<SaveSlotMeta> slots = ListSaveSlots();
        if (slots.Count > 0)
        {
            meta = slots[0];
            return true;
        }

        if (HasLegacyProgressFiles())
        {
            EnsureActiveSlot();
            slots = ListSaveSlots();
            if (slots.Count > 0)
            {
                meta = slots[0];
                return true;
            }
        }

        meta = null;
        return false;
    }

    public static bool TryReadSlotMeta(string slotId, out SaveSlotMeta meta)
    {
        meta = null;
        string path = GetSlotFilePath(slotId, MetaFileName);
        if (!File.Exists(path))
            return false;

        try
        {
            meta = JsonUtility.FromJson<SaveSlotMeta>(File.ReadAllText(path));
            return meta != null && !string.IsNullOrWhiteSpace(meta.slotId);
        }
        catch (Exception ex)
        {
            Debug.LogWarning($"SaveSlotManager: Failed to read save slot meta at {path}: {ex.Message}");
            return false;
        }
    }

    public static void WriteSlotMeta(SaveSlotMeta meta)
    {
        if (meta == null || string.IsNullOrWhiteSpace(meta.slotId))
            return;

        string slotPath = GetSlotPath(meta.slotId);
        Directory.CreateDirectory(slotPath);
        File.WriteAllText(Path.Combine(slotPath, MetaFileName), JsonUtility.ToJson(meta, true));
    }

    private static string CreateSlotFromLegacyProgress()
    {
        string slotId = CreateNewSlot("Legacy Save");
        string slotPath = GetSlotPath(slotId);

        foreach (string fileName in ProgressFileNames)
        {
            string legacyPath = Path.Combine(Application.persistentDataPath, fileName);
            if (File.Exists(legacyPath))
                File.Copy(legacyPath, Path.Combine(slotPath, fileName), true);
        }

        return slotId;
    }

    private static void WriteInitialGameSave(string slotId, string savedAtUtc)
    {
        var data = new GameSaveData
        {
            slotId = slotId,
            savedAtUtc = savedAtUtc,
            sceneName = "GameScene",
            currentModuleName = "New Internship",
            nextInstruction = "Start a new NovaTech internship."
        };

        File.WriteAllText(
            GetSlotFilePath(slotId, GameSaveFileName),
            JsonUtility.ToJson(data, true));
    }

    public static bool HasLegacyProgressFiles()
    {
        foreach (string fileName in ProgressFileNames)
        {
            if (File.Exists(Path.Combine(Application.persistentDataPath, fileName)))
                return true;
        }

        return false;
    }

    private static string GetLatestSlotId()
    {
        List<SaveSlotMeta> slots = ListSaveSlots();
        return slots.Count == 0 ? string.Empty : slots[0].slotId;
    }

    private static string GenerateSlotId()
    {
        string timestamp = DateTime.UtcNow.ToString("yyyyMMdd_HHmmss_fff", CultureInfo.InvariantCulture);
        string slotId = SlotIdPrefix + timestamp;
        int suffix = 1;

        while (SlotExists(slotId))
        {
            slotId = $"{SlotIdPrefix}{timestamp}_{suffix:00}";
            suffix++;
        }

        return slotId;
    }

    private static string BuildDefaultDisplayName()
    {
        int count = Directory.Exists(SavesRootPath) ? Directory.GetDirectories(SavesRootPath).Length : 0;
        return $"Internship Save {count + 1}";
    }

    private static int CompareBySavedTimeDescending(SaveSlotMeta left, SaveSlotMeta right)
    {
        DateTime leftTime = ParseUtc(left?.savedAtUtc);
        DateTime rightTime = ParseUtc(right?.savedAtUtc);
        return rightTime.CompareTo(leftTime);
    }

    private static DateTime ParseUtc(string value)
    {
        if (DateTime.TryParse(value, CultureInfo.InvariantCulture, DateTimeStyles.AdjustToUniversal, out DateTime parsed))
            return parsed.ToUniversalTime();

        return DateTime.MinValue;
    }
}
