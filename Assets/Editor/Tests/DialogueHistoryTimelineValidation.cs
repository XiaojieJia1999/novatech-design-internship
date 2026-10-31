using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Boundary checks for history data, full-history filters and atomic persistence.
/// Uses a unique project Temp directory; never selects a save slot or touches a scene.
/// </summary>
public static class DialogueHistoryTimelineValidation
{
    [MenuItem("Tools/Dialogue/Validate History Story Timeline")]
    private static void ExecuteFromMenu() => Debug.Log(Execute());

    public static string Execute()
    {
        var suite = new ValidationSuite();
        return suite.Run();
    }

    private sealed class ValidationSuite
    {
        private const string SlotId = "timeline-isolated-validation";
        private readonly string testRoot;
        private readonly string runRoot;
        private readonly StringBuilder results = new();
        private readonly MethodInfo saveMethod;
        private readonly MethodInfo loadMethod;
        private int passed;
        private int failed;
        private int assertions;

        public ValidationSuite()
        {
            string projectRoot = Path.GetFullPath(Path.Combine(Application.dataPath, ".."));
            testRoot = Path.GetFullPath(Path.Combine(projectRoot, "Temp", "Coplay", "HistoryTimelineTests"));
            runRoot = Path.Combine(testRoot, Guid.NewGuid().ToString("N"));
            saveMethod = typeof(DialogueHistoryPersistence).GetMethod("SaveEntriesAtPath", BindingFlags.Static | BindingFlags.NonPublic);
            loadMethod = typeof(DialogueHistoryPersistence).GetMethod("LoadEntriesAtPath", BindingFlags.Static | BindingFlags.NonPublic);
            if (saveMethod == null || loadMethod == null)
                throw new InvalidOperationException("History persistence needs internal SaveEntriesAtPath and LoadEntriesAtPath seams before isolated validation.");
        }

        public string Run()
        {
            Directory.CreateDirectory(runRoot);
            try
            {
                Check("Missing history has a distinct result", MissingHistory);
                Check("v1 migration preserves text and keeps narrative context unknown", LegacyMigration);
                Check("v2 round trip preserves metadata and multiline choices", StructuredRoundTrip);
                Check("Invalid primary recovers backup without losing it on the next write", BackupRecovery);
                Check("Unrecoverable history refuses overwrite and preserves both files", CorruptHistoryIsPreserved);
                Check("Backup-only history can recover and rebuild its primary", BackupOnlyRecovery);
                Check("Wrong-slot and malformed schema files are rejected", InvalidSchemas);
                Check("Story-day filters include exact, current, range and unknown boundaries", StoryDayFiltering);
                Check("Activity and case-insensitive search compose across the full archive", CombinedFiltering);
                Check("Snapshot cloning does not share mutable choices", CloneIsolation);
            }
            finally
            {
                // Resolve and check the absolute target before any recursive removal.
                string resolved = Path.GetFullPath(runRoot);
                string allowedPrefix = testRoot.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar)
                    + Path.DirectorySeparatorChar;
                if (!resolved.StartsWith(allowedPrefix, StringComparison.OrdinalIgnoreCase)
                    || !string.Equals(Path.GetDirectoryName(resolved), testRoot, StringComparison.OrdinalIgnoreCase))
                    throw new InvalidOperationException("Refused to clean a test directory outside the isolated history test root.");
                if (Directory.Exists(resolved)) Directory.Delete(resolved, true);
            }

            string summary = $"Dialogue history timeline: {passed} cases passed, {failed} failed, {assertions} assertions. "
                + "Temporary files removed; no active slots or scenes changed.\n" + results;
            if (failed > 0) throw new InvalidOperationException(summary);
            return summary;
        }

        private void Check(string label, Action action)
        {
            try
            {
                action();
                passed++;
                results.AppendLine("PASS: " + label);
            }
            catch (Exception exception)
            {
                failed++;
                Exception cause = exception is TargetInvocationException wrapped && wrapped.InnerException != null
                    ? wrapped.InnerException : exception;
                results.AppendLine("FAIL: " + label + " — " + cause.Message);
            }
        }

        private void Assert(bool condition, string message)
        {
            assertions++;
            if (!condition) throw new InvalidOperationException(message);
        }

        private string DirectoryFor(string name)
        {
            string path = Path.Combine(runRoot, name);
            Directory.CreateDirectory(path);
            return path;
        }

        private static string HistoryPath(string directory) => Path.Combine(directory, DialogueHistoryPersistence.FileName);
        private bool Save(string directory, IEnumerable<DialogueHistoryEntry> entries)
            => (bool)saveMethod.Invoke(null, new object[] { directory, SlotId, entries });

        private DialogueHistoryLoadStatus Load(string directory, out List<DialogueHistoryEntry> records)
        {
            object[] arguments = { directory, SlotId, null };
            var result = (DialogueHistoryLoadStatus)loadMethod.Invoke(null, arguments);
            records = (List<DialogueHistoryEntry>)arguments[2];
            return result;
        }

        private void MissingHistory()
        {
            string directory = DirectoryFor("missing");
            Assert(Load(directory, out var records) == DialogueHistoryLoadStatus.Missing, "A new directory should report Missing.");
            Assert(records != null && records.Count == 0, "Missing history should provide an empty usable collection.");
            Assert(Directory.GetFiles(directory).Length == 0, "Reading a missing history must not create files.");
        }

        private void LegacyMigration()
        {
            string directory = DirectoryFor("legacy");
            const string dialogue = "<b>Mentor</b>: Check the pressure sensor.";
            const string choices = "<color=#fafaf7>  Inspect\nLED</color>\n<color=#FFD700>> Reset</color>";
            var fixture = new LegacyFixture
            {
                version = 1,
                slotId = SlotId,
                savedAtUtc = "2040-12-31T23:59:59Z",
                entries = new List<string> { dialogue, choices, "", "  \n  " }
            };
            string original = JsonUtility.ToJson(fixture, true);
            File.WriteAllText(HistoryPath(directory), original);
            Assert(Load(directory, out var records) == DialogueHistoryLoadStatus.Loaded, "Valid v1 should load.");
            Assert(records.Count == 2, "v1 whitespace-only entries should not become visible rows.");
            Assert(records.All(record => record.storyDay == 0 && string.IsNullOrEmpty(record.activityId)
                && string.IsNullOrEmpty(record.sessionId)), "v1 must not invent a story day, activity or session.");
            Assert(records.All(record => record.kind == "legacy" && !string.IsNullOrEmpty(record.id)), "Migrated records need identity and a legacy kind.");
            Assert(records[0].ToRichText() == dialogue && records[1].ToRichText() == choices, "Legacy formatting and multiline choices must be preserved verbatim.");
            Assert(File.ReadAllText(HistoryPath(directory)) == original, "Reading legacy history must not rewrite it.");
            Assert(Save(directory, records), "Migrated records should save in v2.");
            Assert(Load(directory, out var migrated) == DialogueHistoryLoadStatus.Loaded && migrated.Count == 2,
                "Migrated history should remain readable after saving.");
            Assert(migrated[1].ToRichText() == choices && migrated[1].storyDay == 0, "Migration must keep unknown narrative context after v2 round trip.");
        }

        private void StructuredRoundTrip()
        {
            string directory = DirectoryFor("structured");
            var spoken = Record("line-1", 2, "sensors", "Check the pressure sensor.");
            spoken.sceneName = "GameScene";
            spoken.activityName = "Sensors practice";
            spoken.sessionId = "session-a";
            spoken.nodeName = "Sensor_Practice_Intro";
            spoken.speaker = "Ada";
            var choice = ChoiceRecord();
            Assert(Save(directory, new[] { spoken, choice }), "Initial structured save should succeed.");
            Assert(Load(directory, out var loaded) == DialogueHistoryLoadStatus.Loaded && loaded.Count == 2,
                "Both ordered structured records should reload.");
            var line = loaded[0];
            Assert(line.id == "line-1" && line.storyDay == 2 && line.sceneName == "GameScene", "Record identity, story day and scene were not retained.");
            Assert(line.activityId == "sensors" && line.activityName == "Sensors practice" && line.sessionId == "session-a"
                && line.nodeName == "Sensor_Practice_Intro", "Activity and session metadata were not retained.");
            Assert(line.speaker == "Ada" && line.text == "Check the pressure sensor.", "Speaker or dialogue body was changed.");
            Assert(loaded[1].chosenIndex == 1 && loaded[1].options.SequenceEqual(choice.options), "Choice index and multiline option bodies must round trip.");
            Assert(loaded[1].ToRichText().Contains("<color=#FFD700>> Reset\nCALIBRATION</color>"), "Chosen multiline option should retain its highlight.");
            Assert(loaded[1].ToRichText().Contains("Inspect LED") && loaded[1].ToRichText().Contains("Log finding"), "Unselected options must remain present.");
            Assert(!File.Exists(HistoryPath(directory) + ".bak"), "The first save should not invent an older backup.");
            Assert(Directory.GetFiles(directory, "*.tmp").Length == 0, "Successful atomic saves should not leave temporary files.");
        }

        private void BackupRecovery()
        {
            string directory = DirectoryFor("recover");
            string primary = HistoryPath(directory);
            string backup = primary + ".bak";
            Assert(Save(directory, new[] { Record("earlier", 1, "sensors", "Known-good earlier conversation") }), "Backup seed save failed.");
            Assert(Save(directory, new[] { Record("later", 2, "iot", "Later conversation") }), "Second save should rotate a valid backup.");
            Assert(File.Exists(backup), "Replacing an existing valid primary should create its backup.");
            string backupBefore = File.ReadAllText(backup);
            File.WriteAllText(primary, "{\"version\":2,\"records\":");
            Assert(Load(directory, out var recovered) == DialogueHistoryLoadStatus.RecoveredBackup,
                "Truncated primary should recover the readable backup.");
            Assert(recovered.Count == 1 && recovered[0].id == "earlier", "Recovery should return the last backup's records.");
            Assert(File.ReadAllText(backup) == backupBefore, "Reading recovery must preserve the backup bytes.");
            recovered.Add(Record("new", 3, "sensors", "A newly recorded line"));
            Assert(Save(directory, recovered), "A recovered archive should accept subsequent records.");
            Assert(File.ReadAllText(backup) == backupBefore, "A corrupt primary must never be rotated over the good backup.");
            Assert(Load(directory, out var repaired) == DialogueHistoryLoadStatus.Loaded
                && repaired.Select(record => record.id).SequenceEqual(new[] { "earlier", "new" }),
                "New primary must preserve recovery order and the appended record.");
        }

        private void CorruptHistoryIsPreserved()
        {
            string directory = DirectoryFor("unrecoverable");
            string primary = HistoryPath(directory);
            string backup = primary + ".bak";
            const string primaryBytes = "broken-primary";
            const string backupBytes = "broken-backup";
            File.WriteAllText(primary, primaryBytes);
            File.WriteAllText(backup, backupBytes);
            Assert(Load(directory, out var records) == DialogueHistoryLoadStatus.Corrupt && records.Count == 0,
                "Two unreadable copies must report Corrupt, not Missing or Loaded.");
            Assert(!Save(directory, new List<DialogueHistoryEntry>()), "An empty archive must not overwrite two unreadable copies.");
            Assert(!Save(directory, new[] { Record("new", 1, "sensors", "New line") }), "New records must not silently overwrite an unrecovered archive either.");
            Assert(File.ReadAllText(primary) == primaryBytes && File.ReadAllText(backup) == backupBytes,
                "Refused saves must leave both original files byte-for-byte unchanged.");
            Assert(Directory.GetFiles(directory, "*.tmp").Length == 0, "Refused saves should not leave temporary files.");
        }

        private void BackupOnlyRecovery()
        {
            string directory = DirectoryFor("backup-only");
            string primary = HistoryPath(directory);
            Assert(Save(directory, new[] { Record("backup-only", 2, "iot", "Recover me") }), "Backup-only seed failed.");
            File.Move(primary, primary + ".bak");
            string backupBefore = File.ReadAllText(primary + ".bak");
            Assert(Load(directory, out var recovered) == DialogueHistoryLoadStatus.RecoveredBackup && recovered.Count == 1,
                "A missing primary and valid backup must recover.");
            Assert(Save(directory, recovered), "Saving recovered backup-only content should recreate a primary.");
            Assert(File.ReadAllText(primary + ".bak") == backupBefore, "Recreating a primary should retain its valid backup.");
            Assert(Load(directory, out var loaded) == DialogueHistoryLoadStatus.Loaded && loaded[0].id == "backup-only",
                "Recreated primary should load normally.");
        }

        private void InvalidSchemas()
        {
            string[] invalidJson =
            {
                "{}",
                "{\"version\":1}",
                "{\"version\":2}",
                "{\"version\":3,\"records\":[]}",
                "{\"version\":2,\"slotId\":\"different-slot\",\"records\":[]}",
                "{\"version\":2,\"records\":[{\"kind\":\"future-kind\",\"text\":\"do not erase\"}]}"
            };
            for (int i = 0; i < invalidJson.Length; i++)
            {
                string directory = DirectoryFor("invalid-schema-" + i);
                string primary = HistoryPath(directory);
                File.WriteAllText(primary, invalidJson[i]);
                Assert(Load(directory, out var records) == DialogueHistoryLoadStatus.Corrupt && records.Count == 0,
                    "Invalid schema " + i + " was treated as an empty valid history.");
                Assert(!Save(directory, new List<DialogueHistoryEntry>()) && File.ReadAllText(primary) == invalidJson[i],
                    "Invalid schema " + i + " should be protected from destructive empty saves.");
            }
        }

        private void StoryDayFiltering()
        {
            var archive = Archive();
            Assert(archive.Count > 200, "Fixture must exceed the UI rendering window.");
            Assert(Matching(archive, new DialogueHistoryFilter()).Count == 406, "All days should include unknown legacy records.");
            Assert(Matching(archive, new DialogueHistoryFilter { day = -1 }, 2).Count == 400, "Current day must resolve from narrative day 2.");
            Assert(Matching(archive, new DialogueHistoryFilter { day = -1 }, 0).Count == 0, "Unavailable current story day must not match unknown records.");
            Assert(Matching(archive, new DialogueHistoryFilter { day = 3 }).Count == 3, "Exact day must exclude adjacent and unknown days.");
            Assert(Matching(archive, new DialogueHistoryFilter { day = -2 }).Count == 1, "Unknown-day query must find only the migrated record.");
            Assert(Matching(archive, new DialogueHistoryFilter { day = -3, fromDay = 2, toDay = 3 }).Count == 403,
                "Day range must be inclusive at both boundaries and exclude unknown days.");
            Assert(Matching(archive, new DialogueHistoryFilter { day = -3, fromDay = 3 }).Count == 4,
                "An omitted upper bound should include all later known days.");
            Assert(Matching(archive, new DialogueHistoryFilter { day = -3, toDay = 1 }).Count == 1,
                "An omitted lower bound must include the first day but not unknown records.");
            var reversed = new DialogueHistoryFilter { day = -3, fromDay = 4, toDay = 2 };
            Assert(reversed.HasInvalidRange && Matching(archive, reversed).Count == 0,
                "A reversed range must be flagged and return no results.");
            Assert(!new DialogueHistoryFilter().Matches(null, 1), "A null record must not satisfy a filter.");
        }

        private void CombinedFiltering()
        {
            var archive = Archive();
            var earlyQuery = new DialogueHistoryFilter { day = 1, activityId = "sensors", search = " cALIBRATE " };
            var early = Matching(archive, earlyQuery);
            Assert(early.Count == 1 && early[0].id == "oldest-match", "Combined query should find the oldest record outside the newest 200.");
            Assert(Matching(archive.Skip(archive.Count - 200), earlyQuery).Count == 0,
                "Fixture must expose a bug where filtering would only examine the rendered window.");
            var choiceQuery = new DialogueHistoryFilter { day = 3, activityId = "sensors", search = "cAlIbRaTiOn" };
            Assert(Matching(archive, choiceQuery).Single().id == "choice-1", "Case-insensitive search must include multiline choice text.");
            Assert(Matching(archive, new DialogueHistoryFilter { day = 3, activityId = "sensors", search = "ADA" }).Single().id == "pressure",
                "Search should also find the recorded speaker within the chosen activity and day.");
            Assert(Matching(archive, new DialogueHistoryFilter { activityId = DialogueHistoryFilter.UnknownActivity }).Single().kind == "legacy",
                "Unknown activity must not match known practice records.");
            Assert(Matching(archive, new DialogueHistoryFilter { day = -2, activityId = DialogueHistoryFilter.UnknownActivity, search = "mentor" }).Count == 1,
                "Unknown-day, unknown-activity and plain text search should compose.");
            Assert(Matching(archive, new DialogueHistoryFilter { search = "<b>" }).Count == 0, "Formatting tags must not create text-search matches.");
            Assert(Matching(archive, new DialogueHistoryFilter { search = "   " }).Count == archive.Count, "Whitespace search should behave as no keyword filter.");
            Assert(Matching(archive, new DialogueHistoryFilter { day = 2, activityId = "sensors", search = "not-present" }).Count == 0,
                "A query with no matches must return an empty result.");
        }

        private void CloneIsolation()
        {
            var original = ChoiceRecord();
            var copy = original.Clone();
            copy.options[1] = "Changed in copy";
            copy.storyDay = 99;
            Assert(original.options[1] == "Reset\nCALIBRATION" && original.storyDay == 3,
                "Snapshot clones must not mutate the live record or its option collection.");
        }

        private static DialogueHistoryEntry Record(string id, int day, string activity, string text) => new()
        {
            id = id, storyDay = day, activityId = activity, activityName = activity,
            speaker = "Bo", text = text, kind = "line"
        };

        private static DialogueHistoryEntry ChoiceRecord() => new()
        {
            id = "choice-1", storyDay = 3, activityId = "sensors", activityName = "Sensors practice",
            kind = "options", chosenIndex = 1,
            options = new List<string> { "Inspect LED", "Reset\nCALIBRATION", "Log finding" }
        };

        private static List<DialogueHistoryEntry> Archive()
        {
            var entries = new List<DialogueHistoryEntry> { Record("oldest-match", 1, "sensors", "Calibrate pressure sensor") };
            for (int i = 1; i <= 400; i++) entries.Add(Record("iot-" + i, 2, "iot", "Network sample " + i));
            entries.Add(DialogueHistoryEntry.FromLegacy("<b>Mentor</b>: Legacy relay note"));
            entries.Add(ChoiceRecord());
            entries.Add(Record("function", 4, "function_modeling", "Draft the function flow"));
            var pressure = Record("pressure", 3, "sensors", "Pressure circuit");
            pressure.speaker = "Ada";
            entries.Add(pressure);
            entries.Add(Record("other-activity", 3, "test", "SENSOR"));
            return entries;
        }

        private static List<DialogueHistoryEntry> Matching(IEnumerable<DialogueHistoryEntry> records, DialogueHistoryFilter filter, int currentDay = 2)
            => records.Where(entry => filter.Matches(entry, currentDay)).ToList();
    }

    [Serializable]
    private sealed class LegacyFixture
    {
        public int version;
        public string slotId;
        public string savedAtUtc;
        public List<string> entries;
    }
}
