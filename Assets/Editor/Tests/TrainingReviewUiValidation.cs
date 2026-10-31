using System;
using System.Collections.Generic;
using System.Reflection;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>Disposable, save-free visual fixture for the actual HUD prefab.</summary>
public static class TrainingReviewUiValidation
{
    private const string PreviewName = "TargetedReviewUiPreview";
    private static GameObject FindRoot()
    {
        Scene scene = SceneManager.GetSceneByName(PreviewName);
        return scene.IsValid() ? Array.Find(scene.GetRootGameObjects(), root => root.name == "TargetedReviewPreview") : null;
    }

    public static string CreateModePreview()
    {
        if (EditorApplication.isPlaying) throw new InvalidOperationException("Use Edit Mode.");
        Cleanup();
        Scene original = SceneManager.GetActiveScene();
        Scene preview = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
        preview.name = PreviewName;
        GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefab/UI/ConceptRoomStatusHUD.prefab");
        GameObject root = (GameObject)PrefabUtility.InstantiatePrefab(prefab, preview);
        root.name = "TargetedReviewPreview";
        foreach (var behaviour in root.GetComponents<MonoBehaviour>()) behaviour.enabled = false;
        var view = root.GetComponent<ConceptRoomStatusHudView>();
        Invoke(view, "Awake");
        Invoke(root.GetComponent<TrainingReviewFlow>(), "Awake");
        root.transform.Find("ReviewModeOverlay").gameObject.SetActive(true);
        SceneManager.SetActiveScene(original);
        Canvas.ForceUpdateCanvases();
        return "Mode preview ready at /TargetedReviewPreview. No saves or existing scenes changed.";
    }

    public static string ShowDirectoryPreview()
    {
        GameObject root = FindRoot();
        if (root == null) throw new InvalidOperationException("CreateModePreview first.");
        var flow = root.GetComponent<TrainingReviewFlow>();
        Invoke(flow, "HidePanels");
        var units = new List<TrainingReviewUnit>
        {
            new TrainingReviewUnit { id="sensors",title="Sensors",hasAssessment=true,score=0.8f,maxScore=1 },
            new TrainingReviewUnit { id="control",title="Control",hasAssessment=true,score=0.4f,maxScore=1,needsReview=true },
            new TrainingReviewUnit { id="signals",title="Signals and interfacing",hasAssessment=true,score=0.3f,maxScore=1,needsReview=true },
            new TrainingReviewUnit { id="testing",title="Testing",hasOriginalResult=false },
            new TrainingReviewUnit { id="final",title="Final comprehensive challenge",hasAssessment=true,score=1.5f,maxScore=3 }
        };
        Set(flow,"units",units); Set(flow,"displayName","Mechatronics");
        Set(flow,"record",new TrainingReviewRoomRecord { key="validation" });
        Set(flow,"<IsPractice>k__BackingField",true);
        Invoke(flow,"ShowDirectory");
        var view=root.GetComponent<ConceptRoomStatusHudView>();
        var pool=(List<ConceptRoomSubmoduleHudRow>)Get(view,"rowPool");
        if(pool.Count!=5) throw new Exception("Wrong review row count.");
        // Awake is not automatic in Edit Mode; bind exactly the same row listener used at runtime.
        foreach(var row in pool) Invoke(row,"Awake");
        for(int i=0;i<units.Count;i++) Require((string)Get(pool[i],"boundId")==units[i].id,"Review rows retain teaching order.");
        Require(DefaultUnit(flow)?.id=="control","The first weak unit is the automatic starting point.");
        pool[0].GetComponent<Button>().onClick.Invoke();
        var selection=(TrainingReviewUnit)Get(flow,"selected");
        if(selection==null||selection.id!="sensors") throw new Exception("An already-mastered unit cannot be entered manually.");
        Set(flow,"selected",null);
        pool[1].GetComponent<Button>().onClick.Invoke();
        selection=(TrainingReviewUnit)Get(flow,"selected");
        Require(selection?.id=="control","A weak row click resolves its stable unit ID.");
        Set(flow,"<IsUnitRunning>k__BackingField",true); Invoke(flow,"RenderDirectory");
        Require(!pool[1].GetComponent<Button>().interactable && pool[0].GetComponent<Button>().interactable
            && pool[2].GetComponent<Button>().interactable,"Only the current unit is disabled; other units remain selectable.");
        pool[2].GetComponent<Button>().onClick.Invoke();
        Require(flow.IsUnitSwitchRequested && (TrainingReviewUnit)Get(flow,"selected")==selection
            && ((TrainingReviewUnit)Get(flow,"pendingUnit")).id=="signals","Switch requests keep the old active unit until cleanup finishes.");
        flow.SetUnitResult(1,1,true);
        Require(Get(flow,"outcome")==null,"An interrupted unit cannot submit a result.");
        Set(flow,"pendingUnit",null);
        Set(flow,"<IsUnitRunning>k__BackingField",false); Set(flow,"selected",null);
        Invoke(flow,"ShowDirectory");
        Require(((Image)Get(pool[1],"statePill")).color==(Color)Get(pool[1],"reviewPill")
            && ((Image)Get(pool[0],"statePill")).color!=(Color)Get(pool[0],"reviewPill"),"Orange marks weak units without recoloring mastered units.");
        var allText = string.Join("\n", Array.ConvertAll(root.GetComponentsInChildren<TMP_Text>(), t=>t.text));
        if(!allText.Contains("Latest full learning: Unavailable")||!allText.Contains("Official total unchanged")||!allText.Contains("Latest targeted review: None since full learning")||!allText.Contains("Current mastery: Not assessed")) throw new Exception("Missing review/unknown-score/latest-learning labels.");
        Canvas.ForceUpdateCanvases();
        return "Review UI passed: teaching order, weak default, manual mastered entry, safe switch requests, orange weak labels and unknown history. Directory preview ready.";
    }

    public static string ShowResultPreview()
    {
        var root=FindRoot(); var flow=root.GetComponent<TrainingReviewFlow>(); Invoke(flow,"HidePanels");
        root.transform.Find("ReviewResultOverlay").gameObject.SetActive(true);
        ((TMP_Text)Get(flow,"resultTitle")).text="Practice complete: Control";
        ((TMP_Text)Get(flow,"resultDescription")).text="Targeted review score: 1 / 1\nCurrent mastery: Mastered\n\nOfficial total unchanged. Your best full-learning scores are kept.";
        Canvas.ForceUpdateCanvases(); return "Result preview ready.";
    }

    public static string ValidateLatestAssessmentRefresh()
    {
        CreateModePreview();
        try
        {
            ShowDirectoryPreview();
            var root = FindRoot();
            var flow = root.GetComponent<TrainingReviewFlow>();
            var units = (List<TrainingReviewUnit>)Get(flow, "units");
            var control = units.Find(unit => unit.id == "control");
            var record = (TrainingReviewRoomRecord)Get(flow, "record");
            var rows = (List<ConceptRoomSubmoduleHudRow>)Get(root.GetComponent<ConceptRoomStatusHudView>(), "rowPool");
            control.sourceRecordedAtUtc = "2026-01-01T00:00:00Z";
            var practice = new TrainingReviewResult
            {
                unitId = "control", score = 1f, maxScore = 1f, hasAssessment = true,
                mastered = true, completedAtUtc = "2026-01-02T00:00:00Z", attempts = 1
            };
            record.results.Add(practice);
            Invoke(flow, "RenderDirectory");
            Require((string)Get(rows[0], "boundId") == "sensors" && DefaultUnit(flow)?.id == "signals", "Completed practice changes the next weak target without reordering the map.");
            Require(RowText(rows, "control").Contains("Latest targeted review: 1 / 1"), "The current practice score is visible.");

            // A later full run reports a new weakness even though the player mastered it in old practice.
            control.sourceRecordedAtUtc = "2026-01-03T00:00:00Z";
            control.score = 0.2f;
            Invoke(flow, "RenderDirectory");
            Require((string)Get(rows[0], "boundId") == "sensors" && DefaultUnit(flow)?.id == "control", "The new full run restores Control as the default weak target without reordering.");
            Require(RowText(rows, "control").Contains("Latest full learning: 0.2 / 1") && RowText(rows, "control").Contains("Latest targeted review: None since full learning"), "Old practice no longer overrides the new full score.");
            Require(record.results.Count == 1 && practice.score == 1f, "Refreshing the directory preserves the stored older practice result.");

            practice.completedAtUtc = "2026-01-04T00:00:00Z";
            practice.score = 0.3f;
            practice.mastered = false;
            Invoke(flow, "RenderDirectory");
            Require(RowText(rows, "control").Contains("Latest targeted review: 0.3 / 1") && RowText(rows, "control").Contains("Needs review"), "A new weak practice result is shown after the new baseline.");
            practice.score = 0.9f;
            practice.mastered = true;
            Invoke(flow, "RenderDirectory");
            Require(DefaultUnit(flow)?.id == "signals" && RowText(rows, "control").Contains("Latest targeted review: 0.9 / 1"), "New mastery updates the next weak target.");
            practice.score = 0.1f;
            practice.mastered = false;
            Invoke(flow, "RenderDirectory");
            Require(DefaultUnit(flow)?.id == "control" && RowText(rows, "control").Contains("Latest targeted review: 0.1 / 1"), "A lower latest practice result can make a unit weak again.");
            record.results.Clear();
            foreach(var unit in units) unit.needsReview=false;
            Require(DefaultUnit(flow)==null,"Mastered units are never chosen automatically when no weaknesses remain.");
            return "Review refresh UI: 9 checks passed, plus directory, selection, cancellation and color checks. No player saves or existing scenes changed.";
        }
        finally { Cleanup(); }
    }

    private static string RowText(List<ConceptRoomSubmoduleHudRow> rows, string id)
    {
        var row = rows.Find(item => (string)Get(item, "boundId") == id);
        return ((TMP_Text)Get(row, "titleText")).text;
    }

    private static TrainingReviewUnit DefaultUnit(TrainingReviewFlow flow)
        => (TrainingReviewUnit)typeof(TrainingReviewFlow).GetMethod("FindDefaultReviewUnit",BindingFlags.Instance|BindingFlags.NonPublic).Invoke(flow,null);

    private static void Require(bool condition, string message)
    {
        if (!condition) throw new Exception(message);
    }

    public static string Cleanup()
    {
        Scene preview=SceneManager.GetSceneByName(PreviewName);
        if(preview.IsValid()) EditorSceneManager.CloseScene(preview,true);
        return "Temporary review UI preview removed.";
    }

    private static object Get(object target,string name)=>target.GetType().GetField(name,BindingFlags.Instance|BindingFlags.NonPublic).GetValue(target);
    private static void Set(object target,string name,object value)=>target.GetType().GetField(name,BindingFlags.Instance|BindingFlags.NonPublic).SetValue(target,value);
    private static void Invoke(object target,string name)=>target.GetType().GetMethod(name,BindingFlags.Instance|BindingFlags.NonPublic).Invoke(target,null);
}
