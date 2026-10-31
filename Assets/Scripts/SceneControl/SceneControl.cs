using UnityEngine;
using UnityEngine.SceneManagement;
public class SceneControl : MonoBehaviour
{

    [Header("触发设置")]

    public string sceneName;

    public string playerTag = "Player"; // 确保 Player 物体的 Tag 是 "Player"

    [Header("Badge Gate")]
    [Tooltip("One-based badge number required before this trigger can load its scene. Use 0 for no gate.")]
    public int requiredBadgeNumber = 0;
    [Tooltip("Optional list of one-based badge numbers required before this trigger can load its scene. All listed badges are required.")]
    public int[] requiredBadgeNumbers = new int[0];
    public string lockedInstruction = "Earn the required badge before entering this room.";
    public string lockedBlinkObjectName = "ResultTrigger";
    public bool allowPersistentResultFallback = true;
    public bool enforceBadgeGate = false;

    private bool hasTriggered = false;  // 防止重复触发

    private void OnTriggerEnter2D(Collider2D other)
    {
      
        // 防止重复触发
        if (hasTriggered) return;
        // 检查进入的是否是 Player
        if (!other.CompareTag(playerTag)) return;

        if (enforceBadgeGate && !CanEnterRoom())
        {
            NotifyLockedRoom();
            return;
        }

        hasTriggered = true;

        ObjectBlinker blinker = GetComponent<ObjectBlinker>();
        if (blinker != null)
        {
            blinker.StopBlink();
        }

        // 可选：停止玩家移动
        // other.GetComponent<PlayerMovement>().enabled = false;
        //dialogueRunner.StartDialogue(startNode);
        SceneManager.LoadSceneAsync(sceneName);
    }

    private bool CanEnterRoom()
    {
        bool hasMultiBadgeGate = requiredBadgeNumbers != null && requiredBadgeNumbers.Length > 0;
        if (!hasMultiBadgeGate && requiredBadgeNumber <= 0)
            return true;

        if (hasMultiBadgeGate)
        {
            foreach (int badgeNumber in requiredBadgeNumbers)
            {
                if (badgeNumber > 0 && !HasRequiredBadge(badgeNumber))
                    return false;
            }

            return true;
        }

        return HasRequiredBadge(requiredBadgeNumber);
    }

    private bool HasRequiredBadge(int badgeNumber)
    {
        if (badgeNumber <= 0)
            return true;

        if (allowPersistentResultFallback)
            return LearningPrerequisiteGuard.HasBadgeOrLocalResult(badgeNumber);

        return GameManager.Instance != null && GameManager.Instance.HasBadge(badgeNumber);
    }

    private void NotifyLockedRoom()
    {
        string message = string.IsNullOrWhiteSpace(lockedInstruction)
            ? $"Earn {BuildRequiredBadgeText()} before entering this room."
            : lockedInstruction;

        if (GameManager.Instance != null)
        {
            GameManager.Instance.SetNextInstruction(message);
        }

        if (!string.IsNullOrWhiteSpace(lockedBlinkObjectName))
        {
            GameObject target = GameObject.Find(lockedBlinkObjectName);
            target?.GetComponent<ObjectBlinker>()?.StartBlink();
        }

        Debug.Log($"SceneControl: '{name}' blocked. {BuildRequiredBadgeText()} is required before loading '{sceneName}'.");
    }

    private string BuildRequiredBadgeText()
    {
        bool hasMultiBadgeGate = requiredBadgeNumbers != null && requiredBadgeNumbers.Length > 0;
        if (!hasMultiBadgeGate)
            return $"Badge {requiredBadgeNumber}";

        return $"Badges {string.Join(", ", requiredBadgeNumbers)}";
    }
}
