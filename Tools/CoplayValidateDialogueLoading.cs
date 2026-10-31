public static class CoplayValidateDialogueLoading
{
    public static string Validate()
    {
        ValidateDialogueLoadingIndicator.Execute();
        return "Loading indicator validation passed. Previews: Temp/DialogueLoadingPreviews";
    }
}
