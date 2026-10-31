#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

public static partial class SetupEditableTeachingScreens
{
    private static void ValidateCpsDialogueHighlights(
        CpsScreenDefinition definition,
        GameObject prefab,
        List<string> issues,
        HashSet<string> globalLineIds,
        ref int totalLineCount,
        ref int playerLineCount)
    {
        IReadOnlyList<DialogueHighlightYarnLine> lines = DialogueHighlightYarnIndex.GetLines(definition.stepId);
        totalLineCount += lines.Count;
        HashSet<string> currentLineIds = new HashSet<string>(StringComparer.Ordinal);
        HashSet<string> playerLineIds = new HashSet<string>(StringComparer.Ordinal);
        for (int i = 0; i < lines.Count; i++)
        {
            DialogueHighlightYarnLine line = lines[i];
            string normalizedLineId = NormalizeCpsHighlightLineId(line.LineId);
            if (string.IsNullOrWhiteSpace(normalizedLineId))
            {
                issues.Add(definition.stepId + $": dialogue line {i} has no stable #line ID");
                continue;
            }

            currentLineIds.Add(normalizedLineId);
            if (!globalLineIds.Add(normalizedLineId))
            {
                issues.Add(definition.stepId + ": duplicate dialogue line ID " + normalizedLineId);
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
            issues.Add(definition.stepId + ": missing DialogueHighlightAuthoring");
            return;
        }

        RectTransform rootRect = prefab.transform as RectTransform;
        float rootArea = rootRect == null ? 0f : Mathf.Abs(rootRect.rect.width * rootRect.rect.height);
        DialogueHighlightRegion[] regions = prefab.GetComponentsInChildren<DialogueHighlightRegion>(true);
        Dictionary<string, DialogueHighlightRegion> regionsById = new Dictionary<string, DialogueHighlightRegion>(StringComparer.Ordinal);
        for (int i = 0; i < regions.Length; i++)
        {
            DialogueHighlightRegion region = regions[i];
            if (region == null || string.IsNullOrWhiteSpace(region.RegionId))
            {
                issues.Add(definition.stepId + ": contains a highlight region without a region ID");
                continue;
            }
            if (!regionsById.TryAdd(region.RegionId, region))
            {
                issues.Add(definition.stepId + ": duplicate highlight region ID " + region.RegionId);
            }

            RectTransform rect = region.RectTransform;
            if (rect == null || rect.rect.width <= 0.5f || rect.rect.height <= 0.5f)
            {
                issues.Add(definition.stepId + ": highlight region has no visible area " + region.RegionId);
                continue;
            }

            float area = Mathf.Abs(rect.rect.width * rect.rect.height);
            if (rootArea > 0f && area / rootArea > 0.92f)
            {
                issues.Add(definition.stepId + ": highlight region is effectively full-screen " + region.RegionId);
            }
        }

        Dictionary<string, HashSet<string>> boundRegionIdsByLine = new Dictionary<string, HashSet<string>>(StringComparer.Ordinal);
        for (int bindingIndex = 0; bindingIndex < authoring.Bindings.Count; bindingIndex++)
        {
            DialogueHighlightBinding binding = authoring.Bindings[bindingIndex];
            if (binding == null)
            {
                issues.Add(definition.stepId + ": contains a null dialogue-highlight binding");
                continue;
            }

            string normalizedLineId = NormalizeCpsHighlightLineId(binding.LineId);
            if (!currentLineIds.Contains(normalizedLineId))
            {
                issues.Add(definition.stepId + ": binding references stale line ID " + binding.LineId);
            }
            if (playerLineIds.Contains(normalizedLineId))
            {
                issues.Add(definition.stepId + ": player dialogue must not highlight content (" + binding.LineId + ")");
            }

            if (!boundRegionIdsByLine.TryGetValue(normalizedLineId, out HashSet<string> boundRegionIds))
            {
                boundRegionIds = new HashSet<string>(StringComparer.Ordinal);
                boundRegionIdsByLine.Add(normalizedLineId, boundRegionIds);
            }
            for (int regionIndex = 0; regionIndex < binding.Regions.Count; regionIndex++)
            {
                DialogueHighlightRegion region = binding.Regions[regionIndex];
                if (region == null)
                {
                    issues.Add(definition.stepId + ": binding " + binding.LineId + " contains a missing region reference");
                    continue;
                }
                boundRegionIds.Add(region.RegionId);
            }
        }

        CpsHighlightPageSpec pageSpec = BuildCpsHighlightPageSpecs()
            .FirstOrDefault(spec => string.Equals(spec.stepId, definition.stepId, StringComparison.Ordinal));
        if (pageSpec == null)
        {
            issues.Add(definition.stepId + ": missing expected highlight specification");
            return;
        }

        for (int regionIndex = 0; regionIndex < pageSpec.regions.Length; regionIndex++)
        {
            if (!regionsById.ContainsKey(pageSpec.regions[regionIndex].id))
            {
                issues.Add(definition.stepId + ": missing expected highlight region " + pageSpec.regions[regionIndex].id);
            }
        }

        for (int bindingIndex = 0; bindingIndex < pageSpec.bindings.Length; bindingIndex++)
        {
            CpsHighlightBindingSpec expectedBinding = pageSpec.bindings[bindingIndex];
            string normalizedLineId = NormalizeCpsHighlightLineId(expectedBinding.lineId);
            DialogueHighlightYarnLine expectedLine = lines.FirstOrDefault(
                line => string.Equals(NormalizeCpsHighlightLineId(line.LineId), normalizedLineId, StringComparison.Ordinal));
            if (expectedLine == null)
            {
                issues.Add(definition.stepId + ": expected binding references missing line " + normalizedLineId);
                continue;
            }
            if (!string.Equals(expectedLine.Speaker, "Jim", StringComparison.OrdinalIgnoreCase))
            {
                issues.Add(definition.stepId + ": expected binding is not Jim dialogue " + normalizedLineId);
                continue;
            }
            if (!boundRegionIdsByLine.TryGetValue(normalizedLineId, out HashSet<string> actualRegionIds))
            {
                issues.Add(definition.stepId + ": dialogue line has no highlight binding " + normalizedLineId);
                continue;
            }

            for (int regionIndex = 0; regionIndex < expectedBinding.regionIds.Length; regionIndex++)
            {
                string expectedRegionId = expectedBinding.regionIds[regionIndex];
                if (!actualRegionIds.Contains(expectedRegionId))
                {
                    issues.Add(definition.stepId + ": dialogue line " + normalizedLineId + " is not bound to " + expectedRegionId);
                }
            }
        }
    }
}
#endif
