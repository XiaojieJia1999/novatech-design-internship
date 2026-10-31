using System;
using System.Collections.Generic;
using GameBasedLearning.Avatar;
using UnityEngine;
using UnityEngine.SceneManagement;

// Only the small set of tagged greetings survives scene changes, not the full room plan.
public sealed class RoomEntryTtsPreloader : MonoBehaviour
{
    private sealed class PreparedRoom
    {
        public RoomEntryTtsCatalog.Entry Entry;
        public RoomTtsPreloadProfile Profile;
        public DialogueTtsController Speech;
        public int Generation = -1;
        public int NextLine;
    }

    internal static RoomEntryTtsPreloader Instance { get; private set; }
    private RoomEntryTtsCatalog catalog;
    private RoomTtsPreloadSettings settings;
    private readonly List<PreparedRoom> rooms = new List<PreparedRoom>();
    private string playerName;
    private string avatar;
    private TtsBackend backend;
    private float nextPoll;
    internal int PreparedRoomCount => rooms.Count;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void Reset() => Instance = null;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Install()
    {
        if (Instance != null) return;
        var data = Resources.Load<RoomEntryTtsCatalog>(RoomEntryTtsCatalog.ResourcePath);
        if (data == null || !data.enabled) return;
        var root = new GameObject("Room Entry Speech Preloader");
        DontDestroyOnLoad(root);
        Instance = root.AddComponent<RoomEntryTtsPreloader>();
        Instance.Configure(data);
    }

    internal void Configure(RoomEntryTtsCatalog data)
    {
        ClearPreparedRooms();
        catalog = data;
        settings = RoomTtsPreloadSettings.Load();
        nextPoll = 0;
    }

    internal static DialogueTtsController FindPreparedController(string key)
    {
        if (Instance == null || !Instance.isActiveAndEnabled) return null;
        foreach (var room in Instance.rooms)
            if (room.Speech != null && room.Speech.isActiveAndEnabled && room.Speech.enableTts
                && room.Speech.HasPreparedSpeech(key)) return room.Speech;
        return null;
    }

    private void Update()
    {
        if (Time.unscaledTime < nextPoll) return;
        nextPoll = Time.unscaledTime + 0.25f;
        string scene = SceneManager.GetActiveScene().name;
        bool inHall = catalog != null && Array.IndexOf(catalog.sourceScenes, scene) >= 0;
        bool inRoom = catalog != null && Array.Exists(catalog.rooms, room => room.scene == scene);
        if (catalog == null || !catalog.enabled || settings == null || !settings.enabled || (!inHall && !inRoom)
            || GameSaveService.IsLoadingSavedGame || !PlayerAvatarProfile.HasSelection
            || !GameAudioSettingsPanel.SavedTtsEnabled || !SceneAllowsPreloading())
        {
            ClearPreparedRooms();
            return;
        }
        string name = PlayerAvatarProfile.PlayerDisplayName?.Trim();
        if (string.IsNullOrWhiteSpace(name)) { ClearPreparedRooms(); return; }
        if (playerName != name || avatar != PlayerAvatarProfile.SelectedAvatarVoiceName || backend != TtsModeSettings.EffectiveBackend)
        {
            ClearPreparedRooms();
            playerName = name;
            avatar = PlayerAvatarProfile.SelectedAvatarVoiceName;
            backend = TtsModeSettings.EffectiveBackend;
        }
        // Direct room entry still uses its own preloader. Start speculation only in the configured halls.
        if (rooms.Count == 0 && inHall)
        {
            foreach (var entry in catalog.rooms)
            {
                var profile = Array.Find(settings.rooms, candidate => candidate.scene == entry.scene);
                if (entry.project == null || profile?.playerNameLineIds == null || profile.playerNameLineIds.Length == 0) continue;
                var root = new GameObject("Room Entry Speech: " + entry.scene);
                root.SetActive(false);
                root.transform.SetParent(transform, false);
                var speech = root.AddComponent<DialogueTtsController>();
                speech.PreloadOnly = true;
                speech.ttsEndpoint = entry.endpoint;
                speech.defaultLanguage = entry.language;
                speech.defaultVoice = entry.voice;
                speech.requestTimeoutSeconds = entry.requestTimeoutSeconds;
                speech.maxCachedClips = Math.Max(4, profile.playerNameLineIds.Length);
                speech.maxPreloadQueueSize = Math.Max(4, profile.playerNameLineIds.Length);
                speech.enableTts = true;
                root.SetActive(true);
                rooms.Add(new PreparedRoom { Entry = entry, Profile = profile, Speech = speech });
            }
        }
        foreach (var room in rooms)
        {
            if (room.Generation != room.Speech.PreloadGeneration)
            {
                room.Generation = room.Speech.PreloadGeneration;
                room.NextLine = 0;
            }
            while (room.NextLine < room.Profile.playerNameLineIds.Length)
            {
                if (!room.Speech.PreloadYarnTemplate(room.Entry.project, room.Profile.playerNameLineIds[room.NextLine], name)) break;
                room.NextLine++;
            }
        }
    }

    private static bool SceneAllowsPreloading()
    {
        Scene scene = SceneManager.GetActiveScene();
        foreach (var speech in FindObjectsByType<DialogueTtsController>(FindObjectsSortMode.None))
            if (!speech.PreloadOnly && speech.gameObject.scene == scene)
                return speech.isActiveAndEnabled && speech.enableTts && speech.preloadPossibleNextLines;
        return true;
    }

    private void ClearPreparedRooms()
    {
        foreach (var room in rooms)
        {
            if (room.Speech == null) continue;
            room.Speech.enabled = false;
            Destroy(room.Speech.gameObject);
        }
        rooms.Clear();
    }

    private void OnDisable() => ClearPreparedRooms();
    private void OnDestroy() { if (Instance == this) Instance = null; }
}
