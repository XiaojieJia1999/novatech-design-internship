using System;
using System.IO;
using System.Linq;
using System.Reflection;

// Coplay entry points for the function-modeling Edit Mode checks.
public static class ValidateFunctionModeling
{
    public static string ValidateWorkspace() => RunValidation("FunctionModelingVisualWorkspaceValidation", "workspace-validation.txt");
    public static string ValidateRouting() => RunValidation("FunctionModelingOrthogonalRoutingValidation", "routing-validation.txt");
    public static string ValidateDragging() => RunValidation("FunctionModelingDragValidation", "drag-validation.txt");
    public static string ValidateSelection() => RunValidation("FunctionModelingSelectionValidation", "selection-validation.txt");
    public static string ValidateConnectionWorkflow() => RunValidation("FunctionModelingConnectionWorkflowValidation", "connection-workflow-validation.txt");
    public static string ValidateReview() => RunValidation("ProductTargetedReviewValidation", "targeted-review-validation.txt") + "\n"
        + RunValidation("ProductReviewDialogueValidation", "yarn-review-validation.txt");

    private static string RunValidation(string type, string report)
    {
        string result = Invoke(type, "Execute")?.ToString() ?? "Validation completed.";
        string directory = "Temp/FunctionModelingValidation";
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
