#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

public static partial class SetupEditableTeachingScreens
{
    private static IotDialogueHighlightSnapshot CaptureIotDialogueHighlightSnapshot(string prefabPath)
    {
        GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
        DialogueHighlightAuthoring authoring = prefab == null ? null : prefab.GetComponent<DialogueHighlightAuthoring>();
        if (authoring == null)
        {
            return null;
        }

        IotDialogueHighlightSnapshot snapshot = new IotDialogueHighlightSnapshot();
        DialogueHighlightRegion[] regions = prefab.GetComponentsInChildren<DialogueHighlightRegion>(true);
        for (int i = 0; i < regions.Length; i++)
        {
            DialogueHighlightRegion region = regions[i];
            RectTransform rect = region == null ? null : region.RectTransform;
            if (rect == null || string.IsNullOrWhiteSpace(region.RegionId))
            {
                continue;
            }

            snapshot.regions.Add(new IotHighlightRegionSnapshot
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

        for (int i = 0; i < authoring.Bindings.Count; i++)
        {
            DialogueHighlightBinding binding = authoring.Bindings[i];
            if (binding == null || string.IsNullOrWhiteSpace(binding.LineId))
            {
                continue;
            }

            IotHighlightBindingSnapshot savedBinding = new IotHighlightBindingSnapshot { lineId = binding.LineId };
            for (int regionIndex = 0; regionIndex < binding.Regions.Count; regionIndex++)
            {
                DialogueHighlightRegion region = binding.Regions[regionIndex];
                if (region != null
                    && !string.IsNullOrWhiteSpace(region.RegionId)
                    && !savedBinding.regionIds.Contains(region.RegionId))
                {
                    savedBinding.regionIds.Add(region.RegionId);
                }
            }
            if (savedBinding.regionIds.Count > 0)
            {
                snapshot.bindings.Add(savedBinding);
            }
        }
        return snapshot;
    }

    private static void RestoreIotDialogueHighlightSnapshot(GameObject root, IotDialogueHighlightSnapshot snapshot)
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
        RectTransform container = EnsureIotHighlightContainer(root.transform, ref changed);
        Dictionary<string, DialogueHighlightRegion> regionsById = root
            .GetComponentsInChildren<DialogueHighlightRegion>(true)
            .Where(region => region != null && !string.IsNullOrWhiteSpace(region.RegionId))
            .GroupBy(region => region.RegionId, StringComparer.Ordinal)
            .ToDictionary(group => group.Key, group => group.First(), StringComparer.Ordinal);

        for (int i = 0; i < snapshot.regions.Count; i++)
        {
            IotHighlightRegionSnapshot saved = snapshot.regions[i];
            if (!regionsById.TryGetValue(saved.regionId, out DialogueHighlightRegion region))
            {
                GameObject regionObject = new GameObject(
                    string.IsNullOrWhiteSpace(saved.objectName)
                        ? "Highlight_" + SanitizeIotHighlightObjectName(saved.regionId)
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
        for (int i = 0; i < snapshot.bindings.Count; i++)
        {
            IotHighlightBindingSnapshot savedBinding = snapshot.bindings[i];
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
