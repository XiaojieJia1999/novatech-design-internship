using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class TeachingFullScreenPage : MonoBehaviour
{
    private const float SpeakerNameFontMax = 38f;
    private const float SpeakerNameFontMin = 24f;
    private const float DialogueFontMax = 38f;
    private const float DialogueFontMin = 20f;

    [Tooltip("The TeachFullScreenStep id this prefab is intended for, for example testing_application.")]
    public string stepId;

    [Tooltip("Design canvas size used in Prefab Mode. Runtime keeps this size internally and scales the whole prefab uniformly.")]
    public Vector2 designSize = new Vector2(1360f, 884f);

    [Tooltip("Keep the prefab as a fixed design canvas at runtime so Prefab Mode positioning matches the in-game result.")]
    public bool useUniformRuntimeScale = true;

    [Tooltip("Hide the built-in subtitle above the editable content area and give the prefab more vertical room.")]
    public bool hideBuiltInSubtitle = true;

    [Header("Optional Runtime Text Bindings")]
    public TMP_Text speakerNameText;
    public TMP_Text dialogueLineText;
    public Image speakerImage;

    public void ApplyDialogueContext(string speakerName, string dialogueLine, Sprite speakerSprite)
    {
        if (speakerNameText != null)
        {
            ConfigureBoundedText(speakerNameText, SpeakerNameFontMax, SpeakerNameFontMin);
            speakerNameText.text = speakerName ?? string.Empty;
        }

        if (dialogueLineText != null)
        {
            ConfigureBoundedText(dialogueLineText, GetDialogueFontMax(dialogueLine), DialogueFontMin);
            dialogueLineText.text = dialogueLine ?? string.Empty;
        }

        if (speakerImage != null)
        {
            speakerImage.sprite = speakerSprite;
            speakerImage.enabled = speakerSprite != null;
        }
    }

    private static void ConfigureBoundedText(TMP_Text text, float maxFontSize, float minFontSize)
    {
        if (text == null)
        {
            return;
        }

        text.enableAutoSizing = true;
        text.fontSize = maxFontSize;
        text.fontSizeMax = maxFontSize;
        text.fontSizeMin = minFontSize;
        text.textWrappingMode = TextWrappingModes.Normal;
        text.overflowMode = TextOverflowModes.Ellipsis;
        text.margin = new Vector4(2f, 2f, 2f, 2f);
    }

    private static float GetDialogueFontMax(string line)
    {
        int length = string.IsNullOrEmpty(line) ? 0 : line.Length;
        if (length >= 230)
        {
            return 27f;
        }

        if (length >= 180)
        {
            return 30f;
        }

        if (length >= 130)
        {
            return 33f;
        }

        if (length >= 90)
        {
            return 35f;
        }

        return DialogueFontMax;
    }
}
