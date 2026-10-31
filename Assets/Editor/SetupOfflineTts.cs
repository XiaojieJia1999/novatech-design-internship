using System;
using System.IO;
using TMPro;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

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

    [MenuItem("Tools/Audio/Install Offline Voice Controls")]
    public static void Execute()
    {
        CreatePrefab();
        string path = "Assets/Scenes/GameScene.unity";
        Scene scene = SceneManager.GetSceneByPath(path);
        bool opened = !scene.isLoaded;
        if (opened) scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Additive);
        bool wasDirty = scene.isDirty;
        try
        {
            foreach (GameObject root in scene.GetRootGameObjects())
                foreach (GameAudioSettingsPanel settings in root.GetComponentsInChildren<GameAudioSettingsPanel>(true))
                {
                    Transform panel = settings.panelRoot == null ? null : settings.panelRoot.transform.Find("Panel");
                    if (panel == null) continue;
                    Debug.Log("Preserving audio panel layout: " + ((RectTransform)panel).sizeDelta);
                    if (panel.GetComponentInChildren<TtsModeControls>(true) == null)
                    {
                        GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
                        PrefabUtility.InstantiatePrefab(prefab, panel);
                    }
                    foreach (TMP_Text label in panel.GetComponentsInChildren<TMP_Text>(true))
                        if (label.text == "Click outside to close") label.gameObject.SetActive(false);
                    EditorSceneManager.MarkSceneDirty(scene);
                }
            if (!wasDirty) EditorSceneManager.SaveScene(scene);
            else Debug.LogWarning("Audio controls added. Existing unsaved GameScene changes were not saved automatically.");
        }
        finally { if (opened) EditorSceneManager.CloseScene(scene, true); }
    }

    public static void CreatePrefab()
    {
        if (AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath) != null) return;
        Directory.CreateDirectory(Path.GetDirectoryName(PrefabPath));
        var root = Rect("TtsModeControls", null, new Vector2(440f, 140f), new Vector2(0f, -100f));
        try
        {
            var view = root.gameObject.AddComponent<TtsModeControls>();
            Label("Offline mode", root, new Vector2(-130f, 25f), new Vector2(180f, 32f), 20f);
            var toggleRoot = Rect("OfflineToggle", root, new Vector2(230f, 34f), new Vector2(90f, 25f));
            var toggle = toggleRoot.gameObject.AddComponent<Toggle>();
            Image box = Rect("Background", toggleRoot, new Vector2(28f, 28f), new Vector2(-99f, 0f)).gameObject.AddComponent<Image>();
            box.color = new Color(0.18f, 0.2f, 0.24f);
            Image check = Rect("Checkmark", box.transform, new Vector2(16f, 16f), Vector2.zero).gameObject.AddComponent<Image>();
            check.color = new Color(0.25f, 0.74f, 0.95f);
            toggle.targetGraphic = box;
            toggle.graphic = check;
            toggle.isOn = true;
            view.offlineToggle = toggle;

            Label("Voice engine", root, new Vector2(-130f, -20f), new Vector2(180f, 32f), 20f);
            var resources = new TMP_DefaultControls.Resources
            {
                standard = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UISprite.psd"),
                background = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/Background.psd"),
                checkmark = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/Checkmark.psd"),
                dropdown = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/DropdownArrow.psd"),
                mask = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UIMask.psd")
            };
            GameObject dropdownObject = TMP_DefaultControls.CreateDropdown(resources);
            dropdownObject.name = "VoiceEngine";
            dropdownObject.transform.SetParent(root, false);
            var rect = (RectTransform)dropdownObject.transform;
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0.5f, 0.5f);
            rect.sizeDelta = new Vector2(230f, 34f);
            rect.anchoredPosition = new Vector2(90f, -20f);
            var dropdown = dropdownObject.GetComponent<TMP_Dropdown>();
            dropdown.ClearOptions();
            dropdown.AddOptions(new System.Collections.Generic.List<string> { "Offline (Kokoro)", "Cloud (OpenAI)" });
            foreach (TMP_Text text in dropdownObject.GetComponentsInChildren<TMP_Text>(true))
            {
                text.font = TMP_Settings.defaultFontAsset;
                text.fontSize = 18f;
                text.color = new Color(0.08f, 0.09f, 0.11f);
            }
            view.backendDropdown = dropdown;
            view.statusLabel = Label("Offline voice selected", root, new Vector2(0f, -57f), new Vector2(430f, 24f), 16f);
            view.statusLabel.alignment = TextAlignmentOptions.Center;
            view.statusLabel.color = new Color(0.7f, 0.75f, 0.8f);
            PrefabUtility.SaveAsPrefabAsset(root.gameObject, PrefabPath);
        }
        finally { UnityEngine.Object.DestroyImmediate(root.gameObject); }
    }

    private static RectTransform Rect(string name, Transform parent, Vector2 size, Vector2 position)
    {
        var rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
        if (parent != null) rect.SetParent(parent, false);
        rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0.5f, 0.5f);
        rect.sizeDelta = size;
        rect.anchoredPosition = position;
        return rect;
    }

    private static TMP_Text Label(string value, Transform parent, Vector2 position, Vector2 size, float fontSize)
    {
        TMP_Text text = Rect(value, parent, size, position).gameObject.AddComponent<TextMeshProUGUI>();
        text.text = value;
        text.font = TMP_Settings.defaultFontAsset;
        text.fontSize = fontSize;
        text.color = Color.white;
        text.alignment = TextAlignmentOptions.MidlineLeft;
        text.textWrappingMode = TextWrappingModes.NoWrap;
        text.raycastTarget = false;
        return text;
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
            throw new BuildFailedException("Missing cloud fallback UI. Run CoplayCloudFallback AddRetryControl and CreateNotice.");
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
