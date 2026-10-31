using System;
using System.Collections.Generic;
using System.Text;
using System.Text.RegularExpressions;

/// <summary>A dialogue event in narrative order. Zero means the original story day is unknown.</summary>
[Serializable]
public sealed class DialogueHistoryEntry
{
    public string id;
    public int storyDay;
    public string sceneName;
    public string activityId;
    public string activityName;
    public string sessionId;
    public string nodeName;
    public string speaker;
    public string text;
    public string kind = "line";
    public List<string> options = new List<string>();
    public int chosenIndex = -1;
    public string legacyRichText;

    private static readonly Regex RichTextTag = new Regex("<[^>]*>", RegexOptions.Compiled);

    public string SearchText
    {
        get
        {
            var value = new StringBuilder();
            value.Append(speaker).Append(' ').Append(text).Append(' ')
                .Append(activityName).Append(' ').Append(sceneName).Append(' ').Append(nodeName);
            if (options != null)
                foreach (string option in options)
                    value.Append(' ').Append(option);
            value.Append(' ').Append(legacyRichText);
            return RichTextTag.Replace(value.ToString(), string.Empty);
        }
    }

    public string ToRichText()
    {
        if (kind == "legacy")
            return legacyRichText ?? text ?? string.Empty;

        if (kind == "options")
        {
            var value = new StringBuilder();
            if (options != null)
            {
                for (int i = 0; i < options.Count; i++)
                {
                    if (i > 0)
                        value.AppendLine();
                    value.Append(i == chosenIndex
                        ? $"<color=#FFD700>> {options[i]}</color>"
                        : $"<color=#fafaf7>  {options[i]}</color>");
                }
            }
            return value.ToString();
        }

        return string.IsNullOrEmpty(speaker) ? text ?? string.Empty : $"<b>{speaker}</b>: {text}";
    }

    public DialogueHistoryEntry Clone()
    {
        return new DialogueHistoryEntry
        {
            id = id,
            storyDay = storyDay,
            sceneName = sceneName,
            activityId = activityId,
            activityName = activityName,
            sessionId = sessionId,
            nodeName = nodeName,
            speaker = speaker,
            text = text,
            kind = kind,
            options = options == null ? new List<string>() : new List<string>(options),
            chosenIndex = chosenIndex,
            legacyRichText = legacyRichText
        };
    }

    public static DialogueHistoryEntry FromLegacy(string value)
    {
        return new DialogueHistoryEntry
        {
            id = Guid.NewGuid().ToString("N"),
            kind = "legacy",
            legacyRichText = value ?? string.Empty,
            // v1 never recorded a story day or source. Do not infer either from wall-clock time.
            storyDay = 0
        };
    }
}
