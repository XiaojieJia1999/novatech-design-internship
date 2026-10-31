using UnityEngine;

/// <summary>Proximity and Yarn node binding for an existing seated colleague.</summary>
public sealed class OfficeSmallTalkSpeaker : MonoBehaviour
{
    [SerializeField] private Transform speakerAnchor;
    [SerializeField] private string displayName = "Colleague";
    [SerializeField, Min(0.1f)] private float greetingRadius = 1.05f;
    [SerializeField, Min(0.1f)] private float leaveRadius = 1.5f;
    [SerializeField, Min(0f)] private float repeatCooldown = 12f;
    [SerializeField] private string startNode;

    public Transform Anchor => speakerAnchor != null ? speakerAnchor : transform;
    public string DisplayName => displayName;
    public float GreetingRadius => Mathf.Max(0.1f, greetingRadius);
    public float LeaveRadius => Mathf.Max(GreetingRadius, leaveRadius);
    public float RepeatCooldown => Mathf.Max(0f, repeatCooldown);
    public string StartNode => startNode;

    private void OnValidate()
    {
        greetingRadius = Mathf.Max(0.1f, greetingRadius);
        leaveRadius = Mathf.Max(greetingRadius, leaveRadius);
        repeatCooldown = Mathf.Max(0f, repeatCooldown);
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = new Color(0.5f, 0.7f, 0.4f, 0.8f);
        Gizmos.DrawWireSphere(Anchor.position, GreetingRadius);
        Gizmos.color = new Color(0.8f, 0.6f, 0.25f, 0.6f);
        Gizmos.DrawWireSphere(Anchor.position, LeaveRadius);
    }
}
