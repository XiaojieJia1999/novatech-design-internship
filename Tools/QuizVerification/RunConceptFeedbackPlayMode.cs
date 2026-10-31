using UnityEditor;
using System;
using System.Linq;
using System.Reflection;

/// <summary>Opt-in isolated real-scene validation; requires the Unity Editor.</summary>
public static class RunConceptFeedbackPlayMode
{
    public static string Refresh()
    {
        AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
        return "Refreshed test harness assets.";
    }
    private static Type Find(string name) => AppDomain.CurrentDomain.GetAssemblies()
        .Select(assembly => assembly.GetType(name)).FirstOrDefault(type => type != null)
        ?? throw new InvalidOperationException("Unity has not loaded " + name + ". Refresh script imports first.");

    public static string Execute()
    {
        try { return (string)Find("ConceptFeedbackPlayModeLauncher").GetMethod("Start").Invoke(null, new object[] { "RoomMechantronics" }); }
        catch (TargetInvocationException error) { return "FAILED: " + error.InnerException; }
    }

    public static string Status() => "Playing=" + EditorApplication.isPlaying
        + "; " + Find("ConceptFeedbackPlayModeProbe").GetProperty("Status").GetValue(null)
        + "; isolated saves=" + Find("ConceptFeedbackPlayModeGuard").GetProperty("SaveDirectory").GetValue(null);

    public static string Stop()
    {
        Find("ConceptFeedbackPlayModeLauncher").GetMethod("Stop").Invoke(null, null);
        return "Exiting isolated Play Mode and restoring editor launch settings.";
    }

    public static string CleanupGenerated()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode
            || (bool)Find("ConceptFeedbackPlayModeGuard").GetProperty("IsArmed").GetValue(null))
            throw new InvalidOperationException("Stop the isolated probe before removing generated fixtures.");
        int removed = 0;
        foreach (string room in new[] { "RoomMechantronics", "RoomIoT", "RoomCPS", "RoomBigData" })
        {
            string path = "Assets/Tests/ConceptFeedbackPlayMode/Generated/ConceptFeedbackPlayModeFixture_" + room + ".unity";
            if (AssetDatabase.DeleteAsset(path)) removed++;
        }
        return "Removed " + removed + " disposable scene copies; original scenes retained.";
    }
}
