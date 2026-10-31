using System;
using System.Runtime.InteropServices;
using System.Threading;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.Networking;

internal enum TtsInternetState { Unknown, Offline, Online }

// Reads OS internet status, never adapter status or the TTS server's availability.
internal sealed class TtsInternetConnectivity : IDisposable
{
    internal const string GoogleProbeUrl = "https://www.google.com/generate_204";
    internal const int GoogleTimeoutSeconds = 3;
    private const float SystemPollSeconds = 0.5f;
    private const float GooglePollSeconds = 5f;
    private readonly Func<TtsInternetState> readWindows;
    private readonly Func<CancellationToken, Task<bool>> checkGoogle;
    private TtsInternetState windowsState;
    private float nextSystemPoll;
    private float nextGooglePoll;
    private int googleFailures;
    private CancellationTokenSource googleCancellation;
    private Task<bool> googleCheck;
    internal TtsInternetState State { get; private set; }
    internal bool IsAvailable => State != TtsInternetState.Offline;

    internal TtsInternetConnectivity(Func<TtsInternetState> readWindows = null,
        Func<CancellationToken, Task<bool>> checkGoogle = null)
    {
        this.readWindows = readWindows ?? ReadWindowsState;
        this.checkGoogle = checkGoogle ?? (token => CheckGoogleAsync(GoogleProbeUrl, GoogleTimeoutSeconds, token));
    }

    internal void Refresh(float now, bool allowGoogle)
    {
        if (now >= nextSystemPoll)
        {
            nextSystemPoll = now + SystemPollSeconds;
            windowsState = readWindows();
        }
        if (windowsState != TtsInternetState.Unknown)
        {
            CancelGoogle();
            googleFailures = 0;
            nextGooglePoll = 0f;
            State = windowsState;
            return;
        }
        if (!allowGoogle)
        {
            CancelGoogle();
            googleFailures = 0;
            nextGooglePoll = 0f;
            // Manual offline must not send probes or lock itself behind a stale Google result.
            State = TtsInternetState.Unknown;
            return;
        }
        if (googleCheck != null && googleCheck.IsCompleted)
        {
            bool connected;
            try { connected = googleCheck.GetAwaiter().GetResult(); }
            catch (Exception) { connected = false; }
            googleCheck = null;
            googleCancellation.Dispose();
            googleCancellation = null;
            if (connected)
            {
                googleFailures = 0;
                State = TtsInternetState.Online;
            }
            else if (++googleFailures >= 2) State = TtsInternetState.Offline;
            nextGooglePoll = now + GooglePollSeconds;
        }
        if (googleCheck == null && now >= nextGooglePoll)
        {
            googleCancellation = new CancellationTokenSource();
            googleCheck = checkGoogle(googleCancellation.Token);
        }
    }

    private void CancelGoogle()
    {
        googleCancellation?.Cancel();
        googleCancellation?.Dispose();
        googleCancellation = null;
        googleCheck = null;
    }

    public void Dispose() => CancelGoogle();

    internal static async Task<bool> CheckGoogleAsync(string url, int timeoutSeconds, CancellationToken token)
    {
        if (token.IsCancellationRequested) return false;
        try
        {
            using var request = UnityWebRequest.Get(url);
            request.timeout = timeoutSeconds;
            request.redirectLimit = 0;
            request.SetRequestHeader("Cache-Control", "no-cache");
            using var cancellation = token.Register(request.Abort);
            var operation = request.SendWebRequest();
            while (!operation.isDone)
            {
                if (token.IsCancellationRequested) return false;
                await Task.Yield();
            }
            // Reject captive portals, redirects and HTML error pages.
            return !token.IsCancellationRequested && request.result == UnityWebRequest.Result.Success
                && request.responseCode == 204 && request.downloadedBytes == 0;
        }
        catch (Exception) { return false; }
    }

    internal static TtsInternetState FromWindowsLevel(int level)
    {
        switch (level)
        {
            case 3: return TtsInternetState.Online; // InternetAccess
            case 1: // None
            case 2: // LocalAccess
            case 4: // ConstrainedInternetAccess (captive portal)
            case 5: return TtsInternetState.Offline; // Hidden
            default: return TtsInternetState.Unknown;
        }
    }

    internal static TtsInternetState ReadWindowsState()
    {
#if UNITY_STANDALONE_WIN || UNITY_EDITOR_WIN
        try
        {
            uint error = GetNetworkConnectivityHint(out var hint);
            if (error == 0) return FromWindowsLevel(hint.ConnectivityLevel);
            WarnWindowsUnavailable("Win32 error " + error);
        }
        catch (Exception exception) when (exception is DllNotFoundException || exception is EntryPointNotFoundException
            || exception is NotSupportedException || exception is System.Security.SecurityException)
        {
            WarnWindowsUnavailable(exception.Message);
        }
#endif
        return TtsInternetState.Unknown;
    }

#if UNITY_STANDALONE_WIN || UNITY_EDITOR_WIN
    private static bool warningShown;
    private static void WarnWindowsUnavailable(string reason)
    {
        if (!warningShown) Debug.LogWarning("Windows internet status unavailable; Google fallback permitted when not in manual offline mode. " + reason);
        warningShown = true;
    }

    // NL_NETWORK_CONNECTIVITY_HINT: two 32-bit enums, three one-byte BOOLEANs, then padding.
    [StructLayout(LayoutKind.Sequential)]
    private struct ConnectivityHint
    {
        public int ConnectivityLevel;
        public int ConnectivityCost;
        public byte ApproachingDataLimit;
        public byte OverDataLimit;
        public byte Roaming;
    }

    [DllImport("iphlpapi.dll", ExactSpelling = true)]
    private static extern uint GetNetworkConnectivityHint(out ConnectivityHint hint);
#endif
}
