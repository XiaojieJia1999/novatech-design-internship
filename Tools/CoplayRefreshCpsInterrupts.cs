using UnityEditor;

public static class CoplayRefreshCpsInterrupts
{
    public static string Execute()
    {
        AssetDatabase.Refresh();
        SetupEditableTeachingScreens.InstallCpsInterruptDialogueHighlights();
        return "Refreshed CPS interrupt dialogue highlights.";
    }
}
