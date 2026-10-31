#if UNITY_EDITOR
public static class CoplayExecuteCpsTeachingScreens
{
    public static void Execute()
    {
        SetupEditableTeachingScreens.ExecuteCpsOverwrite();
    }

    public static string Validate()
    {
        return SetupEditableTeachingScreens.ValidateCpsTeachingScreens();
    }

    public static string ExecuteHybridLabelFix()
    {
        bool automaton = SetupEditableTeachingScreens.RebuildCpsTeachingScreen("cps_hybrid_automaton");
        bool summary = SetupEditableTeachingScreens.RebuildCpsTeachingScreen("cps_hybrid_hysteresis_summary");
        return $"Rebuilt hybrid label screens: automaton={automaton}, summary={summary}.";
    }

    public static string ExecuteParityImageFix()
    {
        bool rebuilt = SetupEditableTeachingScreens.RebuildCpsTeachingScreen("cps_reliability_parity_error_codes");
        return $"Rebuilt parity teaching screen: {rebuilt}.";
    }

    public static string ExecuteTimerCaptureCompareLabels()
    {
        bool rebuilt = SetupEditableTeachingScreens.RebuildCpsTeachingScreen("cps_timers_capture_compare_pwm", false);
        return $"Rebuilt timer capture/compare teaching screen: {rebuilt}.";
    }

    public static string ExecuteFlowArrowHeadUpgrade()
    {
        int converted = SetupEditableTeachingScreens.UpgradeCpsFlowArrowHeads();
        return $"Upgraded CPS flow arrow heads: {converted}.";
    }
}
#endif
