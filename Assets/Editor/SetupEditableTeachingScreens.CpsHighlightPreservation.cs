#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

public static partial class SetupEditableTeachingScreens
{
    private static CpsDialogueHighlightSnapshot CaptureCpsDialogueHighlightSnapshot(string prefabPath)
    {
        GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
        if (prefab == null)
        {
            return null;
        }

        DialogueHighlightAuthoring authoring = prefab.GetComponent<DialogueHighlightAuthoring>();
        if (authoring == null)
        {
            return null;
        }

        CpsDialogueHighlightSnapshot snapshot = new CpsDialogueHighlightSnapshot();
        DialogueHighlightRegion[] regions = prefab.GetComponentsInChildren<DialogueHighlightRegion>(true);
        for (int i = 0; i < regions.Length; i++)
        {
            DialogueHighlightRegion region = regions[i];
            RectTransform rect = region == null ? null : region.RectTransform;
            if (region == null || rect == null || string.IsNullOrWhiteSpace(region.RegionId))
            {
                continue;
            }

            snapshot.regions.Add(new CpsHighlightRegionSnapshot
            {
                regionId = region.RegionId,
                displayName = region.DisplayName,
                objectName = rect.name,
                anchorMin = rect.anchorMin,
                anchorMax = rect.anchorMax,
                pivot = rect.pivot,
                anchoredPosition = rect.anchoredPosition,
                sizeDelta = rect.sizeDelta,
                localEulerAngles = rect.localEulerAngles,
                localScale = rect.localScale,
                activeSelf = rect.gameObject.activeSelf
            });
        }

        for (int bindingIndex = 0; bindingIndex < authoring.Bindings.Count; bindingIndex++)
        {
            DialogueHighlightBinding binding = authoring.Bindings[bindingIndex];
            if (binding == null || string.IsNullOrWhiteSpace(binding.LineId))
            {
                continue;
            }

            CpsHighlightBindingSnapshot bindingSnapshot = new CpsHighlightBindingSnapshot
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

    private static void RestoreCpsDialogueHighlightSnapshot(
        GameObject root,
        CpsDialogueHighlightSnapshot snapshot)
    {
        if (root == null || snapshot == null || snapshot.regions.Count == 0)
        {
            return;
        }

        DialogueHighlightAuthoring authoring = root.GetComponent<DialogueHighlightAuthoring>();
        if (authoring == null)
        {
            authoring = root.AddComponent<DialogueHighlightAuthoring>();
        }

        bool changed = false;
        RectTransform container = EnsureCpsHighlightContainer(root.transform, ref changed);
        Dictionary<string, DialogueHighlightRegion> regionsById = root
            .GetComponentsInChildren<DialogueHighlightRegion>(true)
            .Where(region => region != null && !string.IsNullOrWhiteSpace(region.RegionId))
            .GroupBy(region => region.RegionId, StringComparer.Ordinal)
            .ToDictionary(group => group.Key, group => group.First(), StringComparer.Ordinal);

        for (int i = 0; i < snapshot.regions.Count; i++)
        {
            CpsHighlightRegionSnapshot saved = snapshot.regions[i];
            if (!regionsById.TryGetValue(saved.regionId, out DialogueHighlightRegion region))
            {
                GameObject regionObject = new GameObject(
                    string.IsNullOrWhiteSpace(saved.objectName)
                        ? "Highlight_" + SanitizeCpsHighlightObjectName(saved.regionId)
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
            rect.gameObject.SetActive(saved.activeSelf);
            rect.SetAsLastSibling();
        }

        authoring.ClearBindings();
        for (int bindingIndex = 0; bindingIndex < snapshot.bindings.Count; bindingIndex++)
        {
            CpsHighlightBindingSnapshot savedBinding = snapshot.bindings[bindingIndex];
            for (int regionIndex = 0; regionIndex < savedBinding.regionIds.Count; regionIndex++)
            {
                if (regionsById.TryGetValue(savedBinding.regionIds[regionIndex], out DialogueHighlightRegion region))
                {
                    authoring.SetRegionBound(savedBinding.lineId, region, true);
                }
            }
        }

        container.SetAsLastSibling();
        EditorUtility.SetDirty(authoring);
        EditorUtility.SetDirty(root);
    }
}
#endif
