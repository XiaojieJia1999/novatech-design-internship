using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Object = UnityEngine.Object;

public static class DialogueHistoryUiValidation
{
    static int checks;
    static void Check(bool value, string message) { if (!value) throw new Exception(message); checks++; }
    static object Call(object target, string method, params object[] args) => target.GetType().GetMethod(method, BindingFlags.NonPublic | BindingFlags.Instance).Invoke(target, args);
    static object Field(object target, string field) => target.GetType().GetField(field, BindingFlags.NonPublic | BindingFlags.Instance).GetValue(target);
    static float RecordBottom(DialogueHistoryManager manager, ScrollRect scroll, string id)
    {
        var filtered = (List<int>)Field(manager, "_filtered");
        int start = (int)Field(manager, "_renderedStartIndex");
        int end = (int)Field(manager, "_renderedEndIndex");
        var records = manager.ExportEntries();
        for (int i = start; i < end; i++)
        {
            if (records[filtered[i]].id != id) continue;
            var corners = new Vector3[4];
            ((RectTransform)scroll.content.GetChild(i-start)).GetWorldCorners(corners);
            Check(true, "Anchor record remains in overlapping window");
            return scroll.viewport.InverseTransformPoint(corners[0]).y;
        }
        throw new Exception("Paging removed the anchored record");
    }
    [MenuItem("Tools/Dialogue/Validate History Timeline UI")]
    private static void ValidateFromMenu() { Debug.Log(Execute()); }

    public static string Execute()
    {
        if (EditorApplication.isPlaying) throw new Exception("Edit mode required");
        checks = 0;
        var active = SceneManager.GetActiveScene();
        var scene = EditorSceneManager.NewPreviewScene();
        var selection = EventSystem.current != null ? EventSystem.current.currentSelectedGameObject : null;
        var previousManager = DialogueHistoryManager.Instance;
        var instanceField = typeof(DialogueHistoryManager).GetField("<Instance>k__BackingField", BindingFlags.NonPublic | BindingFlags.Static);
        GameObject holder = null;
        try
        {
            holder = new GameObject("HistoryUiValidationManager");
            holder.SetActive(false);
            SceneManager.MoveGameObjectToScene(holder, scene);
            var manager = holder.AddComponent<DialogueHistoryManager>();
            var canvasObject = new GameObject("HistoryValidationCanvas", typeof(RectTransform), typeof(Canvas));
            SceneManager.MoveGameObjectToScene(canvasObject, scene);
            var canvas = canvasObject.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.WorldSpace;
            ((RectTransform)canvas.transform).sizeDelta = new Vector2(1920, 1080);
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Resources/UI/DialogueHistory/HistoryPanel.prefab");
            Check(prefab != null, "Panel resource missing");
            var panel = Object.Instantiate(prefab, canvas.transform);
            panel.SetActive(false);
            var view = panel.GetComponent<DialogueHistoryPanelView>();
            var scroll = panel.transform.Find("ScrollView").GetComponent<ScrollRect>();
            manager.historyPanel = panel;
            manager.historyContent = scroll.content;
            manager.historyLinePrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Resources/UI/DialogueHistory/HistoryLine.prefab");
            panel.transform.Find("TimelineFilters").SetSiblingIndex(1);
            instanceField.SetValue(null, manager);
            Check(view.dayDropdown != null && view.activityDropdown != null && view.searchInput != null && view.rangeFields != null, "Filter references incomplete");
            var records = new List<DialogueHistoryEntry>();
            for (int i = 0; i < 430; i++)
                records.Add(new DialogueHistoryEntry { id = "entry" + i, storyDay = i / 150 + 1,
                    activityId = i % 2 == 0 ? "iot" : "cps", activityName = i % 2 == 0 ? "IoT" : "CPS",
                    sessionId = "session" + i / 12, speaker = "Instructor", kind = "line",
                    text = i % 7 == 0 ? "Sensors transform a physical signal into measurable data. " + string.Join(" ", Enumerable.Repeat("Consider the input signal and feedback loop.", 8)) : "A feedback loop connects measurement to control. Record " + i });
            manager.ImportEntries(records);
            manager.OpenHistory();
            Check(manager.RecordCount == 430 && manager.FilteredRecordCount == 430, "Initial count");
            Check(ReferenceEquals(Call(manager,"ResolveHistoryScroll"), scroll), "Reordering filters must not bind a dropdown ScrollRect");
            Check(scroll.content.Cast<Transform>().Count(t => t.gameObject.activeSelf) == 200, "Expected 200 pooled visible rows");
            Check(Mathf.Abs(scroll.verticalNormalizedPosition) < .01f, "Opening latest not at bottom");
            foreach (Transform row in scroll.content)
            {
                var text = row.GetComponent<TMP_Text>();
                Check(((RectTransform)row).rect.height + 1 >= text.preferredHeight, "Long row overlaps next row");
            }
            scroll.verticalNormalizedPosition = 1;
            Canvas.ForceUpdateCanvases();
            var anchorBefore = Call(manager, "CaptureReadingAnchor");
            string anchorId = (string)anchorBefore.GetType().GetField("id").GetValue(anchorBefore);
            float anchorY = (float)anchorBefore.GetType().GetField("bottom").GetValue(anchorBefore);
            Call(manager, "ShowOlderHistoryWindow");
            Check(Mathf.Abs(RecordBottom(manager, scroll, anchorId) - anchorY) < 1, "Older page moved the anchored body after removing its heading");
            Check((int)Field(manager,"_renderedStartIndex") == 130, "Older page step");
            scroll.verticalNormalizedPosition = 0;
            Canvas.ForceUpdateCanvases();
            anchorBefore = Call(manager, "CaptureReadingAnchor");
            anchorId = (string)anchorBefore.GetType().GetField("id").GetValue(anchorBefore);
            anchorY = (float)anchorBefore.GetType().GetField("bottom").GetValue(anchorBefore);
            Call(manager, "ShowNewerHistoryWindow");
            Check(Mathf.Abs(RecordBottom(manager, scroll, anchorId) - anchorY) < 1, "Newer page moved the anchored body");
            manager.ShowLatestHistoryWindow();
            scroll.verticalNormalizedPosition = .6f;
            Canvas.ForceUpdateCanvases();
            Vector2 beforeAppend = scroll.content.anchoredPosition;
            manager.AddLine("Instructor", "A new line while reading.", new DialogueHistoryContext { storyDay=3,activityId="iot",activityName="IoT",sessionId="new" });
            Check(Vector2.Distance(beforeAppend, scroll.content.anchoredPosition) < 1, "New line forced jump while reading");
            manager.CloseHistory();
            manager.OpenHistory();
            Check(Vector2.Distance(beforeAppend, scroll.content.anchoredPosition) < 1, "Close/open lost reading location");
            view.dayDropdown.value = view.dayDropdown.options.FindIndex(o => o.text == "Day 1");
            Check(manager.FilteredRecordCount == 150, "Day dropdown not wired");
            view.activityDropdown.value = view.activityDropdown.options.FindIndex(o => o.text == "IoT");
            Check(manager.FilteredRecordCount == 75, "Activity AND day not wired");
            view.searchInput.text = "SENSORS";
            Check(manager.FilteredRecordCount == 11, "Search across complete history failed");
            view.searchInput.text = "no such phrase";
            Check(manager.FilteredRecordCount == 0 && view.emptyText.gameObject.activeSelf, "No results message missing");
            manager.CloseHistory();
            manager.AddLine("Instructor", "no such phrase", new DialogueHistoryContext { storyDay=1,activityId="iot",activityName="IoT",sessionId="new-match" });
            manager.OpenHistory();
            Check(manager.FilteredRecordCount == 1 && scroll.content.Cast<Transform>().Count(t => t.gameObject.activeSelf) == 1,
                "A previously empty filter must render its first match when reopened");
            view.resetButton.onClick.Invoke();
            Check(manager.FilteredRecordCount == 432 && view.dayDropdown.value == 0 && view.SearchTerm == "", "Reset not wired");
            view.dayDropdown.value = 3;
            Check(view.rangeFields.activeSelf, "Range controls hidden");
            view.fromDayInput.text = "3";
            view.toDayInput.text = "2";
            Check(manager.FilteredRecordCount == 0 && view.emptyText.text.Contains("starting day"), "Invalid range message");
            view.fromDayInput.text = "2";
            Check(manager.FilteredRecordCount == 150, "Inclusive range wiring");
            view.resetButton.onClick.Invoke();
            manager.ImportEntries(new[] {
                new DialogueHistoryEntry { id="s1",storyDay=1,activityId="onboarding",activityName="Intro Quiz",sessionId="s1",speaker="Nick",text="Welcome to NovaTech. Let's start your internship." },
                new DialogueHistoryEntry { id="s2",storyDay=1,activityId="onboarding",activityName="Intro Quiz",sessionId="s1",speaker="You",text="I'm ready to begin." },
                new DialogueHistoryEntry { id="s3",storyDay=2,activityId="iot",activityName="IoT",sessionId="s2",speaker="Instructor",text="Which signal would you measure to monitor the room?" },
                new DialogueHistoryEntry { id="s4",storyDay=2,activityId="iot",activityName="IoT",sessionId="s2",kind="options",options=new List<string>{"Temperature sensor","Actuator output"},chosenIndex=0 },
                new DialogueHistoryEntry { id="s5",storyDay=2,activityId="iot",activityName="IoT",sessionId="s2",speaker="Instructor",text="Use that measurement as the input to your control loop." }
            });
            scroll.verticalNormalizedPosition = 1;
            Canvas.ForceUpdateCanvases();
            Capture(scene, canvas, "Temp/Coplay/HistoryReview/Timeline-All.png");
            view.dayDropdown.value = view.dayDropdown.options.FindIndex(o=>o.text=="Day 2");
            view.activityDropdown.value = view.activityDropdown.options.FindIndex(o=>o.text=="IoT");
            Capture(scene, canvas, "Temp/Coplay/HistoryReview/Timeline-Filtered.png");
            Check(view.dayDropdown.template != null && view.dayDropdown.itemText != null
                && view.activityDropdown.template != null && view.activityDropdown.itemText != null, "Native dropdown templates incomplete");
            manager.CloseHistory();
            Check(!panel.activeSelf, "Close button state");
            return "PASS: " + checks + " UI/layout/pagination/filter assertions; screenshots in Temp/Coplay/HistoryReview. Active scene preserved: " + (SceneManager.GetActiveScene()==active);
        }
        finally
        {
            instanceField.SetValue(null, previousManager);
            if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(selection);
            EditorSceneManager.ClosePreviewScene(scene);
        }
    }

    static void Capture(Scene scene, Canvas canvas, string path)
    {
        foreach(var scroll in canvas.GetComponentsInChildren<ScrollRect>()) Call(scroll, "LateUpdate");
        foreach(var t in canvas.GetComponentsInChildren<Transform>(true)) t.gameObject.layer=31;
        canvas.transform.position=Vector3.zero;
        var go = new GameObject("HistoryValidationCamera",typeof(Camera));
        SceneManager.MoveGameObjectToScene(go,scene);
        var camera=go.GetComponent<Camera>();
        camera.scene=scene;
        camera.transform.position=new Vector3(0,0,-10);
        camera.orthographic=true;
        camera.orthographicSize=540;
        camera.cullingMask=1<<31;
        camera.clearFlags=CameraClearFlags.SolidColor;
        camera.backgroundColor=new Color(.12f,.14f,.16f);
        var rt=new RenderTexture(1920,1080,24);
        var old=RenderTexture.active;
        Texture2D png=null;
        try
        {
            camera.targetTexture=rt; camera.Render(); RenderTexture.active=rt;
            png=new Texture2D(1920,1080,TextureFormat.RGB24,false);
            png.ReadPixels(new Rect(0,0,1920,1080),0,0); png.Apply();
            Directory.CreateDirectory(Path.GetDirectoryName(path)); File.WriteAllBytes(path,png.EncodeToPNG());
        }
        finally
        {
            RenderTexture.active=old; camera.targetTexture=null;
            if(png!=null) Object.DestroyImmediate(png);
            Object.DestroyImmediate(rt); Object.DestroyImmediate(go);
        }
    }
}
