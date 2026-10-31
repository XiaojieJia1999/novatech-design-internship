using TMPro;
using UnityEngine;

public sealed class TtsAvailabilityNotice : MonoBehaviour
{
    public const string ResourcePath = "UI/Audio/TtsAvailabilityNotice";
    public CanvasGroup canvasGroup;
    public TMP_Text label;
    [Min(1f)] public float durationSeconds = 6f;
    private float hideAt;
    private string lastMessage;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Install()
    {
        var prefab = Resources.Load<TtsAvailabilityNotice>(ResourcePath);
        if (prefab == null) return;
        var notice = Instantiate(prefab);
        DontDestroyOnLoad(notice.gameObject);
    }

    private void OnEnable()
    {
        canvasGroup.alpha = 0;
        canvasGroup.blocksRaycasts = false;
        canvasGroup.interactable = false;
        TtsModeSettings.CloudAvailabilityChanged += Refresh;
        TtsModeSettings.Changed += Refresh;
    }

    private void Start() => Refresh();
    private void OnDisable()
    {
        TtsModeSettings.CloudAvailabilityChanged -= Refresh;
        TtsModeSettings.Changed -= Refresh;
    }

    private void Refresh()
    {
        if (TtsModeSettings.OfflineModePreference || !GameAudioSettingsPanel.SavedTtsEnabled
            || TtsModeSettings.IsCheckingCloud
            || (TtsModeSettings.NetworkAvailable && TtsModeSettings.CloudFailure == CloudVoiceFailure.None))
        {
            lastMessage = null;
            canvasGroup.alpha = 0;
            return;
        }
        string message = TtsModeSettings.AvailabilityMessage;
        if (lastMessage == message) return;
        lastMessage = message;
        label.text = message;
        canvasGroup.alpha = 1;
        hideAt = Time.unscaledTime + durationSeconds;
    }

    private void Update()
    {
        if (Time.unscaledTime >= hideAt) canvasGroup.alpha = 0;
    }
}
