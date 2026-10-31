using System;

/// <summary>Filters the complete record set, before UI pagination. Days are narrative days, never dates.</summary>
[Serializable]
public sealed class DialogueHistoryFilter
{
    public const string UnknownActivity = "__unknown";
    // 0 = all, -1 = current story day, -2 = unknown, -3 = inclusive range.
    public int day;
    public int fromDay;
    public int toDay;
    public string activityId = "";
    public string search = "";

    public bool HasInvalidRange => day == -3 && fromDay > 0 && toDay > 0 && fromDay > toDay;

    public bool Matches(DialogueHistoryEntry entry, int currentStoryDay)
    {
        if (entry == null || HasInvalidRange) return false;
        if (day > 0 && entry.storyDay != day) return false;
        if (day == -1 && (currentStoryDay <= 0 || entry.storyDay != currentStoryDay)) return false;
        if (day == -2 && entry.storyDay > 0) return false;
        if (day == -3 && (entry.storyDay <= 0 || (fromDay > 0 && entry.storyDay < fromDay)
            || (toDay > 0 && entry.storyDay > toDay))) return false;
        if (activityId == UnknownActivity)
        {
            if (!string.IsNullOrWhiteSpace(entry.activityId)) return false;
        }
        else if (!string.IsNullOrEmpty(activityId) && !string.Equals(activityId, entry.activityId, StringComparison.Ordinal))
            return false;
        string term = search == null ? "" : search.Trim();
        return term.Length == 0 || entry.SearchText.IndexOf(term, StringComparison.OrdinalIgnoreCase) >= 0;
    }
}
