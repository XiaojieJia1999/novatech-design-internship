using UnityEditor;

public static class CoplaySetupDialogueLoading
{
    public static string Execute()
    {
        SetupDialogueLoadingIndicator.Execute();
        return SetupDialogueLoadingIndicator.PrefabPath;
    }

    public static string Refresh()
    {
        AssetDatabase.Refresh();
        return "Unity asset refresh requested.";
    }

    public static string Validate()
    {
        ValidateDialogueLoadingIndicator.Execute();
        return "Loading indicator validation passed. Previews: Temp/DialogueLoadingPreviews";
    }
}
