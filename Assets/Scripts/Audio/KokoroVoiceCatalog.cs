using System;
using UnityEngine;

public static class KokoroVoiceCatalog
{
    [Serializable]
    public sealed class Voice
    {
        public string speaker;
        public string voice;
        public int speakerId = 3;
        public float speed = 1f;
    }
    [Serializable]
    private sealed class Catalog { public Voice[] voices = Array.Empty<Voice>(); }
    private static Catalog catalog;
    private static readonly Voice Default = new Voice { speaker = "default", voice = "af_heart", speakerId = 3, speed = 1f };

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    public static void Reload() => catalog = null;

    public static Voice Resolve(string speaker)
    {
        if (catalog == null)
        {
            TextAsset resource = Resources.Load<TextAsset>("Audio/KokoroVoices");
            catalog = resource != null ? JsonUtility.FromJson<Catalog>(resource.text) : new Catalog();
        }
        if (catalog.voices != null)
            foreach (Voice voice in catalog.voices)
                if (string.Equals(voice.speaker, speaker?.Trim(), StringComparison.OrdinalIgnoreCase)) return voice;
        return Default;
    }
}
