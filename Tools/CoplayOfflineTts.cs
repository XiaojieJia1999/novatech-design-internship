using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class CoplayOfflineTts
{
    private static bool queuedScriptsOnly;

    public static string QueueBuild() => QueueBuildCore(false);
    public static string QueueScriptBuild() => QueueBuildCore(true);

    private static string QueueBuildCore(bool scriptsOnly)
    {
        if (EditorApplication.isPlaying || EditorApplication.isCompiling)
            return "Editor is busy; no build queued.";
        if (!scriptsOnly)
            for (int i = 0; i < SceneManager.sceneCount; i++)
                if (SceneManager.GetSceneAt(i).isDirty)
                    return "Unsaved scene; no build queued: " + SceneManager.GetSceneAt(i).path;
        queuedScriptsOnly = scriptsOnly;
        System.IO.Directory.CreateDirectory("Temp/OfflineTtsBuild");
        System.IO.File.WriteAllText("Temp/OfflineTtsBuild/queued-build-result.txt", "QUEUED");
        EditorApplication.update += BuildOnEditorUpdate;
        return "Build queued for one editor update outside the player loop.";
    }
    private static void BuildOnEditorUpdate()
    {
        EditorApplication.update -= BuildOnEditorUpdate;
        try
        {
            System.IO.File.WriteAllText("Temp/OfflineTtsBuild/queued-build-result.txt", "RUNNING");
            string result = SetupOfflineTts.BuildSmokeTest(queuedScriptsOnly);
            System.IO.File.WriteAllText("Temp/OfflineTtsBuild/queued-build-result.txt", "SUCCESS " + result);
        }
        catch (System.Exception exception)
        {
            System.IO.File.WriteAllText("Temp/OfflineTtsBuild/queued-build-result.txt", "FAILED " + exception);
            Debug.LogException(exception);
        }
    }
    public static string Build() => SetupOfflineTts.BuildSmokeTest();
    public static string ValidateUi() => ValidateOfflineTtsUi.Execute();
    public static string ExportBaked() => ExportKokoroPrebake.Execute();
    public static string ExportRoomBaked() => ExportRoomKokoroPrebake.Execute();
    public static string ClearPendingBuild()
    {
        if (EditorApplication.delayCall != null)
            foreach (System.Delegate callback in EditorApplication.delayCall.GetInvocationList())
                if (callback.Method.DeclaringType?.FullName.Contains("CoplayOfflineTts") == true
                    && callback.Method.Name.Contains("ScheduleBuild"))
                    EditorApplication.delayCall -= (EditorApplication.CallbackFunction)callback;
        return "Cleared only this task's old build callback.";
    }
    public static string Refresh()
    {
        AssetDatabase.Refresh();
        return "Asset refresh requested.";
    }
    public static string Execute()
    {
        SetupOfflineTts.Execute();
        return "Offline voice controls installed without replacing existing scene layouts.";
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
