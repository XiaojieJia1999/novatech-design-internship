using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

[CustomEditor(typeof(DialogueHighlightAuthoring))]
public sealed class DialogueHighlightAuthoringEditor : Editor
{
    private readonly Dictionary<string, bool> lineFoldouts = new Dictionary<string, bool>();

    public override void OnInspectorGUI()
    {
        DialogueHighlightAuthoring authoring = (DialogueHighlightAuthoring)target;
        TeachingFullScreenPage page = authoring.GetComponent<TeachingFullScreenPage>();
        string stepId = page == null ? string.Empty : page.stepId;

        EditorGUILayout.LabelField("Dialogue Highlight Bindings", EditorStyles.boldLabel);
        using (new EditorGUI.DisabledScope(true))
        {
            EditorGUILayout.TextField("Teaching Step", stepId);
        }

        if (page == null || string.IsNullOrWhiteSpace(stepId))
        {
            EditorGUILayout.HelpBox("This authoring component must be on the same prefab root as a TeachingFullScreenPage with a stepId.", MessageType.Error);
            return;
        }

        DialogueHighlightRegion[] regions = authoring.GetComponentsInChildren<DialogueHighlightRegion>(true)
            .OrderBy(region => region.DisplayName, StringComparer.OrdinalIgnoreCase)
            .ToArray();

        DrawRegions(authoring, regions);
        EditorGUILayout.Space(8f);
        DrawDialogueBindings(authoring, stepId, regions);
    }

    public void OnSceneGUI()
    {
        DialogueHighlightAuthoring authoring = (DialogueHighlightAuthoring)target;
        DialogueHighlightRegion[] regions = authoring.GetComponentsInChildren<DialogueHighlightRegion>(true);
        for (int i = 0; i < regions.Length; i++)
        {
            DrawRegionOutline(regions[i], false);
        }
    }

    private static void DrawRegions(DialogueHighlightAuthoring authoring, DialogueHighlightRegion[] regions)
    {
        EditorGUILayout.LabelField("Editable Highlight Regions", EditorStyles.boldLabel);
        if (regions.Length == 0)
        {
            EditorGUILayout.HelpBox("No regions exist yet. Add one, then use Unity's Rect Tool in Prefab Mode to position it.", MessageType.Info);
        }

        for (int i = 0; i < regions.Length; i++)
        {
            DialogueHighlightRegion region = regions[i];
            using (new EditorGUILayout.HorizontalScope())
            {
                using (new EditorGUI.DisabledScope(true))
                {
                    EditorGUILayout.ObjectField(region.DisplayName, region, typeof(DialogueHighlightRegion), true);
                }
                if (GUILayout.Button("Select", GUILayout.Width(56f)))
                {
                    Selection.activeGameObject = region.gameObject;
                }

                if (GUILayout.Button("Delete", GUILayout.Width(56f)))
                {
                    Undo.RecordObject(authoring, "Delete dialogue highlight region");
                    authoring.RemoveRegionReferences(region);
                    Undo.DestroyObjectImmediate(region.gameObject);
                    EditorUtility.SetDirty(authoring);
                    GUIUtility.ExitGUI();
                }
            }
        }

        if (GUILayout.Button("Add Highlight Region"))
        {
            CreateRegion(authoring);
        }
    }

    private void DrawDialogueBindings(
        DialogueHighlightAuthoring authoring,
        string stepId,
        DialogueHighlightRegion[] regions)
    {
        IReadOnlyList<DialogueHighlightYarnLine> lines = DialogueHighlightYarnIndex.GetLines(stepId);
        EditorGUILayout.LabelField("Yarn Dialogue", EditorStyles.boldLabel);
        EditorGUILayout.LabelField("The text below is read live from the current Yarn source; only the stable line ID is stored in this prefab.", EditorStyles.wordWrappedMiniLabel);

        if (lines.Count == 0)
        {
            EditorGUILayout.HelpBox($"No Yarn dialogue was found after <<TeachFullScreenStep {stepId}>>.", MessageType.Warning);
            return;
        }

        int missingIdCount = lines.Count(line => string.IsNullOrWhiteSpace(line.LineId));
        if (missingIdCount > 0)
        {
            EditorGUILayout.HelpBox($"{missingIdCount} dialogue line(s) do not have a stable #line ID yet. Add IDs before binding them.", MessageType.Warning);
            if (GUILayout.Button("Add Stable IDs To These Yarn Lines"))
            {
                int added = DialogueHighlightYarnIndex.EnsureStableLineIds(stepId);
                Debug.Log($"Added {added} stable Yarn line IDs for teaching step '{stepId}'.");
                Repaint();
                GUIUtility.ExitGUI();
            }
        }

        HashSet<string> currentLineIds = new HashSet<string>(
            lines.Where(line => !string.IsNullOrWhiteSpace(line.LineId)).Select(line => line.LineId),
            StringComparer.Ordinal);

        for (int lineIndex = 0; lineIndex < lines.Count; lineIndex++)
        {
            DialogueHighlightYarnLine line = lines[lineIndex];
            string foldoutKey = $"{stepId}|{line.AssetPath}|{line.SourceLineIndex}";
            bool hasBinding = !string.IsNullOrWhiteSpace(line.LineId)
                && authoring.Bindings.Any(binding => string.Equals(binding.LineId, line.LineId, StringComparison.Ordinal));
            bool expanded = lineFoldouts.TryGetValue(foldoutKey, out bool storedExpanded)
                ? storedExpanded
                : hasBinding;

            using (new EditorGUILayout.VerticalScope(EditorStyles.helpBox))
            {
                expanded = EditorGUILayout.Foldout(expanded, $"{line.Speaker}: {line.Text}", true, EditorStyles.foldoutHeader);
                lineFoldouts[foldoutKey] = expanded;
                if (!expanded)
                {
                    continue;
                }

                using (new EditorGUI.DisabledScope(true))
                {
                    EditorGUILayout.TextField("Yarn Line ID", string.IsNullOrWhiteSpace(line.LineId) ? "Missing #line ID" : line.LineId);
                }

                if (string.IsNullOrWhiteSpace(line.LineId))
                {
                    continue;
                }

                if (string.Equals(line.Speaker, "You", StringComparison.OrdinalIgnoreCase))
                {
                    EditorGUILayout.HelpBox("Player lines clear the mentor highlight and cannot be bound to a region.", MessageType.Info);
                    continue;
                }

                if (regions.Length == 0)
                {
                    EditorGUILayout.HelpBox("Add at least one highlight region before creating a binding.", MessageType.Info);
                    continue;
                }

                EditorGUI.indentLevel++;
                for (int regionIndex = 0; regionIndex < regions.Length; regionIndex++)
                {
                    DialogueHighlightRegion region = regions[regionIndex];
                    bool bound = authoring.IsRegionBound(line.LineId, region);
                    bool nextBound = EditorGUILayout.ToggleLeft(region.DisplayName, bound);
                    if (nextBound != bound)
                    {
                        Undo.RecordObject(authoring, "Edit dialogue highlight binding");
                        authoring.SetRegionBound(line.LineId, region, nextBound);
                        EditorUtility.SetDirty(authoring);
                    }
                }
                EditorGUI.indentLevel--;
            }
        }

        List<string> missingBindings = authoring.Bindings
            .Where(binding => binding != null
                && !string.IsNullOrWhiteSpace(binding.LineId)
                && !currentLineIds.Contains(binding.LineId))
            .Select(binding => binding.LineId)
            .Distinct(StringComparer.Ordinal)
            .ToList();
        if (missingBindings.Count > 0)
        {
            EditorGUILayout.Space(6f);
            EditorGUILayout.HelpBox("Some saved mappings point to Yarn lines that no longer exist. Rebind them to a current line or remove them below.", MessageType.Error);
            for (int i = 0; i < missingBindings.Count; i++)
            {
                using (new EditorGUILayout.HorizontalScope())
                {
                    EditorGUILayout.LabelField(missingBindings[i]);
                    if (GUILayout.Button("Remove", GUILayout.Width(64f)))
                    {
                        Undo.RecordObject(authoring, "Remove missing dialogue binding");
                        authoring.RemoveBinding(missingBindings[i]);
                        EditorUtility.SetDirty(authoring);
                    }
                }
            }
        }
    }

    private static void CreateRegion(DialogueHighlightAuthoring authoring)
    {
        RectTransform root = authoring.transform as RectTransform;
        if (root == null)
        {
            Debug.LogError("DialogueHighlightAuthoring requires a RectTransform prefab root.");
            return;
        }

        Transform existingContainer = root.Find("DialogueHighlightRegions");
        RectTransform container;
        if (existingContainer is RectTransform existingRect)
        {
            container = existingRect;
        }
        else
        {
            GameObject containerObject = new GameObject("DialogueHighlightRegions", typeof(RectTransform));
            Undo.RegisterCreatedObjectUndo(containerObject, "Create dialogue highlight region container");
            container = containerObject.GetComponent<RectTransform>();
            Undo.SetTransformParent(container, root, "Parent dialogue highlight region container");
            container.anchorMin = Vector2.zero;
            container.anchorMax = Vector2.one;
            container.offsetMin = Vector2.zero;
            container.offsetMax = Vector2.zero;
            container.localScale = Vector3.one;
        }

        int suffix = authoring.GetComponentsInChildren<DialogueHighlightRegion>(true).Length + 1;
        GameObject regionObject = new GameObject($"HighlightRegion_{suffix}", typeof(RectTransform));
        Undo.RegisterCreatedObjectUndo(regionObject, "Create dialogue highlight region");
        RectTransform regionRect = regionObject.GetComponent<RectTransform>();
        Undo.SetTransformParent(regionRect, container, "Parent dialogue highlight region");
        regionRect.anchorMin = new Vector2(0.35f, 0.4f);
        regionRect.anchorMax = new Vector2(0.65f, 0.6f);
        regionRect.offsetMin = Vector2.zero;
        regionRect.offsetMax = Vector2.zero;
        regionRect.localScale = Vector3.one;

        DialogueHighlightRegion region = Undo.AddComponent<DialogueHighlightRegion>(regionObject);
        region.Configure($"region_{suffix}", $"Region {suffix}");
        EditorUtility.SetDirty(region);
        Selection.activeGameObject = regionObject;
    }

    internal static void DrawRegionOutline(DialogueHighlightRegion region, bool selected)
    {
        RectTransform rect = region?.RectTransform;
        if (rect == null)
        {
            return;
        }

        Vector3[] corners = new Vector3[4];
        rect.GetWorldCorners(corners);
        Color outline = selected ? new Color(1f, 0.74f, 0.08f, 1f) : new Color(1f, 0.74f, 0.08f, 0.75f);
        Color fill = new Color(1f, 0.65f, 0.05f, selected ? 0.13f : 0.055f);
        Handles.DrawSolidRectangleWithOutline(corners, fill, outline);
        Handles.Label(corners[1], region.DisplayName);
    }
}

[CustomEditor(typeof(DialogueHighlightRegion))]
public sealed class DialogueHighlightRegionEditor : Editor
{
    public override void OnInspectorGUI()
    {
        serializedObject.Update();
        EditorGUILayout.PropertyField(serializedObject.FindProperty("regionId"));
        EditorGUILayout.PropertyField(serializedObject.FindProperty("displayName"));
        serializedObject.ApplyModifiedProperties();
        EditorGUILayout.HelpBox("Use Unity's Rect Tool in Prefab Mode to move or resize this highlight region. The translucent orange rectangle is editor-only.", MessageType.Info);
    }

    public void OnSceneGUI()
    {
        DialogueHighlightAuthoringEditor.DrawRegionOutline((DialogueHighlightRegion)target, true);
    }
}
