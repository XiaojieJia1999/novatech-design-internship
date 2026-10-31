using System;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

// One-time entry points for Coplay; normal gameplay never invokes scene migration.
public static class Level8EditorMigration
{
    public static string Upgrade()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) throw new InvalidOperationException("Edit Mode required.");
        const string path = "Assets/Scenes/FunctionModelingRoom.unity";
        var original = SceneManager.GetActiveScene();
        var scene = SceneManager.GetSceneByPath(path);
        bool opened = !scene.IsValid() || !scene.isLoaded;
        if (opened) scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Additive);
        try
        {
            SceneManager.SetActiveScene(scene);
            Invoke("UpgradeFunctionModelingVisualWorkspace", "UpgradeOpenScene");
            if (!EditorSceneManager.SaveScene(scene)) throw new InvalidOperationException("Scene save failed.");
            return "Level 8 native workspace upgraded and saved. Original active scene preserved.";
        }
        finally
        {
            if (original.IsValid() && original.isLoaded) SceneManager.SetActiveScene(original);
            if (opened) EditorSceneManager.CloseScene(scene, true);
        }
    }

    public static string ValidateWorkspace() => RunValidation("FunctionModelingVisualWorkspaceValidation", "workspace-validation.txt");
    public static string ValidateRouting() => RunValidation("FunctionModelingOrthogonalRoutingValidation", "routing-validation.txt");
    public static string ValidateDragging() => RunValidation("FunctionModelingDragValidation", "drag-validation.txt");
    public static string ValidateSelection() => RunValidation("FunctionModelingSelectionValidation", "selection-validation.txt");
    public static string ValidateConnectionWorkflow() => RunValidation("FunctionModelingConnectionWorkflowValidation", "connection-workflow-validation.txt");
    public static string ValidateReview() => RunValidation("ProductTargetedReviewValidation", "targeted-review-validation.txt") + "\n"
        + RunValidation("ProductReviewDialogueValidation", "yarn-review-validation.txt");

    public static string RepairWorkspace()
    {
        var original = SceneManager.GetActiveScene();
        const string path = "Assets/Scenes/FunctionModelingRoom.unity";
        var scene = SceneManager.GetSceneByPath(path);
        bool opened = !scene.IsValid() || !scene.isLoaded;
        if (opened) scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Additive);
        try
        {
            SceneManager.SetActiveScene(scene);
            Invoke("UpgradeFunctionModelingVisualWorkspace", "RepairOpenScene");
            if (!EditorSceneManager.SaveScene(scene)) throw new InvalidOperationException("Scene repair save failed.");
            return "Targeted Level 8 workspace repairs saved; original active scene preserved.";
        }
        finally
        {
            if (original.IsValid() && original.isLoaded) SceneManager.SetActiveScene(original);
            if (opened) EditorSceneManager.CloseScene(scene, true);
        }
    }

    private static string RunValidation(string type, string report)
    {
        string result = Invoke(type, "Execute")?.ToString() ?? "Validation completed.";
        string directory = "LocalBackups/Level8VisualUpgrade_20261006";
        Directory.CreateDirectory(directory);
        File.WriteAllText(Path.Combine(directory, report), result);
        return result;
    }

    private static object Invoke(string name, string method)
    {
        Type type = AppDomain.CurrentDomain.GetAssemblies().Select(a => a.GetType(name)).FirstOrDefault(t => t != null);
        if (type == null) throw new InvalidOperationException("Missing type: " + name);
        MethodInfo entry = type.GetMethod(method, BindingFlags.Public | BindingFlags.Static);
        if (entry == null) throw new InvalidOperationException("Missing entry: " + name + "." + method);
        try { return entry.Invoke(null, entry.GetParameters().Select(p => p.HasDefaultValue ? p.DefaultValue : null).ToArray()); }
        catch (TargetInvocationException error) { throw new InvalidOperationException(error.InnerException?.ToString() ?? error.ToString()); }
    }
}
