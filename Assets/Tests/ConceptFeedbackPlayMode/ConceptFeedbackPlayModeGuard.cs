#if UNITY_EDITOR
using System;
using System.IO;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object = UnityEngine.Object;

/// <summary>Editor-only isolation for real scene feedback probes. Never present in a player build.</summary>
[DefaultExecutionOrder(-32000)]
public sealed class ConceptFeedbackPlayModeGuard : MonoBehaviour
{
    public const string ArmedKey = "ConceptFeedbackProbe.Armed";
    public const string SaveDirectoryKey = "ConceptFeedbackProbe.SaveDirectory";
    public const string SourceSceneKey = "ConceptFeedbackProbe.SourceScene";
    public const string FixtureDirectory = "Assets/Tests/ConceptFeedbackPlayMode/Generated";
    public static readonly string[] RoomSceneNames = { "RoomMechantronics", "RoomIoT", "RoomCPS", "RoomBigData" };
    public static string FixturePathFor(string roomSceneName)
    {
        if (Array.IndexOf(RoomSceneNames, roomSceneName) < 0) throw new ArgumentException("Unknown concept room scene.", nameof(roomSceneName));
        return FixtureDirectory + "/ConceptFeedbackPlayModeFixture_" + roomSceneName + ".unity";
    }
    public static bool IsArmed => SessionState.GetBool(ArmedKey, false);
    public static string SaveDirectory => SessionState.GetString(SaveDirectoryKey, "");
    public static string SourceSceneName => SessionState.GetString(SourceSceneKey, "");
    public static bool Ready { get; private set; }
    public static int InitialCloudRequests { get; private set; }
    private static readonly FieldInfo ActiveSlot = typeof(SaveSlotManager).GetField("activeSlotId", BindingFlags.Static | BindingFlags.NonPublic);

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Install()
    {
        Ready = false;
        if (!IsArmed) return;
        if (AssetDatabase.GetAssetPath(EditorSceneManager.playModeStartScene) != FixturePathFor(SourceSceneName))
            throw new InvalidOperationException("The feedback probe is armed without its isolated fixture scene.");
        string directory = Path.GetFullPath(SaveDirectory);
        string allowed = Path.GetFullPath(Path.Combine(Application.dataPath, "../Temp/MiniGameFeedback/PlayModeSave")) + Path.DirectorySeparatorChar;
        if (!directory.StartsWith(allowed, StringComparison.OrdinalIgnoreCase))
            throw new InvalidOperationException("Feedback probe save path escaped its temporary directory.");
        Directory.CreateDirectory(directory);
        string now = DateTime.UtcNow.ToString("o");
        File.WriteAllText(Path.Combine(directory, SaveSlotManager.MetaFileName), JsonUtility.ToJson(new SaveSlotMeta
        {
            slotId = directory, displayName = "Isolated feedback probe", createdAtUtc = now, savedAtUtc = now,
            sceneName = "ConceptFeedbackPlayModeFixture", currentTask = "Temporary automated validation"
        }, true));
        File.WriteAllText(Path.Combine(directory, SaveSlotManager.GameSaveFileName), JsonUtility.ToJson(new GameSaveData
        {
            slotId = directory, savedAtUtc = now, sceneName = "ConceptFeedbackPlayModeFixture", hasPlayedIntroDialogue = true,
            currentModuleName = "Isolated feedback probe"
        }, true));
        // Deliberately do not call SetActiveSlot: the user's PlayerPrefs selection must stay unchanged.
        ActiveSlot.SetValue(null, directory);
        InitialCloudRequests = DialogueTtsController.CloudRequestsStarted;
        var host = new GameObject("Isolated concept feedback probe guard");
        DontDestroyOnLoad(host);
        host.AddComponent<ConceptFeedbackPlayModeGuard>();
        AssertIsolated();
    }

    private void Start()
    {
        QuietSideEffects();
        AssertIsolated();
        Ready = true;
    }

    private void Update()
    {
        try
        {
            QuietSideEffects();
            AssertIsolated();
        }
        catch (Exception exception)
        {
            File.WriteAllText(Path.Combine(SaveDirectory, "guard-failure.txt"), exception.ToString());
            Debug.LogException(exception);
            EditorApplication.isPlaying = false;
        }
    }

    public static void QuietSideEffects()
    {
        foreach (var runtime in Object.FindObjectsByType<GameSaveRuntime>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            // Its delayed startup restore would apply avatar preferences from the disposable seed.
            runtime.StopAllCoroutines();
            runtime.enabled = false;
        }
        foreach (var speech in Object.FindObjectsByType<DialogueTtsController>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            speech.SetTtsEnabled(false);
            speech.enabled = false;
        }
        foreach (var preload in Object.FindObjectsByType<RoomTtsPreloader>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            preload.enabled = false;
        foreach (var preload in Object.FindObjectsByType<RoomEntryTtsPreloader>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            preload.enabled = false;
    }

    public static void AssertIsolated()
    {
        if (!IsArmed || string.IsNullOrWhiteSpace(SaveDirectory))
            throw new InvalidOperationException("The feedback probe must be armed by the editor launcher.");
        string expected = Path.GetFullPath(SaveDirectory);
        if (!SaveSlotManager.HasActiveSlot
            || !string.Equals(Path.GetFullPath(SaveSlotManager.GetSlotPath(SaveSlotManager.ActiveSlotId)), expected, StringComparison.OrdinalIgnoreCase))
            throw new InvalidOperationException("The feedback probe lost its disposable save slot.");
        if (DialogueTtsController.CloudRequestsStarted != InitialCloudRequests)
            throw new InvalidOperationException("Cloud TTS was requested during the silent feedback probe.");
    }
}
#endif
