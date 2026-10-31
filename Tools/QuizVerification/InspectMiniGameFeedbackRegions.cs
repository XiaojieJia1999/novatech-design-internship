using System;
using System.IO;
using System.Linq;
using System.Text;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

public static class InspectMiniGameFeedbackRegions
{
    public static string Execute()
    {
        if (Application.isPlaying) throw new InvalidOperationException("Requires Edit Mode.");
        var report = new StringBuilder();
        foreach (string room in new[] { "RoomMechantronics", "RoomIoT", "RoomCPS", "RoomBigData" })
        {
            string path = "Assets/Scenes/" + room + ".unity";
            var scene = EditorSceneManager.OpenPreviewScene(path);
            try
            {
                report.AppendLine(room);
                foreach (var c in scene.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<MonoBehaviour>(true)))
                {
                    TMP_Text feedback = c is HotspotMinigameController h ? h.feedbackText
                        : c is SequenceMinigameController s ? s.feedbackText
                        : c is AssemblyMinigameController a ? a.feedbackText : null;
                    if (feedback == null) continue;
                    var panel = feedback.GetComponentInParent<ProductDesignMiniGamePanelTheme>(true);
                    for (Transform p = panel.transform; p != null; p = p.parent) p.gameObject.SetActive(true);
                    Canvas.ForceUpdateCanvases();
                    LayoutRebuilder.ForceRebuildLayoutImmediate((RectTransform)panel.transform);
                    report.AppendLine("PANEL " + panel.name + " " + ((RectTransform)panel.transform).rect);
                    report.AppendLine(c.GetType().Name + " controller=" + PathOf(c.transform));
                    report.AppendLine("THEME " + EditorJsonUtility.ToJson(panel));
                    foreach (RectTransform rect in panel.GetComponentsInChildren<RectTransform>(true))
                    {
                        if (rect.parent != panel.transform && rect != feedback.rectTransform) continue;
                        var text = rect.GetComponent<TMP_Text>();
                        var img = rect.GetComponent<Image>();
                        report.AppendLine(PathOf(rect) + " active=" + rect.gameObject.activeSelf + " rect=" + rect.rect
                            + " anchors=" + rect.anchorMin + "/" + rect.anchorMax + " pos=" + rect.anchoredPosition + " size=" + rect.sizeDelta
                            + (text == null ? "" : " font=" + text.fontSize + " auto=" + text.enableAutoSizing + " color=" + text.color + " margin=" + text.margin + " text=" + text.text.Replace("\n", " | "))
                            + (img == null ? "" : " image=" + img.color));
                    }
                }
            }
            finally { EditorSceneManager.ClosePreviewScene(scene); }
        }
        Directory.CreateDirectory("Temp/FeedbackScroll");
        File.WriteAllText("Temp/FeedbackScroll/before-inspection.txt", report.ToString());
        return "Inspected 12 feedback regions in disposable previews. Report: Temp/FeedbackScroll/before-inspection.txt";
    }
    static string PathOf(Transform t) => t.parent == null ? t.name : PathOf(t.parent) + "/" + t.name;
}
