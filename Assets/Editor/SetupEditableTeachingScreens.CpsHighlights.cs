#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

public static partial class SetupEditableTeachingScreens
{
    private const string CpsHighlightContainerName = "DialogueHighlightRegions";

    private sealed class CpsHighlightRegionSpec
    {
        public string id;
        public string label;
        public string[] selectors;
        public bool useNormalizedRect;
        public Vector2 normalizedMin;
        public Vector2 normalizedMax;
        public float padding = 9f;
    }

    private sealed class CpsHighlightBindingSpec
    {
        public string lineId;
        public string[] regionIds;
    }

    private sealed class CpsHighlightPageSpec
    {
        public string stepId;
        public CpsHighlightRegionSpec[] regions;
        public CpsHighlightBindingSpec[] bindings;
    }

    private sealed class CpsHighlightRegionSnapshot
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

    private sealed class CpsHighlightBindingSnapshot
    {
        public string lineId;
        public readonly List<string> regionIds = new List<string>();
    }

    private sealed class CpsDialogueHighlightSnapshot
    {
        public readonly List<CpsHighlightRegionSnapshot> regions = new List<CpsHighlightRegionSnapshot>();
        public readonly List<CpsHighlightBindingSnapshot> bindings = new List<CpsHighlightBindingSnapshot>();
    }

    [MenuItem("Tools/Training/Add Stable IDs To CPS Dialogue Lines")]
    public static void AddCpsDialogueLineIds()
    {
        int added = DialogueHighlightYarnIndex.EnsureStableLineIds(
            CpsScreens.Select(screen => screen.stepId));
        DialogueHighlightYarnIndex.Invalidate();
        Debug.Log($"SetupEditableTeachingScreens: added {added} stable CPS dialogue line IDs.");
    }

    [MenuItem("Tools/Training/Install Level4 CPS Dialogue Highlights (Preserve Layout)")]
    public static void InstallCpsDialogueHighlights()
    {
        InstallCpsDialogueHighlights(CpsScreens.Select(screen => screen.stepId));
    }

    [MenuItem("Tools/Training/Install CPS Moore and Mealy Dialogue Highlights (Preserve Layout)")]
    public static void InstallCpsFsmMooreMealyDialogueHighlights()
    {
        InstallCpsDialogueHighlights(new[]
        {
            "cps_fsm_moore",
            "cps_fsm_mealy",
            "cps_fsm_moore_mealy_comparison"
        });
    }

    [MenuItem("Tools/Training/Install CPS Interrupt Dialogue Highlights (Preserve Layout)")]
    public static void InstallCpsInterruptDialogueHighlights()
    {
        InstallCpsDialogueHighlights(new[]
        {
            "cps_interrupts_polling",
            "cps_interrupts_irq",
            "cps_interrupts_polling_irq_comparison",
            "cps_interrupts_architectures"
        });
    }

    [MenuItem("Tools/Training/Install CPS Numbers Comparison Dialogue Highlights (Preserve Layout)")]
    public static void InstallCpsNumbersComparisonDialogueHighlights()
    {
        InstallCpsDialogueHighlights(new[] { "cps_numbers_comparison" });
    }

    [MenuItem("Tools/Training/Install CPS Two's Complement Dialogue Highlights (Preserve Layout)")]
    public static void InstallCpsNumbersTwosComplementDialogueHighlights()
    {
        InstallCpsDialogueHighlights(new[] { "cps_numbers_twos_complement" });
    }

    private static void InstallCpsDialogueHighlights(IEnumerable<string> targetStepIds)
    {
        HashSet<string> targetSteps = new HashSet<string>(targetStepIds, StringComparer.Ordinal);
        int stableIdsAdded = DialogueHighlightYarnIndex.EnsureStableLineIds(
            targetSteps);
        DialogueHighlightYarnIndex.Invalidate();

        CpsHighlightPageSpec[] pageSpecs = BuildCpsHighlightPageSpecs();
        Dictionary<string, CpsHighlightPageSpec> specsByStep = pageSpecs.ToDictionary(
            spec => spec.stepId,
            StringComparer.Ordinal);

        List<string> issues = new List<string>();
        int changedPrefabs = 0;
        int createdRegions = 0;
        for (int i = 0; i < CpsScreens.Length; i++)
        {
            CpsScreenDefinition definition = CpsScreens[i];
            if (!targetSteps.Contains(definition.stepId))
            {
                continue;
            }

            if (!specsByStep.TryGetValue(definition.stepId, out CpsHighlightPageSpec pageSpec))
            {
                issues.Add(definition.stepId + ": missing dialogue-highlight specification");
                continue;
            }

            string path = GetCpsPrefabPath(definition);
            if (AssetDatabase.LoadAssetAtPath<GameObject>(path) == null)
            {
                issues.Add(definition.stepId + ": missing prefab " + path);
                continue;
            }

            GameObject root = PrefabUtility.LoadPrefabContents(path);
            try
            {
                int pageCreatedRegions = 0;
                bool changed = InstallCpsHighlightPage(
                    root,
                    pageSpec,
                    issues,
                    ref pageCreatedRegions);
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
        ApplyCpsDialogueHighlightSceneStyle();

        string summary = $"SetupEditableTeachingScreens: CPS dialogue highlights installed for {targetSteps.Count} page(s). "
            + $"Stable line IDs added: {stableIdsAdded}; changed prefabs: {changedPrefabs}; "
            + $"new regions: {createdRegions}.";
        if (issues.Count > 0)
        {
            summary += "\nInstaller warnings:\n- " + string.Join("\n- ", issues);
        }

        Debug.Log(summary);
        Debug.Log(ValidateCpsTeachingScreens());
    }

    private static bool InstallCpsHighlightPage(
        GameObject root,
        CpsHighlightPageSpec pageSpec,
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

        if (pageSpec.stepId.StartsWith("cps_interrupts_", StringComparison.Ordinal))
        {
            authoring.ClearBindings();
            changed = true;
        }

        RectTransform container = EnsureCpsHighlightContainer(root.transform, ref changed);
        Dictionary<string, DialogueHighlightRegion> regionsById = root
            .GetComponentsInChildren<DialogueHighlightRegion>(true)
            .Where(region => region != null && !string.IsNullOrWhiteSpace(region.RegionId))
            .GroupBy(region => region.RegionId, StringComparer.Ordinal)
            .ToDictionary(group => group.Key, group => group.First(), StringComparer.Ordinal);

        if (string.Equals(pageSpec.stepId, "cps_fsm_moore_mealy_comparison", StringComparison.Ordinal))
        {
            string[] retiredColumnRegionIds = { "moore", "mealy" };
            for (int retiredIndex = 0; retiredIndex < retiredColumnRegionIds.Length; retiredIndex++)
            {
                string retiredId = retiredColumnRegionIds[retiredIndex];
                if (!regionsById.TryGetValue(retiredId, out DialogueHighlightRegion retiredRegion))
                {
                    continue;
                }

                authoring.RemoveRegionReferences(retiredRegion);
                UnityEngine.Object.DestroyImmediate(retiredRegion.gameObject);
                regionsById.Remove(retiredId);
                changed = true;
            }
        }

        if (string.Equals(pageSpec.stepId, "cps_numbers_comparison", StringComparison.Ordinal))
        {
            authoring.ClearBindings();
            string[] retiredColumnRegionIds = { "unsigned", "signed", "float" };
            for (int retiredIndex = 0; retiredIndex < retiredColumnRegionIds.Length; retiredIndex++)
            {
                string retiredId = retiredColumnRegionIds[retiredIndex];
                if (!regionsById.TryGetValue(retiredId, out DialogueHighlightRegion retiredRegion))
                {
                    continue;
                }

                authoring.RemoveRegionReferences(retiredRegion);
                UnityEngine.Object.DestroyImmediate(retiredRegion.gameObject);
                regionsById.Remove(retiredId);
                changed = true;
            }
        }

        for (int regionIndex = 0; regionIndex < pageSpec.regions.Length; regionIndex++)
        {
            CpsHighlightRegionSpec regionSpec = pageSpec.regions[regionIndex];
            if (regionsById.ContainsKey(regionSpec.id))
            {
                continue;
            }

            List<RectTransform> sources = FindCpsHighlightSources(root.transform, regionSpec.selectors);
            if (sources.Count == 0)
            {
                issues.Add(pageSpec.stepId + ": no source object found for region " + regionSpec.id);
                continue;
            }

            GameObject regionObject = new GameObject(
                "Highlight_" + SanitizeCpsHighlightObjectName(regionSpec.id),
                typeof(RectTransform),
                typeof(DialogueHighlightRegion));
            RectTransform regionRect = regionObject.GetComponent<RectTransform>();
            regionRect.SetParent(container, false);
            PositionCpsHighlightRegion(regionRect, container, sources, regionSpec);

            DialogueHighlightRegion region = regionObject.GetComponent<DialogueHighlightRegion>();
            region.Configure(regionSpec.id, regionSpec.label);
            regionsById.Add(regionSpec.id, region);
            createdRegionCount++;
            changed = true;
        }

        IReadOnlyList<DialogueHighlightYarnLine> lines = DialogueHighlightYarnIndex.GetLines(pageSpec.stepId);
        Dictionary<string, DialogueHighlightYarnLine> linesById = lines
            .Where(line => !string.IsNullOrWhiteSpace(line.LineId))
            .GroupBy(line => NormalizeCpsHighlightLineId(line.LineId), StringComparer.Ordinal)
            .ToDictionary(group => group.Key, group => group.First(), StringComparer.Ordinal);

        for (int bindingIndex = 0; bindingIndex < pageSpec.bindings.Length; bindingIndex++)
        {
            CpsHighlightBindingSpec bindingSpec = pageSpec.bindings[bindingIndex];
            string normalizedLineId = NormalizeCpsHighlightLineId(bindingSpec.lineId);
            if (!linesById.TryGetValue(normalizedLineId, out DialogueHighlightYarnLine line))
            {
                issues.Add(pageSpec.stepId + ": expected Jim line is missing: " + normalizedLineId);
                continue;
            }
            if (!string.Equals(line.Speaker, "Jim", StringComparison.OrdinalIgnoreCase))
            {
                issues.Add(pageSpec.stepId + ": highlight line belongs to " + line.Speaker + ", not Jim: " + normalizedLineId);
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

    private static RectTransform EnsureCpsHighlightContainer(Transform root, ref bool changed)
    {
        Transform existing = root.Find(CpsHighlightContainerName);
        RectTransform container = existing as RectTransform;
        if (container == null)
        {
            GameObject containerObject = new GameObject(CpsHighlightContainerName, typeof(RectTransform));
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

    private static List<RectTransform> FindCpsHighlightSources(Transform root, string[] selectors)
    {
        List<RectTransform> matches = new List<RectTransform>();
        RectTransform[] candidates = root.GetComponentsInChildren<RectTransform>(true);
        for (int candidateIndex = 0; candidateIndex < candidates.Length; candidateIndex++)
        {
            RectTransform candidate = candidates[candidateIndex];
            if (candidate == root || IsInsideCpsHighlightContainer(candidate))
            {
                continue;
            }

            for (int selectorIndex = 0; selectorIndex < selectors.Length; selectorIndex++)
            {
                if (CpsHighlightSelectorMatches(candidate.name, selectors[selectorIndex]))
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

    private static bool IsInsideCpsHighlightContainer(Transform candidate)
    {
        Transform current = candidate;
        while (current != null)
        {
            if (current.name == CpsHighlightContainerName)
            {
                return true;
            }
            current = current.parent;
        }
        return false;
    }

    private static bool CpsHighlightSelectorMatches(string objectName, string selector)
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

    private static void PositionCpsHighlightRegion(
        RectTransform region,
        RectTransform container,
        List<RectTransform> sources,
        CpsHighlightRegionSpec spec)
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

    private static string SanitizeCpsHighlightObjectName(string value)
    {
        return string.IsNullOrWhiteSpace(value)
            ? "Region"
            : value.Replace(' ', '_').Replace('/', '_').Replace('\\', '_');
    }

    private static string NormalizeCpsHighlightLineId(string lineId)
    {
        if (string.IsNullOrWhiteSpace(lineId))
        {
            return string.Empty;
        }
        string trimmed = lineId.Trim();
        return trimmed.StartsWith("line:", StringComparison.Ordinal)
            ? trimmed
            : "line:" + trimmed;
    }

    private static CpsHighlightRegionSpec CpsR(string id, string label, params string[] selectors)
    {
        return new CpsHighlightRegionSpec
        {
            id = id,
            label = label,
            selectors = selectors,
            normalizedMin = Vector2.zero,
            normalizedMax = Vector2.one
        };
    }

    private static CpsHighlightRegionSpec CpsRS(
        string id,
        string label,
        string selector,
        Vector2 normalizedMin,
        Vector2 normalizedMax,
        float padding = 5f)
    {
        return new CpsHighlightRegionSpec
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

    private static CpsHighlightBindingSpec CpsB(string lineId, params string[] regionIds)
    {
        return new CpsHighlightBindingSpec
        {
            lineId = NormalizeCpsHighlightLineId(lineId),
            regionIds = regionIds
        };
    }

    private static CpsHighlightPageSpec CpsP(
        string stepId,
        CpsHighlightRegionSpec[] regions,
        CpsHighlightBindingSpec[] bindings)
    {
        return new CpsHighlightPageSpec
        {
            stepId = stepId,
            regions = regions ?? Array.Empty<CpsHighlightRegionSpec>(),
            bindings = bindings ?? Array.Empty<CpsHighlightBindingSpec>()
        };
    }
}
#endif
