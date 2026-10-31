using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Yarn.Unity;

public static class SetupDialogue1TypingSfx
{
    private const string Dialogue1ScenePath = "Assets/Scenes/Dialogue/dialogue1.unity";
    private const string GameScenePath = "Assets/Scenes/GameScene.unity";
    private const string RoomMechantronicsScenePath = "Assets/Scenes/RoomMechantronics.unity";
    private const string RoomCpsScenePath = "Assets/Scenes/RoomCPS.unity";
    private const string RoomIotScenePath = "Assets/Scenes/RoomIoT.unity";
    private const string RoomBigDataScenePath = "Assets/Scenes/RoomBigData.unity";
    private const string GameScene2Path = "Assets/Scenes/GameScene2.unity";
    private const string TypingClipPath = "Assets/Keyboards and Typewriters/Keyboards/Keyboard Key.wav";

    private static readonly string[] TargetScenePaths =
    {
        Dialogue1ScenePath,
        GameScenePath,
        RoomMechantronicsScenePath,
        RoomCpsScenePath,
        RoomIotScenePath,
        RoomBigDataScenePath,
        GameScene2Path,
    };

    [MenuItem("Tools/Dialogue/Setup Dialogue1 Typing SFX")]
    public static void Execute()
    {
        ConfigureScene(Dialogue1ScenePath);
    }

    [MenuItem("Tools/Dialogue/Setup RoomMechantronics Typing SFX")]
    public static void ExecuteRoomMechantronics()
    {
        ConfigureScene(RoomMechantronicsScenePath);
    }

    [MenuItem("Tools/Dialogue/Setup All Typing SFX")]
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
        var scene = EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);

        var dialogueSystem = GameObject.Find("Dialogue System");
        if (dialogueSystem == null)
        {
            Debug.LogError($"SetupDialogue1TypingSfx: Could not find 'Dialogue System' in {scenePath}.");
            return;
        }

        var linePresenter = dialogueSystem.GetComponentInChildren<LinePresenter>(true);
        if (linePresenter == null)
        {
            Debug.LogError("SetupDialogue1TypingSfx: Could not find a Yarn LinePresenter under 'Dialogue System'.");
            return;
        }

        TMP_Text lineText = linePresenter.lineText;
        if (lineText == null)
        {
            Debug.LogError("SetupDialogue1TypingSfx: The LinePresenter has no lineText assigned.");
            return;
        }

        var typingClip = AssetDatabase.LoadAssetAtPath<AudioClip>(TypingClipPath);
        if (typingClip == null)
        {
            Debug.LogError($"SetupDialogue1TypingSfx: Could not load typing clip at '{TypingClipPath}'.");
            return;
        }

        var audioSource = dialogueSystem.GetComponent<AudioSource>();
        if (audioSource == null)
        {
            audioSource = dialogueSystem.AddComponent<AudioSource>();
        }

        audioSource.playOnAwake = false;
        audioSource.loop = false;
        audioSource.spatialBlend = 0f;
        audioSource.volume = 1f;

        var typingSfx = dialogueSystem.GetComponent<DialogueTypingSfx>();
        if (typingSfx == null)
        {
            typingSfx = dialogueSystem.AddComponent<DialogueTypingSfx>();
        }

        typingSfx.dialogueText = lineText;
        typingSfx.audioSource = audioSource;
        typingSfx.typingClip = typingClip;
        typingSfx.charactersPerSound = 3;
        typingSfx.volume = 0.35f;
        typingSfx.minimumInterval = 0.035f;
        typingSfx.pitchRange = new Vector2(0.95f, 1.05f);

        var ttsControllerType = System.Type.GetType("DialogueTtsController, Assembly-CSharp");
        Component ttsController = null;
        if (ttsControllerType != null)
        {
            ttsController = dialogueSystem.GetComponent(ttsControllerType);
            if (ttsController == null)
            {
                ttsController = dialogueSystem.AddComponent(ttsControllerType);
            }
        }

        AudioSource voiceAudioSource = null;
        foreach (var source in dialogueSystem.GetComponents<AudioSource>())
        {
            if (source != audioSource)
            {
                voiceAudioSource = source;
                break;
            }
        }

        if (voiceAudioSource == null)
        {
            voiceAudioSource = dialogueSystem.AddComponent<AudioSource>();
        }

        voiceAudioSource.playOnAwake = false;
        voiceAudioSource.loop = false;
        voiceAudioSource.spatialBlend = 0f;
        voiceAudioSource.volume = 1f;

        if (ttsController != null)
        {
            var serializedTts = new SerializedObject(ttsController);
            SetObjectReference(serializedTts, "voiceAudioSource", voiceAudioSource);
            SetString(serializedTts, "ttsEndpoint", DialogueTtsController.DefaultTtsEndpoint);
            SetString(serializedTts, "defaultLanguage", "en");
            SetString(serializedTts, "defaultVoice", "coral");
            SetFloat(serializedTts, "volume", 0.9f);
            SetBool(serializedTts, "stopPreviousLine", true);
            SetBool(serializedTts, "reduceTypingSfxWhileSpeaking", true);
            SetFloat(serializedTts, "typingSfxVolumeWhileSpeaking", 0.05f);
            serializedTts.ApplyModifiedPropertiesWithoutUndo();
        }

        EditorUtility.SetDirty(audioSource);
        EditorUtility.SetDirty(voiceAudioSource);
        EditorUtility.SetDirty(typingSfx);
        if (ttsController != null)
        {
            EditorUtility.SetDirty(ttsController);
        }
        EditorUtility.SetDirty(dialogueSystem);
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);

        Debug.Log($"SetupDialogue1TypingSfx: Dialogue typing SFX has been configured for {scenePath}.");
    }

    private static void SetObjectReference(SerializedObject serializedObject, string propertyName, Object value)
    {
        var property = serializedObject.FindProperty(propertyName);
        if (property != null)
        {
            property.objectReferenceValue = value;
        }
    }

    private static void SetString(SerializedObject serializedObject, string propertyName, string value)
    {
        var property = serializedObject.FindProperty(propertyName);
        if (property != null)
        {
            property.stringValue = value;
        }
    }

    private static void SetFloat(SerializedObject serializedObject, string propertyName, float value)
    {
        var property = serializedObject.FindProperty(propertyName);
        if (property != null)
        {
            property.floatValue = value;
        }
    }

    private static void SetBool(SerializedObject serializedObject, string propertyName, bool value)
    {
        var property = serializedObject.FindProperty(propertyName);
        if (property != null)
        {
            property.boolValue = value;
        }
    }
}
