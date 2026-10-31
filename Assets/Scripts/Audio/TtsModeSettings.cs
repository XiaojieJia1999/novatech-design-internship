using System;
using System.Threading;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.Networking;

public enum TtsBackend { Kokoro = 0, Cloud = 1 }
public enum CloudVoiceFailure { None, NoConnection, Timeout, Service }

public static class TtsModeSettings
{
    public const string OfflineModeKey = "AudioSettings.OfflineMode";
    public const string BackendKey = "AudioSettings.TtsBackend";
    public const string CloudFailureKey = "AudioSettings.CloudVoiceFailure";
    public static event Action Changed;
    public static event Action CloudAvailabilityChanged;
    public static CloudVoiceFailure CloudFailure => (CloudVoiceFailure)Mathf.Clamp(PlayerPrefs.GetInt(CloudFailureKey, 0), 0, 3);
    private static CancellationTokenSource cloudCheck;
    public static bool IsCheckingCloud => cloudCheck != null;
    [Serializable] private sealed class HealthResponse { public bool ok = false; }
    // Internet status is independent of TTS endpoint failures.
    internal static Func<bool> NetworkProbe = ReadDeviceNetworkAvailability;
    private static TtsInternetConnectivity internetConnectivity = new TtsInternetConnectivity();

    private static bool ReadDeviceNetworkAvailability()
    {
        internetConnectivity.Refresh(Time.realtimeSinceStartup, !OfflineModePreference);
        return internetConnectivity.IsAvailable;
    }

    public static bool OfflineModePreference => PlayerPrefs.GetInt(OfflineModeKey, GameAudioSettingsDefaults.OfflineMode ? 1 : 0) != 0;
    public static bool IsOfflineForced => !NetworkAvailable;
    public static bool OfflineMode => OfflineModePreference || IsOfflineForced;
    public static TtsBackend PreferredBackend => PlayerPrefs.GetInt(BackendKey, (int)GameAudioSettingsDefaults.VoiceEngine) == 1 ? TtsBackend.Cloud : TtsBackend.Kokoro;
    public static bool NetworkAvailable => NetworkProbe();
    public static bool CloudSelectable => !OfflineMode && NetworkAvailable && !IsCheckingCloud && CloudFailure == CloudVoiceFailure.None;
    public static TtsBackend EffectiveBackend => ResolveBackend(OfflineMode, PreferredBackend,
        NetworkAvailable && !IsCheckingCloud && CloudFailure == CloudVoiceFailure.None);
    public static bool CanUseCloud => CloudSelectable && PreferredBackend == TtsBackend.Cloud;
    public static string AvailabilityMessage => !NetworkAvailable ? "No connection. Using offline voice."
        : CloudFailure == CloudVoiceFailure.Timeout ? "Cloud timed out. Using offline voice."
        : CloudFailure == CloudVoiceFailure.NoConnection ? "Cloud paused. Using offline voice."
        : "Cloud unavailable. Using offline voice.";

    public static TtsBackend ResolveBackend(bool offline, TtsBackend preferred, bool networkAvailable)
        => !offline && networkAvailable && preferred == TtsBackend.Cloud ? TtsBackend.Cloud : TtsBackend.Kokoro;

    public static void SetOfflineMode(bool value)
    {
        if (!value && IsOfflineForced)
        {
            NotifyConnectionChanged();
            return;
        }
        CancelCloudCheck();
        PlayerPrefs.SetInt(OfflineModeKey, value ? 1 : 0);
        // Changing connectivity permission does not itself select a cloud voice.
        PlayerPrefs.SetInt(BackendKey, (int)TtsBackend.Kokoro);
        PlayerPrefs.Save();
        Changed?.Invoke();
        CloudAvailabilityChanged?.Invoke();
    }

    public static void SetBackend(TtsBackend value)
    {
        if (value == TtsBackend.Cloud)
        {
            _ = TrySelectCloudAsync(DialogueTtsController.DefaultTtsEndpoint);
            return;
        }
        CancelCloudCheck();
        PlayerPrefs.SetInt(BackendKey, (int)TtsBackend.Kokoro);
        PlayerPrefs.Save();
        Changed?.Invoke();
        CloudAvailabilityChanged?.Invoke();
    }

    public static async Task<bool> TrySelectCloudAsync(string ttsEndpoint, int timeoutSeconds = 5,
        CancellationToken cancellationToken = default)
    {
        if (OfflineModePreference || IsCheckingCloud || cancellationToken.IsCancellationRequested) return false;
        if (!NetworkAvailable)
        {
            ReportCloudFailure(CloudVoiceFailure.NoConnection);
            return false;
        }
        if (CanUseCloud) return true;
        var lifetime = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        cloudCheck = lifetime;
        CloudAvailabilityChanged?.Invoke();
        try
        {
            if (!Uri.TryCreate(ttsEndpoint, UriKind.Absolute, out var endpoint)
                || (endpoint.Scheme != Uri.UriSchemeHttps && endpoint.Scheme != Uri.UriSchemeHttp))
            {
                ReportCloudFailure(CloudVoiceFailure.Service);
                return false;
            }
            var health = new UriBuilder(endpoint) { Query = string.Empty, Fragment = string.Empty };
            string path = health.Path.TrimEnd('/');
            health.Path = path.Substring(0, path.LastIndexOf('/') + 1) + "health";
            using var request = UnityWebRequest.Get(health.Uri);
            request.timeout = Mathf.Clamp(timeoutSeconds, 1, 15);
            request.SetRequestHeader("Accept", "application/json");
            var operation = request.SendWebRequest();
            while (!operation.isDone)
            {
                if (lifetime.IsCancellationRequested || OfflineMode || !NetworkAvailable || cloudCheck != lifetime)
                {
                    request.Abort();
                    if (!lifetime.IsCancellationRequested && cloudCheck == lifetime && !OfflineModePreference && !NetworkAvailable)
                        ReportCloudFailure(CloudVoiceFailure.NoConnection);
                    return false;
                }
                await Task.Yield();
            }
            if (lifetime.IsCancellationRequested || cloudCheck != lifetime || OfflineModePreference) return false;
            if (!NetworkAvailable)
            {
                ReportCloudFailure(CloudVoiceFailure.NoConnection);
                return false;
            }
            HealthResponse response = null;
            if (request.result == UnityWebRequest.Result.Success && request.responseCode == 200
                && request.downloadHandler.data.Length <= 4096)
            {
                try { response = JsonUtility.FromJson<HealthResponse>(request.downloadHandler.text); }
                catch (ArgumentException) { }
            }
            if (response == null || !response.ok)
            {
                ReportCloudFailure(request.error?.IndexOf("timeout", StringComparison.OrdinalIgnoreCase) >= 0
                    || request.error?.IndexOf("timed out", StringComparison.OrdinalIgnoreCase) >= 0
                    ? CloudVoiceFailure.Timeout : CloudVoiceFailure.Service);
                return false;
            }
            // Commit only after a valid response, and only if this is still the user's active selection.
            cloudCheck = null;
            PlayerPrefs.DeleteKey(CloudFailureKey);
            PlayerPrefs.SetInt(BackendKey, (int)TtsBackend.Cloud);
            PlayerPrefs.Save();
            Changed?.Invoke();
            CloudAvailabilityChanged?.Invoke();
            return true;
        }
        catch (Exception exception)
        {
            if (!lifetime.IsCancellationRequested && cloudCheck == lifetime)
            {
                Debug.LogWarning("Cloud voice connection check failed: " + exception.Message);
                ReportCloudFailure(CloudVoiceFailure.Service);
            }
            return false;
        }
        finally
        {
            if (cloudCheck == lifetime)
            {
                cloudCheck = null;
                CloudAvailabilityChanged?.Invoke();
            }
            lifetime.Dispose();
        }
    }

    private static void CancelCloudCheck()
    {
        var previous = cloudCheck;
        cloudCheck = null;
        previous?.Cancel();
    }

    internal static void ReportCloudFailure(CloudVoiceFailure reason)
    {
        if (OfflineModePreference) return;
        bool changed = CloudFailure != reason || PreferredBackend != TtsBackend.Kokoro || IsCheckingCloud;
        CancelCloudCheck();
        PlayerPrefs.SetInt(CloudFailureKey, (int)reason);
        PlayerPrefs.SetInt(BackendKey, (int)TtsBackend.Kokoro);
        PlayerPrefs.Save();
        if (changed) CloudAvailabilityChanged?.Invoke();
        TryWarmUp();
    }

    internal static void NotifyConnectionChanged()
    {
        if (!NetworkAvailable && !OfflineModePreference && (PreferredBackend == TtsBackend.Cloud || IsCheckingCloud))
            ReportCloudFailure(CloudVoiceFailure.NoConnection);
        else CloudAvailabilityChanged?.Invoke();
        TryWarmUp();
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void Reset()
    {
        Changed = null;
        CloudAvailabilityChanged = null;
        CancelCloudCheck();
        internetConnectivity.Dispose();
        internetConnectivity = new TtsInternetConnectivity();
        NetworkProbe = ReadDeviceNetworkAvailability;
        KokoroSpeechService.Shutdown();
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Install()
    {
        var root = new GameObject("TTS Connection Monitor");
        UnityEngine.Object.DontDestroyOnLoad(root);
        root.AddComponent<TtsConnectionMonitor>();
        TryWarmUp();
    }

    internal static void TryWarmUp()
    {
        if (EffectiveBackend == TtsBackend.Kokoro
            && GameAudioSettingsPanel.SavedTtsEnabled)
            KokoroSpeechService.WarmUp();
    }

    internal static void StopNetworkMonitoring() => internetConnectivity.Dispose();
}

public sealed class TtsConnectionMonitor : MonoBehaviour
{
    private bool networkAvailable;
    private void Awake()
    {
        networkAvailable = TtsModeSettings.NetworkAvailable;
        if (!networkAvailable) TtsModeSettings.NotifyConnectionChanged();
    }
    private void Update()
    {
        bool current = TtsModeSettings.NetworkAvailable;
        if (current == networkAvailable) return;
        networkAvailable = current;
        TtsModeSettings.NotifyConnectionChanged();
        TtsModeSettings.TryWarmUp();
    }
    private void OnApplicationQuit()
    {
        TtsModeSettings.StopNetworkMonitoring();
        KokoroSpeechService.Shutdown();
    }
}
