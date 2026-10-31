using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public partial class ConceptTeachingPlayer
{
    [Header("Dialogue Highlights")]
    [Tooltip("Yellow filament at the center of the mentor-linked highlight.")]
    public Color dialogueHighlightFilamentColor = new Color(1f, 0.78f, 0.10f, 0.92f);
    [Min(0f)] public float dialogueHighlightPulseSpeed = 3.6f;
    [Range(0f, 0.025f)] public float dialogueHighlightScaleAmount = 0.002f;
    [Range(1f, 8f)] public float dialogueHighlightOutlineDistance = 3f;

    private const string DialogueHighlightObjectName = "DialogueHighlight";

    private sealed class DialogueHighlightVisual
    {
        public RectTransform rect;
        public Image[] filamentBorders;
        public float phase;
    }

    private readonly List<DialogueHighlightVisual> dialogueHighlights = new List<DialogueHighlightVisual>();
    private readonly HashSet<RectTransform> dialogueHighlightTargets = new HashSet<RectTransform>();
    private readonly List<RectTransform> mappedDialogueHighlightRegions = new List<RectTransform>();
    private Material dialogueHighlightAdditiveMaterial;

    private void UpdateDialogueHighlights(string lineId, string speaker)
    {
        ClearDialogueHighlights();

        if (activeDialogueHighlightAuthoring == null
            || string.IsNullOrWhiteSpace(lineId)
            || IsPlayerSpeaker(speaker))
        {
            return;
        }

        mappedDialogueHighlightRegions.Clear();
        activeDialogueHighlightAuthoring.CollectRegions(lineId, mappedDialogueHighlightRegions);
        for (int i = 0; i < mappedDialogueHighlightRegions.Count; i++)
        {
            AddDialogueHighlight(mappedDialogueHighlightRegions[i]);
        }
    }

    private void AddDialogueHighlight(RectTransform target)
    {
        if (target == null || !dialogueHighlightTargets.Add(target))
        {
            return;
        }

        GameObject overlay = new GameObject(DialogueHighlightObjectName, typeof(RectTransform));
        overlay.layer = target.gameObject.layer;
        RectTransform rect = overlay.GetComponent<RectTransform>();
        rect.SetParent(target, false);
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
        rect.localScale = Vector3.one;
        rect.SetAsLastSibling();

        RegisterDialogueHighlight(rect);
    }

    private void RegisterDialogueHighlight(RectTransform rect)
    {
        if (rect == null)
        {
            return;
        }

        float filamentThickness = Mathf.Max(1f, dialogueHighlightOutlineDistance);
        Image[] filamentBorders = CreateDialogueHighlightBorders(
            rect,
            "Filament",
            filamentThickness,
            dialogueHighlightFilamentColor);

        dialogueHighlights.Add(new DialogueHighlightVisual
        {
            rect = rect,
            filamentBorders = filamentBorders,
            phase = 0f
        });
    }

    private Image[] CreateDialogueHighlightBorders(
        RectTransform parent,
        string layerName,
        float thickness,
        Color color)
    {
        float half = thickness * 0.5f;
        return new[]
        {
            CreateDialogueHighlightBorder(parent, $"{layerName}_Top", new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(-half, -half), new Vector2(half, half), color),
            CreateDialogueHighlightBorder(parent, $"{layerName}_Bottom", Vector2.zero, new Vector2(1f, 0f), new Vector2(-half, -half), new Vector2(half, half), color),
            CreateDialogueHighlightBorder(parent, $"{layerName}_Left", Vector2.zero, new Vector2(0f, 1f), new Vector2(-half, -half), new Vector2(half, half), color),
            CreateDialogueHighlightBorder(parent, $"{layerName}_Right", new Vector2(1f, 0f), Vector2.one, new Vector2(-half, -half), new Vector2(half, half), color)
        };
    }

    private Image CreateDialogueHighlightBorder(
        RectTransform parent,
        string borderName,
        Vector2 anchorMin,
        Vector2 anchorMax,
        Vector2 offsetMin,
        Vector2 offsetMax,
        Color color)
    {
        GameObject borderObject = new GameObject(borderName, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        borderObject.layer = parent.gameObject.layer;

        RectTransform borderRect = borderObject.GetComponent<RectTransform>();
        borderRect.SetParent(parent, false);
        borderRect.anchorMin = anchorMin;
        borderRect.anchorMax = anchorMax;
        borderRect.offsetMin = offsetMin;
        borderRect.offsetMax = offsetMax;

        Image border = borderObject.GetComponent<Image>();
        border.color = color;
        border.raycastTarget = false;
        border.maskable = true;
        Material additiveMaterial = GetDialogueHighlightAdditiveMaterial();
        if (additiveMaterial != null)
        {
            border.material = additiveMaterial;
        }

        return border;
    }

    private Material GetDialogueHighlightAdditiveMaterial()
    {
        if (dialogueHighlightAdditiveMaterial != null)
        {
            return dialogueHighlightAdditiveMaterial;
        }

        Shader shader = Shader.Find("UI/ConceptTeachingAdditiveGlow");
        if (shader == null)
        {
            return null;
        }

        dialogueHighlightAdditiveMaterial = new Material(shader)
        {
            name = "ConceptTeachingAdditiveGlow (Runtime)",
            hideFlags = HideFlags.HideAndDontSave
        };
        return dialogueHighlightAdditiveMaterial;
    }

    private void AnimateDialogueHighlights()
    {
        if (dialogueHighlights.Count == 0)
        {
            return;
        }

        float speed = Mathf.Max(0.1f, dialogueHighlightPulseSpeed);
        for (int i = dialogueHighlights.Count - 1; i >= 0; i--)
        {
            DialogueHighlightVisual highlight = dialogueHighlights[i];
            if (highlight?.rect == null || highlight.filamentBorders == null)
            {
                dialogueHighlights.RemoveAt(i);
                continue;
            }

            float wave = (Mathf.Sin(Time.unscaledTime * speed + highlight.phase) + 1f) * 0.5f;
            Color filamentColor = dialogueHighlightFilamentColor;
            filamentColor.a *= Mathf.Lerp(0.68f, 1f, wave);
            SetDialogueHighlightBorderColors(highlight.filamentBorders, filamentColor);

            float scale = 1f + Mathf.Max(0f, dialogueHighlightScaleAmount) * wave;
            highlight.rect.localScale = new Vector3(scale, scale, 1f);
        }
    }

    private static void SetDialogueHighlightBorderColors(Image[] borders, Color color)
    {
        if (borders == null)
        {
            return;
        }

        for (int borderIndex = 0; borderIndex < borders.Length; borderIndex++)
        {
            if (borders[borderIndex] != null)
            {
                borders[borderIndex].color = color;
            }
        }
    }

    private void ClearDialogueHighlights()
    {
        for (int i = 0; i < dialogueHighlights.Count; i++)
        {
            DialogueHighlightVisual highlight = dialogueHighlights[i];
            if (highlight?.rect != null)
            {
                Destroy(highlight.rect.gameObject);
            }
        }

        dialogueHighlights.Clear();
        dialogueHighlightTargets.Clear();
        mappedDialogueHighlightRegions.Clear();
    }

    private void OnDestroy()
    {
        if (dialogueHighlightAdditiveMaterial == null)
        {
            return;
        }

        if (Application.isPlaying)
        {
            Destroy(dialogueHighlightAdditiveMaterial);
        }
        else
        {
            DestroyImmediate(dialogueHighlightAdditiveMaterial);
        }

        dialogueHighlightAdditiveMaterial = null;
    }
}
