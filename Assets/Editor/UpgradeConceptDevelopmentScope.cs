using System;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>Installs only the shared Step 1 scope; retains existing scene layout and bindings.</summary>
public static class UpgradeConceptDevelopmentScope
{
    private const string ScenePath = "Assets/Scenes/ConceptDevelopmentRoom.unity";

    [MenuItem("Tools/Product Design/Install Level 9 Shared Function Scope")]
    public static void ExecuteFromMenu() => Debug.Log(Execute());

    public static string Execute()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
            throw new InvalidOperationException("Install function scope in Edit Mode.");
        Scene previous = SceneManager.GetActiveScene();
        Scene scene = SceneManager.GetSceneByPath(ScenePath);
        bool opened = !scene.IsValid() || !scene.isLoaded;
        if (opened) scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Additive);
        try
        {
            var controller = scene.GetRootGameObjects()
                .SelectMany(root => root.GetComponentsInChildren<ConceptDevelopmentMinigameController>(true)).Single();
            if (controller.scopeView != null)
                return "Shared scope already bound; preserved existing objects and Inspector adjustments.";
            Apply(controller);
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            return "Installed editable shared function scope above Step 1 methods; saved only ConceptDevelopmentRoom.";
        }
        finally
        {
            if (previous.IsValid() && previous.isLoaded) SceneManager.SetActiveScene(previous);
            if (opened) EditorSceneManager.CloseScene(scene, true);
        }
    }

    public static void Apply(ConceptDevelopmentMinigameController controller)
    {
        if (controller == null || controller.contentText == null || controller.methodVisualViewer == null)
            throw new InvalidOperationException("Existing content and gallery bindings are required.");
        if (controller.scopeView != null) return;
        Transform content = controller.contentText.transform.parent;
        if (content.Find("SubfunctionScope") != null)
            throw new InvalidOperationException("An unbound scope exists. Inspect or bind it before installing.");
        var root = Rect(content, "SubfunctionScope");
        Undo.RegisterCreatedObjectUndo(root.gameObject, "Add shared subfunction scope");
        root.SetSiblingIndex(controller.methodVisualViewer.transform.GetSiblingIndex());
        var surface = root.gameObject.AddComponent<Image>();
        surface.color = new Color(0.055f, 0.095f, 0.13f, 1f);
        surface.raycastTarget = false;
        var layout = root.gameObject.AddComponent<VerticalLayoutGroup>();
        var gallery = controller.methodVisualViewer.transform;
        var imageFrame = gallery.Find("ImageFrame") as RectTransform;
        var copy = gallery.Find("CopyAndControls") as RectTransform;
        int leftInset = imageFrame != null ? Mathf.Max(0, Mathf.RoundToInt(imageFrame.offsetMin.x)) : 20;
        int rightInset = copy != null ? Mathf.Max(0, Mathf.RoundToInt(-copy.offsetMax.x)) : 20;
        layout.padding = new RectOffset(leftInset, rightInset, 16, 16);
        layout.spacing = 8f;
        layout.childControlWidth = true;
        layout.childControlHeight = true;
        layout.childForceExpandWidth = true;
        layout.childForceExpandHeight = false;
        var scope = root.gameObject.AddComponent<ConceptDevelopmentScopeView>();
        var font = controller.contentText.font;
        var ink = new Color(0.91f, 0.95f, 0.98f, 1f);
        var header = Rect(root, "FunctionHeader");
        var row = header.gameObject.AddComponent<HorizontalLayoutGroup>();
        row.spacing = 20f;
        row.childControlWidth = true;
        row.childControlHeight = true;
        row.childForceExpandWidth = false;
        row.childForceExpandHeight = false;
        row.childAlignment = TextAnchor.MiddleLeft;
        scope.functionTitleText = Text(header, "FunctionTitle", font, 38f, ink);
        scope.functionTitleText.text = "Function name";
        scope.functionTitleText.fontStyle = FontStyles.Bold;
        var titleLayout = scope.functionTitleText.gameObject.AddComponent<LayoutElement>();
        titleLayout.minWidth = 0;
        titleLayout.flexibleWidth = 1;
        var buttonRect = Rect(header, "ToggleFunctionDetails");
        var buttonImage = buttonRect.gameObject.AddComponent<Image>();
        buttonImage.color = new Color(0.1f, 0.32f, 0.4f, 1f);
        var buttonLayout = buttonRect.gameObject.AddComponent<LayoutElement>();
        buttonLayout.minWidth = 350f;
        buttonLayout.preferredWidth = 350f;
        buttonLayout.minHeight = 52f;
        buttonLayout.preferredHeight = 52f;
        scope.toggleButton = buttonRect.gameObject.AddComponent<Button>();
        scope.toggleButton.targetGraphic = buttonImage;
        scope.toggleLabel = Text(buttonRect, "Label", font, 32f, ink);
        scope.toggleLabel.text = scope.expandLabel;
        scope.toggleLabel.alignment = TextAlignmentOptions.Center;
        var labelRect = scope.toggleLabel.rectTransform;
        labelRect.anchorMin = Vector2.zero;
        labelRect.anchorMax = Vector2.one;
        labelRect.offsetMin = new Vector2(8f, 4f);
        labelRect.offsetMax = new Vector2(-8f, -4f);
        scope.purposeText = Text(root, "Purpose", font, 32f, ink);
        scope.detailsText = Text(root, "FunctionDetails", font, 32f, ink);
        scope.detailsText.gameObject.SetActive(false);
        root.gameObject.SetActive(false);
        Undo.RecordObject(controller, "Bind shared subfunction scope");
        controller.scopeView = scope;
        EditorUtility.SetDirty(controller);
    }

    private static RectTransform Rect(Transform parent, string name)
    {
        var rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
        rect.SetParent(parent, false);
        rect.localScale = Vector3.one;
        return rect;
    }

    private static TMP_Text Text(Transform parent, string name, TMP_FontAsset font, float size, Color color)
    {
        var rect = Rect(parent, name);
        var text = rect.gameObject.AddComponent<TextMeshProUGUI>();
        text.font = font;
        text.fontSize = size;
        text.color = color;
        text.alignment = TextAlignmentOptions.TopLeft;
        text.textWrappingMode = TextWrappingModes.Normal;
        text.raycastTarget = false;
        text.text = string.Empty;
        return text;
    }
}
