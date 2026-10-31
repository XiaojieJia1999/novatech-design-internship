using System;
using System.Globalization;
using System.Text.RegularExpressions;
using UnityEngine;
using Yarn.Unity;

// Previews use the same compiled Yarn strings, substitutions and markup as displayed dialogue.
public static class YarnTtsText
{
    private static readonly Regex Placeholder = new Regex(@"\{(\d+)\}", RegexOptions.CultureInvariant);

    public static RoomTtsPreloadPlan.Line Resolve(YarnProject project, string lineId, params object[] values)
        => ResolveLocalized(project, "en", lineId, values);

    public static RoomTtsPreloadPlan.Line ResolveLocalized(YarnProject project, string locale, string lineId, params object[] values)
    {
        if (project == null || string.IsNullOrWhiteSpace(lineId)) return null;
        string sourceId = project.lineMetadata?.GetShadowLineSource(lineId) ?? lineId;
        string raw = project.GetLocalization(locale)?.GetLocalizedString(sourceId);
        if (string.IsNullOrWhiteSpace(raw))
        {
            Debug.LogWarning($"Yarn TTS: Missing line '{lineId}'; preload skipped.");
            return null;
        }
        values ??= Array.Empty<object>();
        int expected = 0;
        foreach (Match match in Placeholder.Matches(raw))
            expected = Math.Max(expected, int.Parse(match.Groups[1].Value, CultureInfo.InvariantCulture) + 1);
        if (expected != values.Length)
        {
            Debug.LogWarning($"Yarn TTS: '{lineId}' expects {expected} substitutions, received {values.Length}; preload skipped.");
            return null;
        }
        string[] substitutions = Array.ConvertAll(values, value => Convert.ToString(value, CultureInfo.InvariantCulture) ?? string.Empty);
        var parser = new Yarn.Markup.LineParser();
        var builtIns = new Yarn.Markup.BuiltInMarkupReplacer();
        parser.RegisterMarkerProcessor("select", builtIns);
        parser.RegisterMarkerProcessor("plural", builtIns);
        parser.RegisterMarkerProcessor("ordinal", builtIns);
        var line = new LocalizedLine
        {
            TextID = lineId,
            Text = parser.ParseString(Yarn.Markup.LineParser.ExpandSubstitutions(raw, substitutions), locale)
        };
        string text = line.TextWithoutCharacterName.Text.Trim();
        return text.Length == 0 ? null : new RoomTtsPreloadPlan.Line
        {
            LineId = lineId, Speaker = line.CharacterName ?? string.Empty, Text = text
        };
    }
}
