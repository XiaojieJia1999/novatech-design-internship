using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

public static class SetupOfflineTts
{
    [InitializeOnLoadMethod]
    private static void RegisterCleanup()
    {
        AssemblyReloadEvents.beforeAssemblyReload += KokoroSpeechService.Shutdown;
        EditorApplication.playModeStateChanged += state =>
        {
            if (state == PlayModeStateChange.ExitingPlayMode) KokoroSpeechService.Shutdown();
        };
    }
}

public sealed class OfflineTtsBuildCheck : IPreprocessBuildWithReport
{
    public int callbackOrder => 0;
    public void OnPreprocessBuild(BuildReport report)
    {
        if (report.summary.platform != BuildTarget.StandaloneWindows64)
            throw new BuildFailedException("Bundled Kokoro currently supports Windows x64 only.");
        var voiceControls = Resources.Load<TtsModeControls>("UI/Audio/TtsModeControls");
        if (voiceControls == null || voiceControls.retryCloudButton == null
            || Resources.Load<TtsAvailabilityNotice>(TtsAvailabilityNotice.ResourcePath) == null)
            throw new BuildFailedException("Check the TtsModeControls retry button binding and the TtsAvailabilityNotice prefab in Resources/UI/Audio.");
        foreach (string path in new[] { "Windows/KokoroRuntime.zip", "Kokoro/model.int8.onnx", "Kokoro/voices.bin", "Kokoro/tokens.txt", "Kokoro/lexicon-us-en.txt" })
            if (!File.Exists(Path.Combine(Application.streamingAssetsPath, "TTS", path)))
                throw new BuildFailedException("Missing offline voice resource: " + path + ". Run Tools/OfflineTts/Install-Kokoro.ps1.");
        var entryCatalog = Resources.Load<RoomEntryTtsCatalog>(RoomEntryTtsCatalog.ResourcePath);
        if (entryCatalog == null)
            throw new BuildFailedException("Missing room entry TTS catalog: Resources/Audio/RoomEntryTtsCatalog.asset.");
        foreach (var room in RoomTtsPreloadSettings.Load().rooms)
            if (room.playerNameLineIds?.Length > 0 && !Array.Exists(entryCatalog.rooms, entry => entry.scene == room.scene && entry.project != null))
                throw new BuildFailedException("Missing room entry Yarn reference: " + room.scene);
    }
}
