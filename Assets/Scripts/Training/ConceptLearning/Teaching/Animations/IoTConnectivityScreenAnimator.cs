using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class IoTConnectivityScreenAnimator : MonoBehaviour
{
    [Header("Moving Link Packet")]
    public RectTransform signalPacket;
    public RectTransform sourcePoint;
    public RectTransform[] optionTargets;

    [Header("Option Highlight")]
    public Image[] optionCardImages;
    public TMP_Text focusText;
    public string[] focusMessages;
    public Color highlightColor = new Color(0.18f, 0.86f, 1f, 1f);

    [Header("Timing")]
    public float cycleSeconds = 8f;

    private Color[] baseCardColors;
    private Image signalPacketImage;

    private void Awake()
    {
        signalPacketImage = signalPacket != null ? signalPacket.GetComponent<Image>() : null;

        if (optionCardImages == null)
        {
            baseCardColors = new Color[0];
            return;
        }

        baseCardColors = new Color[optionCardImages.Length];
        for (int i = 0; i < optionCardImages.Length; i++)
        {
            baseCardColors[i] = optionCardImages[i] != null ? optionCardImages[i].color : Color.white;
        }
    }

    private void Update()
    {
        int optionCount = optionTargets != null ? optionTargets.Length : 0;
        if (optionCount == 0)
        {
            return;
        }

        float safeCycle = Mathf.Max(0.1f, cycleSeconds);
        float optionPosition = Mathf.Repeat(Time.time / safeCycle, 1f) * optionCount;
        int activeIndex = Mathf.Clamp(Mathf.FloorToInt(optionPosition), 0, optionCount - 1);
        float localT = Mathf.SmoothStep(0f, 1f, optionPosition - activeIndex);

        AnimateSignalPacket(activeIndex, localT);
        HighlightActiveOption(activeIndex);
        UpdateFocusText(activeIndex);
    }

    private void AnimateSignalPacket(int activeIndex, float localT)
    {
        if (signalPacket == null || sourcePoint == null || optionTargets == null || activeIndex >= optionTargets.Length || optionTargets[activeIndex] == null)
        {
            return;
        }

        signalPacket.anchoredPosition = Vector2.Lerp(sourcePoint.anchoredPosition, optionTargets[activeIndex].anchoredPosition, localT);
        signalPacket.localScale = Vector3.one;

        if (signalPacketImage != null)
        {
            Color color = signalPacketImage.color;
            color.a = Mathf.Lerp(0.58f, 1f, Mathf.PingPong(localT * 2f, 1f));
            signalPacketImage.color = color;
        }
    }

    private void HighlightActiveOption(int activeIndex)
    {
        if (optionCardImages == null)
        {
            return;
        }

        for (int i = 0; i < optionCardImages.Length; i++)
        {
            Image image = optionCardImages[i];
            if (image == null)
            {
                continue;
            }

            Color baseColor = i < baseCardColors.Length ? baseCardColors[i] : image.color;
            image.color = i == activeIndex
                ? Color.Lerp(baseColor, highlightColor, 0.45f)
                : baseColor;
        }
    }

    private void UpdateFocusText(int activeIndex)
    {
        if (focusText == null || focusMessages == null || activeIndex >= focusMessages.Length)
        {
            return;
        }

        focusText.text = focusMessages[activeIndex] ?? string.Empty;
    }
}
