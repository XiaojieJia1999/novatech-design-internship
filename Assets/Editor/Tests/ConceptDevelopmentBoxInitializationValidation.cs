using System;
using System.Linq;
using System.Reflection;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Reproduces the Box's hidden initialization followed by ordinary layout cycles.
/// The probe never rebuilds a layout subtree or forces a TMP mesh before sampling.
/// </summary>
public static class ConceptDevelopmentBoxInitializationValidation
{
    private const BindingFlags PrivateInstance = BindingFlags.Instance | BindingFlags.NonPublic;
    private const string ScenePath = "Assets/Scenes/ConceptDevelopmentRoom.unity";

    [MenuItem("Tools/Training/Validate Level 9 Box Initialization")]
    public static void ExecuteFromMenu() => Debug.Log(Execute());

    public static string Execute()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
            throw new InvalidOperationException("Run the disposable-scene Box validation in Edit Mode.");

        Scene originalScene = SceneManager.GetActiveScene();
        int[] originalRoots = originalScene.GetRootGameObjects().Select(root => root.GetInstanceID()).OrderBy(id => id).ToArray();
        GameManager manager = GameManager.Instance;
        float? officialScore = manager != null ? manager.ConceptDevelopmentScore : (float?)null;
        float? totalScore = manager != null ? manager.AllScore : (float?)null;
        Scene preview = EditorSceneManager.OpenPreviewScene(ScenePath);
        int checks = 0;
        try
        {
            var controller = preview.GetRootGameObjects()
                .SelectMany(root => root.GetComponentsInChildren<ConceptDevelopmentMinigameController>(true)).Single();
            controller.gameObject.SetActive(false);
            var canvas = controller.GetComponentInParent<Canvas>();
            // A preview scene has no Game View. Supply only its viewport size;
            // do not initialize any row or tile RectTransform before the probe.
            canvas.renderMode = RenderMode.WorldSpace;
            var canvasRect = (RectTransform)canvas.transform;
            canvasRect.sizeDelta = new Vector2(1920f, 1080f);
            canvas.transform.localScale = Vector3.one;
            Check(controller.BeginTargetedReview("concept_generation"), "Box practice initializes while its parent is hidden", ref checks);
            var workspace = controller.workspaceView;
            Check(workspace != null, "The real scene binds the Box workspace", ref checks);
            var lateUpdate = typeof(ConceptDevelopmentWorkspaceView).GetMethod("LateUpdate", PrivateInstance);
            var showBox = typeof(ConceptDevelopmentMinigameController).GetMethod("ShowMorphologicalBox", PrivateInstance);
            string initialState = controller.CaptureSessionStateJson();

            controller.gameObject.SetActive(true);
            RunCycles(workspace, lateUpdate, "First hidden-to-visible Box", 2, ref checks);
            Check(controller.CaptureSessionStateJson() == initialState,
                "First Box layout leaves the initial practice session unchanged", ref checks);

            controller.gameObject.SetActive(false);
            showBox.Invoke(controller, null);
            controller.gameObject.SetActive(true);
            string reopenedState = controller.CaptureSessionStateJson();
            RunCycles(workspace, lateUpdate, "Reopened Box", 2, ref checks);

            float fixedWorkspaceWidth = ((RectTransform)workspace.transform).rect.width;
            var viewport = workspace.morphologyScroll.viewport;
            Vector2 originalViewportOffset = viewport.offsetMax;
            float wideTileWidth = ActiveTiles(workspace)[0].GetComponent<RectTransform>().rect.width;
            try
            {
                viewport.offsetMax = new Vector2(originalViewportOffset.x - 240f, originalViewportOffset.y);
                RunCycles(workspace, lateUpdate, "Viewport narrowed without changing workspace width", 2, ref checks);
                Check(Mathf.Approximately(fixedWorkspaceWidth, ((RectTransform)workspace.transform).rect.width)
                    && ActiveTiles(workspace)[0].GetComponent<RectTransform>().rect.width < wideTileWidth - 20f,
                    "A changed content width triggers Box reflow even when the workspace width is unchanged", ref checks);
            }
            finally { viewport.offsetMax = originalViewportOffset; }
            RunCycles(workspace, lateUpdate, "Viewport restored without changing workspace width", 2, ref checks);
            Check(Mathf.Abs(ActiveTiles(workspace)[0].GetComponent<RectTransform>().rect.width - wideTileWidth) < 1f,
                "Restoring the viewport restores the original method width", ref checks);

            canvasRect.sizeDelta = new Vector2(960f, 1080f);
            RunCycles(workspace, lateUpdate, "Narrow window", 1, ref checks);
            canvasRect.sizeDelta = new Vector2(1920f, 1080f);
            RunCycles(workspace, lateUpdate, "Window widened again", 2, ref checks);

            // Scrolling only exposes existing rows to the normal clipping/render
            // pipeline. It must not repair their layout or force text generation.
            foreach (float position in new[] { 1f, 0.5f, 0f })
            {
                workspace.morphologyScroll.verticalNormalizedPosition = position;
                RunCycles(workspace, lateUpdate, "Natural scroll position " + position, 2, ref checks);
            }
            Check(controller.CaptureSessionStateJson() == reopenedState, "Box layout and scrolling leave the reopened practice session unchanged", ref checks);
            if (manager != null)
                Check(manager.ConceptDevelopmentScore == officialScore && manager.AllScore == totalScore,
                    "Box layout validation does not change official scores", ref checks);
            Check(originalRoots.SequenceEqual(originalScene.GetRootGameObjects().Select(root => root.GetInstanceID()).OrderBy(id => id)),
                "Box validation leaves the user's active scene objects unchanged", ref checks);
            return $"PASS: {checks} Level 9 Box initialization checks. Hidden startup, reopen, independent viewport width, narrow/wide and scrolling use one normal layout cycle per sample; no forced subtree or TMP-mesh rebuild, no scene/player-save writes.";
        }
        finally { EditorSceneManager.ClosePreviewScene(preview); }
    }

    private static void RunCycles(ConceptDevelopmentWorkspaceView workspace, MethodInfo lateUpdate,
        string scenario, int expectedColumns, ref int checks)
    {
        for (int cycle = 0; cycle < 4; cycle++)
        {
            // This is deliberately the same ordering as the minimal bug
            // reproduction: LateUpdate, then one Canvas update, then read only.
            lateUpdate.Invoke(workspace, null);
            Canvas.ForceUpdateCanvases();
            var tiles = ActiveTiles(workspace);
            string phase = scenario + ", cycle " + cycle;
            Check(tiles.Length == 24, phase + ": all twenty-four methods are active", ref checks);
            foreach (var tile in tiles)
            {
                var grid = tile.transform.parent.GetComponent<GridLayoutGroup>();
                RectTransform methodArea = (RectTransform)grid.transform;
                RectTransform tileRect = (RectTransform)tile.transform;
                TMP_Text label = tile.label;
                string context = phase + ": " + tile.MethodId + "; workspace=" + ((RectTransform)workspace.transform).rect.width
                    + "; grid=" + methodArea.rect.width + "; cell=" + grid.cellSize
                    + "; tile=" + tileRect.rect.size + "; text=" + label.rectTransform.rect.size;
                Check(label.rectTransform.rect.width >= 200f, context + ": method names retain readable width", ref checks);
                Check(grid.constraintCount == expectedColumns && Mathf.Abs(tileRect.rect.width - grid.cellSize.x) < 1f
                    && Mathf.Abs(tileRect.rect.height - grid.cellSize.y) < 1f,
                    context + ": actual tile dimensions match the responsive grid", ref checks);
                float expectedWidth = (methodArea.rect.width - grid.padding.horizontal
                    - grid.spacing.x * (grid.constraintCount - 1)) / grid.constraintCount;
                Check(Mathf.Abs(grid.cellSize.x - expectedWidth) < 1f,
                    context + ": cells use their current parent width rather than a stale one", ref checks);
                // TMP legitimately defers meshes for clipped/off-screen labels.
                // Check natural meshes when present; never ForceMeshUpdate here.
                Check(label.textInfo.characterCount == 0 || label.textInfo.lineCount <= 3,
                    context + ": naturally generated text does not wrap into a column of letters", ref checks);
            }
        }
    }

    private static ConceptDevelopmentMethodThumbnail[] ActiveTiles(ConceptDevelopmentWorkspaceView workspace)
    {
        return workspace.morphologyPanel.GetComponentsInChildren<ConceptDevelopmentMethodThumbnail>(true)
            .Where(tile => tile.gameObject.activeInHierarchy).ToArray();
    }

    private static void Check(bool condition, string message, ref int checks)
    {
        if (!condition) throw new InvalidOperationException(message);
        checks++;
    }
}
