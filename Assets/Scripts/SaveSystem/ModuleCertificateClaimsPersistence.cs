using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using System.Text.RegularExpressions;
using UnityEngine;

/// <summary>Optional HR collection records, independent of scores, badges and internship progression.</summary>
public static class ModuleCertificateClaimsPersistence
{
    public const string FileName = "module_certificate_claims.json";
    private const int SchemaVersion = 1;

    [Serializable]
    private sealed class Claim
    {
        public string moduleId;
        public string claimedAtUtc;
    }

    [Serializable]
    private sealed class Snapshot
    {
        // Leave fields uninitialized so incomplete existing JSON cannot become a valid empty record.
        public int schemaVersion;
        public List<Claim> claims;
    }

    public static bool TryGetClaimed(string moduleId, out bool claimed, out string error)
    {
        claimed = false;
        if (!TryResolveActivePath(null, out string path, out error)) return false;
        return TryGetClaimedAtPath(path, moduleId, out claimed, out error);
    }

    public static bool TryClaim(string moduleId, string expectedSlotId, out string error)
    {
        int badgeNumber = GetBadgeNumber(moduleId);
        if (badgeNumber == 0)
        {
            error = "Unknown concept-module certificate.";
            return false;
        }
        if (string.IsNullOrWhiteSpace(expectedSlotId))
        {
            error = "Select a save before collecting a certificate.";
            return false;
        }
        if (!TryResolveActivePath(expectedSlotId, out string path, out error)) return false;

        try
        {
            bool eligible = LearningPrerequisiteGuard.HasBadgeOrLocalResult(badgeNumber);
            // Recheck after eligibility lookup, and again immediately before committing the file.
            if (!TryResolveActivePath(expectedSlotId, out string currentPath, out error)) return false;
            if (!string.Equals(path, currentPath, StringComparison.Ordinal))
            {
                error = "The save changed while the certificate was open. Please open it again.";
                return false;
            }
            return TryClaimAtPath(path, moduleId, eligible, out error,
                () => IsExpectedSlotActive(expectedSlotId));
        }
        catch (Exception ex)
        {
            error = "Could not collect the certificate: " + ex.Message;
            return false;
        }
    }

    internal static bool TryGetClaimedAtPath(string path, string moduleId, out bool claimed, out string error)
    {
        claimed = false;
        error = null;
        try
        {
            RequireModule(moduleId);
            Snapshot snapshot = Read(path);
            claimed = snapshot.claims.Exists(item => item.moduleId == moduleId);
            return true;
        }
        catch (Exception ex)
        {
            error = "Could not read certificate collections: " + ex.Message;
            return false;
        }
    }

    internal static bool TryClaimAtPath(string path, string moduleId, bool eligible, out string error,
        Func<bool> canCommit = null)
    {
        error = null;
        try
        {
            RequireModule(moduleId);
            if (!eligible)
                throw new InvalidOperationException("Marry must sign off this module before its certificate can be collected.");

            Snapshot snapshot = Read(path);
            if (canCommit != null && !canCommit())
                throw new InvalidOperationException("The save changed while the certificate was open. Please open it again.");
            if (snapshot.claims.Exists(item => item.moduleId == moduleId)) return true;

            snapshot.claims.Add(new Claim
            {
                moduleId = moduleId,
                claimedAtUtc = DateTime.UtcNow.ToString("o", CultureInfo.InvariantCulture)
            });
            WriteAtomic(path, JsonUtility.ToJson(snapshot, true));
            return true;
        }
        catch (Exception ex)
        {
            error = "Could not collect the certificate: " + ex.Message;
            return false;
        }
    }

    private static bool TryResolveActivePath(string expectedSlotId, out string path, out string error)
    {
        path = null;
        error = null;
        try
        {
            string slotId = SaveSlotManager.ActiveSlotId;
            if (string.IsNullOrWhiteSpace(slotId) || !SaveSlotManager.SlotExists(slotId))
                throw new InvalidOperationException("Select a save before collecting a certificate.");
            if (expectedSlotId != null && !string.Equals(slotId, expectedSlotId, StringComparison.Ordinal))
                throw new InvalidOperationException("The save changed while the certificate was open. Please open it again.");

            // GetActiveSlotFilePath would create/select a slot; this read-only resolver deliberately avoids it.
            path = SaveSlotManager.GetSlotFilePath(slotId, FileName);
            return true;
        }
        catch (Exception ex)
        {
            error = ex.Message;
            return false;
        }
    }

    private static bool IsExpectedSlotActive(string expectedSlotId)
    {
        return string.Equals(SaveSlotManager.ActiveSlotId, expectedSlotId, StringComparison.Ordinal)
            && SaveSlotManager.SlotExists(expectedSlotId);
    }

    private static Snapshot Read(string path)
    {
        if (string.IsNullOrWhiteSpace(path)) throw new InvalidDataException("Missing certificate record path.");
        if (!File.Exists(path)) return new Snapshot { schemaVersion = SchemaVersion, claims = new List<Claim>() };

        string json = File.ReadAllText(path);
        // JsonUtility may turn an explicit null list into an empty list. Reject that and missing lists first.
        if (!Regex.IsMatch(json, "\"claims\"\\s*:\\s*\\["))
            throw new InvalidDataException("Missing certificate collection list. The existing file was preserved.");
        Snapshot snapshot = JsonUtility.FromJson<Snapshot>(json);
        if (snapshot == null || snapshot.schemaVersion != SchemaVersion || snapshot.claims == null)
            throw new InvalidDataException("Unsupported or invalid certificate collection record. The existing file was preserved.");

        var seen = new HashSet<string>(StringComparer.Ordinal);
        foreach (Claim claim in snapshot.claims)
        {
            if (claim == null || GetBadgeNumber(claim.moduleId) == 0 || !seen.Add(claim.moduleId)
                || !DateTimeOffset.TryParse(claim.claimedAtUtc, CultureInfo.InvariantCulture,
                    DateTimeStyles.None, out DateTimeOffset timestamp) || timestamp.Offset != TimeSpan.Zero)
                throw new InvalidDataException("Invalid certificate collection entry. The existing file was preserved.");
        }
        return snapshot;
    }

    private static void WriteAtomic(string path, string json)
    {
        string directory = Path.GetDirectoryName(path);
        if (string.IsNullOrWhiteSpace(directory) || !Directory.Exists(directory))
            throw new DirectoryNotFoundException("The selected save folder is no longer available.");

        string temporary = path + ".tmp";
        try
        {
            byte[] bytes = Encoding.UTF8.GetBytes(json);
            using (var stream = new FileStream(temporary, FileMode.Create, FileAccess.Write, FileShare.None))
            {
                stream.Write(bytes, 0, bytes.Length);
                stream.Flush(true);
            }
            if (File.Exists(path)) File.Replace(temporary, path, path + ".bak");
            else File.Move(temporary, path);
        }
        finally
        {
            if (File.Exists(temporary)) File.Delete(temporary);
        }
    }

    private static void RequireModule(string moduleId)
    {
        if (GetBadgeNumber(moduleId) == 0) throw new InvalidDataException("Unknown concept-module certificate.");
    }

    public static int GetBadgeNumber(string moduleId)
    {
        switch (moduleId)
        {
            case "mechatronics": return 2;
            case "iot": return 3;
            case "cps": return 4;
            case "big_data": return 5;
            default: return 0;
        }
    }
}
