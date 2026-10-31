#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

public static partial class SetupEditableTeachingScreens
{
    private static BigDataDialogueHighlightSnapshot CaptureBigDataDialogueHighlightSnapshot(string prefabPath)
    {
        GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
        DialogueHighlightAuthoring authoring = prefab != null
            ? prefab.GetComponent<DialogueHighlightAuthoring>()
            : null;
        if (authoring == null)
        {
            return null;
        }

        BigDataDialogueHighlightSnapshot snapshot = new BigDataDialogueHighlightSnapshot();
        DialogueHighlightRegion[] regions = prefab.GetComponentsInChildren<DialogueHighlightRegion>(true);
        for (int i = 0; i < regions.Length; i++)
        {
            DialogueHighlightRegion region = regions[i];
            RectTransform rect = region != null ? region.RectTransform : null;
            if (rect == null || string.IsNullOrWhiteSpace(region.RegionId))
            {
                continue;
            }

            snapshot.regions.Add(new BdHighlightRegionSnapshot
            {
                regionId = region.RegionId,
                displayName = region.DisplayName,
                objectName = region.gameObject.name,
                anchorMin = rect.anchorMin,
                anchorMax = rect.anchorMax,
                pivot = rect.pivot,
                anchoredPosition = rect.anchoredPosition,
                sizeDelta = rect.sizeDelta,
                localEulerAngles = rect.localEulerAngles,
                localScale = rect.localScale,
                activeSelf = region.gameObject.activeSelf
            });
        }

        for (int bindingIndex = 0; bindingIndex < authoring.Bindings.Count; bindingIndex++)
        {
            DialogueHighlightBinding binding = authoring.Bindings[bindingIndex];
            if (binding == null || string.IsNullOrWhiteSpace(binding.LineId))
            {
                continue;
            }

            BdHighlightBindingSnapshot bindingSnapshot = new BdHighlightBindingSnapshot
            {
                lineId = binding.LineId
            };
            for (int regionIndex = 0; regionIndex < binding.Regions.Count; regionIndex++)
            {
                DialogueHighlightRegion region = binding.Regions[regionIndex];
                if (region != null
                    && !string.IsNullOrWhiteSpace(region.RegionId)
                    && !bindingSnapshot.regionIds.Contains(region.RegionId))
                {
                    bindingSnapshot.regionIds.Add(region.RegionId);
                }
            }
            if (bindingSnapshot.regionIds.Count > 0)
            {
                snapshot.bindings.Add(bindingSnapshot);
            }
        }

        return snapshot;
    }

    private static void RestoreBigDataDialogueHighlightSnapshot(
        GameObject generatedRoot,
        BigDataDialogueHighlightSnapshot snapshot)
    {
        if (generatedRoot == null || snapshot == null)
        {
            return;
        }

        DialogueHighlightAuthoring authoring = generatedRoot.GetComponent<DialogueHighlightAuthoring>();
        if (authoring == null)
        {
            authoring = generatedRoot.AddComponent<DialogueHighlightAuthoring>();
        }

        bool changed = false;
        RectTransform container = EnsureBigDataHighlightContainer(generatedRoot.transform, ref changed);
        Dictionary<string, DialogueHighlightRegion> regionsById = new Dictionary<string, DialogueHighlightRegion>(StringComparer.Ordinal);
        DialogueHighlightRegion[] existingRegions = generatedRoot.GetComponentsInChildren<DialogueHighlightRegion>(true);
        for (int i = 0; i < existingRegions.Length; i++)
        {
            DialogueHighlightRegion existing = existingRegions[i];
            if (existing != null && !string.IsNullOrWhiteSpace(existing.RegionId) && !regionsById.ContainsKey(existing.RegionId))
            {
                regionsById.Add(existing.RegionId, existing);
            }
        }

        for (int i = 0; i < snapshot.regions.Count; i++)
        {
            BdHighlightRegionSnapshot saved = snapshot.regions[i];
            if (!regionsById.TryGetValue(saved.regionId, out DialogueHighlightRegion region))
            {
                GameObject regionObject = new GameObject(
                    string.IsNullOrWhiteSpace(saved.objectName)
                        ? "Highlight_" + SanitizeBigDataHighlightObjectName(saved.regionId)
                        : saved.objectName,
                    typeof(RectTransform),
                    typeof(DialogueHighlightRegion));
                regionObject.transform.SetParent(container, false);
                region = regionObject.GetComponent<DialogueHighlightRegion>();
                regionsById.Add(saved.regionId, region);
            }

            region.Configure(saved.regionId, saved.displayName);
            RectTransform rect = region.RectTransform;
            rect.SetParent(container, false);
            rect.anchorMin = saved.anchorMin;
            rect.anchorMax = saved.anchorMax;
            rect.pivot = saved.pivot;
            rect.anchoredPosition = saved.anchoredPosition;
            rect.sizeDelta = saved.sizeDelta;
            rect.localEulerAngles = saved.localEulerAngles;
            rect.localScale = saved.localScale;
            region.gameObject.SetActive(saved.activeSelf);
        }

        authoring.ClearBindings();
        for (int bindingIndex = 0; bindingIndex < snapshot.bindings.Count; bindingIndex++)
        {
            BdHighlightBindingSnapshot savedBinding = snapshot.bindings[bindingIndex];
            for (int regionIndex = 0; regionIndex < savedBinding.regionIds.Count; regionIndex++)
            {
                if (regionsById.TryGetValue(savedBinding.regionIds[regionIndex], out DialogueHighlightRegion region))
                {
                    authoring.SetRegionBound(savedBinding.lineId, region, true);
                }
            }
        }
    }
}
#endif
