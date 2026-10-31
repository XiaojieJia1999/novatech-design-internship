using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Threading;
using System.Threading.Tasks;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>Observes real production speech during isolated flow tests. It never replaces speech with a fixture.</summary>
[Serializable]
public sealed class OfflineFlowVoiceEvidence
{
    public bool enabled, volumeCaptured, hadVolume, forcedOfflineVerified, complete;
    public bool online, onlineReady, healthSucceeded, actualNetworkAvailable;
    public bool allowCloudFallback, cloudFallbackObserved, cloudCurrentlyDegraded;
    public float previousVolume;
    public int cloudRequestsStarted, cloudRequestBaseline, cloudFailureCount;
    public string healthEndpoint, onlineFailure, lastCloudFailure, networkProbeMethod;
    public List<string> cloudWarnings = new List<string>();
    public List<FlowCloudFallbackEvidence> cloudFallbacks = new List<FlowCloudFallbackEvidence>();
    public string generationSource, cacheSource;
    public float generatedPeak;
    public List<OfflineFlowVoiceSceneEvidence> scenes = new List<OfflineFlowVoiceSceneEvidence>();
    public List<OnlineFlowQuestionPackEvidence> questionPacks = new List<OnlineFlowQuestionPackEvidence>();
}

[Serializable]
public sealed class FlowCloudFallbackEvidence
{
    public string utc, scene, reason, effectiveBackend;
    public bool networkAvailable;
    public int cloudRequestsStarted;
}

[Serializable]
public sealed class OnlineFlowQuestionPackEvidence
{
    public string room, setId, curriculumVersion, sha256;
    public int publishSequence, steps;
    public bool valid, frozenInSession, matchesLoader;
}

[Serializable]
public sealed class OfflineFlowVoiceSceneEvidence
{
    public string key;
    public int playedClips, cloudPlayedClips, nativePlayedClips, trackingClip, firstSample;
    public float maximumPeak;
    public double waitingSince;
    public List<int> observedClips = new List<int>();
}

public static class OfflineFlowVoiceValidation
{
    private static readonly FieldInfo NetworkProbe = typeof(TtsModeSettings).GetField("NetworkProbe", BindingFlags.Static | BindingFlags.NonPublic);
    private static readonly FieldInfo ClipCache = typeof(DialogueTtsController).GetField("clipCache", BindingFlags.Instance | BindingFlags.NonPublic);
    private static object originalProbe;
    private static Task<bool> cloudSelection;
    // Status() reloads serialized evidence into a new object. Keep incoming logs
    // separately until the next Tick can merge them into the current instance.
    private static readonly List<string> pendingOnlineWarnings = new List<string>();
    private static bool captureOnlineWarnings;
    private static Task<KokoroSpeechService.SpeechResult> generation, cached;
    private static string probeText;
    private static byte[] generatedAudio;
    private static CancellationTokenSource lifetime;

    public static void Configure(OfflineFlowVoiceEvidence evidence)
    {
        if (!evidence.enabled) return;
        evidence.hadVolume = PlayerPrefs.HasKey(GameAudioSettingsPanel.TtsVolumeKey);
        evidence.previousVolume = PlayerPrefs.GetFloat(GameAudioSettingsPanel.TtsVolumeKey, .9f);
        evidence.volumeCaptured = true;
        PlayerPrefs.SetFloat(GameAudioSettingsPanel.TtsVolumeKey, .9f);
    }

    // This runs in Play Mode before a test leaves its boot scene. No fake network probe is installed.
    public static bool Ready(OfflineFlowVoiceEvidence evidence)
    {
        if (evidence == null || !evidence.enabled || !evidence.online || evidence.onlineReady) return true;
        evidence.actualNetworkAvailable = TtsModeSettings.NetworkAvailable;
        var network = NetworkProbe?.GetValue(null) as Delegate;
        evidence.networkProbeMethod = network?.Method.Name;
        Check(network?.Method.DeclaringType == typeof(TtsModeSettings)
            && evidence.networkProbeMethod == "ReadDeviceNetworkAvailability", "Online flow refuses a substituted network availability probe.");
        if (TtsModeSettings.OfflineModePreference || !evidence.actualNetworkAvailable)
        {
            evidence.onlineFailure = "Online flow requires the real device network and offline preference disabled.";
            throw new InvalidOperationException(evidence.onlineFailure);
        }
        if (cloudSelection == null)
        {
            pendingOnlineWarnings.Clear();
            captureOnlineWarnings = true;
            Application.logMessageReceived -= ObserveOnlineLog;
            Application.logMessageReceived += ObserveOnlineLog;
            evidence.cloudRequestBaseline = DialogueTtsController.CloudRequestsStarted;
            evidence.healthEndpoint = new Uri(new Uri(DialogueTtsController.DefaultTtsEndpoint), "health").AbsoluteUri;
            cloudSelection = TtsModeSettings.TrySelectCloudAsync(DialogueTtsController.DefaultTtsEndpoint, 8);
        }
        if (!cloudSelection.IsCompleted) return false;
        evidence.healthSucceeded = cloudSelection.GetAwaiter().GetResult();
        if (!evidence.healthSucceeded || TtsModeSettings.EffectiveBackend != TtsBackend.Cloud || !TtsModeSettings.CanUseCloud)
        {
            evidence.onlineFailure = "Live cloud health/selection failed: " + TtsModeSettings.CloudFailure;
            evidence.lastCloudFailure = TtsModeSettings.CloudFailure.ToString();
            evidence.cloudFailureCount++;
            throw new InvalidOperationException(evidence.onlineFailure);
        }
        evidence.onlineReady = true;
        return true;
    }

    public static void Tick(OfflineFlowVoiceEvidence evidence, string key)
    {
        if (evidence == null || !evidence.enabled) return;
        DrainOnlineWarnings(evidence);
        Check(PlayerPrefs.GetInt(GameAudioSettingsPanel.TtsEnabledKey, 0) == 1, "Human Voice was disabled during the flow.");
        evidence.cloudRequestsStarted = DialogueTtsController.CloudRequestsStarted - (evidence.online ? evidence.cloudRequestBaseline : 0);
        if (evidence.online)
        {
            evidence.actualNetworkAvailable = TtsModeSettings.NetworkAvailable;
            if (!evidence.onlineReady || !evidence.actualNetworkAvailable || TtsModeSettings.OfflineMode
                || TtsModeSettings.EffectiveBackend != TtsBackend.Cloud || TtsModeSettings.CloudFailure != CloudVoiceFailure.None)
            {
                string failure = "Live online flow lost cloud voice; failure=" + TtsModeSettings.CloudFailure
                    + "; network=" + evidence.actualNetworkAvailable + "; backend=" + TtsModeSettings.EffectiveBackend;
                if (evidence.allowCloudFallback && evidence.healthSucceeded && !TtsModeSettings.OfflineModePreference
                    && TtsModeSettings.EffectiveBackend == TtsBackend.Kokoro
                    && (TtsModeSettings.CloudFailure != CloudVoiceFailure.None || !evidence.actualNetworkAvailable))
                {
                    if (!evidence.cloudCurrentlyDegraded)
                    {
                        evidence.lastCloudFailure = TtsModeSettings.CloudFailure.ToString();
                        evidence.cloudFailureCount++;
                        evidence.cloudFallbackObserved = true;
                        evidence.cloudFallbacks.Add(new FlowCloudFallbackEvidence
                        {
                            utc = DateTime.UtcNow.ToString("O"), scene = SceneManager.GetActiveScene().name,
                            reason = failure, effectiveBackend = TtsModeSettings.EffectiveBackend.ToString(),
                            networkAvailable = evidence.actualNetworkAvailable, cloudRequestsStarted = evidence.cloudRequestsStarted
                        });
                    }
                    evidence.cloudCurrentlyDegraded = true;
                }
                else
                {
                    evidence.onlineFailure = failure;
                    evidence.lastCloudFailure = TtsModeSettings.CloudFailure.ToString();
                    evidence.cloudFailureCount++;
                    throw new InvalidOperationException(evidence.onlineFailure);
                }
            }
            else evidence.cloudCurrentlyDegraded = false;
        }
        else
        {
            Check(evidence.cloudRequestsStarted == 0, "Offline flow attempted a cloud TTS request.");
            Check(TtsModeSettings.OfflineMode && TtsModeSettings.EffectiveBackend == TtsBackend.Kokoro, "Offline flow did not select the native Kokoro backend.");
        }
        if (!evidence.online && !evidence.forcedOfflineVerified)
        {
            Check(NetworkProbe != null, "Network availability test seam is missing.");
            originalProbe = NetworkProbe.GetValue(null);
            NetworkProbe.SetValue(null, (Func<bool>)(() => false));
            // Exercise forced offline with an online preference without changing the computer's network.
            PlayerPrefs.SetInt(TtsModeSettings.OfflineModeKey, 0);
            Check(TtsModeSettings.IsOfflineForced && TtsModeSettings.OfflineMode && TtsModeSettings.EffectiveBackend == TtsBackend.Kokoro,
                "A missing connection did not force local voice.");
            PlayerPrefs.SetInt(TtsModeSettings.OfflineModeKey, 1);
            evidence.forcedOfflineVerified = true;
        }
        if (!evidence.online) ObserveGeneration(evidence);
        if (key == null) return;
        var scene = GetScene(evidence, key);
        foreach (var speech in UnityEngine.Object.FindObjectsByType<DialogueTtsController>(FindObjectsInactive.Exclude, FindObjectsSortMode.None))
        {
            if (speech.gameObject.scene != SceneManager.GetActiveScene()) continue;
            var source = speech.voiceAudioSource;
            if (source == null || !source.isPlaying || source.clip == null || source.mute || source.volume <= 0 || AudioListener.volume <= 0) continue;
            bool cloudClip = IsCloudClip(speech, source.clip);
            if (evidence.online)
            {
                Check(Uri.TryCreate(speech.ttsEndpoint, UriKind.Absolute, out Uri endpoint)
                    && endpoint.Scheme == Uri.UriSchemeHttps && !endpoint.IsLoopback
                    && endpoint.Host == new Uri(DialogueTtsController.DefaultTtsEndpoint).Host,
                    "Online flow controller is not using the configured real HTTPS TTS host.");
                Check(cloudClip || (evidence.allowCloudFallback && evidence.cloudFallbackObserved && IsNativeClip(speech, source.clip)),
                    "Online flow played an unverified non-cloud clip; strict cloud success cannot use local fallback.");
            }
            int clip = source.clip.GetInstanceID();
            if (scene.observedClips.Contains(clip)) continue;
            if (scene.trackingClip != clip)
            {
                scene.trackingClip = clip;
                scene.firstSample = source.timeSamples;
                continue;
            }
            if (source.timeSamples - scene.firstSample < source.clip.frequency / 5) continue;
            float peak = Peak(source.clip);
            Check(peak > .005f, "Playing speech PCM is silent in " + key);
            scene.maximumPeak = Mathf.Max(scene.maximumPeak, peak);
            scene.observedClips.Add(clip);
            scene.playedClips++;
            if (cloudClip) scene.cloudPlayedClips++;
            else scene.nativePlayedClips++;
            scene.waitingSince = 0;
        }
    }

    public static bool HoldLine(OfflineFlowVoiceEvidence evidence, string key)
    {
        if (evidence == null || !evidence.enabled || key == null) return false;
        var scene = GetScene(evidence, key);
        bool needsNativeFallback = evidence.online && evidence.allowCloudFallback && evidence.cloudCurrentlyDegraded
            && scene.nativePlayedClips < 1;
        if (scene.playedClips >= 2 && !needsNativeFallback) return false;
        if (scene.waitingSince == 0) scene.waitingSince = EditorApplication.timeSinceStartup;
        Check(EditorApplication.timeSinceStartup - scene.waitingSince < 150,
            "Required audible " + (needsNativeFallback ? "native fallback" : evidence.online ? "cloud" : "native") + " dialogue clips not observed in " + key
                + "; played=" + scene.playedClips + "; Kokoro=" + KokoroSpeechService.LastError);
        // Once a clip has actually played, advance to the next authored line to observe another clip.
        if (scene.trackingClip == 0 || !scene.observedClips.Contains(scene.trackingClip)) return true;
        scene.trackingClip = 0;
        return false;
    }

    public static bool HasObserved(OfflineFlowVoiceEvidence evidence, string key)
        => evidence == null || !evidence.enabled || GetScene(evidence, key).playedClips >= 2;

    public static void Complete(OfflineFlowVoiceEvidence evidence, params string[] expected)
    {
        if (evidence == null || !evidence.enabled) return;
        Tick(evidence, null);
        foreach (string key in expected)
        {
            Check(HasObserved(evidence, key), "Voice playback missing in " + key);
            if (evidence.online && !evidence.allowCloudFallback)
                Check(GetScene(evidence, key).cloudPlayedClips >= 2, "Actual cloud playback missing in " + key);
        }
        if (evidence.online)
        {
            Check(evidence.healthSucceeded && evidence.cloudRequestsStarted > 0 && evidence.scenes.Sum(scene => scene.cloudPlayedClips) >= 2,
                "Live health, actual cloud requests and initial successful cloud playback were not all verified.");
            if (evidence.allowCloudFallback)
                Check(!evidence.cloudFallbackObserved || evidence.scenes.Sum(scene => scene.nativePlayedClips) > 0,
                    "Cloud fallback occurred but no real native playback was verified afterward.");
            else Check(evidence.cloudFailureCount == 0, "Strict cloud flow encountered a cloud failure.");
        }
        else
            Check(evidence.generationSource == "generated" && evidence.cacheSource == "disk" && evidence.generatedPeak > .005f,
                "Fresh Kokoro generation and disk cache round trip did not complete.");
        evidence.complete = true;
    }

    public static void Restore(OfflineFlowVoiceEvidence evidence)
    {
        DrainOnlineWarnings(evidence);
        lifetime?.Cancel(); lifetime?.Dispose(); lifetime = null;
        if (originalProbe != null && NetworkProbe != null) NetworkProbe.SetValue(null, originalProbe);
        originalProbe = null;
        Application.logMessageReceived -= ObserveOnlineLog;
        captureOnlineWarnings = false;
        pendingOnlineWarnings.Clear();
        cloudSelection = null;
        generation = null; cached = null; generatedAudio = null; probeText = null;
        if (evidence == null || !evidence.enabled || !evidence.volumeCaptured) return;
        if (evidence.hadVolume) PlayerPrefs.SetFloat(GameAudioSettingsPanel.TtsVolumeKey, evidence.previousVolume);
        else PlayerPrefs.DeleteKey(GameAudioSettingsPanel.TtsVolumeKey);
    }

    public static void VerifyQuestionPack(OfflineFlowVoiceEvidence evidence, string roomId,
        ConceptRoomSessionEntry session, TrainingDataLoader loader)
    {
        Check(evidence != null && evidence.online && evidence.onlineReady, "Remote pack verification requires the live online flow.");
        Check(session != null && session.assessmentSourceResolved && session.questionPack != null && loader != null,
            "Live backend returned no frozen question pack for " + roomId + "; local fallback cannot count as online PASS.");
        RemoteQuizPack pack = session.questionPack;
        TrainingRoomData room = loader.GetRoom(roomId);
        RemoteQuizSettings settings = RemoteQuizSettings.Load();
        string serialized = JsonUtility.ToJson(pack);
        var found = new OnlineFlowQuestionPackEvidence
        {
            room = roomId, setId = pack.setId, curriculumVersion = pack.curriculumVersion,
            publishSequence = pack.publishSequence, steps = pack.steps?.Count ?? 0,
            sha256 = RemoteQuizClient.TrainingHash(serialized), frozenInSession = true,
            valid = settings != null && settings.enabled && settings.MatchesCourse(room, loader.LoadedTrainingSha256)
                && RemoteQuizValidation.IsValid(pack, room, settings.RoomVersionFor(roomId)),
            matchesLoader = JsonUtility.ToJson(loader.GetQuestionPack(roomId)) == serialized
        };
        evidence.questionPacks.RemoveAll(item => item.room == roomId);
        evidence.questionPacks.Add(found);
        Check(found.valid && found.matchesLoader, "Downloaded pack failed course validation or differs from the active loader: " + roomId);
        Check(ConceptRoomSessionPersistence.TryGetResumableRoomSession(roomId, out ConceptRoomSessionEntry saved)
            && saved.assessmentSourceResolved && saved.questionPack != null
            && JsonUtility.ToJson(saved.questionPack) == serialized,
            "Downloaded pack was not persisted unchanged for deterministic resume: " + roomId);
    }

    private static bool IsCloudClip(DialogueTtsController speech, AudioClip clip)
    {
        var cache = ClipCache?.GetValue(speech) as IDictionary;
        if (cache == null) return false;
        foreach (DictionaryEntry entry in cache)
            if (ReferenceEquals(entry.Value, clip) && entry.Key is string key && key.StartsWith("cloud|", StringComparison.Ordinal)) return true;
        // A playing clip can outlive its LRU dictionary entry. Only successful direct
        // cloud WAV decoding assigns this prefix; local/fallback clips use kokoro_.
        return clip != null && clip.name.StartsWith("tts_", StringComparison.Ordinal);
    }

    private static bool IsNativeClip(DialogueTtsController speech, AudioClip clip)
    {
        var cache = ClipCache?.GetValue(speech) as IDictionary;
        if (cache != null)
            foreach (DictionaryEntry entry in cache)
                if (ReferenceEquals(entry.Value, clip) && entry.Key is string key && key.StartsWith("kokoro-v1|", StringComparison.Ordinal)) return true;
        return clip != null && clip.name.StartsWith("kokoro_", StringComparison.Ordinal);
    }

    private static void DrainOnlineWarnings(OfflineFlowVoiceEvidence evidence)
    {
        if (evidence == null || !evidence.online || pendingOnlineWarnings.Count == 0) return;
        foreach (string warning in pendingOnlineWarnings)
            if (evidence.cloudWarnings.Count < 100) evidence.cloudWarnings.Add(warning);
        pendingOnlineWarnings.Clear();
    }

    private static void ObserveOnlineLog(string message, string stack, LogType type)
    {
        if (!captureOnlineWarnings || type != LogType.Warning || pendingOnlineWarnings.Count >= 100) return;
        if (message.StartsWith("DialogueTtsController: TTS request failed:", StringComparison.Ordinal)
            || message.StartsWith("DialogueTtsController: Audio URL download failed:", StringComparison.Ordinal)
            || message.StartsWith("DialogueTtsController: First-line voice unavailable", StringComparison.Ordinal)
            || message.StartsWith("Invalid cloud audio:", StringComparison.Ordinal)
            || message.StartsWith("Cloud voice connection check failed:", StringComparison.Ordinal))
            pendingOnlineWarnings.Add(message);
    }

    private static void ObserveGeneration(OfflineFlowVoiceEvidence evidence)
    {
        if (!string.IsNullOrEmpty(evidence.cacheSource)) return;
        if (generation == null)
        {
            lifetime = new CancellationTokenSource();
            probeText = "Offline flow validation " + DateTime.UtcNow.Ticks + ".";
            generation = KokoroSpeechService.RequestSpeech(probeText, 3, 1f, lifetime.Token, true).Task;
        }
        if (!generation.IsCompleted) return;
        var result = generation.GetAwaiter().GetResult();
        if (cached == null)
        {
            evidence.generationSource = result.Source;
            generatedAudio = result.Audio;
            var clip = WavUtility.ToAudioClip(result.Audio, "OfflineFlowGenerationProbe");
            try { evidence.generatedPeak = Peak(clip); }
            finally { UnityEngine.Object.Destroy(clip); }
            cached = KokoroSpeechService.RequestSpeech(probeText, 3, 1f, lifetime.Token, true).Task;
        }
        if (!cached.IsCompleted) return;
        var cacheResult = cached.GetAwaiter().GetResult();
        Check(generatedAudio.SequenceEqual(cacheResult.Audio), "Kokoro disk cache changed the generated WAV.");
        evidence.cacheSource = cacheResult.Source;
    }

    private static OfflineFlowVoiceSceneEvidence GetScene(OfflineFlowVoiceEvidence evidence, string key)
    {
        var found = evidence.scenes.FirstOrDefault(item => item.key == key);
        if (found != null) return found;
        found = new OfflineFlowVoiceSceneEvidence { key = key };
        evidence.scenes.Add(found);
        return found;
    }
    private static float Peak(AudioClip clip)
    {
        Check(clip != null && clip.samples > 0, "Native speech returned no audio samples.");
        var samples = new float[clip.samples * clip.channels];
        Check(clip.GetData(samples, 0), "Native speech PCM could not be read.");
        float peak = 0;
        foreach (float sample in samples) peak = Mathf.Max(peak, Mathf.Abs(sample));
        return peak;
    }
    private static void Check(bool condition, string message) { if (!condition) throw new InvalidOperationException(message); }
}
