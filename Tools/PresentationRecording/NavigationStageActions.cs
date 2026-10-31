// Off-camera replay of the native Day 2 transition for a dedicated recording clone.
// The calendar remains derived from genuine saved badges; no award or grade is changed.
using System;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;
using Yarn.Unity;

public static class NavigationStageActions
{
    public static string RestoreOriginalHistoryMetadata()
    {
        if (Application.isPlaying) throw new InvalidOperationException("Restore verified metadata only after leaving Play Mode.");
        string root = Path.GetFullPath("output/recordings/presentation-20261027-navigation/session-audit");
        var rows = new[] {
            new[] { "dialogue_history.json", "3426E1601CA23F836DA272B922E0C438F9D14425A6C2A4420AC82A48D9F66D7C", "BBE86F3BC4FCA7B76BFF8E603712835D75089C390D4C1BB485267F0EA8CF3178" },
            new[] { "dialogue_history.json.bak", "3893AC9277A0BF3CFE20DB71C647E852EAB4A5F1B376A82846D90EF81CB65112", "D74E418811832DC626BBAC2B7DC627260D7A67F94C69B82116BA6A62F68761DE" }
        };
        foreach (var row in rows)
        {
            string target = SaveSlotManager.GetSlotFilePath("slot_20261026_214807_054", row[0]);
            if (Hash(target) != row[1] || Hash(Path.Combine(root, row[0] + ".restore")) != row[2]
                || Hash(Path.Combine(root, row[0] + ".before")) != row[1])
                throw new InvalidOperationException("Current file or exact pre-recording recovery evidence changed: " + row[0]);
        }
        foreach (var row in rows)
        {
            string target = SaveSlotManager.GetSlotFilePath("slot_20261026_214807_054", row[0]);
            File.Copy(Path.Combine(root, row[0] + ".restore"), target, true);
            if (Hash(target) != row[2]) throw new IOException("Restored hash mismatch: " + row[0]);
        }
        File.WriteAllText(Path.Combine(root, "restoration-completed.txt"), DateTime.UtcNow.ToString("o")
            + "\nRestored two exact original dialogue-history files from pre-recording clone evidence. Primary records were unchanged; only savedAtUtc and backup rotation differed. Both original SHA256 values now match.\n");
        return "Original dialogue-history metadata and backup restored to their exact pre-recording SHA256; all records retained.";
    }
    static string Hash(string path)
    {
        using (var sha = SHA256.Create()) return BitConverter.ToString(sha.ComputeHash(File.ReadAllBytes(path))).Replace("-", "");
    }
    public static string ReplayDay2Transition()
    {
        string registry = Path.GetFullPath("output/recordings/presentation-20261027-unified/profile-stages.tsv");
        string slot = File.ReadAllLines(registry).Select(l => l.Split('\t')).Single(p => p[0] == "navigation_concept")[1];
        var g = GameManager.Instance;
        if (!Application.isPlaying || SceneManager.GetActiveScene().name != "GameScene2"
            || SaveSlotManager.ActiveSlotId != slot || g == null || g.currentStep != 1
            || !g.HasBadge(1) || Enumerable.Range(2, 9).Any(n => g.HasBadge(n)))
            throw new InvalidOperationException("Use the authentic Badge-1-only navigation_concept clone in GameScene2.");
        if (UnityEngine.Object.FindObjectsByType<DialogueRunner>(FindObjectsSortMode.None).Any(r => r.IsDialogueRunning))
            throw new InvalidOperationException("Finish the current native dialogue first.");
        string directory = Path.GetFullPath("output/recordings/presentation-20261027-navigation/navigation-evidence");
        Directory.CreateDirectory(directory);
        File.AppendAllText(Path.Combine(directory, "transition-provenance.txt"), DateTime.UtcNow.ToString("o")
            + " | slot=" + slot + " | native EndInternshipDay(concept_training_continue) replay from GameScene2"
            + " | genuine currentStep=" + g.currentStep + " | badge1=true; badges2-10=false"
            + " | task=" + g.currentModuleName + " | next=" + g.nextInstruction
            + " | no StartBlink, award, score, day, or task fields set by this helper.\n");
        InternshipDayTransitionController.EndInternshipDay("concept_training_continue");
        return "Replaying the native return-to-office transition. Wait for the three authored arrival lines to finish before recording.";
    }
}
