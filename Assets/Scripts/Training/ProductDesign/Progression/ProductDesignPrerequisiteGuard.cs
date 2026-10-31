using UnityEngine;

public static class ProductDesignPrerequisiteGuard
{
    public static bool HasBadge(int badgeNumber)
    {
        if (badgeNumber <= 0)
            return true;

        return LearningPrerequisiteGuard.HasBadgeOrLocalResult(badgeNumber);
    }

    public static string BuildMissingInstruction(string previousLevelName, string currentLevelName)
    {
        string previous = string.IsNullOrWhiteSpace(previousLevelName) ? "the previous level" : previousLevelName;
        string current = string.IsNullOrWhiteSpace(currentLevelName) ? "this room" : currentLevelName;
        return $"Finish {previous} and have Marry confirm the result before starting {current}.";
    }

    public static void ApplyMissingPrerequisiteDashboard(
        string previousLevelName,
        string currentLevelName,
        string instruction)
    {
        string message = string.IsNullOrWhiteSpace(instruction)
            ? BuildMissingInstruction(previousLevelName, currentLevelName)
            : instruction;

        if (GameManager.Instance == null)
            return;

        GameManager.Instance.SetNextInstruction(message);
    }
}
