using UnityEngine;
using UnityEngine.UI;

[RequireComponent(typeof(Button))]
public sealed class DialogueHistoryButton : MonoBehaviour
{
    Button _button;

    void Awake()
    {
        _button = GetComponent<Button>();
    }

    void OnEnable()
    {
        if (_button == null)
            _button = GetComponent<Button>();

        _button.onClick.AddListener(OpenHistory);
    }

    void OnDisable()
    {
        if (_button != null)
            _button.onClick.RemoveListener(OpenHistory);
    }

    public void OpenHistory()
    {
        var manager = DialogueHistoryManager.Instance ?? DialogueHistoryManager.EnsureInstance();
        if (manager == null)
        {
            Debug.LogWarning("DialogueHistoryButton: No DialogueHistoryManager.Instance found. Start from MainMenu so DialogueHistorySystem is created.", this);
            return;
        }

        manager.OpenHistory();
    }
}
