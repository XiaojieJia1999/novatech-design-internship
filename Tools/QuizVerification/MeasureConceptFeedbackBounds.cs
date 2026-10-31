using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Globalization;
using TMPro;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using Yarn.Unity;

// Disposable EditMode copies only. No production scene, UI, save, or PlayerPrefs writes.
public static class Script
{
    [Serializable] public class Entry { public string source, roomId, taskId, type, before, after; public int variant, length; }
    [Serializable] public class Entries { public Entry[] entries; }
    [Serializable] public class TrainingFile { public TrainingRoomData[] rooms; }
    [Serializable] public class CloudChanges { public int changedCount; public CloudChange[] changes; }
    [Serializable] public class CloudChange { public string roomId, taskId, type, after; }
    [Serializable] public class Box { public float x, y, width, height; public Box(Rect r) { x=r.x; y=r.y; width=r.width; height=r.height; } }
    [Serializable] public class Result
    {
        public string id, source, text; public int characters, lines; public bool overflow, allInsideScreen;
        public float bodyWidth, bodyHeight, bubbleHudOverlapArea, bodyHudOverlapArea, nameHudOverlapArea, indicatorHudOverlapArea;
        public Box bubble, body, name, indicator;
    }
    [Serializable] public class Report
    {
        public string room, sourceScene, method, contentSources; public int width, height, contentCount;
        public float fontSize, canvasScale; public Box hudMain, hudSubmodule;
        public Result[] results; public bool previewClosed;
    }
    const BindingFlags Flags = BindingFlags.Instance | BindingFlags.NonPublic;
    const string Output = "Temp/MiniGameFeedback/LengthFix";
    const string CombinedOutput = "Temp/MiniGameFeedback/CombinedFeedback";
    const string CloudSnapshot = "Temp/MiniGameFeedback/Humanized/cloud-changes.json";
    const string Old425 = "A direct-current motor suits continuous rotation over a broad speed range, while a stepper motor suits movement in defined increments. A servo motor uses feedback for precise control of position or speed, and a solenoid provides a short on/off stroke. A pneumatic cylinder uses compressed air for fast linear motion with moderate force. A hydraulic cylinder uses pressurized oil where very high force is the main requirement.";
    public static string Execute() => Measure("mechatronics", "RoomMechantronics");
    public static string ExecuteIoT() => Measure("iot", "RoomIoT");
    public static string ExecuteCPS() => Measure("cps", "RoomCPS");
    public static string ExecuteBigData() => Measure("big_data", "RoomBigData");
    public static string ExecuteFinal() => Measure("mechatronics", "RoomMechantronics", true);
    public static string ExecuteFinalIoT() => Measure("iot", "RoomIoT", true);
    public static string ExecuteFinalCPS() => Measure("cps", "RoomCPS", true);
    public static string ExecuteFinalBigData() => Measure("big_data", "RoomBigData", true);

    static string Measure(string room, string sceneName, bool final = false)
    {
        if (Application.isPlaying) throw new InvalidOperationException("Requires EditMode.");
        string output = final ? CombinedOutput : Output;
        Directory.CreateDirectory(output);
        var entries = final ? CurrentEntries(room).ToArray() : LegacyEntries(room).ToArray();
        var report = new Report {room=room, sourceScene="Assets/Scenes/"+sceneName+".unity", width=Screen.width, height=Screen.height, contentCount=entries.Length,
            contentSources=final ? "Local: current Assets/Resources/Training/training.json, including actual variants. Cloud: previously verified deployment snapshot " + CloudSnapshot + " when available; otherwise cloud rows from legacy LengthFix TSV. Snapshot rows are labeled explicitly and are not a fresh server read. The full success and failure dialogue is built through the current runtime presenter, plus synthetic 150-unit boundaries with the longest 20-character opening." : "Historical LengthFix explanation-measurements.tsv; explanation-only measurements.",
            method="Disposable source-scene PreviewScene; original font, dimensions, scaler, speaker placement, production SetWindowLocalPosition/ClampToScreen. Overlay canvases rendered with same-resolution preview camera. HUD open, submodule list collapsed; HUD overlap is informational only because the HUD can be hidden. No production objects saved."};
        var scene=EditorSceneManager.OpenPreviewScene(report.sourceScene);
        RenderTexture target=null;
        var results = new List<Result>();
        try
        {
            var roots=scene.GetRootGameObjects();
            var components=roots.SelectMany(r=>r.GetComponentsInChildren<MonoBehaviour>(true)).ToArray();
            var coordinator=components.OfType<RoomSessionCoordinator>().Single();
            var line=coordinator.dialogueRunner.DialoguePresenters.OfType<LinePresenter>().Single();
            var positioner=components.OfType<ChangeDialoguePosition>().Single();
            var camera=roots.SelectMany(r=>r.GetComponentsInChildren<Camera>(true)).First(c=>c.CompareTag("MainCamera"));
            camera.overrideSceneCullingMask=EditorSceneManager.GetSceneCullingMask(scene);
            target=new RenderTexture(report.width,report.height,24); camera.targetTexture=target;
            foreach(var canvas in roots.SelectMany(r=>r.GetComponentsInChildren<Canvas>(true)).Where(c=>c.isRootCanvas))
            {
                canvas.renderMode=RenderMode.ScreenSpaceCamera; canvas.worldCamera=camera; canvas.planeDistance=1;
                var scaler=canvas.GetComponent<CanvasScaler>();
                if(scaler!=null && scaler.uiScaleMode==CanvasScaler.ScaleMode.ScaleWithScreenSize)
                {
                    float sx=report.width/scaler.referenceResolution.x, sy=report.height/scaler.referenceResolution.y;
                    canvas.scaleFactor=scaler.screenMatchMode==CanvasScaler.ScreenMatchMode.Expand?Mathf.Min(sx,sy):scaler.screenMatchMode==CanvasScaler.ScreenMatchMode.Shrink?Mathf.Max(sx,sy):Mathf.Pow(2,Mathf.Lerp(Mathf.Log(sx,2),Mathf.Log(sy,2),scaler.matchWidthOrHeight));
                }
            }
            foreach(var panel in new[]{coordinator.hotspotPanel,coordinator.sequencePanel,coordinator.assemblyPanel,coordinator.choicePanel,coordinator.transitionPanel}) if(panel!=null) panel.SetActive(false);
            positioner.optionsPresenterRect.gameObject.SetActive(false);
            line.gameObject.SetActive(true); line.GetComponent<CanvasGroup>().alpha=1;
            var speaker=positioner.speakers.First(s=>s.speakerName!="You" && s.speakerTransform!=null);
            if(line.characterNameText!=null) {line.characterNameText.gameObject.SetActive(true);line.characterNameText.text=speaker.speakerName;}
            var indicator=(RectTransform)line.transform.Find("Button Container/Continue Button");
            indicator.parent.gameObject.SetActive(true); indicator.gameObject.SetActive(true);
            var hud=components.OfType<ConceptRoomStatusHudView>().Single();
            foreach(string field in new[]{"submoduleExpandedRoot","blockingBannerRoot"}) ((GameObject)typeof(ConceptRoomStatusHudView).GetField(field,Flags).GetValue(hud)).SetActive(false);
            var curtain=(RectTransform)typeof(ConceptRoomStatusHudView).GetField("curtainContent",Flags).GetValue(hud);
            var dock=(RectTransform)typeof(ConceptRoomStatusHudView).GetField("submoduleDock",Flags).GetValue(hud);
            var curtainGroup=curtain.GetComponent<CanvasGroup>(); if(curtainGroup!=null)curtainGroup.alpha=1;
            Canvas.ForceUpdateCanvases();
            File.WriteAllText(output+"/hud-rects-"+room+".txt",string.Join("\n",hud.GetComponentsInChildren<Image>(false).Where(i=>i.color.a>0).Select(i=>i.name+" | "+i.transform.parent.name+" | "+ScreenRect(i.rectTransform,camera)+" | alpha="+i.color.a)));
            var hudImages=hud.GetComponentsInChildren<Image>(false);
            var metrics=hudImages.Where(i=>new[]{"RoomCard","ScoreCard","ProgressCard","TimeCard","AccuracyCard"}.Contains(i.name)).Select(i=>ScreenRect(i.rectTransform,camera)).ToArray();
            Rect mainHud=Rect.MinMaxRect(metrics.Min(r=>r.xMin),metrics.Min(r=>r.yMin),metrics.Max(r=>r.xMax),metrics.Max(r=>r.yMax));
            Rect subHud=ScreenRect(hudImages.Single(i=>i.name=="CurrentSubmoduleToggle").rectTransform,camera);
            report.fontSize=line.lineText.fontSize; report.canvasScale=positioner.dialogueCanvas.scaleFactor;
            report.hudMain=new Box(mainHud); report.hudSubmodule=new Box(subHud);
            typeof(ChangeDialoguePosition).GetField("canvasRect",Flags).SetValue(positioner,(RectTransform)positioner.dialogueCanvas.transform);
            var world=(Vector3)typeof(ChangeDialoguePosition).GetMethod("GetSpeakerTopWorldPosition",Flags).Invoke(positioner,new object[]{speaker.speakerTransform});
            var screen=(Vector2)camera.WorldToScreenPoint(world);
            Action<string> show=text=>
            {
                line.lineText.text=text; line.lineText.maxVisibleCharacters=int.MaxValue;
                for(int n=0;n<3;n++) {line.lineText.ForceMeshUpdate(true);LayoutRebuilder.ForceRebuildLayoutImmediate((RectTransform)line.transform);Canvas.ForceUpdateCanvases();}
                typeof(ChangeDialoguePosition).GetMethod("SetWindowLocalPosition",Flags).Invoke(positioner,new object[]{(RectTransform)line.transform,screen,positioner.uiOffset});
                line.lineText.ForceMeshUpdate(true);Canvas.ForceUpdateCanvases();
            };
            Func<string,string,string,Result> measure=(id,source,text)=>
            {
                show(text);
                Rect bubble=ScreenRect((RectTransform)line.transform,camera),body=ScreenRect(line.lineText.rectTransform,camera),name=ScreenRect(line.characterNameText.rectTransform,camera),arrow=ScreenRect(indicator,camera);
                Rect main=mainHud,sub=subHud;
                return new Result{id=id,source=source,text=text,characters=text.Length,lines=line.lineText.textInfo.lineCount,overflow=line.lineText.isTextOverflowing,
                    allInsideScreen=new[]{bubble,body,name,arrow}.All(r=>Inside(r,report.width,report.height)),bodyWidth=line.lineText.rectTransform.rect.width,bodyHeight=line.lineText.rectTransform.rect.height,
                    bubble=new Box(bubble),body=new Box(body),name=new Box(name),indicator=new Box(arrow),bubbleHudOverlapArea=Overlap(bubble,main)+Overlap(bubble,sub),bodyHudOverlapArea=Overlap(body,main)+Overlap(body,sub),nameHudOverlapArea=Overlap(name,main)+Overlap(name,sub),indicatorHudOverlapArea=Overlap(arrow,main)+Overlap(arrow,sub)};
            };
            if(final)
            {
                foreach(var entry in entries)
                    foreach(bool passed in new[]{true,false})
                        results.Add(measure(entry.taskId+"/"+entry.variant+(passed?"/passed":"/failed"),entry.source,CombinedText(entry,passed)));
                int limit=RemoteQuizValidation.ExplanationMaxLength;
                string natural=("The sensor measures the physical state, then the controller decides how to respond. The actuator follows the command to change the output, and a new measurement shows whether the target has been reached. ").Substring(0,limit);
                string wide=string.Concat(Enumerable.Repeat("WWW MMM ",(limit+7)/8)).Substring(0,limit);
                foreach(var boundary in new[]{new Entry{roomId=room,taskId="boundary-natural-"+limit,type="sequence",after=natural},new Entry{roomId=room,taskId="boundary-wide-"+limit,type="sequence",after=wide}})
                {
                    foreach(bool passed in new[]{true,false})
                        results.Add(measure(boundary.taskId+(passed?"/passed":"/failed"),"boundary-runtime",CombinedText(boundary,passed)));
                    // Covers the maximum current opening independently of which stable hash a synthetic question selects.
                    results.Add(measure(boundary.taskId+"/max-prefix-20","boundary-max-prefix","Here's how it works: "+boundary.after));
                }
                foreach(string ending in new[]{"/passed","/failed"})
                {
                    var worstBranch=results.Where(r=>!r.source.StartsWith("boundary",StringComparison.Ordinal)&&r.id.EndsWith(ending,StringComparison.Ordinal)).OrderByDescending(r=>r.bodyHeight).ThenByDescending(r=>r.characters).First();
                    show(worstBranch.text);Save(camera,target,output+"/"+room+"-combined-longest-"+ending.Substring(1)+".png");
                }
                var worstFinal=results.OrderByDescending(r=>r.bodyHeight).ThenByDescending(r=>r.characters).First();
                show(worstFinal.text);Save(camera,target,output+"/"+room+"-combined-boundary-longest.png");
                report.results=results.ToArray();camera.targetTexture=null;
            }
            else
            {
            foreach(var entry in entries) results.Add(measure(entry.taskId+"/"+entry.variant,entry.source,entry.after));
            int limit = RemoteQuizValidation.ExplanationMaxLength;
            string natural=("The sensor measures the physical state, then the controller decides how to respond. The actuator follows the command to change the output, and a new measurement shows whether the target has been reached. ").Substring(0,limit);
            results.Add(measure("boundary-natural-"+limit,"boundary",natural));
            Save(camera,target,Output+"/"+room+"-boundary-"+limit+".png");
            string wide=string.Concat(Enumerable.Repeat("WWW MMM ",(limit+7)/8)).Substring(0,limit);
            results.Add(measure("boundary-wide-"+limit,"boundary",wide));
            results.Add(measure("previous-425","comparison",Old425));
            Save(camera,target,Output+"/"+room+"-previous-425.png");
            var worst=results.Where(r=>r.source=="local"||r.source=="cloud").OrderByDescending(r=>r.bodyHeight).First();
            show(worst.text);Save(camera,target,Output+"/"+room+"-longest-new.png");
            // Compare wrapping at different lengths; HUD intersections are not failures.
            foreach(int length in new[]{60,70,80,90,100,110,120,140,150,160,180,220,240,260})
            {
                results.Add(measure("reference-prefix-"+length,"threshold",Old425.Substring(0,length)));
                if(length==80||length==100)Save(camera,target,Output+"/"+room+"-reference-"+length+".png");
            }
            report.results=results.ToArray();
            camera.targetTexture=null;
            }
        }
        finally
        {
            if(target!=null) UnityEngine.Object.DestroyImmediate(target);
            EditorSceneManager.ClosePreviewScene(scene); report.previewClosed=true;
        }
        File.WriteAllText(output+(final?"/combined-bounds-":"/bounds-")+room+".json",Json(report));
        if(final)return room+": "+entries.Length+" explanations; "+results.Count+" combined measurements; screen failures="+results.Count(r=>!r.allInsideScreen)+"; TMP overflow="+results.Count(r=>r.overflow)+"; HUD overlap (informational only)="+results.Count(r=>r.nameHudOverlapArea>1||r.bodyHudOverlapArea>1||r.indicatorHudOverlapArea>1)+"; failures="+string.Join(",",results.Where(r=>!r.allInsideScreen||r.overflow).Select(r=>r.id+"/"+r.characters+" chars/"+r.lines+" lines"))+"; output="+output+"; preview closed.";
        return room+": "+entries.Length+" content; "+results.Count+" measurements; screen failures="+results.Count(r=>!r.allInsideScreen)+"; TMP overflow="+results.Count(r=>r.overflow)+"; HUD overlap (informational only)="+results.Count(r=>(r.source=="local"||r.source=="cloud")&&r.bubbleHudOverlapArea>1)+"; current-limit natural="+Json(results.First(r=>r.id=="boundary-natural-"+RemoteQuizValidation.ExplanationMaxLength))+"; preview closed.";
    }
    static IEnumerable<Entry> LegacyEntries(string room)
    {
        string path=Output+"/explanation-measurements.tsv";
        if(!File.Exists(path))yield break;
        foreach(var columns in File.ReadAllLines(path).Select(row=>row.Split('\t')).Where(c=>c[1]==room))
            yield return new Entry{source=columns[0],roomId=columns[1],taskId=columns[2],variant=int.Parse(columns[3]),type="sequence",after=Encoding.UTF8.GetString(Convert.FromBase64String(columns[4]))};
    }
    static IEnumerable<Entry> CurrentEntries(string room)
    {
        var training=JsonUtility.FromJson<TrainingFile>(File.ReadAllText("Assets/Resources/Training/training.json"));
        var data=training.rooms.Single(value=>value.roomId==room);
        foreach(var objective in data.learningObjectives)
            foreach(var step in objective.tests)
            {
                var variants=new List<int>{0};
                if(step.variants!=null)variants.AddRange(step.variants.Where(value=>value!=null).Select(value=>value.variantIndex));
                foreach(int variant in variants.Distinct())
                {
                    var resolved=step.ResolveVariant(variant);
                    if(!ConceptMiniGameFeedbackPresenter.Supports(resolved))continue;
                    string explanation=Explanation(resolved);
                    if(string.IsNullOrWhiteSpace(explanation))throw new InvalidOperationException("Missing explanation: "+room+"/"+step.TaskId+"/"+variant);
                    yield return new Entry{source="local-current",roomId=room,taskId=resolved.TaskId,type=resolved.NormalizedType,variant=variant,after=explanation};
                }
            }
        if(File.Exists(CloudSnapshot))
        {
            // Coplay compiles this helper dynamically. Unity's native JsonUtility can
            // leave arrays of these temporary helper types unset; managed JSON avoids that.
            CloudChanges snapshot;
            var serializer=new System.Runtime.Serialization.Json.DataContractJsonSerializer(typeof(CloudChanges));
            using(var input=new MemoryStream(Encoding.UTF8.GetBytes(File.ReadAllText(CloudSnapshot))))
                snapshot=(CloudChanges)serializer.ReadObject(input);
            if(snapshot?.changes==null||snapshot.changes.Length!=snapshot.changedCount)
                throw new InvalidDataException("Cloud snapshot changes must match changedCount: "+CloudSnapshot);
            if(snapshot.changes.Any(value=>value==null||string.IsNullOrWhiteSpace(value.roomId)||string.IsNullOrWhiteSpace(value.taskId)||string.IsNullOrWhiteSpace(value.type)||string.IsNullOrWhiteSpace(value.after)))
                throw new InvalidDataException("Cloud snapshot contains an incomplete explanation: "+CloudSnapshot);
            foreach(var entry in snapshot.changes.Where(value=>value.roomId==room))
                yield return new Entry{source="cloud-snapshot-humanized",roomId=room,taskId=entry.taskId,type=entry.type,after=entry.after};
        }
        else
        {
            foreach(var entry in LegacyEntries(room).Where(value=>value.source=="cloud"))
            {
                entry.source="cloud-snapshot-legacy-tsv";
                yield return entry;
            }
        }
    }
    static string Explanation(TrainingMiniGameStepData step)
    {
        switch(step.NormalizedType)
        {
            case "hotspot":return step.hotspotTask?.explanation;
            case "sequence":return step.sequenceTask?.explanation;
            case "assembly":return step.assemblyTask?.explanation;
            default:return null;
        }
    }
    static string CombinedText(Entry entry,bool passed)
    {
        var step=new TrainingMiniGameStepData{type=entry.type};
        switch(entry.type)
        {
            case "hotspot":step.hotspotTask=new HotspotTaskData{taskId=entry.taskId,explanation=entry.after};break;
            case "sequence":step.sequenceTask=new SequenceTaskData{taskId=entry.taskId,explanation=entry.after};break;
            case "assembly":step.assemblyTask=new AssemblyTaskData{taskId=entry.taskId,explanation=entry.after};break;
            default:throw new InvalidOperationException("Unsupported measured question type: "+entry.type);
        }
        var result=new MiniGameResult();
        if(passed)result.RecordAttempt(true);
        else for(int attempt=0;attempt<MiniGameResult.MaxAttempts;attempt++)result.RecordAttempt(false);
        if(!ConceptMiniGameFeedbackPresenter.TryBuild(step,entry.roomId,result,0,out var feedback))
            throw new InvalidOperationException("Unable to build combined feedback: "+entry.roomId+"/"+entry.taskId);
        string speakerPrefix=feedback.MentorName+": ";
        if(!feedback.Line.StartsWith(speakerPrefix,StringComparison.Ordinal))throw new InvalidOperationException("Combined feedback has no expected speaker prefix.");
        return feedback.Line.Substring(speakerPrefix.Length);
    }
    static Rect ScreenRect(RectTransform rect, Camera camera)
    {
        var points=new Vector3[4];rect.GetWorldCorners(points);var screen=points.Select(p=>camera.WorldToScreenPoint(p)).ToArray();
        return Rect.MinMaxRect(screen.Min(p=>p.x),screen.Min(p=>p.y),screen.Max(p=>p.x),screen.Max(p=>p.y));
    }
    static bool Inside(Rect r,int width,int height)=>r.xMin>=-1&&r.yMin>=-1&&r.xMax<=width+1&&r.yMax<=height+1;
    static float Overlap(Rect a,Rect b)=>Mathf.Max(0,Mathf.Min(a.xMax,b.xMax)-Mathf.Max(a.xMin,b.xMin))*Mathf.Max(0,Mathf.Min(a.yMax,b.yMax)-Mathf.Max(a.yMin,b.yMin));
    static string Json(object value)
    {
        if(value==null)return "null";
        if(value is string)return "\""+((string)value).Replace("\\","\\\\").Replace("\"","\\\"").Replace("\r","\\r").Replace("\n","\\n")+"\"";
        if(value is bool)return (bool)value?"true":"false";
        if(value.GetType().IsPrimitive)return Convert.ToString(value,CultureInfo.InvariantCulture);
        if(value is Array)return "["+string.Join(",",((Array)value).Cast<object>().Select(Json))+"]";
        return "{"+string.Join(",",value.GetType().GetFields(BindingFlags.Instance|BindingFlags.Public).Select(f=>Json(f.Name)+":"+Json(f.GetValue(value))))+"}";
    }
    static void Save(Camera camera,RenderTexture target,string path)
    {
        var previous=RenderTexture.active;Texture2D image=null;
        try{camera.Render();RenderTexture.active=target;image=new Texture2D(target.width,target.height,TextureFormat.RGB24,false);image.ReadPixels(new Rect(0,0,target.width,target.height),0,0);image.Apply();File.WriteAllBytes(path,image.EncodeToPNG());}
        finally{RenderTexture.active=previous;if(image!=null)UnityEngine.Object.DestroyImmediate(image);}
    }
}
