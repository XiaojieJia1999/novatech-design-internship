#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

public static partial class SetupEditableTeachingScreens
{
    private const string BigDataHighlightContainerName = "DialogueHighlightRegions";
    private const int ExpectedBigDataDialogueLineCount = 170;
    private const int ExpectedBigDataPlayerLineCount = 34;

    private sealed class BdHighlightRegionSpec
    {
        public string id;
        public string label;
        public string[] selectors;
        public bool useNormalizedRect;
        public Vector2 normalizedMin;
        public Vector2 normalizedMax;
        public float padding = 10f;
    }

    private sealed class BdHighlightBindingSpec
    {
        public int lineIndex;
        public string[] regionIds;
    }

    private sealed class BdHighlightPageSpec
    {
        public string stepId;
        public BdHighlightRegionSpec[] regions;
        public BdHighlightBindingSpec[] bindings;
    }

    private sealed class BdHighlightRegionSnapshot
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

    private sealed class BdHighlightBindingSnapshot
    {
        public string lineId;
        public readonly List<string> regionIds = new List<string>();
    }

    private sealed class BigDataDialogueHighlightSnapshot
    {
        public readonly List<BdHighlightRegionSnapshot> regions = new List<BdHighlightRegionSnapshot>();
        public readonly List<BdHighlightBindingSnapshot> bindings = new List<BdHighlightBindingSnapshot>();
    }

    [MenuItem("Tools/Training/Install Level5 Big Data Dialogue Highlights (Preserve Layout)")]
    public static void InstallBigDataDialogueHighlights()
    {
        BdHighlightPageSpec[] pageSpecs = BuildBigDataHighlightPageSpecs();
        Dictionary<string, BdHighlightPageSpec> specsByStep = pageSpecs.ToDictionary(
            spec => spec.stepId,
            StringComparer.Ordinal);

        int stableIdsAdded = DialogueHighlightYarnIndex.EnsureStableLineIds(
            BigDataScreens.Select(screen => screen.stepId));
        DialogueHighlightYarnIndex.Invalidate();

        List<string> issues = new List<string>();
        int changedPrefabs = 0;
        int createdRegions = 0;
        for (int i = 0; i < BigDataScreens.Length; i++)
        {
            BdScreen definition = BigDataScreens[i];
            if (!specsByStep.TryGetValue(definition.stepId, out BdHighlightPageSpec pageSpec))
            {
                issues.Add(definition.stepId + ": missing dialogue-highlight specification");
                continue;
            }

            string path = GetBigDataPrefabPath(definition);
            if (!System.IO.File.Exists(path))
            {
                issues.Add(definition.stepId + ": missing prefab " + path);
                continue;
            }

            GameObject root = PrefabUtility.LoadPrefabContents(path);
            try
            {
                int pageCreatedRegions = 0;
                bool changed = InstallBigDataHighlightPage(root, pageSpec, issues, ref pageCreatedRegions);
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

        string summary = $"SetupEditableTeachingScreens: Big Data dialogue highlights installed. "
            + $"Stable line IDs added: {stableIdsAdded}; changed prefabs: {changedPrefabs}; "
            + $"new regions: {createdRegions}.";
        if (issues.Count > 0)
        {
            summary += "\nInstaller warnings:\n- " + string.Join("\n- ", issues);
        }

        Debug.Log(summary);
        Debug.Log(ValidateBigDataTeachingScreens());
    }

    [MenuItem("Tools/Training/Refresh Level5 Big Data Classification Dialogue Highlights")]
    public static void RefreshBigDataClassificationDialogueHighlights()
    {
        const string StepId = "bigdata_task_classification";
        int stableIdsAdded = DialogueHighlightYarnIndex.EnsureStableLineIds(StepId);
        DialogueHighlightYarnIndex.Invalidate();

        BdScreen definition = BigDataScreens.First(screen => screen.stepId == StepId);
        BdHighlightPageSpec pageSpec = BuildBigDataHighlightPageSpecs().First(spec => spec.stepId == StepId);
        string path = GetBigDataPrefabPath(definition);
        List<string> issues = new List<string>();
        int createdRegions = 0;
        bool changed = false;

        GameObject root = PrefabUtility.LoadPrefabContents(path);
        try
        {
            changed = InstallBigDataHighlightPage(root, pageSpec, issues, ref createdRegions);
            if (changed)
            {
                PrefabUtility.SaveAsPrefabAsset(root, path);
            }
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        string warningText = issues.Count == 0 ? string.Empty : "\n- " + string.Join("\n- ", issues);
        Debug.Log($"SetupEditableTeachingScreens: classification dialogue highlights refreshed. "
            + $"Changed: {changed}; stable IDs added: {stableIdsAdded}; new regions: {createdRegions}."
            + warningText);
        Debug.Log(ValidateBigDataTeachingScreens());
    }

    private static bool InstallBigDataHighlightPage(
        GameObject root,
        BdHighlightPageSpec pageSpec,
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

        changed |= RemoveLegacyBigDataClassificationHighlightRegions(root, pageSpec.stepId, authoring);
        RectTransform container = EnsureBigDataHighlightContainer(root.transform, ref changed);
        Dictionary<string, DialogueHighlightRegion> regionsById = root
            .GetComponentsInChildren<DialogueHighlightRegion>(true)
            .Where(region => region != null && !string.IsNullOrWhiteSpace(region.RegionId))
            .GroupBy(region => region.RegionId, StringComparer.Ordinal)
            .ToDictionary(group => group.Key, group => group.First(), StringComparer.Ordinal);

        for (int regionIndex = 0; regionIndex < pageSpec.regions.Length; regionIndex++)
        {
            BdHighlightRegionSpec regionSpec = pageSpec.regions[regionIndex];
            if (regionsById.ContainsKey(regionSpec.id))
            {
                continue;
            }

            List<RectTransform> sources = FindBigDataHighlightSources(root.transform, regionSpec.selectors);
            if (sources.Count == 0)
            {
                issues.Add(pageSpec.stepId + ": no source object found for region " + regionSpec.id);
                continue;
            }

            GameObject regionObject = new GameObject(
                "Highlight_" + SanitizeBigDataHighlightObjectName(regionSpec.id),
                typeof(RectTransform),
                typeof(DialogueHighlightRegion));
            RectTransform regionRect = regionObject.GetComponent<RectTransform>();
            regionRect.SetParent(container, false);
            PositionBigDataHighlightRegion(regionRect, container, sources, regionSpec);

            DialogueHighlightRegion region = regionObject.GetComponent<DialogueHighlightRegion>();
            region.Configure(regionSpec.id, regionSpec.label);
            regionsById.Add(regionSpec.id, region);
            createdRegionCount++;
            changed = true;
        }

        IReadOnlyList<DialogueHighlightYarnLine> lines = DialogueHighlightYarnIndex.GetLines(pageSpec.stepId);
        for (int bindingIndex = 0; bindingIndex < pageSpec.bindings.Length; bindingIndex++)
        {
            BdHighlightBindingSpec bindingSpec = pageSpec.bindings[bindingIndex];
            if (bindingSpec.lineIndex < 0 || bindingSpec.lineIndex >= lines.Count)
            {
                issues.Add(pageSpec.stepId + $": dialogue line index {bindingSpec.lineIndex} is out of range ({lines.Count})");
                continue;
            }

            DialogueHighlightYarnLine line = lines[bindingSpec.lineIndex];
            if (!string.Equals(line.Speaker, "Chris", StringComparison.OrdinalIgnoreCase))
            {
                issues.Add(pageSpec.stepId + $": line {bindingSpec.lineIndex} belongs to {line.Speaker}, not Chris");
                continue;
            }
            if (string.IsNullOrWhiteSpace(line.LineId))
            {
                issues.Add(pageSpec.stepId + $": line {bindingSpec.lineIndex} has no stable #line ID");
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

                if (!authoring.IsRegionBound(line.LineId, region))
                {
                    authoring.SetRegionBound(line.LineId, region, true);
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

    private static bool RemoveLegacyBigDataClassificationHighlightRegions(
        GameObject root,
        string stepId,
        DialogueHighlightAuthoring authoring)
    {
        if (!string.Equals(stepId, "bigdata_task_classification", StringComparison.Ordinal))
        {
            return false;
        }

        bool changed = false;
        DialogueHighlightRegion[] regions = root.GetComponentsInChildren<DialogueHighlightRegion>(true);
        for (int i = 0; i < regions.Length; i++)
        {
            DialogueHighlightRegion region = regions[i];
            if (region == null
                || region.transform.parent == null
                || region.transform.parent.name != BigDataHighlightContainerName
                || (region.RegionId != "training" && region.RegionId != "inference"))
            {
                continue;
            }

            authoring.RemoveRegionReferences(region);
            UnityEngine.Object.DestroyImmediate(region.gameObject);
            changed = true;
        }
        return changed;
    }

    private static RectTransform EnsureBigDataHighlightContainer(Transform root, ref bool changed)
    {
        Transform existing = root.Find(BigDataHighlightContainerName);
        RectTransform container = existing as RectTransform;
        if (container == null)
        {
            GameObject containerObject = new GameObject(BigDataHighlightContainerName, typeof(RectTransform));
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

    private static List<RectTransform> FindBigDataHighlightSources(Transform root, string[] selectors)
    {
        List<RectTransform> matches = new List<RectTransform>();
        RectTransform[] candidates = root.GetComponentsInChildren<RectTransform>(true);
        for (int candidateIndex = 0; candidateIndex < candidates.Length; candidateIndex++)
        {
            RectTransform candidate = candidates[candidateIndex];
            if (candidate == root || IsInsideBigDataHighlightContainer(candidate))
            {
                continue;
            }

            for (int selectorIndex = 0; selectorIndex < selectors.Length; selectorIndex++)
            {
                if (BigDataHighlightSelectorMatches(candidate.name, selectors[selectorIndex]))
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

    private static bool IsInsideBigDataHighlightContainer(Transform candidate)
    {
        Transform current = candidate;
        while (current != null)
        {
            if (current.name == BigDataHighlightContainerName)
            {
                return true;
            }
            current = current.parent;
        }
        return false;
    }

    private static bool BigDataHighlightSelectorMatches(string objectName, string selector)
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

    private static void PositionBigDataHighlightRegion(
        RectTransform region,
        RectTransform container,
        List<RectTransform> sources,
        BdHighlightRegionSpec spec)
    {
        Vector2 minimum = new Vector2(float.PositiveInfinity, float.PositiveInfinity);
        Vector2 maximum = new Vector2(float.NegativeInfinity, float.NegativeInfinity);
        Vector3[] corners = new Vector3[4];
        for (int sourceIndex = 0; sourceIndex < sources.Count; sourceIndex++)
        {
            RectTransform source = sources[sourceIndex];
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

    private static string SanitizeBigDataHighlightObjectName(string value)
    {
        return string.IsNullOrWhiteSpace(value)
            ? "Region"
            : value.Replace(' ', '_').Replace('/', '_').Replace('\\', '_');
    }

    private static BdHighlightRegionSpec BdR(string id, string label, params string[] selectors)
    {
        return new BdHighlightRegionSpec
        {
            id = id,
            label = label,
            selectors = selectors,
            normalizedMin = Vector2.zero,
            normalizedMax = Vector2.one
        };
    }

    private static BdHighlightRegionSpec BdRS(
        string id,
        string label,
        string selector,
        Vector2 normalizedMin,
        Vector2 normalizedMax)
    {
        return new BdHighlightRegionSpec
        {
            id = id,
            label = label,
            selectors = new[] { selector },
            useNormalizedRect = true,
            normalizedMin = normalizedMin,
            normalizedMax = normalizedMax,
            padding = 5f
        };
    }

    private static BdHighlightBindingSpec BdB(int lineIndex, params string[] regionIds)
    {
        return new BdHighlightBindingSpec { lineIndex = lineIndex, regionIds = regionIds };
    }

    private static BdHighlightPageSpec BdP(
        string stepId,
        BdHighlightRegionSpec[] regions,
        BdHighlightBindingSpec[] bindings)
    {
        return new BdHighlightPageSpec { stepId = stepId, regions = regions, bindings = bindings };
    }

    private static BdHighlightPageSpec[] BuildBigDataHighlightPageSpecs()
    {
        return new[]
        {
            // Specifications continue below. Regions are intentionally semantic blocks,
            // never the whole teaching screen.
            BuildBigDataOverviewDefinitionHighlights(),
            BuildBigDataOverviewFiveVsHighlights(),
            BuildBigDataClusterHighlights(),
            BuildBigDataHdfsHighlights(),
            BuildBigDataMapReduceHighlights(),
            BuildBigDataSparkHighlights(),
            BuildBigDataMapReduceSparkComparisonHighlights(),
            BuildBigDataSqlHighlights(),
            BuildBigDataNoSqlHighlights(),
            BuildBigDataSqlNoSqlComparisonHighlights(),
            BuildBigDataGraphModelHighlights(),
            BuildBigDataGraphUseCaseHighlights(),
            BuildBigDataPipelineQualityHighlights(),
            BuildBigDataPipelineModelingHighlights(),
            BuildBigDataPipelineDeployHighlights(),
            BuildBigDataTaskRegressionHighlights(),
            BuildBigDataTaskClassificationHighlights(),
            BuildBigDataTaskClusteringHighlights(),
            BuildBigDataTaskComparisonHighlights(),
            BuildBigDataLinearRegressionHighlights(),
            BuildBigDataForestHighlights(),
            BuildBigDataXgBoostHighlights(),
            BuildBigDataRegressionMetricHighlights(),
            BuildBigDataLogisticHighlights(),
            BuildBigDataClassificationTreeHighlights(),
            BuildBigDataClassificationMetricHighlights(),
            BuildBigDataImbalanceHighlights(),
            BuildBigDataKMeansStepHighlights(),
            BuildBigDataScalingHighlights(),
            BuildBigDataElbowHighlights(),
            BuildBigDataClusterInterpretationHighlights(),
            BuildBigDataHonestEvaluationHighlights(),
            BuildBigDataOverfittingHighlights(),
            BuildBigDataMetricSelectionHighlights(),
            BuildBigDataMeasurableRequirementHighlights(),
            BuildBigDataToolSelectionHighlights(),
            BuildBigDataFinalArchitectureHighlights()
        };
    }
}
#endif
