using UnityEngine;

/// <summary>
/// Scene-editable visual theme for product design mini-game panels.
/// Attach this to HotspotUI, SequenceUI, AssemblyUI or similar panel roots so
/// designers can tune region colours and generated UI styling in the Inspector.
/// </summary>
public class ProductDesignMiniGamePanelTheme : MonoBehaviour
{
    [Header("Panel")]
    public Color panelBackgroundColor = ProductDesignMiniGameUi.PanelBackgroundColor;
    public Color panelBorderColor = new Color(0.38f, 0.53f, 0.68f, 0.38f);
    public Color panelShadowColor = new Color(0f, 0f, 0f, 0.36f);
    public Vector2 panelBorderDistance = new Vector2(2f, -2f);
    public Vector2 panelShadowDistance = new Vector2(0f, -4f);

    [Header("Scene Regions")]
    public Color headerRegionColor = ProductDesignMiniGameUi.HeaderRegionColor;
    public Color instructionRegionColor = ProductDesignMiniGameUi.InstructionRegionColor;
    public Color feedbackRegionColor = ProductDesignMiniGameUi.FeedbackRegionColor;
    public Color contentRegionColor = ProductDesignMiniGameUi.ContentRegionColor;
    public Color headerBorderColor = new Color(0.46f, 0.68f, 0.88f, 0.56f);
    public Color instructionBorderColor = new Color(0.40f, 0.64f, 0.88f, 0.36f);
    public Color feedbackBorderColor = new Color(0.96f, 0.72f, 0.28f, 0.34f);
    public Color contentBorderColor = new Color(0.42f, 0.52f, 0.62f, 0.28f);
    public Vector2 headerPadding = new Vector2(16f, 10f);
    public Vector2 textRegionPadding = new Vector2(18f, 12f);

    [Header("Generated Cards")]
    public Color surfaceColor = ProductDesignMiniGameUi.SurfaceColor;
    public Color surfaceRaisedColor = ProductDesignMiniGameUi.SurfaceRaisedColor;
    public Color surfaceActiveColor = ProductDesignMiniGameUi.SurfaceActiveColor;
    public Color dropTargetColor = ProductDesignMiniGameUi.DropTargetColor;
    public Color surfaceBorderColor = new Color(0.74f, 0.86f, 0.96f, 0.18f);
    public Vector2 surfaceBorderDistance = new Vector2(1.5f, -1.5f);
    public Vector2 surfaceShadowDistance = new Vector2(0f, -2.5f);
    public Color accentRailColor = new Color(0.38f, 0.66f, 0.94f, 0.78f);
    public float accentRailWidth = 5f;

    [Header("Buttons")]
    public Color commandButtonNormalColor = new Color(0.28f, 0.48f, 0.72f, 1f);
    public Color commandButtonHighlightedColor = new Color(0.36f, 0.58f, 0.82f, 1f);
    public Color commandButtonPressedColor = new Color(0.20f, 0.38f, 0.60f, 1f);
    public Color commandButtonDisabledColor = new Color(0.42f, 0.42f, 0.42f, 1f);
    public Color compactButtonNormalColor = ProductDesignMiniGameUi.SurfaceActiveColor;
    public Color compactButtonHighlightedColor = new Color(0.23f, 0.33f, 0.43f, 1f);
    public Color compactButtonPressedColor = new Color(0.10f, 0.17f, 0.24f, 1f);
    public Color dangerButtonColor = ProductDesignMiniGameUi.DangerColor;

    [Header("Status")]
    public Color accentColor = ProductDesignMiniGameUi.AccentColor;
    public Color accentGoldColor = ProductDesignMiniGameUi.AccentGoldColor;
    public Color successColor = ProductDesignMiniGameUi.SuccessColor;
    public Color warningColor = ProductDesignMiniGameUi.WarningColor;
    public Color dangerColor = ProductDesignMiniGameUi.DangerColor;
    public Color moduleRequiredColor = ProductDesignMiniGameUi.ModuleRequiredColor;
    public Color moduleOptionalColor = ProductDesignMiniGameUi.ModuleOptionalColor;
    public Color primaryTextColor = ProductDesignMiniGameUi.PrimaryTextColor;
    public Color mutedTextColor = ProductDesignMiniGameUi.MutedTextColor;
    public Color outputPortColor = new Color(0.88f, 0.55f, 0.20f, 1f);
    public Color outputPortHighlightedColor = new Color(1f, 0.70f, 0.28f, 1f);
    public Color outputPortPressedColor = new Color(0.68f, 0.38f, 0.10f, 1f);
    public Color inputPortColor = new Color(0.12f, 0.58f, 0.52f, 1f);
    public Color inputPortHighlightedColor = new Color(0.18f, 0.72f, 0.65f, 1f);
    public Color inputPortPressedColor = new Color(0.08f, 0.42f, 0.38f, 1f);
}
