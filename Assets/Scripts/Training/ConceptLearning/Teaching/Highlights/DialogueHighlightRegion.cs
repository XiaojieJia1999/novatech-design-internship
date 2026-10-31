using UnityEngine;

[DisallowMultipleComponent]
[RequireComponent(typeof(RectTransform))]
public sealed class DialogueHighlightRegion : MonoBehaviour
{
    [SerializeField]
    [Tooltip("Stable identifier used to recognize this authoring region inside its teaching prefab.")]
    private string regionId;

    [SerializeField]
    [Tooltip("Human-readable label shown beside dialogue binding checkboxes in the Inspector.")]
    private string displayName;

    public string RegionId => regionId ?? string.Empty;

    public string DisplayName => string.IsNullOrWhiteSpace(displayName)
        ? gameObject.name
        : displayName;

    public RectTransform RectTransform => transform as RectTransform;

    public void Configure(string id, string label)
    {
        regionId = id ?? string.Empty;
        displayName = label ?? string.Empty;
    }
}
