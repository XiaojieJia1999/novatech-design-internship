using System;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Yarn.Unity;

public static class SetupDialogueRealtimeTts
{
    private const string Dialogue1ScenePath = "Assets/Scenes/Dialogue/dialogue1.unity";
    private const string GameScenePath = "Assets/Scenes/GameScene.unity";
    private const string RoomMechantronicsScenePath = "Assets/Scenes/RoomMechantronics.unity";
    private const string RoomCpsScenePath = "Assets/Scenes/RoomCPS.unity";
    private const string RoomIotScenePath = "Assets/Scenes/RoomIoT.unity";
    private const string RoomBigDataScenePath = "Assets/Scenes/RoomBigData.unity";
    private const string Room1ScenePath = "Assets/Scenes/Room1.unity";
    private const string GameScene2Path = "Assets/Scenes/GameScene2.unity";

    private static readonly string[] TargetScenePaths =
    {
        Dialogue1ScenePath,
        GameScenePath,
        RoomMechantronicsScenePath,
        RoomCpsScenePath,
        RoomIotScenePath,
        RoomBigDataScenePath,
        Room1ScenePath,
        GameScene2Path,
    };

    [MenuItem("Tools/Dialogue/Setup All Realtime TTS")]
    public static void ExecuteAll()
    {
        string activeScenePath = EditorSceneManager.GetActiveScene().path;

        foreach (string scenePath in TargetScenePaths)
        {
            ConfigureScene(scenePath);
        }

        if (!string.IsNullOrEmpty(activeScenePath))
        {
            EditorSceneManager.OpenScene(activeScenePath, OpenSceneMode.Single);
        }
    }

    private static void ConfigureScene(string scenePath)
    {
        var sceneAsset = AssetDatabase.LoadAssetAtPath<SceneAsset>(scenePath);
        if (sceneAsset == null)
        {
            Debug.LogWarning($"SetupDialogueRealtimeTts: Scene not found at '{scenePath}'.");
            return;
        }

        var scene = EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);

        var dialogueSystem = GameObject.Find("Dialogue System");
        if (dialogueSystem == null)
        {
            var runner = UnityEngine.Object.FindFirstObjectByType<DialogueRunner>();
            dialogueSystem = runner == null ? null : runner.gameObject;
        }

        if (dialogueSystem == null)
        {
            Debug.LogWarning($"SetupDialogueRealtimeTts: Could not find a Dialogue System or DialogueRunner in {scenePath}.");
            return;
        }

        var controller = dialogueSystem.GetComponent<DialogueTtsController>();
        if (controller == null)
        {
            controller = dialogueSystem.AddComponent<DialogueTtsController>();
        }

        var typingSfx = dialogueSystem.GetComponent<DialogueTypingSfx>();
        AudioSource typingAudioSource = typingSfx == null ? null : typingSfx.audioSource;
        AudioSource voiceAudioSource = FindVoiceAudioSource(dialogueSystem, typingAudioSource);
        if (voiceAudioSource == null)
        {
            voiceAudioSource = dialogueSystem.AddComponent<AudioSource>();
        }

        voiceAudioSource.playOnAwake = false;
        voiceAudioSource.loop = false;
        voiceAudioSource.spatialBlend = 0f;
        voiceAudioSource.volume = 1f;

        controller.voiceAudioSource = voiceAudioSource;
        controller.enableTts = false;
        controller.ttsEndpoint = DialogueTtsController.DefaultTtsEndpoint;
        controller.defaultLanguage = "en";
        controller.defaultVoice = "coral";
        controller.volume = 0.9f;
        controller.stopPreviousLine = true;
        controller.reduceTypingSfxWhileSpeaking = true;
        controller.typingSfxVolumeWhileSpeaking = 0.05f;

        var runnerForScene = dialogueSystem.GetComponent<DialogueRunner>();
        if (runnerForScene != null)
        {
            RegisterPresenter(runnerForScene, controller);
            EditorUtility.SetDirty(runnerForScene);
        }

        EditorUtility.SetDirty(voiceAudioSource);
        EditorUtility.SetDirty(controller);
        EditorUtility.SetDirty(dialogueSystem);
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);

        Debug.Log($"SetupDialogueRealtimeTts: Realtime TTS has been configured for {scenePath}.");
    }

    private static AudioSource FindVoiceAudioSource(GameObject dialogueSystem, AudioSource typingAudioSource)
    {
        foreach (var source in dialogueSystem.GetComponents<AudioSource>())
        {
            if (source != typingAudioSource)
            {
                return source;
            }
        }

        return null;
    }

    private static void RegisterPresenter(DialogueRunner runner, DialogueTtsController controller)
    {
        var serializedRunner = new SerializedObject(runner);
        var presenters = serializedRunner.FindProperty("dialoguePresenters");
        if (presenters == null || !presenters.isArray)
        {
            return;
        }

        for (int i = 0; i < presenters.arraySize; i++)
        {
            if (presenters.GetArrayElementAtIndex(i).objectReferenceValue == controller)
            {
                return;
            }
        }

        presenters.InsertArrayElementAtIndex(presenters.arraySize);
        presenters.GetArrayElementAtIndex(presenters.arraySize - 1).objectReferenceValue = controller;
        serializedRunner.ApplyModifiedPropertiesWithoutUndo();
    }
}
