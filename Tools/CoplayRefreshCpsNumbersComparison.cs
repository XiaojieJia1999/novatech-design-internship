using UnityEditor;

public static class CoplayRefreshCpsNumbersComparison
{
    public static string Execute()
    {
        AssetDatabase.Refresh();
        SetupEditableTeachingScreens.InstallCpsNumbersComparisonDialogueHighlights();
        return "Installed row-by-row highlights for cps_numbers_comparison.";
    }

    public static string ExecuteTwosComplement()
    {
        AssetDatabase.Refresh();
        SetupEditableTeachingScreens.InstallCpsNumbersTwosComplementDialogueHighlights();
        return "Installed the additional two's-complement dialogue highlight.";
    }
}
