using System;
using System.IO;
using System.Reflection;
using UnityEditor;
using UnityEngine;

public static class TrainingReviewIsolationValidation
{
    [MenuItem("Tools/Game-based Learning/Review/Validate Persistence Boundaries")]
    public static string Execute()
    {
        if (EditorApplication.isPlaying) throw new InvalidOperationException("Run in Edit Mode.");
        string fixture = Path.GetFullPath("Temp/training_review_validation.json");
        const BindingFlags StaticPrivate = BindingFlags.Static | BindingFlags.NonPublic;
        MethodInfo read = typeof(TrainingReviewPersistence).GetMethod("Read", StaticPrivate);
        int checks = 0;
        try
        {
            var snapshot = new TrainingReviewSnapshot();
            var room = new TrainingReviewRoomRecord { key = "concept:test", activeUnitId = "control" };
            room.results.Add(new TrainingReviewResult { unitId = "sensor", score = 1, maxScore = 1, hasAssessment = true, mastered = true, attempts = 2, completedAtUtc = "2026-01-02T00:00:00Z" });
            snapshot.rooms.Add(room);
            File.WriteAllText(fixture, JsonUtility.ToJson(snapshot));
            var restored = (TrainingReviewSnapshot)read.Invoke(null, new object[] { fixture });
            Require(restored.rooms[0].key == room.key && restored.rooms[0].activeUnitId == "control", ref checks);
            Require(restored.rooms[0].results[0].attempts == 2 && restored.rooms[0].results[0].score == 1, ref checks);
            var unit = new TrainingReviewUnit { id="sensor", sourceRecordedAtUtc="2026-01-01T00:00:00Z" };
            Require(TrainingReviewPersistence.FindLatest(restored.rooms[0],unit)!=null,ref checks);
            unit.sourceRecordedAtUtc="2026-01-03T00:00:00Z";
            Require(TrainingReviewPersistence.FindLatest(restored.rooms[0],unit)==null,ref checks);
            unit.sourceRecordedAtUtc="2026-01-01T00:00:00Z";
            unit.sourceTimeIsFallback=true;
            Require(TrainingReviewPersistence.FindLatest(restored.rooms[0],unit)==null,ref checks);
            TrainingReviewResult boundPractice=restored.rooms[0].results[0];
            boundPractice.hasSourceBaseline=true;
            boundPractice.sourceRecordedAtUtc=unit.sourceRecordedAtUtc;
            File.WriteAllText(fixture,JsonUtility.ToJson(restored));
            restored=(TrainingReviewSnapshot)read.Invoke(null,new object[]{fixture});
            Require(TrainingReviewPersistence.FindLatest(restored.rooms[0],unit)?.hasSourceBaseline==true,ref checks);
            unit.sourceRecordedAtUtc="2026-01-03T00:00:00Z";
            Require(TrainingReviewPersistence.FindLatest(restored.rooms[0],unit)==null,ref checks);
            unit.sourceRecordedAtUtc=null;
            Require(TrainingReviewPersistence.FindLatest(restored.rooms[0],unit)==null,ref checks);
            restored.rooms[0].results[0].sourceRecordedAtUtc=null;
            Require(TrainingReviewPersistence.FindLatest(restored.rooms[0],unit)!=null,ref checks);
            restored.rooms[0].results[0].hasSourceBaseline=false;
            unit.sourceTimeIsFallback=false;
            Require(TrainingReviewPersistence.FindLatest(restored.rooms[0],unit)==null,ref checks);
            string invalid="{\"schemaVersion\":1,\"rooms\":[{\"key\":\"concept:test\",\"results\":null}]}";
            File.WriteAllText(fixture,invalid);
            bool safe=false;
            try { var normalized=(TrainingReviewSnapshot)read.Invoke(null,new object[]{fixture}); safe=normalized.rooms[0].results!=null; }
            catch(TargetInvocationException ex) { safe=ex.InnerException is InvalidDataException; }
            // JsonUtility may normalize explicit null lists to empty; either a safe list or rejection is valid.
            Require(safe && File.ReadAllText(fixture)==invalid,ref checks);
            invalid="{\"schemaVersion\":99,\"rooms\":[]}";
            File.WriteAllText(fixture,invalid);
            bool rejected=false;
            try { read.Invoke(null,new object[]{fixture}); } catch(TargetInvocationException ex) { rejected=ex.InnerException is InvalidDataException; }
            Require(rejected && File.ReadAllText(fixture)==invalid,ref checks);
            MethodInfo resolve=typeof(TrainingReviewPersistence).GetMethod("ResolvePath",StaticPrivate);
            string wrongSlot="validation_not_active_"+Guid.NewGuid().ToString("N");
            rejected=false;
            try { resolve.Invoke(null,new object[]{wrongSlot}); } catch(TargetInvocationException ex) { rejected=ex.InnerException is InvalidOperationException; }
            Require(rejected,ref checks);
            Require(!Directory.Exists(SaveSlotManager.GetSlotPath(wrongSlot)),ref checks);
            Require(ConceptRoomResultsPersistence.IsSubmoduleMastered(true,0.5f,1),ref checks);
            Require(!ConceptRoomResultsPersistence.IsSubmoduleMastered(true,0.4999f,1),ref checks);
            Require(ConceptRoomResultsPersistence.IsSubmoduleMastered(true,0.6f,1),ref checks);
            Require(ConceptRoomResultsPersistence.IsSubmoduleMastered(false,0,0),ref checks);
            var legacy = new TrainingReviewRoomRecord { key = "concept:legacy" };
            legacy.results.Add(new TrainingReviewResult { unitId = "half", hasAssessment = true, score = 0.5f, maxScore = 1f,
                mastered = false, hasSourceBaseline = true, sourceRecordedAtUtc = "baseline" });
            legacy.results.Add(new TrainingReviewResult { unitId = "weak", hasAssessment = true, score = 0.4999f, maxScore = 1f, mastered = true });
            legacy.results.Add(new TrainingReviewResult { unitId = "teaching", hasAssessment = false, mastered = true });
            legacy.results.Add(new TrainingReviewResult { unitId = "unknown", hasAssessment = true, maxScore = 0f, mastered = false });
            File.WriteAllText(fixture, JsonUtility.ToJson(new TrainingReviewSnapshot { rooms = new System.Collections.Generic.List<TrainingReviewRoomRecord> { legacy } }));
            restored = (TrainingReviewSnapshot)read.Invoke(null, new object[] { fixture });
            Require(restored.rooms[0].results[0].mastered && !restored.rooms[0].results[1].mastered, ref checks);
            Require(restored.rooms[0].results[2].mastered && !restored.rooms[0].results[3].mastered, ref checks);
            unit = new TrainingReviewUnit { id = "half", sourceRecordedAtUtc = "baseline" };
            Require(TrainingReviewPersistence.FindLatest(legacy, unit)?.mastered == true, ref checks);
        }
        finally { if(File.Exists(fixture)) File.Delete(fixture); }
        return $"Review persistence: {checks} checks passed (round trip, unfinished unit, newer assessment, legacy baseline binding, malformed record, slot mismatch, mastery threshold). Only a project Temp fixture was used.";
    }
    private static void Require(bool valid,ref int checks) { if(!valid) throw new Exception("Review isolation check "+(checks+1)+" failed."); checks++; }
}
