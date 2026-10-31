using System;
using System.Collections.Generic;
using UnityEngine;

[Serializable]
public sealed class DialogueHighlightBinding
{
    [SerializeField] private string lineId;
    [SerializeField] private List<DialogueHighlightRegion> regions = new List<DialogueHighlightRegion>();

    public string LineId
    {
        get => lineId ?? string.Empty;
        set => lineId = value ?? string.Empty;
    }

    public List<DialogueHighlightRegion> Regions => regions;
}

[DisallowMultipleComponent]
public sealed class DialogueHighlightAuthoring : MonoBehaviour
{
    [SerializeField]
    [Tooltip("Yarn line IDs mapped to the editable highlight regions stored inside this teaching prefab.")]
    private List<DialogueHighlightBinding> bindings = new List<DialogueHighlightBinding>();

    public IReadOnlyList<DialogueHighlightBinding> Bindings => bindings;

    public int CollectRegions(string lineId, List<RectTransform> destination)
    {
        if (destination == null || string.IsNullOrWhiteSpace(lineId))
        {
            return 0;
        }

        string normalizedLineId = NormalizeLineId(lineId);
        for (int bindingIndex = 0; bindingIndex < bindings.Count; bindingIndex++)
        {
            DialogueHighlightBinding binding = bindings[bindingIndex];
            if (binding == null
                || !string.Equals(NormalizeLineId(binding.LineId), normalizedLineId, StringComparison.Ordinal))
            {
                continue;
            }

            List<DialogueHighlightRegion> mappedRegions = binding.Regions;
            for (int regionIndex = 0; regionIndex < mappedRegions.Count; regionIndex++)
            {
                RectTransform rect = mappedRegions[regionIndex]?.RectTransform;
                if (rect != null && rect.gameObject.activeInHierarchy && !destination.Contains(rect))
                {
                    destination.Add(rect);
                }
            }
        }

        return destination.Count;
    }

    public bool IsRegionBound(string lineId, DialogueHighlightRegion region)
    {
        DialogueHighlightBinding binding = FindBinding(lineId);
        return binding != null && region != null && binding.Regions.Contains(region);
    }

    public void SetRegionBound(string lineId, DialogueHighlightRegion region, bool bound)
    {
        if (string.IsNullOrWhiteSpace(lineId) || region == null)
        {
            return;
        }

        DialogueHighlightBinding binding = FindBinding(lineId);
        if (bound)
        {
            if (binding == null)
            {
                binding = new DialogueHighlightBinding { LineId = NormalizeLineId(lineId) };
                bindings.Add(binding);
            }

            if (!binding.Regions.Contains(region))
            {
                binding.Regions.Add(region);
            }
        }
        else if (binding != null)
        {
            binding.Regions.Remove(region);
            if (binding.Regions.Count == 0)
            {
                bindings.Remove(binding);
            }
        }
    }

    public void RemoveBinding(string lineId)
    {
        DialogueHighlightBinding binding = FindBinding(lineId);
        if (binding != null)
        {
            bindings.Remove(binding);
        }
    }

    public void RemoveRegionReferences(DialogueHighlightRegion region)
    {
        if (region == null)
        {
            return;
        }

        for (int bindingIndex = bindings.Count - 1; bindingIndex >= 0; bindingIndex--)
        {
            DialogueHighlightBinding binding = bindings[bindingIndex];
            if (binding == null)
            {
                bindings.RemoveAt(bindingIndex);
                continue;
            }

            binding.Regions.RemoveAll(candidate => candidate == null || candidate == region);
            if (binding.Regions.Count == 0)
            {
                bindings.RemoveAt(bindingIndex);
            }
        }
    }

    public void ClearBindings()
    {
        bindings.Clear();
    }

    private DialogueHighlightBinding FindBinding(string lineId)
    {
        string normalizedLineId = NormalizeLineId(lineId);
        if (string.IsNullOrEmpty(normalizedLineId))
        {
            return null;
        }

        for (int i = 0; i < bindings.Count; i++)
        {
            DialogueHighlightBinding binding = bindings[i];
            if (binding != null
                && string.Equals(NormalizeLineId(binding.LineId), normalizedLineId, StringComparison.Ordinal))
            {
                return binding;
            }
        }

        return null;
    }

    private static string NormalizeLineId(string lineId)
    {
        if (string.IsNullOrWhiteSpace(lineId))
        {
            return string.Empty;
        }

        string trimmed = lineId.Trim();
        return trimmed.StartsWith("line:", StringComparison.Ordinal)
            ? trimmed
            : $"line:{trimmed}";
    }
}
