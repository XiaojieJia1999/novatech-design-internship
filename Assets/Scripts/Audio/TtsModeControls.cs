using System.Threading;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public sealed class TtsModeControls : MonoBehaviour
{
    public Toggle offlineToggle;
    public TMP_Dropdown backendDropdown;
    public TMP_Text statusLabel;
    public Button retryCloudButton;
    internal string CloudEndpointOverride { get; set; }
    internal int ConnectionTimeoutSeconds { get; set; } = 5;
    private float nextRefresh;
    private CancellationTokenSource lifetime;

    private void OnEnable()
    {
        lifetime = new CancellationTokenSource();
        offlineToggle.onValueChanged.AddListener(SetOffline);
        backendDropdown.onValueChanged.AddListener(SetBackend);
        TtsModeSettings.Changed += Refresh;
        TtsModeSettings.CloudAvailabilityChanged += Refresh;
        if (retryCloudButton != null) retryCloudButton.onClick.AddListener(SelectCloud);
        Refresh();
    }

    private void OnDisable()
    {
        offlineToggle.onValueChanged.RemoveListener(SetOffline);
        backendDropdown.onValueChanged.RemoveListener(SetBackend);
        TtsModeSettings.Changed -= Refresh;
        TtsModeSettings.CloudAvailabilityChanged -= Refresh;
        if (retryCloudButton != null) retryCloudButton.onClick.RemoveListener(SelectCloud);
        lifetime?.Cancel();
        lifetime?.Dispose();
        lifetime = null;
    }

    private void Update()
    {
        if (Time.unscaledTime < nextRefresh) return;
        nextRefresh = Time.unscaledTime + 0.5f;
        Refresh();
    }

    private void SetOffline(bool value) => TtsModeSettings.SetOfflineMode(value);
    private void SetBackend(int value)
    {
        if (value == (int)TtsBackend.Cloud) SelectCloud();
        else TtsModeSettings.SetBackend(TtsBackend.Kokoro);
        Refresh();
    }

    private async void SelectCloud()
    {
        if (lifetime == null) return;
        string endpoint = CloudEndpointOverride;
        if (string.IsNullOrWhiteSpace(endpoint))
        {
            endpoint = DialogueTtsController.DefaultTtsEndpoint;
            foreach (var candidate in FindObjectsByType<DialogueTtsController>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (candidate.PreloadOnly || candidate.gameObject.scene != SceneManager.GetActiveScene()) continue;
                endpoint = candidate.ttsEndpoint;
                break;
            }
        }
        await TtsModeSettings.TrySelectCloudAsync(endpoint, ConnectionTimeoutSeconds, lifetime.Token);
    }

    public void Refresh()
    {
        offlineToggle.SetIsOnWithoutNotify(TtsModeSettings.OfflineMode);
        offlineToggle.interactable = !TtsModeSettings.IsOfflineForced;
        backendDropdown.SetValueWithoutNotify((int)TtsModeSettings.EffectiveBackend);
        backendDropdown.interactable = TtsModeSettings.CloudSelectable;
        if (!backendDropdown.interactable) backendDropdown.Hide();
        if (retryCloudButton != null)
        {
            retryCloudButton.gameObject.SetActive(!TtsModeSettings.OfflineModePreference
                && (TtsModeSettings.IsCheckingCloud || TtsModeSettings.CloudFailure != CloudVoiceFailure.None || !TtsModeSettings.NetworkAvailable));
            retryCloudButton.interactable = !TtsModeSettings.OfflineMode && TtsModeSettings.NetworkAvailable && !TtsModeSettings.IsCheckingCloud;
        }
        if (statusLabel == null) return;
        if (TtsModeSettings.IsCheckingCloud) statusLabel.text = "Checking cloud connection...";
        else if (TtsModeSettings.EffectiveBackend == TtsBackend.Cloud) statusLabel.text = "Cloud voice selected";
        else if (!KokoroSpeechService.IsSupported) statusLabel.text = "Offline voice requires Windows x64";
        else if (!string.IsNullOrEmpty(KokoroSpeechService.LastError)) statusLabel.text = "Offline voice unavailable";
        else if (!TtsModeSettings.OfflineModePreference && (!TtsModeSettings.NetworkAvailable
            || TtsModeSettings.CloudFailure != CloudVoiceFailure.None)) statusLabel.text = TtsModeSettings.AvailabilityMessage;
        else statusLabel.text = KokoroSpeechService.IsReady ? "Offline voice ready" : "Offline voice selected";
    }
}
