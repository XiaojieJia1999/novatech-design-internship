#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

public static partial class SetupEditableTeachingScreens
{
    [MenuItem("Tools/Training/Validate Level3 IoT Teaching Screens")]
    public static void ValidateIotTeachingScreensMenu()
    {
        Debug.Log(ValidateIotTeachingScreens());
    }

    public static string ValidateIotTeachingScreens()
    {
        List<string> issues = new List<string>();
        HashSet<string> globalLineIds = new HashSet<string>(StringComparer.Ordinal);
        Dictionary<string, IotHighlightPageSpec> specsByStep = BuildIotHighlightPageSpecs()
            .ToDictionary(spec => spec.stepId, StringComparer.Ordinal);
        int totalLineCount = 0;
        int playerLineCount = 0;
        int regionCount = 0;
        int boundLineCount = 0;

        for (int i = 0; i < IotHighlightStepIds.Length; i++)
        {
            string stepId = IotHighlightStepIds[i];
            string path = GetPrefabPath(stepId);
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (prefab == null)
            {
                issues.Add(stepId + ": missing prefab " + path);
                continue;
            }
            if (!specsByStep.TryGetValue(stepId, out IotHighlightPageSpec pageSpec))
            {
                issues.Add(stepId + ": missing expected highlight specification");
                continue;
            }

            ValidateIotDialogueHighlights(
                stepId,
                prefab,
                pageSpec,
                issues,
                globalLineIds,
                ref totalLineCount,
                ref playerLineCount,
                ref regionCount,
                ref boundLineCount);
        }

        string summary = $"Level3 IoT dialogue highlights: {IotHighlightStepIds.Length} prefabs, "
            + $"{totalLineCount} screen-context lines, {playerLineCount} player lines, "
            + $"{regionCount} semantic regions, {boundLineCount} bound Emily lines.";
        return issues.Count == 0
            ? summary + " Validation passed."
            : summary + $" Validation found {issues.Count} issue(s):\n- " + string.Join("\n- ", issues);
    }

    private static void ValidateIotDialogueHighlights(
        string stepId,
        GameObject prefab,
        IotHighlightPageSpec pageSpec,
        List<string> issues,
        HashSet<string> globalLineIds,
        ref int totalLineCount,
        ref int playerLineCount,
        ref int regionCount,
        ref int boundLineCount)
    {
        IReadOnlyList<DialogueHighlightYarnLine> lines = DialogueHighlightYarnIndex.GetLines(stepId);
        totalLineCount += lines.Count;
        HashSet<string> currentLineIds = new HashSet<string>(StringComparer.Ordinal);
        HashSet<string> playerLineIds = new HashSet<string>(StringComparer.Ordinal);
        for (int i = 0; i < lines.Count; i++)
        {
            DialogueHighlightYarnLine line = lines[i];
            string normalizedLineId = NormalizeIotHighlightLineId(line.LineId);
            if (string.IsNullOrWhiteSpace(normalizedLineId))
            {
                issues.Add(stepId + $": dialogue line {i} has no stable #line ID");
                continue;
            }
            currentLineIds.Add(normalizedLineId);
            if (!globalLineIds.Add(normalizedLineId))
            {
                issues.Add(stepId + ": duplicate dialogue line ID " + normalizedLineId);
            }
            if (string.Equals(line.Speaker, "You", StringComparison.OrdinalIgnoreCase))
            {
                playerLineCount++;
                playerLineIds.Add(normalizedLineId);
            }
        }

        DialogueHighlightAuthoring authoring = prefab.GetComponent<DialogueHighlightAuthoring>();
        if (authoring == null)
        {
            issues.Add(stepId + ": missing DialogueHighlightAuthoring");
            return;
        }

        RectTransform rootRect = prefab.transform as RectTransform;
        float rootArea = rootRect == null ? 0f : Mathf.Abs(rootRect.rect.width * rootRect.rect.height);
        Dictionary<string, IotHighlightRegionSpec> expectedRegionsById = new Dictionary<string, IotHighlightRegionSpec>(StringComparer.Ordinal);
        for (int i = 0; i < pageSpec.regions.Length; i++)
        {
            IotHighlightRegionSpec expectedRegion = pageSpec.regions[i];
            if (expectedRegion == null || string.IsNullOrWhiteSpace(expectedRegion.id))
            {
                issues.Add(stepId + ": specification contains a highlight region without an ID");
                continue;
            }
            if (!expectedRegionsById.TryAdd(expectedRegion.id, expectedRegion))
            {
                issues.Add(stepId + ": duplicate expected highlight region ID " + expectedRegion.id);
            }
        }

        DialogueHighlightRegion[] regions = prefab.GetComponentsInChildren<DialogueHighlightRegion>(true);
        regionCount += regions.Length;
        Dictionary<string, DialogueHighlightRegion> regionsById = new Dictionary<string, DialogueHighlightRegion>(StringComparer.Ordinal);
        for (int i = 0; i < regions.Length; i++)
        {
            DialogueHighlightRegion region = regions[i];
            if (region == null || string.IsNullOrWhiteSpace(region.RegionId))
            {
                issues.Add(stepId + ": contains a highlight region without a region ID");
                continue;
            }
            if (!regionsById.TryAdd(region.RegionId, region))
            {
                issues.Add(stepId + ": duplicate highlight region ID " + region.RegionId);
            }
            if (!expectedRegionsById.TryGetValue(region.RegionId, out IotHighlightRegionSpec expectedRegion))
            {
                issues.Add(stepId + ": unexpected highlight region " + region.RegionId);
            }

            RectTransform rect = region.RectTransform;
            if (rect == null || rect.rect.width <= 0.5f || rect.rect.height <= 0.5f)
            {
                issues.Add(stepId + ": highlight region has no visible area " + region.RegionId);
                continue;
            }
            float area = Mathf.Abs(rect.rect.width * rect.rect.height);
            if (rootArea > 0f && area / rootArea > 0.92f)
            {
                issues.Add(stepId + ": highlight region is effectively full-screen " + region.RegionId);
            }
            if (expectedRegion != null && expectedRegion.useExplicitRect)
            {
                ValidateIotExplicitRegion(stepId, region, expectedRegion, issues);
            }
        }

        Dictionary<string, HashSet<string>> actualBindings = new Dictionary<string, HashSet<string>>(StringComparer.Ordinal);
        for (int i = 0; i < authoring.Bindings.Count; i++)
        {
            DialogueHighlightBinding binding = authoring.Bindings[i];
            if (binding == null)
            {
                issues.Add(stepId + ": contains a null dialogue-highlight binding");
                continue;
            }

            string lineId = NormalizeIotHighlightLineId(binding.LineId);
            if (!currentLineIds.Contains(lineId))
            {
                issues.Add(stepId + ": binding references stale line ID " + binding.LineId);
            }
            if (playerLineIds.Contains(lineId))
            {
                issues.Add(stepId + ": player dialogue must not highlight content (" + binding.LineId + ")");
            }

            if (!actualBindings.TryGetValue(lineId, out HashSet<string> ids))
            {
                ids = new HashSet<string>(StringComparer.Ordinal);
                actualBindings.Add(lineId, ids);
                boundLineCount++;
            }
            for (int regionIndex = 0; regionIndex < binding.Regions.Count; regionIndex++)
            {
                DialogueHighlightRegion region = binding.Regions[regionIndex];
                if (region == null)
                {
                    issues.Add(stepId + ": binding " + binding.LineId + " contains a missing region reference");
                    continue;
                }
                ids.Add(region.RegionId);
            }
        }

        Dictionary<string, HashSet<string>> expectedBindings = new Dictionary<string, HashSet<string>>(StringComparer.Ordinal);
        for (int i = 0; i < pageSpec.bindings.Length; i++)
        {
            IotHighlightBindingSpec expectedBinding = pageSpec.bindings[i];
            string lineId = NormalizeIotHighlightLineId(expectedBinding.lineId);
            if (!expectedBindings.TryAdd(lineId, new HashSet<string>(expectedBinding.regionIds, StringComparer.Ordinal)))
            {
                issues.Add(stepId + ": duplicate expected dialogue-highlight binding " + lineId);
            }
            for (int regionIndex = 0; regionIndex < expectedBinding.regionIds.Length; regionIndex++)
            {
                if (!expectedRegionsById.ContainsKey(expectedBinding.regionIds[regionIndex]))
                {
                    issues.Add(stepId + ": expected binding " + lineId
                        + " references undefined region " + expectedBinding.regionIds[regionIndex]);
                }
            }
        }

        foreach (string actualLineId in actualBindings.Keys)
        {
            if (!expectedBindings.ContainsKey(actualLineId))
            {
                issues.Add(stepId + ": unexpected dialogue-highlight binding " + actualLineId);
            }
        }

        for (int i = 0; i < pageSpec.regions.Length; i++)
        {
            if (!regionsById.ContainsKey(pageSpec.regions[i].id))
            {
                issues.Add(stepId + ": missing expected highlight region " + pageSpec.regions[i].id);
            }
        }

        for (int i = 0; i < pageSpec.bindings.Length; i++)
        {
            IotHighlightBindingSpec expected = pageSpec.bindings[i];
            string lineId = NormalizeIotHighlightLineId(expected.lineId);
            DialogueHighlightYarnLine line = lines.FirstOrDefault(
                item => string.Equals(NormalizeIotHighlightLineId(item.LineId), lineId, StringComparison.Ordinal));
            if (line == null)
            {
                issues.Add(stepId + ": expected binding references missing line " + lineId);
                continue;
            }
            if (!string.Equals(line.Speaker, "Emily", StringComparison.OrdinalIgnoreCase))
            {
                issues.Add(stepId + ": expected binding is not Emily dialogue " + lineId);
                continue;
            }
            if (!actualBindings.TryGetValue(lineId, out HashSet<string> actualRegionIds))
            {
                issues.Add(stepId + ": dialogue line has no highlight binding " + lineId);
                continue;
            }
            for (int regionIndex = 0; regionIndex < expected.regionIds.Length; regionIndex++)
            {
                if (!actualRegionIds.Contains(expected.regionIds[regionIndex]))
                {
                    issues.Add(stepId + ": dialogue line " + lineId + " is not bound to " + expected.regionIds[regionIndex]);
                }
            }
            HashSet<string> expectedRegionIds = expectedBindings[lineId];
            foreach (string actualRegionId in actualRegionIds)
            {
                if (!expectedRegionIds.Contains(actualRegionId))
                {
                    issues.Add(stepId + ": dialogue line " + lineId
                        + " has unexpected region binding " + actualRegionId);
                }
            }
        }
    }

    private static void ValidateIotExplicitRegion(
        string stepId,
        DialogueHighlightRegion region,
        IotHighlightRegionSpec expected,
        List<string> issues)
    {
        RectTransform rect = region.RectTransform;
        bool matches = rect != null
            && string.Equals(rect.name, expected.objectName, StringComparison.Ordinal)
            && string.Equals(region.DisplayName, expected.label, StringComparison.Ordinal)
            && IotApproximately(rect.anchorMin, expected.anchorMin)
            && IotApproximately(rect.anchorMax, expected.anchorMax)
            && IotApproximately(rect.pivot, expected.pivot)
            && IotApproximately(rect.anchoredPosition, expected.anchoredPosition)
            && IotApproximately(rect.sizeDelta, expected.sizeDelta)
            && IotApproximatelyEuler(rect.localEulerAngles, expected.localEulerAngles)
            && IotApproximately(rect.localScale, expected.localScale)
            && rect.gameObject.activeSelf == expected.activeSelf;
        if (!matches)
        {
            issues.Add(stepId + ": explicit highlight region differs from specification " + expected.id);
        }
    }

    private static bool IotApproximately(Vector2 actual, Vector2 expected)
    {
        return Mathf.Abs(actual.x - expected.x) <= 0.01f
            && Mathf.Abs(actual.y - expected.y) <= 0.01f;
    }

    private static bool IotApproximately(Vector3 actual, Vector3 expected)
    {
        return Mathf.Abs(actual.x - expected.x) <= 0.01f
            && Mathf.Abs(actual.y - expected.y) <= 0.01f
            && Mathf.Abs(actual.z - expected.z) <= 0.01f;
    }

    private static bool IotApproximatelyEuler(Vector3 actual, Vector3 expected)
    {
        return Mathf.Abs(Mathf.DeltaAngle(actual.x, expected.x)) <= 0.01f
            && Mathf.Abs(Mathf.DeltaAngle(actual.y, expected.y)) <= 0.01f
            && Mathf.Abs(Mathf.DeltaAngle(actual.z, expected.z)) <= 0.01f;
    }
}
#endif
