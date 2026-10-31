using System;
using UnityEngine;
using Yarn.Unity;

[CreateAssetMenu(menuName = "Audio/Room Entry TTS Catalog")]
public sealed class RoomEntryTtsCatalog : ScriptableObject
{
    public const string ResourcePath = "Audio/RoomEntryTtsCatalog";
    public bool enabled = true;
    public string[] sourceScenes = { "GameScene", "GameScene2" };
    public Entry[] rooms = Array.Empty<Entry>();

    [Serializable]
    public sealed class Entry
    {
        public string scene;
        public YarnProject project;
        public string endpoint = DialogueTtsController.DefaultTtsEndpoint;
        public string language = "en";
        public string voice = "coral";
        public int requestTimeoutSeconds = 15;
    }
}
