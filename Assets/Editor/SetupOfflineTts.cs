using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class SetupOfflineTts
{
    public const string PrefabPath = "Assets/Resources/UI/Audio/TtsModeControls.prefab";

    public static string BuildSmokeTest(bool scriptsOnly = false)
    {
        if (EditorApplication.isPlaying) throw new InvalidOperationException("Exit Play Mode before building the offline smoke test.");
        string path = "Assets/OfflineTtsSmoke.unity";
        if (scriptsOnly && (!File.Exists(path) || !File.Exists("Temp/OfflineTtsBuild/OfflineTtsSmoke.exe")))
            throw new InvalidOperationException("Create a full offline smoke build before updating scripts only.");
        if (!scriptsOnly)
        {
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
            try
            {
                GameObject root = new GameObject("Offline TTS Smoke Test");
                SceneManager.MoveGameObjectToScene(root, scene);
                var test = root.AddComponent<OfflineTtsSmokeRunner>();
                test.roomTestProject =
                    AssetDatabase.LoadAssetAtPath<Yarn.Unity.YarnProject>("Assets/Yarn/ProjectIntroduction.yarnproject");
                test.openingTestProject = AssetDatabase.LoadAssetAtPath<Yarn.Unity.YarnProject>("Assets/Tests/OfflineTts/OpeningBuffer.yarnproject");
                test.speechTemplateProjects = Array.ConvertAll(new[] {
                    "Assets/Yarn/ProjectIntroduction.yarnproject", "Assets/Yarn/Dialogue/Project.yarnproject",
                    "Assets/Yarn/RoomMechantronics/Project.yarnproject", "Assets/Yarn/RequirementGeneration/Project.yarnproject",
                    "Assets/Yarn/ProductDesignResult/Project.yarnproject"
                }, AssetDatabase.LoadAssetAtPath<Yarn.Unity.YarnProject>);
                EditorSceneManager.SaveScene(scene, path);
            }
            finally { EditorSceneManager.CloseScene(scene, true); }
        }
        Directory.CreateDirectory("Temp/OfflineTtsBuild");
        string company = PlayerSettings.companyName;
        string product = PlayerSettings.productName;
        const string settingsPath = "ProjectSettings/ProjectSettings.asset";
        byte[] settingsFile = File.ReadAllBytes(settingsPath);
        BuildReport report;
        try
        {
            PlayerSettings.companyName = "OfflineTtsValidation";
            PlayerSettings.productName = "KokoroSmokeTest";
            report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = new[] { path },
                locationPathName = "Temp/OfflineTtsBuild/OfflineTtsSmoke.exe",
                target = BuildTarget.StandaloneWindows64,
                options = BuildOptions.Development | (scriptsOnly ? BuildOptions.BuildScriptsOnly : BuildOptions.None)
            });
        }
        finally
        {
            PlayerSettings.companyName = company;
            PlayerSettings.productName = product;
            // BuildPlayer persists its temporary identity before returning; restore the disk copy too.
            File.WriteAllBytes(settingsPath, settingsFile);
        }
        if (report.summary.result != BuildResult.Succeeded) throw new InvalidOperationException("Offline smoke build failed.");
        File.WriteAllText("Temp/OfflineTtsBuild/build-result.txt", "SUCCESS");
        return "Temp/OfflineTtsBuild/OfflineTtsSmoke.exe";
    }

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
