using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using UnityEditor;

public sealed class DialogueHighlightYarnLine
{
    public string StepId;
    public string LineId;
    public string Speaker;
    public string Text;
    public string AssetPath;
    public string NodeName;
    public int SourceLineIndex;
}

public static class DialogueHighlightYarnIndex
{
    private static readonly Regex FullScreenCommandRegex = new Regex(
        @"^\s*<<TeachFullScreenStep\s+([^\s>]+)",
        RegexOptions.Compiled | RegexOptions.IgnoreCase);

    private static readonly Regex OtherTeachingCommandRegex = new Regex(
        @"^\s*<<(TeachStep|HideConceptTeaching|EndTeaching)\b",
        RegexOptions.Compiled | RegexOptions.IgnoreCase);

    private static readonly Regex LineTagRegex = new Regex(
        @"(?:^|\s)#line:([A-Za-z0-9_-]+)",
        RegexOptions.Compiled);

    private static Dictionary<string, List<DialogueHighlightYarnLine>> linesByStep;

    public static IReadOnlyList<DialogueHighlightYarnLine> GetLines(string stepId)
    {
        EnsureBuilt();
        string normalizedStepId = NormalizeStepId(stepId);
        return linesByStep.TryGetValue(normalizedStepId, out List<DialogueHighlightYarnLine> lines)
            ? lines
            : Array.Empty<DialogueHighlightYarnLine>();
    }

    public static int EnsureStableLineIds(string stepId)
    {
        return EnsureStableLineIds(new[] { stepId });
    }

    public static int EnsureStableLineIds(IEnumerable<string> stepIds)
    {
        if (stepIds == null)
        {
            return 0;
        }

        HashSet<string> normalizedStepIds = new HashSet<string>(
            stepIds.Select(NormalizeStepId).Where(stepId => !string.IsNullOrWhiteSpace(stepId)),
            StringComparer.OrdinalIgnoreCase);
        if (normalizedStepIds.Count == 0)
        {
            return 0;
        }

        EnsureBuilt();
        List<DialogueHighlightYarnLine> missing = normalizedStepIds
            .Where(stepId => linesByStep.ContainsKey(stepId))
            .SelectMany(stepId => linesByStep[stepId])
            .Where(line => string.IsNullOrWhiteSpace(line.LineId))
            .ToList();
        if (missing.Count == 0)
        {
            return 0;
        }

        HashSet<string> existingTags = CollectExistingTags();
        int changed = 0;
        foreach (IGrouping<string, DialogueHighlightYarnLine> fileGroup in missing.GroupBy(line => line.AssetPath))
        {
            string assetPath = fileGroup.Key;
            string source = File.ReadAllText(assetPath);
            string newline = source.Contains("\r\n", StringComparison.Ordinal) ? "\r\n" : "\n";
            string[] sourceLines = Regex.Split(source, "\r\n|\n|\r");

            foreach (DialogueHighlightYarnLine line in fileGroup.OrderByDescending(item => item.SourceLineIndex))
            {
                if (line.SourceLineIndex < 0 || line.SourceLineIndex >= sourceLines.Length
                    || LineTagRegex.IsMatch(sourceLines[line.SourceLineIndex]))
                {
                    continue;
                }

                string tag = CreateStableTag(line, existingTags);
                sourceLines[line.SourceLineIndex] = sourceLines[line.SourceLineIndex].TrimEnd() + $" #line:{tag}";
                existingTags.Add(tag);
                changed++;
            }

            File.WriteAllText(assetPath, string.Join(newline, sourceLines), new UTF8Encoding(false));
            AssetDatabase.ImportAsset(assetPath, ImportAssetOptions.ForceUpdate);
        }

        Invalidate();
        AssetDatabase.Refresh(ImportAssetOptions.ForceUpdate);
        return changed;
    }

    public static void Invalidate()
    {
        linesByStep = null;
    }

    private static void EnsureBuilt()
    {
        if (linesByStep != null)
        {
            return;
        }

        linesByStep = new Dictionary<string, List<DialogueHighlightYarnLine>>(StringComparer.OrdinalIgnoreCase);
        if (!Directory.Exists("Assets/Yarn"))
        {
            return;
        }

        string[] files = Directory.GetFiles("Assets/Yarn", "*.yarn", SearchOption.AllDirectories);
        for (int fileIndex = 0; fileIndex < files.Length; fileIndex++)
        {
            ParseFile(files[fileIndex].Replace('\\', '/'));
        }

        foreach (List<DialogueHighlightYarnLine> lines in linesByStep.Values)
        {
            lines.Sort((left, right) =>
            {
                int pathComparison = string.Compare(left.AssetPath, right.AssetPath, StringComparison.OrdinalIgnoreCase);
                return pathComparison != 0 ? pathComparison : left.SourceLineIndex.CompareTo(right.SourceLineIndex);
            });
        }
    }

    private static void ParseFile(string assetPath)
    {
        string[] sourceLines = Regex.Split(File.ReadAllText(assetPath), "\r\n|\n|\r");
        string currentNode = string.Empty;
        string activeStepId = string.Empty;
        bool inNodeBody = false;

        for (int lineIndex = 0; lineIndex < sourceLines.Length; lineIndex++)
        {
            string rawLine = sourceLines[lineIndex];
            string trimmed = rawLine.Trim();

            if (!inNodeBody && trimmed.StartsWith("title:", StringComparison.OrdinalIgnoreCase))
            {
                currentNode = trimmed.Substring("title:".Length).Trim();
                continue;
            }

            if (trimmed == "---")
            {
                inNodeBody = true;
                activeStepId = string.Empty;
                continue;
            }

            if (trimmed == "===")
            {
                inNodeBody = false;
                activeStepId = string.Empty;
                continue;
            }

            if (!inNodeBody)
            {
                continue;
            }

            Match fullScreenCommand = FullScreenCommandRegex.Match(trimmed);
            if (fullScreenCommand.Success)
            {
                activeStepId = NormalizeStepId(fullScreenCommand.Groups[1].Value);
                continue;
            }

            if (OtherTeachingCommandRegex.IsMatch(trimmed))
            {
                activeStepId = string.Empty;
                continue;
            }

            if (string.IsNullOrEmpty(activeStepId)
                || string.IsNullOrEmpty(trimmed)
                || trimmed.StartsWith("<<", StringComparison.Ordinal)
                || trimmed.StartsWith("->", StringComparison.Ordinal)
                || trimmed.StartsWith("//", StringComparison.Ordinal))
            {
                continue;
            }

            int colonIndex = trimmed.IndexOf(':');
            if (colonIndex <= 0 || colonIndex >= trimmed.Length - 1)
            {
                continue;
            }

            string speaker = trimmed.Substring(0, colonIndex).Trim();
            if (speaker.IndexOfAny(new[] { '<', '>', '[', ']' }) >= 0)
            {
                continue;
            }

            string dialogueText = trimmed.Substring(colonIndex + 1).Trim();
            Match lineTag = LineTagRegex.Match(dialogueText);
            string lineId = lineTag.Success ? $"line:{lineTag.Groups[1].Value}" : string.Empty;
            if (lineTag.Success)
            {
                dialogueText = dialogueText.Remove(lineTag.Index).TrimEnd();
            }

            if (!linesByStep.TryGetValue(activeStepId, out List<DialogueHighlightYarnLine> stepLines))
            {
                stepLines = new List<DialogueHighlightYarnLine>();
                linesByStep.Add(activeStepId, stepLines);
            }

            stepLines.Add(new DialogueHighlightYarnLine
            {
                StepId = activeStepId,
                LineId = lineId,
                Speaker = speaker,
                Text = dialogueText,
                AssetPath = assetPath,
                NodeName = currentNode,
                SourceLineIndex = lineIndex
            });
        }
    }

    private static HashSet<string> CollectExistingTags()
    {
        HashSet<string> result = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        string[] files = Directory.GetFiles("Assets/Yarn", "*.yarn", SearchOption.AllDirectories);
        for (int fileIndex = 0; fileIndex < files.Length; fileIndex++)
        {
            string source = File.ReadAllText(files[fileIndex]);
            MatchCollection matches = LineTagRegex.Matches(source);
            for (int matchIndex = 0; matchIndex < matches.Count; matchIndex++)
            {
                result.Add(matches[matchIndex].Groups[1].Value);
            }
        }

        return result;
    }

    private static string CreateStableTag(DialogueHighlightYarnLine line, HashSet<string> existingTags)
    {
        string seed = $"{line.AssetPath}|{line.NodeName}|{line.SourceLineIndex}|{line.Speaker}|{line.Text}";
        using SHA256 sha = SHA256.Create();
        byte[] hash = sha.ComputeHash(Encoding.UTF8.GetBytes(seed));
        string full = BitConverter.ToString(hash).Replace("-", string.Empty).ToLowerInvariant();
        for (int length = 12; length <= full.Length; length += 2)
        {
            string candidate = full.Substring(0, length);
            if (!existingTags.Contains(candidate))
            {
                return candidate;
            }
        }

        return Guid.NewGuid().ToString("N");
    }

    private static string NormalizeStepId(string value)
    {
        return string.IsNullOrWhiteSpace(value) ? string.Empty : value.Trim().ToLowerInvariant();
    }
}

internal sealed class DialogueHighlightYarnAssetPostprocessor : AssetPostprocessor
{
    private static void OnPostprocessAllAssets(
        string[] importedAssets,
        string[] deletedAssets,
        string[] movedAssets,
        string[] movedFromAssetPaths)
    {
        if (ContainsYarnAsset(importedAssets)
            || ContainsYarnAsset(deletedAssets)
            || ContainsYarnAsset(movedAssets)
            || ContainsYarnAsset(movedFromAssetPaths))
        {
            DialogueHighlightYarnIndex.Invalidate();
        }
    }

    private static bool ContainsYarnAsset(string[] paths)
    {
        return paths != null && paths.Any(path => path.EndsWith(".yarn", StringComparison.OrdinalIgnoreCase));
    }
}
