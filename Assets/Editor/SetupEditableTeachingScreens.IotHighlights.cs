#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

public static partial class SetupEditableTeachingScreens
{
    private const string IotHighlightContainerName = "DialogueHighlightRegions";

    private static readonly string[] IotHighlightStepIds =
    {
        "iot_overview",
        "iot_connectivity",
        "iot_connectivity_options",
        "iot_connectivity_selection",
        "iot_edge_intro",
        "iot_cloud_intro",
        "iot_edge_cloud",
        "iot_protocols_mqtt",
        "iot_protocols_rest_coap",
        "iot_protocols_mqtt_rest_comparison",
        "iot_protocols_data_security",
        "iot_cloud_pipeline",
        "iot_cloud_ingest_store",
        "iot_cloud_process_action",
        "iot_architecture_flow",
        "iot_architecture_summary",
        "iot_requirements_overview",
        "iot_requirements_checklist",
        "iot_requirements_specification",
        "iot_testing_overview",
        "iot_testing_network_quality",
        "iot_testing_resilience_security",
        "iot_system_final_intro"
    };

    private sealed class IotHighlightRegionSpec
    {
        public string id;
        public string label;
        public string[] selectors;
        public bool useNormalizedRect;
        public Vector2 normalizedMin;
        public Vector2 normalizedMax;
        public float padding = 9f;
        public bool useExplicitRect;
        public string objectName;
        public Vector2 anchorMin;
        public Vector2 anchorMax;
        public Vector2 pivot = new Vector2(0.5f, 0.5f);
        public Vector2 anchoredPosition;
        public Vector2 sizeDelta;
        public Vector3 localEulerAngles;
        public Vector3 localScale = Vector3.one;
        public bool activeSelf = true;
    }

    private sealed class IotHighlightBindingSpec
    {
        public string lineId;
        public string[] regionIds;
    }

    private sealed class IotHighlightPageSpec
    {
        public string stepId;
        public IotHighlightRegionSpec[] regions;
        public IotHighlightBindingSpec[] bindings;
    }

    private sealed class IotHighlightRegionSnapshot
    {
        public string regionId;
        public string displayName;
        public string objectName;
        public Vector2 anchorMin;
        public Vector2 anchorMax;
        public Vector2 pivot;
        public Vector2 anchoredPosition;
        public Vector2 sizeDelta;
        public Vector3 localEulerAngles;
        public Vector3 localScale;
        public bool activeSelf;
    }

    private sealed class IotHighlightBindingSnapshot
    {
        public string lineId;
        public readonly List<string> regionIds = new List<string>();
    }

    private sealed class IotDialogueHighlightSnapshot
    {
        public readonly List<IotHighlightRegionSnapshot> regions = new List<IotHighlightRegionSnapshot>();
        public readonly List<IotHighlightBindingSnapshot> bindings = new List<IotHighlightBindingSnapshot>();
    }

    [MenuItem("Tools/Training/Add Stable IDs To IoT Dialogue Lines")]
    public static void AddIotDialogueLineIds()
    {
        int added = DialogueHighlightYarnIndex.EnsureStableLineIds(IotHighlightStepIds);
        DialogueHighlightYarnIndex.Invalidate();
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Debug.Log($"SetupEditableTeachingScreens: added {added} stable IoT dialogue line IDs.");
    }

    [MenuItem("Tools/Training/Install Level3 IoT Dialogue Highlights (Preserve Layout)")]
    public static void InstallIotDialogueHighlights()
    {
        int stableIdsAdded = DialogueHighlightYarnIndex.EnsureStableLineIds(IotHighlightStepIds);
        DialogueHighlightYarnIndex.Invalidate();

        Dictionary<string, IotHighlightPageSpec> specsByStep = BuildIotHighlightPageSpecs()
            .ToDictionary(spec => spec.stepId, StringComparer.Ordinal);
        List<string> issues = new List<string>();
        int changedPrefabs = 0;
        int createdRegions = 0;

        for (int i = 0; i < IotHighlightStepIds.Length; i++)
        {
            string stepId = IotHighlightStepIds[i];
            if (!specsByStep.TryGetValue(stepId, out IotHighlightPageSpec pageSpec))
            {
                issues.Add(stepId + ": missing dialogue-highlight specification");
                continue;
            }

            string path = GetPrefabPath(stepId);
            if (AssetDatabase.LoadAssetAtPath<GameObject>(path) == null)
            {
                issues.Add(stepId + ": missing prefab " + path);
                continue;
            }

            GameObject root = PrefabUtility.LoadPrefabContents(path);
            try
            {
                int pageCreatedRegions = 0;
                bool changed = InstallIotHighlightPage(root, pageSpec, issues, ref pageCreatedRegions);
                if (changed)
                {
                    PrefabUtility.SaveAsPrefabAsset(root, path);
                    changedPrefabs++;
                    createdRegions += pageCreatedRegions;
                }
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        ApplyIotDialogueHighlightSceneStyle();

        string summary = $"SetupEditableTeachingScreens: IoT dialogue highlights installed for {IotHighlightStepIds.Length} page(s). "
            + $"Stable line IDs added: {stableIdsAdded}; changed prefabs: {changedPrefabs}; new regions: {createdRegions}.";
        if (issues.Count > 0)
        {
            summary += "\nInstaller warnings:\n- " + string.Join("\n- ", issues);
        }
        Debug.Log(summary);
        Debug.Log(ValidateIotTeachingScreens());
    }

    private static bool InstallIotHighlightPage(
        GameObject root,
        IotHighlightPageSpec pageSpec,
        List<string> issues,
        ref int createdRegionCount)
    {
        bool changed = false;
        DialogueHighlightAuthoring authoring = root.GetComponent<DialogueHighlightAuthoring>();
        if (authoring == null)
        {
            authoring = root.AddComponent<DialogueHighlightAuthoring>();
            changed = true;
        }

        RectTransform container = EnsureIotHighlightContainer(root.transform, ref changed);
        Dictionary<string, DialogueHighlightRegion> regionsById = root
            .GetComponentsInChildren<DialogueHighlightRegion>(true)
            .Where(region => region != null && !string.IsNullOrWhiteSpace(region.RegionId))
            .GroupBy(region => region.RegionId, StringComparer.Ordinal)
            .ToDictionary(group => group.Key, group => group.First(), StringComparer.Ordinal);

        for (int i = 0; i < pageSpec.regions.Length; i++)
        {
            IotHighlightRegionSpec regionSpec = pageSpec.regions[i];
            if (regionsById.ContainsKey(regionSpec.id))
            {
                continue;
            }

            List<RectTransform> sources = regionSpec.useExplicitRect
                ? null
                : FindIotHighlightSources(root.transform, regionSpec.selectors);
            if (!regionSpec.useExplicitRect && sources.Count == 0)
            {
                issues.Add(pageSpec.stepId + ": no source object found for region " + regionSpec.id);
                continue;
            }

            GameObject regionObject = new GameObject(
                string.IsNullOrWhiteSpace(regionSpec.objectName)
                    ? "Highlight_" + SanitizeIotHighlightObjectName(regionSpec.id)
                    : regionSpec.objectName,
                typeof(RectTransform),
                typeof(DialogueHighlightRegion));
            RectTransform regionRect = regionObject.GetComponent<RectTransform>();
            regionRect.SetParent(container, false);
            PositionIotHighlightRegion(regionRect, container, sources, regionSpec);

            DialogueHighlightRegion region = regionObject.GetComponent<DialogueHighlightRegion>();
            region.Configure(regionSpec.id, regionSpec.label);
            regionsById.Add(regionSpec.id, region);
            createdRegionCount++;
            changed = true;
        }

        IReadOnlyList<DialogueHighlightYarnLine> lines = DialogueHighlightYarnIndex.GetLines(pageSpec.stepId);
        Dictionary<string, DialogueHighlightYarnLine> linesById = lines
            .Where(line => !string.IsNullOrWhiteSpace(line.LineId))
            .GroupBy(line => NormalizeIotHighlightLineId(line.LineId), StringComparer.Ordinal)
            .ToDictionary(group => group.Key, group => group.First(), StringComparer.Ordinal);

        // Migrate the original compound cloud sentence to the new one-card-per-line mapping.
        if (string.Equals(pageSpec.stepId, "iot_cloud_intro", StringComparison.Ordinal))
        {
            changed |= SetIotRegionBinding(
                authoring,
                "line:2a377ce2f322",
                "scale_value",
                regionsById,
                false);
            changed |= SetIotRegionBinding(
                authoring,
                "line:2a377ce2f322",
                "cloud_jobs",
                regionsById,
                false);
        }

        for (int i = 0; i < pageSpec.bindings.Length; i++)
        {
            IotHighlightBindingSpec bindingSpec = pageSpec.bindings[i];
            string normalizedLineId = NormalizeIotHighlightLineId(bindingSpec.lineId);
            if (!linesById.TryGetValue(normalizedLineId, out DialogueHighlightYarnLine line))
            {
                issues.Add(pageSpec.stepId + ": expected Emily line is missing: " + normalizedLineId);
                continue;
            }
            if (!string.Equals(line.Speaker, "Emily", StringComparison.OrdinalIgnoreCase))
            {
                issues.Add(pageSpec.stepId + ": highlight line belongs to " + line.Speaker + ", not Emily: " + normalizedLineId);
                continue;
            }

            for (int regionIndex = 0; regionIndex < bindingSpec.regionIds.Length; regionIndex++)
            {
                string regionId = bindingSpec.regionIds[regionIndex];
                if (!regionsById.TryGetValue(regionId, out DialogueHighlightRegion region))
                {
                    issues.Add(pageSpec.stepId + ": binding references missing region " + regionId);
                    continue;
                }
                if (!authoring.IsRegionBound(normalizedLineId, region))
                {
                    authoring.SetRegionBound(normalizedLineId, region, true);
                    changed = true;
                }
            }
        }

        if (changed)
        {
            EditorUtility.SetDirty(authoring);
            EditorUtility.SetDirty(root);
        }
        return changed;
    }

    private static bool SetIotRegionBinding(
        DialogueHighlightAuthoring authoring,
        string lineId,
        string regionId,
        Dictionary<string, DialogueHighlightRegion> regionsById,
        bool bound)
    {
        if (authoring == null || !regionsById.TryGetValue(regionId, out DialogueHighlightRegion region))
        {
            return false;
        }

        bool isBound = authoring.IsRegionBound(lineId, region);
        if (isBound == bound)
        {
            return false;
        }

        authoring.SetRegionBound(lineId, region, bound);
        return true;
    }

    private static RectTransform EnsureIotHighlightContainer(Transform root, ref bool changed)
    {
        Transform existing = root.Find(IotHighlightContainerName);
        RectTransform container = existing as RectTransform;
        if (container == null)
        {
            GameObject containerObject = new GameObject(IotHighlightContainerName, typeof(RectTransform));
            container = containerObject.GetComponent<RectTransform>();
            container.SetParent(root, false);
            container.anchorMin = Vector2.zero;
            container.anchorMax = Vector2.one;
            container.offsetMin = Vector2.zero;
            container.offsetMax = Vector2.zero;
            container.pivot = new Vector2(0.5f, 0.5f);
            changed = true;
        }
        container.SetAsLastSibling();
        return container;
    }

    private static List<RectTransform> FindIotHighlightSources(Transform root, string[] selectors)
    {
        List<RectTransform> matches = new List<RectTransform>();
        RectTransform[] candidates = root.GetComponentsInChildren<RectTransform>(true);
        for (int i = 0; i < candidates.Length; i++)
        {
            RectTransform candidate = candidates[i];
            if (candidate == root || IsInsideIotHighlightContainer(candidate))
            {
                continue;
            }

            for (int selectorIndex = 0; selectorIndex < selectors.Length; selectorIndex++)
            {
                if (IotHighlightSelectorMatches(candidate.name, selectors[selectorIndex]))
                {
                    if (!matches.Contains(candidate))
                    {
                        matches.Add(candidate);
                    }
                    break;
                }
            }
        }
        return matches;
    }

    private static bool IsInsideIotHighlightContainer(Transform candidate)
    {
        Transform current = candidate;
        while (current != null)
        {
            if (current.name == IotHighlightContainerName)
            {
                return true;
            }
            current = current.parent;
        }
        return false;
    }

    private static bool IotHighlightSelectorMatches(string objectName, string selector)
    {
        const string PrefixSelector = "prefix:";
        const string SuffixSelector = "suffix:";
        if (selector.StartsWith(PrefixSelector, StringComparison.Ordinal))
        {
            return objectName.StartsWith(selector.Substring(PrefixSelector.Length), StringComparison.Ordinal);
        }
        if (selector.StartsWith(SuffixSelector, StringComparison.Ordinal))
        {
            return objectName.EndsWith(selector.Substring(SuffixSelector.Length), StringComparison.Ordinal);
        }
        return string.Equals(objectName, selector, StringComparison.Ordinal);
    }

    private static void PositionIotHighlightRegion(
        RectTransform region,
        RectTransform container,
        List<RectTransform> sources,
        IotHighlightRegionSpec spec)
    {
        if (spec.useExplicitRect)
        {
            region.anchorMin = spec.anchorMin;
            region.anchorMax = spec.anchorMax;
            region.pivot = spec.pivot;
            region.anchoredPosition = spec.anchoredPosition;
            region.sizeDelta = spec.sizeDelta;
            region.localEulerAngles = spec.localEulerAngles;
            region.localScale = spec.localScale;
            region.gameObject.SetActive(spec.activeSelf);
            return;
        }

        Vector2 minimum = new Vector2(float.PositiveInfinity, float.PositiveInfinity);
        Vector2 maximum = new Vector2(float.NegativeInfinity, float.NegativeInfinity);
        Vector3[] corners = new Vector3[4];
        for (int i = 0; i < sources.Count; i++)
        {
            RectTransform source = sources[i];
            if (spec.useNormalizedRect && sources.Count == 1)
            {
                Rect rect = source.rect;
                float xMin = Mathf.Lerp(rect.xMin, rect.xMax, spec.normalizedMin.x);
                float xMax = Mathf.Lerp(rect.xMin, rect.xMax, spec.normalizedMax.x);
                float yMin = Mathf.Lerp(rect.yMin, rect.yMax, spec.normalizedMin.y);
                float yMax = Mathf.Lerp(rect.yMin, rect.yMax, spec.normalizedMax.y);
                corners[0] = source.TransformPoint(new Vector3(xMin, yMin, 0f));
                corners[1] = source.TransformPoint(new Vector3(xMin, yMax, 0f));
                corners[2] = source.TransformPoint(new Vector3(xMax, yMax, 0f));
                corners[3] = source.TransformPoint(new Vector3(xMax, yMin, 0f));
            }
            else
            {
                source.GetWorldCorners(corners);
            }

            for (int cornerIndex = 0; cornerIndex < corners.Length; cornerIndex++)
            {
                Vector3 local = container.InverseTransformPoint(corners[cornerIndex]);
                minimum = Vector2.Min(minimum, local);
                maximum = Vector2.Max(maximum, local);
            }
        }

        minimum -= Vector2.one * spec.padding;
        maximum += Vector2.one * spec.padding;
        region.anchorMin = new Vector2(0.5f, 0.5f);
        region.anchorMax = new Vector2(0.5f, 0.5f);
        region.pivot = new Vector2(0.5f, 0.5f);
        region.anchoredPosition = (minimum + maximum) * 0.5f;
        region.sizeDelta = maximum - minimum;
        region.localScale = Vector3.one;
        region.localRotation = Quaternion.identity;
    }

    private static string SanitizeIotHighlightObjectName(string value)
    {
        return string.IsNullOrWhiteSpace(value)
            ? "Region"
            : value.Replace(' ', '_').Replace('/', '_').Replace('\\', '_');
    }

    private static string NormalizeIotHighlightLineId(string lineId)
    {
        if (string.IsNullOrWhiteSpace(lineId))
        {
            return string.Empty;
        }
        string trimmed = lineId.Trim();
        return trimmed.StartsWith("line:", StringComparison.Ordinal) ? trimmed : "line:" + trimmed;
    }

    private static IotHighlightRegionSpec IotR(string id, string label, params string[] selectors)
    {
        return new IotHighlightRegionSpec
        {
            id = id,
            label = label,
            selectors = selectors,
            normalizedMin = Vector2.zero,
            normalizedMax = Vector2.one
        };
    }

    private static IotHighlightRegionSpec IotRS(
        string id,
        string label,
        string selector,
        Vector2 normalizedMin,
        Vector2 normalizedMax,
        float padding = 5f)
    {
        return new IotHighlightRegionSpec
        {
            id = id,
            label = label,
            selectors = new[] { selector },
            useNormalizedRect = true,
            normalizedMin = normalizedMin,
            normalizedMax = normalizedMax,
            padding = padding
        };
    }

    private static IotHighlightRegionSpec IotRM(
        string id,
        string label,
        string objectName,
        Vector2 anchorMin,
        Vector2 anchorMax,
        Vector2 anchoredPosition,
        Vector2 sizeDelta)
    {
        return new IotHighlightRegionSpec
        {
            id = id,
            label = label,
            selectors = Array.Empty<string>(),
            useExplicitRect = true,
            objectName = objectName,
            anchorMin = anchorMin,
            anchorMax = anchorMax,
            pivot = new Vector2(0.5f, 0.5f),
            anchoredPosition = anchoredPosition,
            sizeDelta = sizeDelta,
            localEulerAngles = Vector3.zero,
            localScale = Vector3.one,
            activeSelf = true
        };
    }

    private static IotHighlightBindingSpec IotB(string lineId, params string[] regionIds)
    {
        return new IotHighlightBindingSpec
        {
            lineId = NormalizeIotHighlightLineId(lineId),
            regionIds = regionIds
        };
    }

    private static IotHighlightPageSpec IotP(
        string stepId,
        IotHighlightRegionSpec[] regions,
        IotHighlightBindingSpec[] bindings)
    {
        return new IotHighlightPageSpec
        {
            stepId = stepId,
            regions = regions ?? Array.Empty<IotHighlightRegionSpec>(),
            bindings = bindings ?? Array.Empty<IotHighlightBindingSpec>()
        };
    }
}
#endif
