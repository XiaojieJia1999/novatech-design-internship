using UnityEditor;

public static class CoplayRebuildCpsFsmScreens
{
    public static string Execute()
    {
        AssetDatabase.Refresh();
        SetupEditableTeachingScreens.ExecuteCpsFsmMooreMealyOverwrite();
        return "Rebuilt cps_fsm_moore and cps_fsm_mealy.";
    }

    public static string Validate()
    {
        return SetupEditableTeachingScreens.ValidateCpsTeachingScreens();
    }

    public static string InstallHighlights()
    {
        AssetDatabase.Refresh();
        SetupEditableTeachingScreens.RebuildCpsTeachingScreen(
            "cps_fsm_moore_mealy_comparison",
            false);
        SetupEditableTeachingScreens.InstallCpsFsmMooreMealyDialogueHighlights();
        return "Rebuilt the comparison page and installed row-by-row Moore/Mealy highlights.";
    }
}
