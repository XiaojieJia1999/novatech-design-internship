using System.Linq;
using System.Text;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class InspectLevel8Workspace
{
    public static string Execute()
    {
        var report = new StringBuilder();
        for (int i = 0; i < SceneManager.sceneCount; i++)
        {
            var open = SceneManager.GetSceneAt(i);
            report.AppendLine("Open scene: " + open.path + "; dirty=" + open.isDirty);
        }
        var scene = EditorSceneManager.OpenPreviewScene("Assets/Scenes/FunctionModelingRoom.unity");
        try
        {
            var controller = scene.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<FunctionModelingMinigameController>(true)).Single();
            report.AppendLine("Controller " + controller.name + "; panel=" + controller.rootPanel.name);
            foreach (var rect in controller.rootPanel.GetComponentsInChildren<RectTransform>(true)
                .Where(r => r == controller.rootPanel || r.parent == controller.rootPanel || r == controller.diagramRenderer.diagramRoot || r == controller.diagramRenderer.systemBoundary))
                report.AppendLine(rect.name + "; active=" + rect.gameObject.activeSelf + "; size=" + rect.sizeDelta + "; anchor=" + rect.anchorMin + "/" + rect.anchorMax + "; offsets=" + rect.offsetMin + "/" + rect.offsetMax);
            report.AppendLine("Renderer=" + controller.diagramRenderer.name + "; slots=" + controller.overallOptionSlots.Count + "/" + controller.subfunctionOptionSlots.Count);
            return report.ToString();
        }
        finally { EditorSceneManager.ClosePreviewScene(scene); }
    }
}
