using System;
using UnityEngine;
using UnityEngine.UI;

public class IoTProtocolFlowAnimator : MonoBehaviour
{
    [Serializable]
    public class PacketTrack
    {
        public RectTransform packet;
        public RectTransform[] path;
        public float delay;
    }

    [Header("Packet Tracks")]
    public PacketTrack[] tracks;

    [Header("Timing")]
    public float cycleSeconds = 4.2f;

    private void Update()
    {
        if (tracks == null || tracks.Length == 0)
        {
            return;
        }

        float safeCycle = Mathf.Max(0.1f, cycleSeconds);
        for (int i = 0; i < tracks.Length; i++)
        {
            AnimateTrack(tracks[i], Mathf.Repeat(Time.time / safeCycle + tracks[i].delay, 1f));
        }
    }

    private static void AnimateTrack(PacketTrack track, float normalizedTime)
    {
        if (track == null || track.packet == null || track.path == null || track.path.Length == 0)
        {
            return;
        }

        RectTransform packet = track.packet;
        if (track.path.Length == 1)
        {
            packet.anchoredPosition = track.path[0].anchoredPosition;
            packet.localScale = Vector3.one;
            return;
        }

        float pathPosition = normalizedTime * (track.path.Length - 1);
        int fromIndex = Mathf.Clamp(Mathf.FloorToInt(pathPosition), 0, track.path.Length - 2);
        int toIndex = fromIndex + 1;
        float segmentT = Mathf.SmoothStep(0f, 1f, pathPosition - fromIndex);

        packet.anchoredPosition = Vector2.Lerp(track.path[fromIndex].anchoredPosition, track.path[toIndex].anchoredPosition, segmentT);
        packet.localScale = Vector3.one;

        Image image = packet.GetComponent<Image>();
        if (image != null)
        {
            Color color = image.color;
            color.a = Mathf.Lerp(0.55f, 1f, Mathf.PingPong(normalizedTime * 2f, 1f));
            image.color = color;
        }
    }
}
