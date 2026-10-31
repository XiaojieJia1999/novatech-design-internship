using UnityEngine;
using UnityEngine.UI;

public class IoTOverviewScreenAnimator : MonoBehaviour
{
    [Header("Packets")]
    public RectTransform dataPacket;
    public RectTransform commandPacket;

    [Header("Paths")]
    public RectTransform[] dataPath;
    public RectTransform[] commandPath;

    [Header("Timing")]
    public float cycleSeconds = 4.5f;
    public float commandDelay = 0.42f;

    private Image dataPacketImage;
    private Image commandPacketImage;

    private void Awake()
    {
        dataPacketImage = dataPacket != null ? dataPacket.GetComponent<Image>() : null;
        commandPacketImage = commandPacket != null ? commandPacket.GetComponent<Image>() : null;
    }

    private void Update()
    {
        float safeCycle = Mathf.Max(0.1f, cycleSeconds);
        float dataT = Mathf.Repeat(Time.time / safeCycle, 1f);
        float commandT = Mathf.Repeat(Time.time / safeCycle + commandDelay, 1f);

        AnimatePacket(dataPacket, dataPacketImage, dataPath, dataT);
        AnimatePacket(commandPacket, commandPacketImage, commandPath, commandT);
    }

    private void AnimatePacket(RectTransform packet, Image image, RectTransform[] path, float normalizedTime)
    {
        if (packet == null || path == null || path.Length == 0)
        {
            return;
        }

        if (path.Length == 1)
        {
            packet.anchoredPosition = path[0].anchoredPosition;
            packet.localScale = Vector3.one;
            return;
        }

        float pathPosition = normalizedTime * (path.Length - 1);
        int fromIndex = Mathf.Clamp(Mathf.FloorToInt(pathPosition), 0, path.Length - 2);
        int toIndex = fromIndex + 1;
        float segmentT = Mathf.SmoothStep(0f, 1f, pathPosition - fromIndex);

        packet.anchoredPosition = Vector2.Lerp(path[fromIndex].anchoredPosition, path[toIndex].anchoredPosition, segmentT);
        packet.localScale = Vector3.one;

        if (image != null)
        {
            Color color = image.color;
            color.a = Mathf.Lerp(0.55f, 1f, Mathf.PingPong(normalizedTime * 2f, 1f));
            image.color = color;
        }
    }
}
