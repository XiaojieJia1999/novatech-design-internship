using System;
using System.IO;
using System.Reflection;
using UnityEditor;

/// <summary>Persistence checks use only unique project Temp paths and never switch the active save.</summary>
public static class ModuleCertificateClaimsValidation
{
    private const BindingFlags InternalStatic = BindingFlags.Static | BindingFlags.NonPublic;
    private static readonly MethodInfo ReadMethod = typeof(ModuleCertificateClaimsPersistence)
        .GetMethod("TryGetClaimedAtPath", InternalStatic);
    private static readonly MethodInfo ClaimMethod = typeof(ModuleCertificateClaimsPersistence)
        .GetMethod("TryClaimAtPath", InternalStatic);

    [MenuItem("Tools/Game-based Learning/Certificates/Validate Module Claim Persistence")]
    public static string Execute()
    {
        if (EditorApplication.isPlaying) throw new InvalidOperationException("Run certificate validation in Edit Mode.");
        string fixtureRoot = Path.GetFullPath(Path.Combine("Temp", "ModuleCertificateClaimsValidation"));
        string root = Path.GetFullPath(Path.Combine(fixtureRoot, Guid.NewGuid().ToString("N")));
        string firstSlot = Path.Combine(root, "slot_a");
        string secondSlot = Path.Combine(root, "slot_b");
        string first = Path.Combine(firstSlot, ModuleCertificateClaimsPersistence.FileName);
        string second = Path.Combine(secondSlot, ModuleCertificateClaimsPersistence.FileName);
        string activeSlotBefore = SaveSlotManager.ActiveSlotId;
        int checks = 0;
        Directory.CreateDirectory(firstSlot);
        Directory.CreateDirectory(secondSlot);
        try
        {
            Require(Read(first, "mechatronics", out bool claimed, out _) && !claimed,
                "An older save without a claim file must remain unclaimed.", ref checks);
            Require(!File.Exists(first), "Reading must not create a file.", ref checks);
            Require(!Claim(first, "mechatronics", false, out _) && !File.Exists(first),
                "Unsigned learning cannot create a claim.", ref checks);
            Require(!Claim(first, "onboarding", true, out _) && !File.Exists(first),
                "Only the four supported concept modules can be claimed.", ref checks);
            Require(!Claim(first, "mechatronics", true, out _, () => false) && !File.Exists(first),
                "A changed slot must abort before committing.", ref checks);

            Require(Claim(first, "mechatronics", true, out _), "A signed module can be collected.", ref checks);
            Require(Read(first, "mechatronics", out claimed, out _) && claimed,
                "The first collection survives a reload.", ref checks);
            string initial = File.ReadAllText(first);
            Require(Claim(first, "mechatronics", true, out _) && File.ReadAllText(first) == initial,
                "Repeated collection is idempotent and keeps the original timestamp.", ref checks);
            Require(!File.Exists(first + ".bak"), "Idempotent collection must not perform another write.", ref checks);
            Require(Read(second, "mechatronics", out claimed, out _) && !claimed && !File.Exists(second),
                "Another slot does not inherit the first slot's collection.", ref checks);

            Require(Claim(first, "iot", true, out _), "A second module can be appended.", ref checks);
            Require(File.ReadAllText(first + ".bak") == initial,
                "Atomic replacement keeps the previous valid file as a backup.", ref checks);
            Require(Read(first, "mechatronics", out claimed, out _) && claimed,
                "Adding another module keeps existing collections.", ref checks);
            Require(Claim(first, "cps", true, out _) && Claim(first, "big_data", true, out _),
                "All four supported modules can be collected independently.", ref checks);
            Require(Claim(second, "iot", true, out _) && Read(second, "mechatronics", out claimed, out _) && !claimed,
                "Writing the second slot does not copy the first slot's claims.", ref checks);
            Require(Read(first, "big_data", out claimed, out _) && claimed,
                "Writing another slot does not change the original slot.", ref checks);
            Require(!File.Exists(first + ".tmp") && !File.Exists(second + ".tmp"),
                "Successful writes leave no temporary files.", ref checks);

            string[] invalidRecords =
            {
                "not json",
                "{\"schemaVersion\":1,\"claims\":[",
                "{}",
                "{\"schemaVersion\":1}",
                "{\"schemaVersion\":1,\"claims\":null}",
                "{\"schemaVersion\":99,\"claims\":[]}",
                "{\"schemaVersion\":1,\"claims\":[null]}",
                "{\"schemaVersion\":1,\"claims\":[{\"moduleId\":\"unknown\",\"claimedAtUtc\":\"2026-01-01T00:00:00Z\"}]}",
                "{\"schemaVersion\":1,\"claims\":[{\"moduleId\":\"iot\",\"claimedAtUtc\":\"not a date\"}]}",
                "{\"schemaVersion\":1,\"claims\":[{\"moduleId\":\"iot\",\"claimedAtUtc\":\"2026-01-01T00:00:00Z\"},{\"moduleId\":\"iot\",\"claimedAtUtc\":\"2026-01-02T00:00:00Z\"}]}"
            };
            string preservedBackup = File.ReadAllText(first + ".bak");
            foreach (string invalid in invalidRecords)
            {
                File.WriteAllText(first, invalid);
                Require(!Read(first, "mechatronics", out claimed, out string readError) && !claimed
                    && !string.IsNullOrWhiteSpace(readError), "Invalid records must not appear as empty records.", ref checks);
                Require(!Claim(first, "mechatronics", true, out string claimError)
                    && !string.IsNullOrWhiteSpace(claimError), "Invalid records must reject new writes.", ref checks);
                Require(File.ReadAllText(first) == invalid && File.ReadAllText(first + ".bak") == preservedBackup,
                    "A rejected record and its previous backup must remain byte-for-byte unchanged.", ref checks);
            }

            string missingDirectory = Path.Combine(root, "not_created");
            Require(!Claim(Path.Combine(missingDirectory, ModuleCertificateClaimsPersistence.FileName), "iot", true, out _)
                && !Directory.Exists(missingDirectory), "Claiming must not create a missing save folder.", ref checks);
            string wrongSlot = "certificate_validation_not_active_" + Guid.NewGuid().ToString("N");
            Require(!ModuleCertificateClaimsPersistence.TryClaim("iot", wrongSlot, out string slotError)
                && !string.IsNullOrWhiteSpace(slotError) && !Directory.Exists(SaveSlotManager.GetSlotPath(wrongSlot)),
                "The public API rejects a different slot without creating it.", ref checks);
            Require(!ModuleCertificateClaimsPersistence.TryClaim("iot", null, out _),
                "The public API requires the slot that opened the certificate.", ref checks);
            Require(SaveSlotManager.ActiveSlotId == activeSlotBefore,
                "Validation must leave the active slot unchanged.", ref checks);
            Require(Directory.GetFiles(root, "game_save.json", SearchOption.AllDirectories).Length == 0
                && Directory.GetFiles(root, "concept_room_results.json", SearchOption.AllDirectories).Length == 0,
                "Collection does not write learning or game progress.", ref checks);
        }
        finally
        {
            // Only the unique directory created above is removed; no real save path is used.
            string allowedPrefix = fixtureRoot.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar)
                + Path.DirectorySeparatorChar;
            if (!Path.GetFullPath(root).StartsWith(allowedPrefix, StringComparison.OrdinalIgnoreCase))
                throw new InvalidOperationException("Refused to clean a certificate fixture outside project Temp.");
            if (Directory.Exists(root)) Directory.Delete(root, true);
        }
        return $"Module certificate claims: {checks} checks passed (legacy saves, eligibility, idempotence, slot isolation, backups, malformed/unknown records and stale slots). Only project Temp fixtures were used.";
    }

    private static bool Read(string path, string moduleId, out bool claimed, out string error)
    {
        object[] args = { path, moduleId, false, null };
        bool success = (bool)ReadMethod.Invoke(null, args);
        claimed = (bool)args[2];
        error = (string)args[3];
        return success;
    }

    private static bool Claim(string path, string moduleId, bool eligible, out string error, Func<bool> canCommit = null)
    {
        object[] args = { path, moduleId, eligible, null, canCommit };
        bool success = (bool)ClaimMethod.Invoke(null, args);
        error = (string)args[3];
        return success;
    }

    private static void Require(bool valid, string description, ref int checks)
    {
        if (!valid) throw new Exception("Certificate collection check " + (checks + 1) + " failed: " + description);
        checks++;
    }
}
