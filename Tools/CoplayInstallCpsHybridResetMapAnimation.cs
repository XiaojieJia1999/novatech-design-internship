using UnityEditor;

public static class CoplayInstallCpsHybridResetMapAnimation
{
    public static string Execute()
    {
        AssetDatabase.Refresh();
        SetupEditableTeachingScreens.InstallCpsHybridResetMapAnimation();
        return SetupEditableTeachingScreens.ValidateCpsHybridResetMapAnimation();
    }
}
