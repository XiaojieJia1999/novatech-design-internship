using UnityEditor;
using UnityEngine.SceneManagement;

public static class CoplayOfflineTts
{
    public static string ExportBaked() => ExportKokoroPrebake.Execute();
    public static string ExportRoomBaked() => ExportRoomKokoroPrebake.Execute();
    public static string Refresh()
    {
        AssetDatabase.Refresh();
        return "Asset refresh requested.";
    }
    public static string Inspect()
    {
        string result = "Company=" + PlayerSettings.companyName + " Product=" + PlayerSettings.productName
            + " Playing=" + EditorApplication.isPlaying + " Compiling=" + EditorApplication.isCompiling + "\n";
        for (int i = 0; i < SceneManager.sceneCount; i++)
        {
            Scene scene = SceneManager.GetSceneAt(i);
            result += scene.path + " dirty=" + scene.isDirty + "\n";
        }
        return result;
    }
}
