using UnityEngine;
using UnityEngine.UI;

[DisallowMultipleComponent]
public sealed class CpsHybridResetMapAnimator : MonoBehaviour
{
    [Header("Bouncing-ball states")]
    public RectTransform fallingBall;
    public RectTransform risingBall;

    [Header("Visual stages")]
    public Graphic[] fallingVisuals = new Graphic[0];
    public Graphic[] guardVisuals = new Graphic[0];
    public Graphic[] resetVisuals = new Graphic[0];
    public Graphic[] risingVisuals = new Graphic[0];
    public RectTransform resetPulseTarget;

    [Header("Timing")]
    [Min(0.1f)] public float cycleSeconds = 4f;
    [Range(0.1f, 0.7f)] public float fallEnd = 0.42f;
    [Range(0.2f, 0.85f)] public float impactEnd = 0.50f;
    [Range(0.4f, 0.95f)] public float riseEnd = 0.92f;

    [Header("Motion")]
    public float fallStartOffset = 22f;
    public float impactOffset = -44f;
    [Range(0.05f, 0.8f)] public float inactiveAlpha = 0.36f;
    [Range(0f, 0.2f)] public float resetPulseScale = 0.08f;

    private Vector2 fallingBasePosition;
    private Vector2 risingBasePosition;
    private Vector3 fallingBaseScale = Vector3.one;
    private Vector3 risingBaseScale = Vector3.one;
    private Vector3 resetBaseScale = Vector3.one;
    private Color[] fallingBaseColors = new Color[0];
    private Color[] guardBaseColors = new Color[0];
    private Color[] resetBaseColors = new Color[0];
    private Color[] risingBaseColors = new Color[0];
    private float elapsedSeconds;
    private bool baseStateCaptured;

    private void Awake()
    {
        if (Application.isPlaying)
        {
            CaptureBaseState();
        }
    }

    private void OnEnable()
    {
        if (!Application.isPlaying)
        {
            return;
        }

        CaptureBaseState();
        elapsedSeconds = 0f;
        ApplyNormalizedTime(0f);
    }

    private void Update()
    {
        if (!Application.isPlaying || !baseStateCaptured)
        {
            return;
        }

        elapsedSeconds += Time.deltaTime;
        float safeCycle = Mathf.Max(0.1f, cycleSeconds);
        ApplyNormalizedTime(Mathf.Repeat(elapsedSeconds / safeCycle, 1f));
    }

    private void OnDisable()
    {
        RestoreBaseState();
    }

    public void SampleNormalizedTime(float normalizedTime)
    {
        CaptureBaseState();
        ApplyNormalizedTime(Mathf.Clamp01(normalizedTime));
    }

    public void RestoreVisualState()
    {
        RestoreBaseState();
    }

    private void CaptureBaseState()
    {
        if (baseStateCaptured)
        {
            return;
        }

        fallingBasePosition = fallingBall != null ? fallingBall.anchoredPosition : Vector2.zero;
        risingBasePosition = risingBall != null ? risingBall.anchoredPosition : Vector2.zero;
        fallingBaseScale = fallingBall != null ? fallingBall.localScale : Vector3.one;
        risingBaseScale = risingBall != null ? risingBall.localScale : Vector3.one;
        resetBaseScale = resetPulseTarget != null ? resetPulseTarget.localScale : Vector3.one;
        fallingBaseColors = CaptureColors(fallingVisuals);
        guardBaseColors = CaptureColors(guardVisuals);
        resetBaseColors = CaptureColors(resetVisuals);
        risingBaseColors = CaptureColors(risingVisuals);
        baseStateCaptured = true;
    }

    private void RestoreBaseState()
    {
        if (!baseStateCaptured)
        {
            return;
        }

        if (fallingBall != null)
        {
            fallingBall.anchoredPosition = fallingBasePosition;
            fallingBall.localScale = fallingBaseScale;
        }
        if (risingBall != null)
        {
            risingBall.anchoredPosition = risingBasePosition;
            risingBall.localScale = risingBaseScale;
        }
        if (resetPulseTarget != null)
        {
            resetPulseTarget.localScale = resetBaseScale;
        }

        RestoreColors(fallingVisuals, fallingBaseColors);
        RestoreColors(guardVisuals, guardBaseColors);
        RestoreColors(resetVisuals, resetBaseColors);
        RestoreColors(risingVisuals, risingBaseColors);
        baseStateCaptured = false;
    }

    private void ApplyNormalizedTime(float normalizedTime)
    {
        if (!baseStateCaptured)
        {
            return;
        }

        float safeFallEnd = Mathf.Clamp(fallEnd, 0.1f, 0.7f);
        float safeImpactEnd = Mathf.Clamp(impactEnd, safeFallEnd + 0.05f, 0.85f);
        float safeRiseEnd = Mathf.Clamp(riseEnd, safeImpactEnd + 0.05f, 0.95f);

        Vector2 fallingImpact = fallingBasePosition + Vector2.up * impactOffset;
        Vector2 risingImpact = risingBasePosition + Vector2.up * impactOffset;
        Vector2 risingPeak = risingBasePosition + Vector2.up * fallStartOffset;
        float travelHeight = Mathf.Max(0.01f, fallStartOffset - impactOffset);

        if (fallingBall != null)
        {
            fallingBall.localScale = fallingBaseScale;
        }
        if (risingBall != null)
        {
            risingBall.localScale = risingBaseScale;
        }

        float fallingAlpha;
        float guardAlpha;
        float resetAlpha;
        float risingAlpha;
        float guardPulse = 0f;
        float resetPulse = 0f;

        if (normalizedTime < safeFallEnd)
        {
            float phase = Mathf.Clamp01(normalizedTime / safeFallEnd);
            float heightAboveImpact = travelHeight * (1f - phase * phase);
            SetPosition(
                fallingBall,
                fallingBasePosition + Vector2.up * (impactOffset + heightAboveImpact));
            SetPosition(risingBall, risingImpact);
            fallingAlpha = 1f;
            guardAlpha = 0.58f;
            resetAlpha = inactiveAlpha;
            risingAlpha = inactiveAlpha;
        }
        else if (normalizedTime < safeImpactEnd)
        {
            float phase = Mathf.InverseLerp(safeFallEnd, safeImpactEnd, normalizedTime);
            float guardPhase = Mathf.Clamp01(phase / 0.28f);
            float resetPhase = Mathf.InverseLerp(0.28f, 1f, phase);
            float resetFlash = Mathf.Sin(Mathf.Clamp01(resetPhase) * Mathf.PI);
            SetPosition(fallingBall, fallingImpact);
            SetPosition(risingBall, risingImpact);
            fallingAlpha = phase < 0.28f
                ? 1f
                : Mathf.Lerp(1f, inactiveAlpha, Smooth01(resetPhase));
            guardAlpha = 1f;
            resetAlpha = Mathf.Lerp(inactiveAlpha, 1f, resetFlash);
            risingAlpha = Mathf.Lerp(inactiveAlpha, 1f, Smooth01(resetPhase));
            guardPulse = Mathf.Sin(guardPhase * Mathf.PI);
            resetPulse = resetFlash;
            if (fallingBall != null)
            {
                fallingBall.localScale = new Vector3(
                    fallingBaseScale.x * (1f + 0.16f * guardPulse),
                    fallingBaseScale.y * (1f - 0.18f * guardPulse),
                    fallingBaseScale.z);
            }
        }
        else if (normalizedTime < safeRiseEnd)
        {
            float phase = Mathf.InverseLerp(safeImpactEnd, safeRiseEnd, normalizedTime);
            float heightAboveImpact = travelHeight * (2f * phase - phase * phase);
            SetPosition(fallingBall, fallingImpact);
            SetPosition(
                risingBall,
                risingBasePosition + Vector2.up * (impactOffset + heightAboveImpact));
            fallingAlpha = inactiveAlpha;
            guardAlpha = Mathf.Lerp(0.74f, 0.48f, phase);
            resetAlpha = inactiveAlpha;
            risingAlpha = 1f;
        }
        else
        {
            float phase = Smooth01(Mathf.InverseLerp(safeRiseEnd, 1f, normalizedTime));
            SetPosition(fallingBall, fallingImpact);
            SetPosition(risingBall, risingPeak);
            fallingAlpha = inactiveAlpha;
            guardAlpha = inactiveAlpha;
            resetAlpha = inactiveAlpha;
            risingAlpha = Mathf.Lerp(1f, inactiveAlpha, phase);
        }

        if (resetPulseTarget != null)
        {
            resetPulseTarget.localScale = resetBaseScale * (1f + resetPulseScale * resetPulse);
        }

        ApplyColors(fallingVisuals, fallingBaseColors, fallingAlpha, 0.04f);
        ApplyColors(guardVisuals, guardBaseColors, guardAlpha, guardPulse * 0.45f);
        ApplyColors(resetVisuals, resetBaseColors, resetAlpha, resetPulse * 0.32f);
        ApplyColors(risingVisuals, risingBaseColors, risingAlpha, 0.08f);
    }

    private static float Smooth01(float value)
    {
        return Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(value));
    }

    private static void SetPosition(RectTransform target, Vector2 position)
    {
        if (target != null)
        {
            target.anchoredPosition = position;
        }
    }

    private static Color[] CaptureColors(Graphic[] graphics)
    {
        int count = graphics != null ? graphics.Length : 0;
        Color[] colors = new Color[count];
        for (int i = 0; i < count; i++)
        {
            colors[i] = graphics[i] != null ? graphics[i].color : Color.white;
        }
        return colors;
    }

    private static void RestoreColors(Graphic[] graphics, Color[] colors)
    {
        int count = Mathf.Min(graphics != null ? graphics.Length : 0, colors != null ? colors.Length : 0);
        for (int i = 0; i < count; i++)
        {
            if (graphics[i] != null)
            {
                graphics[i].color = colors[i];
            }
        }
    }

    private static void ApplyColors(Graphic[] graphics, Color[] baseColors, float alphaMultiplier, float brighten)
    {
        int count = Mathf.Min(graphics != null ? graphics.Length : 0, baseColors != null ? baseColors.Length : 0);
        for (int i = 0; i < count; i++)
        {
            Graphic graphic = graphics[i];
            if (graphic == null)
            {
                continue;
            }

            Color color = Color.Lerp(baseColors[i], Color.white, Mathf.Clamp01(brighten));
            color.a = baseColors[i].a * Mathf.Clamp01(alphaMultiplier);
            graphic.color = color;
        }
    }
}
