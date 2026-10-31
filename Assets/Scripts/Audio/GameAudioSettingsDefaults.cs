using UnityEngine;

// One project-wide source for settings before the player has saved a preference.
// Keep this in Resources so direct room entry and startup services use the same data
// even before the settings panel has been created.
public sealed class GameAudioSettingsDefaults : ScriptableObject
{
    public const string ResourcePath = "Audio/GameAudioSettingsDefaults";

    [Tooltip("Enable Human Voice on a new installation.")]
    public bool humanVoiceEnabled = true;
    [Range(0f, 1f)] public float humanVoiceVolume = 0.9f;
    [Tooltip("Disable cloud access on a new installation. No connection still forces offline voice.")]
    public bool offlineMode = false;
    [Tooltip("Initial voice engine when cloud access is allowed. Saved selections and fallback take priority.")]
    public TtsBackend voiceEngine = TtsBackend.Cloud;

    private static GameAudioSettingsDefaults shared;
    public static GameAudioSettingsDefaults Shared => shared != null
        ? shared : shared = Resources.Load<GameAudioSettingsDefaults>(ResourcePath);

    public static bool HumanVoiceEnabled => Shared == null || Shared.humanVoiceEnabled;
    public static float HumanVoiceVolume => Shared == null ? 0.9f : Mathf.Clamp01(Shared.humanVoiceVolume);
    public static bool OfflineMode => Shared != null && Shared.offlineMode;
    public static TtsBackend VoiceEngine => Shared == null ? TtsBackend.Cloud : Shared.voiceEngine;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetCache() => shared = null;
}
