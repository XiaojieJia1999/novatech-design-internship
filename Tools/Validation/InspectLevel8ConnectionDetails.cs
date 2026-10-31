using System;
using System.Linq;
using System.Reflection;
using System.Text;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

public static class InspectLevel8ConnectionDetails
{
    public static string Execute()
    {
        var scene = EditorSceneManager.OpenPreviewScene("Assets/Scenes/FunctionModelingRoom.unity");
        try
        {
            var c = scene.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<FunctionModelingMinigameController>(true)).Single();
            c.rootPanel.gameObject.SetActive(true);
            var canvas = c.rootPanel.GetComponentInParent<Canvas>();
            canvas.renderMode = RenderMode.WorldSpace;
            ((RectTransform)canvas.transform).sizeDelta = new Vector2(1920, 1080);
            canvas.transform.localScale = Vector3.one;
            c.BeginTargetedReview("connections");
            var task = JsonUtility.FromJson<FunctionModelingTaskData>(Resources.Load<TextAsset>(c.functionModelingJsonResourcePath).text);
            var connection = task.diagramConnections.First(x => x.prefilled);
            typeof(FunctionModelingWorkspaceView).GetMethod("ShowSelectedConnection", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(c.visualWorkspace, new object[] { connection });
            Canvas.ForceUpdateCanvases();
            LayoutRebuilder.ForceRebuildLayoutImmediate(c.rootPanel);
            var view = c.visualWorkspace;
            var scroll = view.selectedConnectionText.GetComponentInParent<ScrollRect>(true);
            var text = view.selectedConnectionText;
            var report = new StringBuilder();
            report.AppendLine("Details=" + view.selectedConnectionDetailsRoot.rect + "; viewport=" + scroll.viewport.rect + "; content=" + scroll.content.rect);
            report.AppendLine("Text=" + text.rectTransform.rect + "; preferred=" + text.preferredHeight + "; body=" + text.text);
            report.AppendLine("Diagram viewport offsets=" + c.diagramRenderer.diagramViewport.offsetMin + " / " + c.diagramRenderer.diagramViewport.offsetMax);
            ProductIllustratedPanelValidationUtility.Capture(scene, c.rootPanel,
                "LocalBackups/Level8ConnectionDetailsFix_20261006/before-selected.png",
                refresh: () => c.diagramRenderer.RefreshRoutesNow());
            return report.ToString();
        }
        finally { EditorSceneManager.ClosePreviewScene(scene); }
    }
}
