using System;
using System.Diagnostics;
using System.IO;
using System.Collections.Generic;
using System.Net;
using System.Net.Sockets;
using System.Reflection;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using UnityEngine;

// Used only by the standalone validation scene, not by production scenes.
public sealed class OfflineTtsSmokeRunner : MonoBehaviour
{
    private static readonly BindingFlags Private = BindingFlags.Instance | BindingFlags.NonPublic;
    private DialogueTtsController controller;
    public Yarn.Unity.YarnProject roomTestProject;
    public Yarn.Unity.YarnProject openingTestProject;
    public Yarn.Unity.YarnProject[] speechTemplateProjects;

    private async void Start()
    {
        bool hadOffline = PlayerPrefs.HasKey(TtsModeSettings.OfflineModeKey);
        bool hadBackend = PlayerPrefs.HasKey(TtsModeSettings.BackendKey);
        bool hadFailure = PlayerPrefs.HasKey(TtsModeSettings.CloudFailureKey);
        int oldOffline = PlayerPrefs.GetInt(TtsModeSettings.OfflineModeKey, 1);
        int oldBackend = PlayerPrefs.GetInt(TtsModeSettings.BackendKey, 0);
        int oldFailure = PlayerPrefs.GetInt(TtsModeSettings.CloudFailureKey, 0);
        int code = 1;
        try
        {
            TestInternetStatusPolicy();
            await TestInternetProbeTransport();
            await TestWindowsInternetTransitions();
            await TestCloudRetryTolerance();
            PlayerPrefs.DeleteKey(TtsModeSettings.CloudFailureKey);
            if (Array.IndexOf(Environment.GetCommandLineArgs(), "-cloudFallbackOnly") >= 0)
            {
                await TestForcedOfflinePolicy();
                await TestCloudSelection();
                await TestCloudFallback();
                UnityEngine.Debug.Log("CLOUD_FALLBACK_SUITE_PASS");
                code = 0;
                return;
            }
            await TestYarnSpeechTemplates();
            await TestPriorityQueue();
            await TestBundledAudio();
            await TestSharedRoomRequests();
            await TestRoomLifecycle();
            await TestRoomPlayerNamePreload();
            await TestAheadOfRoomPreload();
            await TestOpeningBuffer();
            await TestPersonalisedFirstLine();
            await TestForcedOfflinePolicy();
            await TestCloudSelection();
            await TestCloudFallback();
            Require(TtsModeSettings.ResolveBackend(true, TtsBackend.Cloud, true) == TtsBackend.Kokoro, "Offline policy allowed cloud.");
            Require(TtsModeSettings.ResolveBackend(false, TtsBackend.Cloud, false) == TtsBackend.Kokoro, "No-connection policy allowed cloud.");
            Require(TtsModeSettings.ResolveBackend(false, TtsBackend.Cloud, true) == TtsBackend.Cloud, "Explicit cloud choice was lost.");
            TtsModeSettings.SetOfflineMode(true);
            GameObject controls = Instantiate(Resources.Load<GameObject>("UI/Audio/TtsModeControls"));
            TtsModeControls view = controls.GetComponent<TtsModeControls>();
            Require(view.offlineToggle.isOn && !view.backendDropdown.interactable, "Offline UI did not lock the cloud selector.");
            controller = new GameObject("TtsSmokeController").AddComponent<DialogueTtsController>();
            controller.ttsEndpoint = "http://127.0.0.1:9/this-must-never-be-called";
            controller.SetTtsEnabled(true);
            int initialCloudRequests = DialogueTtsController.CloudRequestsStarted;

            object line = MakeLine("Marry", "Hello Alex. Your score is eighty five percent.");
            var watch = Stopwatch.StartNew();
            object request = StartRequest(line);
            Require(ReferenceEquals(request, StartRequest(line)), "In-flight requests were not deduplicated.");
            object promoted = typeof(DialogueTtsController).GetMethod("GetOrStartSpeechRequest", Private)
                .Invoke(controller, new[] { line, "runtime" });
            Require(ReferenceEquals(request, promoted) && (bool)request.GetType().GetField("Foreground").GetValue(request), "Current dialogue did not promote its preload.");
            AudioClip clip = await WaitForClip(request);
            Require(clip != null && clip.length > 0.2f, "Offline Unity AudioClip is empty.");
            float[] samples = new float[clip.samples];
            clip.GetData(samples, 0);
            Require(Array.Exists(samples, sample => Math.Abs(sample) > 0.005f), "Offline AudioClip is silent.");
            Require(DialogueTtsController.CloudRequestsStarted == initialCloudRequests, "Offline mode issued a cloud request.");
            UnityEngine.Debug.Log("OFFLINE PASS elapsedMs=" + watch.ElapsedMilliseconds + " audioSeconds=" + clip.length);

            object cached = StartRequest(line);
            Require((bool)cached.GetType().GetField("IsComplete").GetValue(cached), "Local in-memory cache missed.");
            var cancelled = new CancellationTokenSource();
            cancelled.Cancel();
            Task<byte[]> cancelledTask = KokoroSpeechService.Synthesize("Do not speak this.", 3, 1f, cancelled.Token);
            try { await cancelledTask; throw new Exception("Cancelled request was synthesized."); }
            catch (OperationCanceledException) { }
            cancelled.Dispose();

            await TestDiskCacheBypass();

            byte[] wav = await KokoroSpeechService.Synthesize("Local test audio.", 16, 1f, CancellationToken.None);
            using (var fixture = new LocalCloudFixture(wav))
            {
                controller.ttsEndpoint = fixture.Url;
                view.offlineToggle.isOn = false;
                Require(!TtsModeSettings.OfflineMode && view.backendDropdown.interactable, "Offline toggle did not update the policy.");
                Require(TtsModeSettings.PreferredBackend == TtsBackend.Kokoro, "Disabling offline mode restored cloud without a check.");
                Require(await TtsModeSettings.TrySelectCloudAsync(fixture.Url), "Cloud health fixture failed.");
                object cloudLine = MakeLine("Marry", "Hello Alex. Your score is eighty five percent.");
                Require((TtsBackend)cloudLine.GetType().GetField("Backend").GetValue(cloudLine) == TtsBackend.Cloud, "Cloud selection failed.");
                AudioClip cloudClip = await WaitForClip(StartRequest(cloudLine));
                Require(cloudClip != null && fixture.Requests == 1, "Cloud path did not use the HTTP fixture.");
                Require(!Equals(line.GetType().GetField("CacheKey").GetValue(line), cloudLine.GetType().GetField("CacheKey").GetValue(cloudLine)), "Provider caches overlap.");

                fixture.DelayResponse = true;
                object slow = StartRequest(MakeLine("Mike", "Pending cloud speech must be cancelled."));
                await WaitUntil(() => fixture.Requests == 2);
                view.offlineToggle.isOn = true;
                Require(!view.backendDropdown.interactable, "Cloud selector stayed enabled in offline mode.");
                Require((bool)slow.GetType().GetField("IsComplete").GetValue(slow), "Switching offline did not cancel the cloud request.");
                int count = DialogueTtsController.CloudRequestsStarted;
                AudioClip localAgain = await WaitForClip(StartRequest(MakeLine("Marry", "Hello Alex. Your score is eighty five percent.")));
                Require(localAgain != null && DialogueTtsController.CloudRequestsStarted == count, "Offline switch leaked network traffic.");
            }
            UnityEngine.Debug.Log("OFFLINE_TTS_SMOKE_PASS: bundled runtime/audio, model, audible PCM, priority, promotion, cache without model/queue, deduplication, cancellation, provider separation, cloud fixture, offline network guard.");
            code = 0;
        }
        catch (Exception exception) { UnityEngine.Debug.LogError("OFFLINE_TTS_SMOKE_FAIL: " + exception); }
        finally
        {
            if (controller != null) Destroy(controller.gameObject);
            if (hadOffline) PlayerPrefs.SetInt(TtsModeSettings.OfflineModeKey, oldOffline); else PlayerPrefs.DeleteKey(TtsModeSettings.OfflineModeKey);
            if (hadBackend) PlayerPrefs.SetInt(TtsModeSettings.BackendKey, oldBackend); else PlayerPrefs.DeleteKey(TtsModeSettings.BackendKey);
            if (hadFailure) PlayerPrefs.SetInt(TtsModeSettings.CloudFailureKey, oldFailure); else PlayerPrefs.DeleteKey(TtsModeSettings.CloudFailureKey);
            PlayerPrefs.Save();
            KokoroSpeechService.Shutdown();
            Application.Quit(code);
        }
    }

    [Serializable] private sealed class BakedEntry
    {
        public string key = null;
        public string text = null;
        public int speakerId = 0;
        public float speed = 1f;
    }
    [Serializable] private sealed class BakedManifest { public BakedEntry[] entries = Array.Empty<BakedEntry>(); }

    private async Task TestYarnSpeechTemplates()
    {
        Require(speechTemplateProjects != null && speechTemplateProjects.Length > 0, "Speech template projects are missing.");
        var root = new GameObject("Yarn speech template validation");
        var provider = root.AddComponent<Yarn.Unity.BuiltinLocalisedLineProvider>();
        provider.LocaleCode = provider.AssetLocaleCode = "en";
        int checkedLines = 0;
        try
        {
            foreach (var project in speechTemplateProjects)
            {
                Require(project != null, "A speech template project is missing.");
                provider.YarnProject = project;
                foreach (string lineId in new HashSet<string>(project.GetLineIDsForNodes(project.NodeNames)))
                    {
                        if (!lineId.StartsWith("line:tts_", StringComparison.Ordinal)) continue;
                        string raw = project.GetLocalization("en").GetLocalizedString(lineId);
                        var substitutions = new string[System.Text.RegularExpressions.Regex.Matches(raw, @"\{\d+\}").Count];
                        for (int i = 0; i < substitutions.Length; i++)
                            substitutions[i] = i == 0 ? "Taylor O\u2019Neil" : (7.5f + i).ToString(System.Globalization.CultureInfo.InvariantCulture);
                        var actual = await provider.GetLocalizedLineAsync(new Yarn.Line(lineId, substitutions), CancellationToken.None);
                        var preview = YarnTtsText.Resolve(project, lineId, substitutions);
                        Require(preview != null && preview.Speaker == (actual.CharacterName ?? string.Empty)
                            && preview.Text == actual.TextWithoutCharacterName.Text.Trim(), "Yarn speech preview mismatch: " + lineId);
                        checkedLines++;
                    }
            }
            Require(checkedLines >= 50, "Not all production speech templates were tested.");
            UnityEngine.Debug.Log("YARN_SPEECH_TEMPLATES_PASS lines=" + checkedLines + " canonicalProviderMatch=true");
        }
        finally { Destroy(root); }
    }

    private static async Task TestBundledAudio()
    {
        string path = Path.Combine(Application.streamingAssetsPath, "TTS/Prebaked/manifest.json");
        Require(File.Exists(path), "No fixed dialogue audio was included in the build.");
        var manifest = JsonUtility.FromJson<BakedManifest>(File.ReadAllText(path));
        Require(manifest.entries.Length > 0, "The bundled audio manifest is empty.");
        KokoroSpeechService.Shutdown();
        int starts = KokoroSpeechService.WorkerStarts;
        var watch = Stopwatch.StartNew();
        foreach (BakedEntry entry in manifest.entries)
        {
            Require(KokoroCacheKey.Compute(entry.text, entry.speakerId, entry.speed) == entry.key, "Bundled cache key mismatch.");
            var result = await KokoroSpeechService.RequestSpeech(entry.text, entry.speakerId, entry.speed, CancellationToken.None, true).Task;
            Require(result.Source == "bundled" && KokoroCacheKey.IsWave(result.Audio), "Bundled speech was not read directly: " + entry.key);
        }
        Require(KokoroSpeechService.WorkerStarts == starts && !KokoroSpeechService.IsReady, "Bundled speech started the model.");
        UnityEngine.Debug.Log("BUNDLED_AUDIO_PASS files=" + manifest.entries.Length + " totalMs=" + watch.ElapsedMilliseconds + " workerStarts=0");
    }

    private static async Task TestDiskCacheBypass()
    {
        KokoroSpeechService.Shutdown();
        int starts = KokoroSpeechService.WorkerStarts;
        var gate = (SemaphoreSlim)typeof(KokoroSpeechService).GetField("Gate", BindingFlags.Static | BindingFlags.NonPublic).GetValue(null);
        await gate.WaitAsync();
        using (var timeout = new CancellationTokenSource(3000))
        {
            try
            {
                // Hold the synthesis gate to prove cached playback cannot wait behind synthesis.
                var voice = KokoroVoiceCatalog.Resolve("Marry");
                var job = KokoroSpeechService.RequestSpeech("Hello Alex. Your score is eighty five percent.", voice.speakerId, voice.speed, timeout.Token, true);
                KokoroSpeechService.SpeechResult result = await job.Task;
                Require(result.Source == "disk", "The existing disk cache missed.");
                Require(KokoroSpeechService.WorkerStarts == starts && !KokoroSpeechService.IsReady, "Cached speech restarted the model.");
                UnityEngine.Debug.Log("DISK_CACHE_BYPASS_PASS totalMs=" + result.TotalMs + " workerStarts=0 synthesisGateHeld=true");
            }
            finally { gate.Release(); }
        }
    }

    private static async Task TestSharedRoomRequests()
    {
        KokoroSpeechService.Shutdown();
        var gate = (SemaphoreSlim)typeof(KokoroSpeechService).GetField("Gate", BindingFlags.Static | BindingFlags.NonPublic).GetValue(null);
        await gate.WaitAsync();
        var roomCancellation = new CancellationTokenSource();
        KokoroSpeechService.SpeechRequest current = null;
        try
        {
            string text = "Room request " + DateTime.UtcNow.Ticks + ".";
            var room = KokoroSpeechService.RequestSpeech(text, 3, 1f, roomCancellation.Token, KokoroSpeechPriority.Room);
            current = KokoroSpeechService.RequestSpeech(text, 3, 1f, CancellationToken.None, true);
            Require(ReferenceEquals(room.Shared, current.Shared), "Room/current requests did not share synthesis.");
            Require(current.Shared.Priority == KokoroSpeechPriority.CurrentLine, "Shared room job was not promoted.");
            roomCancellation.Cancel();
            Require(room.Task.IsCanceled && !current.Task.IsCompleted, "Leaving the room cancelled current speech too.");
            current.Demote();
            Require(current.Shared.Priority == KokoroSpeechPriority.NextLine, "Shared request demotion failed.");
        }
        finally { gate.Release(); roomCancellation.Dispose(); }
        var result = await current.Task;
        Require(KokoroCacheKey.IsWave(result.Audio), "Shared generation produced no audio.");
        UnityEngine.Debug.Log("ROOM_SHARED_REQUEST_PASS: joined, promoted, independent cancellation, completed audio.");
    }

    private async Task TestRoomLifecycle()
    {
        TtsModeSettings.SetOfflineMode(true);
        var scene = UnityEngine.SceneManagement.SceneManager.CreateScene("RoomTtsSmoke");
        var root = new GameObject("Room preloader fixture");
        UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(root, scene);
        var runner = root.AddComponent<Yarn.Unity.DialogueRunner>();
        runner.SetProject(roomTestProject);
        var speech = root.AddComponent<DialogueTtsController>();
        speech.SetTtsEnabled(true);
        var preload = root.AddComponent<RoomTtsPreloader>();
        preload.profile = new RoomTtsPreloadProfile { scene = scene.name, priorityNodes = new[] { "Start_Introduction" } };
        preload.settings = new RoomTtsPreloadSettings { initialDelaySeconds = 60f };
        var warmingField = typeof(RoomTtsPreloader).GetField("warming", Private);
        int cloudRequests = DialogueTtsController.CloudRequestsStarted;
        try
        {
            await WaitUntil(() => preload.PendingCount > 0 && warmingField.GetValue(preload) != null);
            int count = preload.PendingCount;
            await speech.OnDialogueCompleteAsync();
            Require(warmingField.GetValue(preload) != null, "Yarn node completion cancelled room warming.");
            speech.SetTtsEnabled(false);
            await WaitUntil(() => warmingField.GetValue(preload) == null);
            Require(preload.PendingCount == count, "Voice toggle discarded the room plan.");
            preload.settings.initialDelaySeconds = 0f;
            speech.SetTtsEnabled(true);
            await WaitUntil(() => preload.CompletedCount > 0);
            Require(DialogueTtsController.CloudRequestsStarted == cloudRequests, "Room warming sent a cloud request.");
            var unload = UnityEngine.SceneManagement.SceneManager.UnloadSceneAsync(scene);
            await WaitUntil(() => unload.isDone);
            Require(preload == null, "Room preloader survived scene unload.");
            UnityEngine.Debug.Log("ROOM_LIFECYCLE_PASS: nonblocking plan, survives node completion, voice pause/resume, cached audio, scene cleanup, no cloud.");
        }
        finally
        {
            if (scene.isLoaded)
            {
                var unload = UnityEngine.SceneManagement.SceneManager.UnloadSceneAsync(scene);
                await WaitUntil(() => unload.isDone);
            }
        }
    }

    private async Task TestRoomPlayerNamePreload()
    {
        Require(Application.companyName == "OfflineTtsValidation", "Name preload test must use isolated test data.");
        var config = RoomTtsPreloadSettings.Load();
        var profile = Array.Find(config.rooms, room => room.scene == "RoomMechantronics");
        Require(profile != null && profile.playerNameLineIds.Length == 2, "Room name templates are not configured.");
        var project = Array.Find(speechTemplateProjects,
            item => Array.IndexOf(item.NodeNames, "Room_Mechatronics_Open") >= 0);
        Require(project != null, "Name preload production Yarn project is missing.");
        TtsModeSettings.SetOfflineMode(true);
        var scene = UnityEngine.SceneManagement.SceneManager.CreateScene("NamePreloadSmoke");
        var root = new GameObject("Room name preload fixture");
        UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(root, scene);
        var runner = root.AddComponent<Yarn.Unity.DialogueRunner>();
        runner.SetProject(project);
        string variable = DialoguePlayerNameVariableBinder.PlayerDisplayNameVariable;
        runner.VariableStorage.SetValue(variable, string.Empty);
        var speech = root.AddComponent<DialogueTtsController>();
        speech.ttsEndpoint = "http://127.0.0.1:9/no-cloud";
        speech.SetTtsEnabled(true);
        var preload = root.AddComponent<RoomTtsPreloader>();
        preload.profile = profile;
        preload.settings = new RoomTtsPreloadSettings { initialDelaySeconds = 3600f };
        int cloudStart = DialogueTtsController.CloudRequestsStarted;
        string name = "Taylor O'Neil";
        Func<bool> allReady = () => Array.TrueForAll(profile.playerNameLineIds,
            id => HasCachedSpeech(speech, YarnTtsText.Resolve(project, id, name)));
        try
        {
            await Task.Delay(600);
            Require((int)typeof(RoomTtsPreloader).GetField("namePreloadIndex", Private).GetValue(preload) == 0,
                "Name preloading ran before the name was available.");
            speech.maxPreloadQueueSize = 0;
            runner.VariableStorage.SetValue(variable, name);
            await Task.Delay(600);
            Require((int)typeof(RoomTtsPreloader).GetField("namePreloadIndex", Private).GetValue(preload) == 0,
                "A rejected name request was marked as preloaded.");
            speech.maxPreloadQueueSize = 32;
            await WaitUntil(allReady);
            Require(!runner.IsDialogueRunning && !speech.voiceAudioSource.isPlaying,
                "Background name preloading advanced dialogue or played audio.");
            Require(DialogueTtsController.CloudRequestsStarted == cloudStart, "Offline name preloading contacted the cloud.");

            speech.SetTtsEnabled(false);
            name = "Jordan Smith";
            runner.VariableStorage.SetValue(variable, name);
            await Task.Delay(600);
            Require(!allReady(), "Voice-off generated the changed name.");
            speech.SetTtsEnabled(true);
            await WaitUntil(allReady);
            Require(DialogueTtsController.CloudRequestsStarted == cloudStart, "Changed offline name contacted the cloud.");
            UnityEngine.Debug.Log("ROOM_NAME_PRELOAD_PASS offline: bound Yarn name, idle generation, queue retry, name change, voice toggle, no cloud.");

            var line = YarnTtsText.Resolve(project, profile.playerNameLineIds[0], name);
            var voice = RoomTtsPreloadPlan.VoiceFor(line.Speaker);
            var audio = await KokoroSpeechService.RequestSpeech(line.Text, voice.speakerId, voice.speed,
                CancellationToken.None, false).Task;
            using (var fixture = new LocalCloudFixture(audio.Audio))
            {
                speech.ttsEndpoint = fixture.Url;
                TtsModeSettings.SetOfflineMode(false);
                Require(await TtsModeSettings.TrySelectCloudAsync(fixture.Url), "Room preload cloud selection failed.");
                await WaitUntil(allReady);
                Require(fixture.Requests == 2, "Cloud mode did not prepare both named greetings.");
                await speech.OnDialogueCompleteAsync();
                await Task.Delay(600);
                Require(fixture.Requests == 2, "Repeated room polling bypassed the name cache.");
                speech.preloadPossibleNextLines = false;
                name = "Taylor O'Neil";
                runner.VariableStorage.SetValue(variable, name);
                await Task.Delay(600);
                Require(fixture.Requests == 2 && !allReady(), "Disabled preloading requested a changed name.");
                speech.preloadPossibleNextLines = true;
                await WaitUntil(allReady);
                Require(fixture.Requests == 4, "Cloud name change was not prepared.");
                speech.enabled = false;
                name = "Jordan Smith";
                runner.VariableStorage.SetValue(variable, name);
                await Task.Delay(600);
                speech.enabled = true;
                await WaitUntil(allReady);
                Require(fixture.Requests == 4, "Controller re-enable did not reuse cached name audio.");
                TtsModeSettings.SetOfflineMode(true);
                await WaitUntil(allReady);
                Require(fixture.Requests == 4, "Switching offline sent another cloud name request.");
            }
            var unload = UnityEngine.SceneManagement.SceneManager.UnloadSceneAsync(scene);
            await WaitUntil(() => unload.isDone);
            Require(preload == null && speech == null, "Name preloading survived scene unload.");
            UnityEngine.Debug.Log("ROOM_NAME_PRELOAD_PASS cloud fixture: both greetings, deduplication, name change, preloading toggle, controller toggle, offline switch, unload.");
        }
        finally
        {
            if (scene.isLoaded)
            {
                var unload = UnityEngine.SceneManagement.SceneManager.UnloadSceneAsync(scene);
                await WaitUntil(() => unload.isDone);
            }
            TtsModeSettings.SetOfflineMode(true);
        }
    }

    private async Task TestAheadOfRoomPreload()
    {
        var service = RoomEntryTtsPreloader.Instance;
        Require(service != null, "Cross-scene room entry preloader was not installed.");
        var originalCatalog = Resources.Load<RoomEntryTtsCatalog>(RoomEntryTtsCatalog.ResourcePath);
        var config = RoomTtsPreloadSettings.Load();
        var profile = Array.Find(config.rooms, room => room.scene == "RoomMechantronics");
        var production = Array.Find(originalCatalog.rooms, room => room.scene == profile.scene);
        Require(production.project != null, "The room entry Yarn reference was not bundled.");
        var oldStrings = new Dictionary<string, string>();
        foreach (string key in new[] { GameBasedLearning.Avatar.PlayerAvatarProfile.SelectedAvatarIdKey,
            GameBasedLearning.Avatar.PlayerAvatarProfile.SelectedAvatarNameKey,
            GameBasedLearning.Avatar.PlayerAvatarProfile.PlayerDisplayNameKey })
            oldStrings[key] = PlayerPrefs.HasKey(key) ? PlayerPrefs.GetString(key) : null;
        bool hadVoice = PlayerPrefs.HasKey(GameAudioSettingsPanel.TtsEnabledKey);
        int oldVoice = PlayerPrefs.GetInt(GameAudioSettingsPanel.TtsEnabledKey);
        var originalScene = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
        var selected = GameBasedLearning.Avatar.PlayerAvatarProfile.Options[0];
        PlayerPrefs.SetString(GameBasedLearning.Avatar.PlayerAvatarProfile.SelectedAvatarIdKey, selected.Id);
        PlayerPrefs.SetString(GameBasedLearning.Avatar.PlayerAvatarProfile.SelectedAvatarNameKey, selected.DisplayName);
        PlayerPrefs.SetString(GameBasedLearning.Avatar.PlayerAvatarProfile.PlayerDisplayNameKey, "Jordan Smith");
        var firstLine = YarnTtsText.Resolve(production.project, profile.playerNameLineIds[0], "Jordan Smith");
        var voice = RoomTtsPreloadPlan.VoiceFor(firstLine.Speaker);
        var audio = await KokoroSpeechService.RequestSpeech(firstLine.Text, voice.speakerId, voice.speed,
            CancellationToken.None, false).Task;
        try
        {
            foreach (string phase in new[] { "offline", "cloud", "cloud-to-offline" })
            {
                var hall = UnityEngine.SceneManagement.SceneManager.CreateScene("EntryPreloadHall_" + phase);
                var room = UnityEngine.SceneManagement.SceneManager.CreateScene(profile.scene);
                var catalog = ScriptableObject.CreateInstance<RoomEntryTtsCatalog>();
                using (var fixture = new LocalCloudFixture(audio.Audio))
                {
                    fixture.DelayResponse = phase != "offline";
                    catalog.sourceScenes = new[] { hall.name };
                    catalog.rooms = new[] { new RoomEntryTtsCatalog.Entry { scene = profile.scene,
                        project = production.project, endpoint = fixture.Url } };
                    try
                    {
                        service.Configure(catalog);
                        PlayerPrefs.SetInt(GameAudioSettingsPanel.TtsEnabledKey, 1);
                        TtsModeSettings.SetOfflineMode(phase == "offline");
                        if (phase != "offline")
                            Require(await TtsModeSettings.TrySelectCloudAsync(fixture.Url), "Ahead-of-room cloud selection failed.");
                        int initialCloud = DialogueTtsController.CloudRequestsStarted;
                        UnityEngine.SceneManagement.SceneManager.SetActiveScene(hall);
                        await WaitUntil(() => service.PreparedRoomCount == 1);
                        if (phase != "offline") await WaitUntil(() => fixture.Requests == 1);
                        if (phase == "cloud-to-offline")
                        {
                            TtsModeSettings.SetOfflineMode(true);
                            await Task.Delay(650);
                        }

                        var root = new GameObject("Cross-scene speech consumer");
                        UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(root, room);
                        var runner = root.AddComponent<Yarn.Unity.DialogueRunner>();
                        runner.SetProject(production.project);
                        runner.VariableStorage.SetValue(DialoguePlayerNameVariableBinder.PlayerDisplayNameVariable, "Jordan Smith");
                        var speech = root.AddComponent<DialogueTtsController>();
                        speech.ttsEndpoint = fixture.Url;
                        speech.SetTtsEnabled(true);
                        object[] dataArgs = { firstLine.Speaker, firstLine.Text, firstLine.LineId, null };
                        Require((bool)typeof(DialogueTtsController).GetMethod("TryCreateTtsLineData", Private).Invoke(speech, dataArgs),
                            "Cross-scene speech data could not be created.");
                        string key = (string)dataArgs[3].GetType().GetField("CacheKey").GetValue(dataArgs[3]);
                        await WaitUntil(() => RoomEntryTtsPreloader.FindPreparedController(key) != null);
                        UnityEngine.SceneManagement.SceneManager.SetActiveScene(room);
                        object pending = typeof(DialogueTtsController).GetMethod("GetOrStartSpeechRequest", Private)
                            .Invoke(speech, new[] { dataArgs[3], "dynamic-priority" });
                        var unloadHall = UnityEngine.SceneManagement.SceneManager.UnloadSceneAsync(hall);
                        await WaitUntil(() => unloadHall.isDone);
                        Require(service.PreparedRoomCount == 1, "Hall unload cancelled ahead-of-room speech.");
                        if (phase == "cloud")
                        {
                            await Task.Delay(300);
                            Require(!(bool)pending.GetType().GetField("IsComplete").GetValue(pending)
                                && pending.GetType().GetField("SharedEntryRequest").GetValue(pending) != null,
                                "Room entry did not join the pending hall request.");
                            fixture.DelayResponse = false;
                        }
                        AudioClip clip = await WaitForClip(pending);
                        Require(clip != null && clip.length > 0 && !speech.voiceAudioSource.isPlaying,
                            $"Ahead-of-room speech invalid: phase={phase}, clip={clip}, samples={clip?.samples}, playing={speech.voiceAudioSource.isPlaying}.");
                        var copiedSamples = new float[clip.samples * clip.channels];
                        Require(clip.GetData(copiedSamples, 0) && Array.Exists(copiedSamples, value => Math.Abs(value) > 0.005f),
                            "Cross-scene audio copy lost its PCM samples.");
                        foreach (string id in profile.playerNameLineIds)
                            Require(DialogueTtsController.PreloadYarnVariables(runner, id,
                                DialoguePlayerNameVariableBinder.PlayerDisplayNameVariable), "Room could not reuse a prepared greeting.");
                        await WaitUntil(() => Array.TrueForAll(profile.playerNameLineIds,
                            id => HasCachedSpeech(speech, YarnTtsText.Resolve(production.project, id, "Jordan Smith"))));
                        int expectedCloud = phase == "offline" ? 0 : phase == "cloud" ? 2 : 1;
                        Require(DialogueTtsController.CloudRequestsStarted - initialCloud == expectedCloud,
                            "Entry transition duplicated cloud requests or leaked a request in offline mode.");
                        PlayerPrefs.SetInt(GameAudioSettingsPanel.TtsEnabledKey, 0);
                        await WaitUntil(() => service.PreparedRoomCount == 0);
                        await Task.Delay(100);
                        Require(clip != null && clip.length > 0 && HasCachedSpeech(speech, firstLine),
                            "Clearing the ahead-of-room cache destroyed the room's audio copy.");
                        UnityEngine.Debug.Log("ROOM_ENTRY_PRELOAD_PASS phase=" + phase
                            + " beforeRoom=true survivesHallUnload=true independentClip=true cloudRequests=" + expectedCloud);
                    }
                    finally
                    {
                        service.Configure(null);
                        UnityEngine.SceneManagement.SceneManager.SetActiveScene(originalScene);
                        if (hall.isLoaded)
                        {
                            var unload = UnityEngine.SceneManagement.SceneManager.UnloadSceneAsync(hall);
                            await WaitUntil(() => unload.isDone);
                        }
                        if (room.isLoaded)
                        {
                            var unload = UnityEngine.SceneManagement.SceneManager.UnloadSceneAsync(room);
                            await WaitUntil(() => unload.isDone);
                        }
                        Destroy(catalog);
                    }
                }
            }
        }
        finally
        {
            foreach (var pair in oldStrings)
                if (pair.Value == null) PlayerPrefs.DeleteKey(pair.Key); else PlayerPrefs.SetString(pair.Key, pair.Value);
            if (hadVoice) PlayerPrefs.SetInt(GameAudioSettingsPanel.TtsEnabledKey, oldVoice);
            else PlayerPrefs.DeleteKey(GameAudioSettingsPanel.TtsEnabledKey);
            TtsModeSettings.SetOfflineMode(true);
            service.Configure(originalCatalog);
        }
    }

    private static bool HasCachedSpeech(DialogueTtsController speech, RoomTtsPreloadPlan.Line line)
    {
        if (line == null) return false;
        object[] args = { line.Speaker, line.Text, line.LineId, null };
        if (!(bool)typeof(DialogueTtsController).GetMethod("TryCreateTtsLineData", Private).Invoke(speech, args)) return false;
        string key = (string)args[3].GetType().GetField("CacheKey").GetValue(args[3]);
        var cache = (Dictionary<string, AudioClip>)typeof(DialogueTtsController).GetField("clipCache", Private).GetValue(speech);
        return cache.TryGetValue(key, out var clip) && clip != null;
    }

    private async Task TestOpeningBuffer()
    {
        Require(Application.companyName == "OfflineTtsValidation", "Entry test must use isolated test data.");
        Require(openingTestProject != null, "Opening buffer test project is missing.");
        TtsModeSettings.SetOfflineMode(true);
        int cloudRequests = DialogueTtsController.CloudRequestsStarted;
        var gate = (SemaphoreSlim)typeof(KokoroSpeechService).GetField("Gate", BindingFlags.Static | BindingFlags.NonPublic).GetValue(null);
        foreach (string phase in new[] { "complete", "timeout", "voice-off", "component-off", "unload" })
        {
            KokoroSpeechService.Shutdown();
            await gate.WaitAsync();
            bool held = true;
            var scene = UnityEngine.SceneManagement.SceneManager.CreateScene("OpeningBuffer_" + phase);
            var root = new GameObject("Opening buffer fixture");
            UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(root, scene);
            var runner = root.AddComponent<Yarn.Unity.DialogueRunner>();
            runner.SetProject(openingTestProject);
            var speech = root.AddComponent<DialogueTtsController>();
            speech.ttsEndpoint = "http://127.0.0.1:9/no-cloud";
            speech.SetTtsEnabled(true);
            var probe = root.AddComponent<OfflineTtsOpeningProbe>();
            runner.DialoguePresenters = new Yarn.Unity.DialoguePresenterBase[] { speech, probe };
            var preload = root.AddComponent<RoomTtsPreloader>();
            preload.profile = new RoomTtsPreloadProfile { scene = scene.name,
                priorityNodes = new[] { "Buffer_Default" }, nodePrefixes = new[] { "Buffer_" } };
            preload.settings = new RoomTtsPreloadSettings { openingLineCount = 5,
                openingTimeoutSeconds = phase == "timeout" ? 0.3f : 60f,
                initialDelaySeconds = phase == "complete" ? 0f : 60f };
            var opening = new List<RoomTtsPreloadPlan.Line>(RoomTtsPreloadPlan.OpeningLines(openingTestProject, "Buffer_Resume", 5));
            Require(opening.Count == 5 && opening[0].Text == "Entry buffer test alpha.", "Opening selected the wrong node or line order.");
            foreach (var line in RoomTtsPreloadPlan.FixedLines(openingTestProject, preload.profile, false))
            {
                string path = TestSpeechCachePath(line.Text);
                if (File.Exists(path)) File.Delete(path);
            }
            try
            {
                if (phase == "complete" || phase == "unload")
                {
                    Task start = StartTestDialogue(runner, "Buffer_Resume");
                    await WaitUntil(() => preload.IsBufferingOpening);
                    Require(!start.IsCompleted && probe.LinesSeen == 0, "Yarn displayed text before the opening was buffered.");
                    if (phase == "unload")
                    {
                        var unload = UnityEngine.SceneManagement.SceneManager.UnloadSceneAsync(scene);
                        await WaitUntil(() => unload.isDone);
                        try { await start; throw new Exception("Pending dialogue resumed after room unload."); }
                        catch (OperationCanceledException) { }
                    }
                    else
                    {
                        await Task.Delay(650);
                        var indicator = (DialogueLoadingIndicator)typeof(DialogueTtsController).GetField("loadingIndicator", Private).GetValue(speech);
                        Require(indicator != null && indicator.canvasGroup.alpha > 0.9f, "Opening loading indicator stayed hidden.");
                        Require(probe.LinesSeen == 0 && preload.OpeningTargetCount == 5, "Opening gate did not hold all five lines.");
                        gate.Release();
                        held = false;
                        await start;
                        await WaitUntil(() => probe.LinesSeen == 1);
                        Require(preload.OpeningReadyCount == 5 && !preload.IsBufferingOpening, "Dialogue started with an incomplete opening.");
                        foreach (var line in opening)
                            Require(File.Exists(TestSpeechCachePath(line.Text)), "Opening audio did not persist.");
                        await WaitUntil(() => File.Exists(TestSpeechCachePath("Background buffer test zeta.")));
                        Require(probe.LinesSeen == 1, "Background warming advanced gameplay.");
                        await runner.Stop();
                        // A later node in this room must not cause another room-entry loading gate.
                        runner.Dialogue.SetNode("Buffer_Resume");
                        await speech.OnDialogueStartedAsync();
                        Require(!preload.IsBufferingOpening, "Room entry buffering repeated at a later node.");
                        await speech.OnDialogueCompleteAsync();
                    }
                }
                else
                {
                    runner.Dialogue.SetNode("Buffer_Resume");
                    Task wait = WaitForTestOpening(speech);
                    await WaitUntil(() => preload.IsBufferingOpening);
                    if (phase == "voice-off") speech.SetTtsEnabled(false);
                    if (phase == "component-off") speech.enabled = false;
                    await WaitUntil(() => wait.IsCompleted);
                    await wait;
                    Require(!preload.IsBufferingOpening && preload.OpeningReadyCount == 0, "Timeout/voice-off did not release the opening wait.");
                    await speech.OnDialogueCompleteAsync();
                }
                UnityEngine.Debug.Log("OPENING_BUFFER_PASS phase=" + phase);
            }
            finally
            {
                if (held) gate.Release();
                if (scene.isLoaded)
                {
                    var unload = UnityEngine.SceneManagement.SceneManager.UnloadSceneAsync(scene);
                    await WaitUntil(() => unload.isDone);
                }
            }
        }
        Require(DialogueTtsController.CloudRequestsStarted == cloudRequests, "Opening buffer used a cloud request.");
    }

    private async Task TestPersonalisedFirstLine()
    {
        Require(Application.companyName == "OfflineTtsValidation", "Personalised line test requires isolated data.");
        TtsModeSettings.SetOfflineMode(true);
        int cloudRequests = DialogueTtsController.CloudRequestsStarted;
        var gate = (SemaphoreSlim)typeof(KokoroSpeechService).GetField("Gate", BindingFlags.Static | BindingFlags.NonPublic).GetValue(null);
        foreach (string phase in new[] { "complete", "timeout", "failure", "voice-off", "stop", "unload", "options-only" })
        {
            KokoroSpeechService.Shutdown();
            await gate.WaitAsync();
            bool held = true;
            var scene = UnityEngine.SceneManagement.SceneManager.CreateScene("PersonalisedEntry_" + phase);
            var root = new GameObject("Personalised entry fixture");
            UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(root, scene);
            var runner = root.AddComponent<Yarn.Unity.DialogueRunner>();
            runner.SetProject(openingTestProject);
            string name = "Taylor O\u2019Neil " + phase;
            string expectedText = phase == "options-only" ? "Hello, " + name + "."
                : "Hello, " + name + ". Your personalised welcome is ready.";
            runner.VariableStorage.SetValue("$entryTestName", name);
            var speech = root.AddComponent<DialogueTtsController>();
            speech.ttsEndpoint = "http://127.0.0.1:9/no-cloud";
            speech.preloadPossibleNextLines = false;
            speech.firstLineSpeechTimeoutSeconds = phase == "timeout" ? 0.3f : 60f;
            speech.SetTtsEnabled(true);
            var probe = root.AddComponent<OfflineTtsOpeningProbe>();
            probe.Speech = speech;
            runner.DialoguePresenters = new Yarn.Unity.DialoguePresenterBase[] { speech, probe };
            var requests = (System.Collections.IDictionary)typeof(DialogueTtsController).GetField("inFlightRequests", Private).GetValue(speech);
            string cachePath = TestSpeechCachePath(expectedText, "Mike");
            if (File.Exists(cachePath)) File.Delete(cachePath);
            try
            {
                if (phase == "complete")
                {
                    speech.preloadPossibleNextLines = true;
                    Require(DialogueTtsController.PreloadYarnVariables(runner, "line:buffer_name", "$entryTestName"), "Yarn variable preload was rejected.");
                    speech.preloadPossibleNextLines = false;
                }
                await runner.StartDialogue(phase == "options-only" ? "Buffer_OptionsFirst" : "Buffer_Name");
                if (phase == "options-only")
                {
                    await WaitUntil(() => probe.OptionsSeen == 1);
                    Require(requests.Count == 0 && probe.LinesSeen == 0, "Option labels waited for or requested first-line speech.");
                    probe.ChosenOption = probe.FirstOption;
                    await WaitUntil(() => requests.Count > 0);
                    Require(probe.LinesSeen == 0, "Selected branch bypassed the actual first-line gate.");
                    gate.Release();
                    held = false;
                    await WaitUntil(() => probe.LinesSeen == 1);
                    await runner.Stop();
                }
                else
                {
                    await WaitUntil(() => requests.Count > 0);
                    Require(probe.LinesSeen == 0, "Personalised first line was displayed before speech was ready.");
                    if (phase == "complete")
                    {
                        await Task.Delay(650);
                        var indicator = (DialogueLoadingIndicator)typeof(DialogueTtsController).GetField("loadingIndicator", Private).GetValue(speech);
                        Require(indicator != null && indicator.canvasGroup.alpha > 0.9f, "Personalised first-line loading indicator stayed hidden.");
                        gate.Release();
                        held = false;
                        await WaitUntil(() => probe.LinesSeen == 1);
                        Require(probe.FirstText == expectedText && probe.SpeechReadyAtFirstLine, "Resolved name or first-line audio was missing.");
                        Require(File.Exists(cachePath), "Personalised audio did not use the resolved-text cache key.");
                        await runner.Stop();
                        await runner.StartDialogue("Buffer_Name");
                        await WaitUntil(() => probe.LinesSeen == 2);
                        Require(requests.Count == 0 && speech.voiceAudioSource.clip != null, "Cached welcome was not reused.");
                        await runner.Stop();
                    }
                    else if (phase == "stop" || phase == "unload")
                    {
                        if (phase == "stop") await runner.Stop();
                        else
                        {
                            var unload = UnityEngine.SceneManagement.SceneManager.UnloadSceneAsync(scene);
                            await WaitUntil(() => unload.isDone);
                        }
                        await Task.Delay(100);
                        Require(probe.LinesSeen == 0, "Stopped personalised line resumed its text presenter.");
                    }
                    else
                    {
                        if (phase == "voice-off") speech.SetTtsEnabled(false);
                        if (phase == "failure") typeof(DialogueTtsController).GetMethod("CancelAllInFlightRequests", Private).Invoke(speech, null);
                        await WaitUntil(() => probe.LinesSeen == 1);
                        Require(!probe.SpeechReadyAtFirstLine && requests.Count == 0, "First-line fallback retried or kept waiting for the same speech.");
                        await runner.Stop();
                    }
                }
                UnityEngine.Debug.Log("PERSONALISED_FIRST_LINE_PASS phase=" + phase);
            }
            finally
            {
                KokoroSpeechService.Shutdown();
                if (held) gate.Release();
                if (scene.isLoaded)
                {
                    var unload = UnityEngine.SceneManagement.SceneManager.UnloadSceneAsync(scene);
                    await WaitUntil(() => unload.isDone);
                }
            }
        }
        Require(DialogueTtsController.CloudRequestsStarted == cloudRequests, "Personalised entry used the cloud.");
    }

    private static void TestInternetStatusPolicy()
    {
        var native = TtsInternetConnectivity.ReadWindowsState();
        Require(native != TtsInternetState.Unknown, "This Windows test machine did not expose internet status.");
        using (var live = new TtsInternetConnectivity(checkGoogle: _ => throw new InvalidOperationException("Known Windows state contacted Google.")))
        {
            live.Refresh(0f, true);
            Require(live.State == native, "Windows status mapping did not match the native query.");
        }
        UnityEngine.Debug.Log("WINDOWS_INTERNET_NATIVE_PASS state=" + native + " adapterEnumeration=false googleRequests=0");

        foreach (int level in new[] { 0, 1, 2, 3, 4, 5, 99 })
        {
            var expected = level == 3 ? TtsInternetState.Online : level == 0 || level == 99
                ? TtsInternetState.Unknown : TtsInternetState.Offline;
            Require(TtsInternetConnectivity.FromWindowsLevel(level) == expected, "Unexpected Windows level mapping: " + level);
        }
        var windows = TtsInternetState.Online;
        int requests = 0;
        CancellationToken probeToken = default;
        TaskCompletionSource<bool> pending = null;
        using var monitor = new TtsInternetConnectivity(() => windows, token =>
        {
            requests++;
            probeToken = token;
            pending = new TaskCompletionSource<bool>();
            return pending.Task;
        });
        monitor.Refresh(0f, true);
        Require(monitor.IsAvailable && requests == 0, "Online Windows state did not suppress Google.");
        windows = TtsInternetState.Unknown;
        monitor.Refresh(1f, true);
        monitor.Refresh(1.1f, true);
        Require(requests == 1 && monitor.IsAvailable, "Unknown state duplicated probes or declared no internet before a result.");
        windows = TtsInternetState.Offline;
        monitor.Refresh(2f, true);
        Require(!monitor.IsAvailable && probeToken.IsCancellationRequested, "Windows offline did not cancel the Google fallback.");
        pending.SetResult(true);
        monitor.Refresh(2.1f, true);
        Require(!monitor.IsAvailable && requests == 1, "Late Google success overrode Windows offline.");
        windows = TtsInternetState.Online;
        monitor.Refresh(3f, true);
        Require(monitor.IsAvailable && requests == 1, "Windows reconnect did not win over fallback.");
        windows = TtsInternetState.Unknown;
        monitor.Refresh(4f, true);
        pending.SetResult(false);
        monitor.Refresh(4.1f, true);
        Require(monitor.IsAvailable, "One Google failure incorrectly forced offline.");
        monitor.Refresh(8f, true);
        Require(requests == 2, "Google polling was not rate limited.");
        monitor.Refresh(10f, true);
        pending.SetResult(false);
        monitor.Refresh(10.1f, true);
        Require(!monitor.IsAvailable, "Two Google failures did not enforce offline.");
        monitor.Refresh(16f, true);
        pending.SetResult(true);
        monitor.Refresh(16.1f, true);
        Require(monitor.IsAvailable, "Google success did not restore internet availability.");
        monitor.Refresh(22f, true);
        monitor.Refresh(22.1f, false);
        Require(probeToken.IsCancellationRequested && monitor.State == TtsInternetState.Unknown,
            "Manual offline did not cancel the probe or clear its stale lock.");
        pending.SetResult(false);
        int before = requests;
        monitor.Refresh(100f, false);
        Require(requests == before, "Manual offline issued a Google request.");
        UnityEngine.Debug.Log("INTERNET_STATUS_POLICY_PASS windowsLevels=7 singleFlight=true rateLimited=true lateResultsIgnored=true twoFailures=true manualOfflineNoProbe=true");
    }

    private static async Task TestInternetProbeTransport()
    {
        foreach (string phase in new[] { "success", "portal", "redirect", "service", "timeout", "cancel", "pre-cancel" })
        {
            using var fixture = new LocalCloudFixture(Array.Empty<byte>());
            using var cancellation = new CancellationTokenSource();
            fixture.HealthStatusCode = phase == "portal" ? 200 : phase == "redirect" ? 302 : phase == "service" ? 503 : 204;
            fixture.HealthBody = phase == "portal" ? "<html>Sign in to Wi-Fi</html>" : string.Empty;
            fixture.DelayHealthResponse = phase == "timeout" || phase == "cancel";
            if (phase == "pre-cancel") cancellation.Cancel();
            var check = TtsInternetConnectivity.CheckGoogleAsync(fixture.Url.Replace("/tts", "/health"), 1, cancellation.Token);
            if (phase == "cancel")
            {
                await WaitUntil(() => fixture.HealthRequests == 1);
                cancellation.Cancel();
            }
            bool success = await check;
            Require(success == (phase == "success") && fixture.Requests == 0
                && fixture.HealthRequests == (phase == "pre-cancel" ? 0 : 1), "Connectivity probe transport failed: " + phase);
            UnityEngine.Debug.Log("INTERNET_PROBE_TRANSPORT_PASS phase=" + phase + " localhostOnly=true");
        }
    }

    private async Task TestWindowsInternetTransitions()
    {
        var originalProbe = TtsModeSettings.NetworkProbe;
        try
        {
            foreach (int offlineLevel in new[] { 1, 2, 4 })
            {
                int level = 3;
                using var monitor = new TtsInternetConnectivity(() => TtsInternetConnectivity.FromWindowsLevel(level),
                    _ => throw new InvalidOperationException("Known Windows state must not probe Google."));
                TtsModeSettings.NetworkProbe = () =>
                {
                    monitor.Refresh(Time.realtimeSinceStartup, !TtsModeSettings.OfflineModePreference);
                    return monitor.IsAvailable;
                };
                TtsModeSettings.SetOfflineMode(false);
                PlayerPrefs.DeleteKey(TtsModeSettings.CloudFailureKey);
                using var fixture = new LocalCloudFixture(Array.Empty<byte>());
                Require(await TtsModeSettings.TrySelectCloudAsync(fixture.Url), "Windows transition seed failed.");
                var controls = Instantiate(Resources.Load<GameObject>("UI/Audio/TtsModeControls")).GetComponent<TtsModeControls>();
                try
                {
                    await Task.Delay(50);
                    level = offlineLevel;
                    // Do not manually notify: the production connection monitor must update settings itself.
                    await WaitUntil(() => controls.offlineToggle.isOn && !controls.offlineToggle.interactable
                        && TtsModeSettings.PreferredBackend == TtsBackend.Kokoro);
                    Require(TtsModeSettings.OfflineMode && !TtsModeSettings.CanUseCloud
                        && controls.backendDropdown.value == 0 && TtsModeSettings.CloudFailure == CloudVoiceFailure.NoConnection,
                        "Windows internet loss did not update UI and runtime together.");
                    Require(!await TtsModeSettings.TrySelectCloudAsync(fixture.Url) && fixture.HealthRequests == 1,
                        "Windows offline allowed a cloud health request.");
                    level = 3;
                    await WaitUntil(() => controls.offlineToggle.interactable && !controls.offlineToggle.isOn);
                    Require(!TtsModeSettings.OfflineMode && TtsModeSettings.PreferredBackend == TtsBackend.Kokoro,
                        "Windows reconnect restored cloud or lost the manual offline preference.");
                    UnityEngine.Debug.Log("WINDOWS_INTERNET_TRANSITION_PASS level=" + offlineLevel + " automaticUi=true actualOffline=true persistsLocal=true");
                }
                finally
                {
                    controls.gameObject.SetActive(false);
                    Destroy(controls.gameObject);
                }
            }
        }
        finally
        {
            TtsModeSettings.SetOfflineMode(true);
            PlayerPrefs.DeleteKey(TtsModeSettings.CloudFailureKey);
            TtsModeSettings.NetworkProbe = originalProbe;
        }
    }

    private async Task TestForcedOfflinePolicy()
    {
        var originalNetworkProbe = TtsModeSettings.NetworkProbe;
        try
        {
            foreach (string phase in new[] { "local", "cloud", "manual-offline" })
            {
                TtsModeSettings.NetworkProbe = () => true;
                PlayerPrefs.DeleteKey(TtsModeSettings.CloudFailureKey);
                bool manualOffline = phase == "manual-offline";
                TtsModeSettings.SetOfflineMode(manualOffline);
                using var fixture = new LocalCloudFixture(Array.Empty<byte>());
                if (phase == "cloud") Require(await TtsModeSettings.TrySelectCloudAsync(fixture.Url), "Forced-offline seed failed.");
                var controls = Instantiate(Resources.Load<GameObject>("UI/Audio/TtsModeControls")).GetComponent<TtsModeControls>();
                controls.CloudEndpointOverride = fixture.Url;
                int healthBefore = fixture.HealthRequests;
                int speechBefore = DialogueTtsController.CloudRequestsStarted;
                int modeChanges = 0;
                Action changed = () => modeChanges++;
                TtsModeSettings.Changed += changed;
                try
                {
                    TtsModeSettings.NetworkProbe = () => false;
                    TtsModeSettings.NotifyConnectionChanged();
                    Require(TtsModeSettings.IsOfflineForced && TtsModeSettings.OfflineMode
                        && controls.offlineToggle.isOn && !controls.offlineToggle.interactable,
                        "No network did not enforce offline policy and checkbox together.");
                    Require(TtsModeSettings.EffectiveBackend == TtsBackend.Kokoro && TtsModeSettings.PreferredBackend == TtsBackend.Kokoro
                        && !TtsModeSettings.CanUseCloud && controls.backendDropdown.value == 0 && !controls.backendDropdown.interactable,
                        "Forced checkbox did not enforce the actual local backend.");
                    controls.offlineToggle.isOn = false;
                    TtsModeSettings.SetOfflineMode(false);
                    Require(controls.offlineToggle.isOn && TtsModeSettings.OfflineMode
                        && TtsModeSettings.OfflineModePreference == manualOffline,
                        "Forced offline was bypassed or overwrote the user's preference.");
                    Require(!await TtsModeSettings.TrySelectCloudAsync(fixture.Url), "Cloud health request was allowed without network.");
                    TtsModeSettings.SetBackend(TtsBackend.Cloud);
                    await Task.Delay(50);
                    controls.gameObject.SetActive(false);
                    controls.gameObject.SetActive(true);
                    Require(controls.offlineToggle.isOn && !controls.offlineToggle.interactable, "Reopened settings lost the network lock.");
                    Require(fixture.Requests == 0 && fixture.HealthRequests == healthBefore
                        && DialogueTtsController.CloudRequestsStarted == speechBefore && modeChanges == 0,
                        "Forced offline sent network traffic or cancelled current fallback waiters.");
                    TtsModeSettings.NetworkProbe = () => true;
                    TtsModeSettings.NotifyConnectionChanged();
                    Require(!TtsModeSettings.IsOfflineForced && controls.offlineToggle.interactable
                        && controls.offlineToggle.isOn == manualOffline && TtsModeSettings.OfflineMode == manualOffline
                        && TtsModeSettings.PreferredBackend == TtsBackend.Kokoro && controls.backendDropdown.value == 0,
                        "Reconnect lost the manual preference or silently selected cloud.");
                    UnityEngine.Debug.Log("FORCED_OFFLINE_PASS phase=" + phase
                        + " checkboxLocked=true runtimeEnforced=true noNetworkRequests=true preservesPreference=true");
                }
                finally
                {
                    TtsModeSettings.Changed -= changed;
                    controls.gameObject.SetActive(false);
                    Destroy(controls.gameObject);
                }
            }
        }
        finally
        {
            TtsModeSettings.SetOfflineMode(true);
            PlayerPrefs.DeleteKey(TtsModeSettings.CloudFailureKey);
            TtsModeSettings.NetworkProbe = originalNetworkProbe;
        }
    }

    private async Task TestCloudSelection()
    {
        var originalNetworkProbe = TtsModeSettings.NetworkProbe;
        try
        {
            foreach (string phase in new[] { "retry", "dropdown", "service", "server-stopped", "invalid-json", "not-ready", "timeout",
                "no-network", "disconnect", "panel-close", "offline-toggle", "manual-local" })
            {
                TtsModeSettings.NetworkProbe = () => true;
                TtsModeSettings.SetOfflineMode(false);
                TtsModeSettings.ReportCloudFailure(CloudVoiceFailure.Service);
                if (phase == "dropdown") PlayerPrefs.DeleteKey(TtsModeSettings.CloudFailureKey);
                using var fixture = new LocalCloudFixture(Array.Empty<byte>());
                fixture.DelayHealthResponse = phase == "retry" || phase == "dropdown" || phase == "timeout"
                    || phase == "disconnect" || phase == "panel-close" || phase == "offline-toggle" || phase == "manual-local";
                fixture.HealthStatusCode = phase == "service" ? 503 : 200;
                fixture.HealthBody = phase == "invalid-json" ? "{invalid" : phase == "not-ready" ? "{\"ok\":false}" : "{\"ok\":true}";
                if (phase == "server-stopped") fixture.Dispose();
                var controls = Instantiate(Resources.Load<GameObject>("UI/Audio/TtsModeControls")).GetComponent<TtsModeControls>();
                controls.CloudEndpointOverride = fixture.Url;
                controls.ConnectionTimeoutSeconds = 1;
                int changes = 0;
                Action changed = () => changes++;
                TtsModeSettings.Changed += changed;
                try
                {
                    if (phase == "no-network") TtsModeSettings.NetworkProbe = () => false;
                    controls.Refresh();
                    if (phase == "dropdown") controls.backendDropdown.value = (int)TtsBackend.Cloud;
                    else controls.retryCloudButton.onClick.Invoke();
                    Require(TtsModeSettings.PreferredBackend == TtsBackend.Kokoro && controls.backendDropdown.value == 0,
                        "Cloud was selected before connection validation: " + phase);
                    if (phase != "no-network")
                    {
                        Require(TtsModeSettings.IsCheckingCloud && !controls.backendDropdown.interactable
                            && !controls.retryCloudButton.interactable && controls.statusLabel.text == "Checking cloud connection...",
                            "Checking state was not reflected in settings.");
                        Require(!await TtsModeSettings.TrySelectCloudAsync(fixture.Url), "Duplicate check was accepted.");
                        if (phase != "server-stopped") await WaitUntil(() => fixture.HealthRequests == 1);
                    }
                    Require(changes == 0, "Pending connection check changed the voice backend.");
                    if (phase == "retry" || phase == "dropdown") fixture.DelayHealthResponse = false;
                    else if (phase == "disconnect") TtsModeSettings.NetworkProbe = () => false;
                    else if (phase == "panel-close") controls.gameObject.SetActive(false);
                    else if (phase == "offline-toggle") controls.offlineToggle.isOn = true;
                    else if (phase == "manual-local") TtsModeSettings.SetBackend(TtsBackend.Kokoro);
                    await WaitUntil(() => !TtsModeSettings.IsCheckingCloud);
                    bool success = phase == "retry" || phase == "dropdown";
                    Require(TtsModeSettings.CanUseCloud == success
                        && PlayerPrefs.GetInt(TtsModeSettings.BackendKey, -1) == (success ? 1 : 0),
                        "Connection result did not match the saved backend: " + phase);
                    if (success)
                    {
                        Require(changes == 1 && !PlayerPrefs.HasKey(TtsModeSettings.CloudFailureKey)
                            && controls.backendDropdown.value == 1 && controls.backendDropdown.interactable,
                            "Valid health response did not commit and refresh cloud exactly once.");
                    }
                    else
                    {
                        if (phase == "timeout") Require(TtsModeSettings.CloudFailure == CloudVoiceFailure.Timeout, "Health timeout reason missing.");
                        if (phase == "disconnect" || phase == "no-network")
                            Require(TtsModeSettings.CloudFailure == CloudVoiceFailure.NoConnection, "Network failure reason missing.");
                        if (phase != "panel-close" && phase != "offline-toggle" && phase != "manual-local")
                            AssertFailureClassification(controls, phase == "disconnect" || phase == "no-network", phase == "timeout", phase);
                        fixture.DelayHealthResponse = false;
                        TtsModeSettings.NetworkProbe = () => true;
                        TtsModeSettings.NotifyConnectionChanged();
                        await Task.Delay(150);
                        controls.gameObject.SetActive(true);
                        controls.Refresh();
                        Require(TtsModeSettings.PreferredBackend == TtsBackend.Kokoro && controls.backendDropdown.value == 0,
                            "Late response, reconnect or reopening settings restored cloud.");
                        if (phase != "offline-toggle" && phase != "manual-local")
                            Require(changes == 0, "Failed or cancelled check interrupted local dialogue.");
                    }
                    Require(fixture.Requests == 0 && fixture.HealthRequests == (phase == "no-network" || phase == "server-stopped" ? 0 : 1),
                        "Connection validation generated speech or duplicated requests.");
                    TtsModeSettings.SetOfflineMode(true);
                    TtsModeSettings.SetOfflineMode(false);
                    Require(TtsModeSettings.PreferredBackend == TtsBackend.Kokoro, "Offline toggle restored cloud without a new check.");
                    UnityEngine.Debug.Log("CLOUD_SELECTION_PASS phase=" + phase
                        + " persistLocal=true checkedCommit=true noSynthesis=true networkAndServiceSeparated=true");
                }
                finally
                {
                    TtsModeSettings.Changed -= changed;
                    controls.gameObject.SetActive(false);
                    Destroy(controls.gameObject);
                }
            }
        }
        finally
        {
            TtsModeSettings.SetOfflineMode(true);
            PlayerPrefs.DeleteKey(TtsModeSettings.CloudFailureKey);
            TtsModeSettings.NetworkProbe = originalNetworkProbe;
        }
    }

    private async Task TestCloudRetryTolerance()
    {
        foreach (long code in new long[] { 408, 425, 500, 502, 503, 504 })
            Require(TtsCloudRetryPolicy.TryGetDelay(code, false, null, 1, out _), "Transient status was not retryable.");
        foreach (long code in new long[] { 400, 401, 403, 404, 429, 501 })
            Require(!TtsCloudRetryPolicy.TryGetDelay(code, false, null, 1, out _), "Permanent/quota status was retried.");
        Require(!TtsCloudRetryPolicy.TryGetDelay(503, false, null, 3, out _)
            && !TtsCloudRetryPolicy.TryGetDelay(429, false, "60", 1, out _)
            && !TtsCloudRetryPolicy.TryGetDelay(503, false, "NaN", 1, out _)
            && TtsCloudRetryPolicy.TryGetDelay(429, false, "2", 1, out float after) && after >= 2f,
            "Retry attempt budget or Retry-After was ignored.");
        var originalProbe = TtsModeSettings.NetworkProbe;
        var line = YarnTtsText.Resolve(openingTestProject, "line:buffer_alpha");
        var voice = RoomTtsPreloadPlan.VoiceFor(line.Speaker);
        byte[] wav = (await KokoroSpeechService.RequestSpeech(line.Text, voice.speakerId, voice.speed,
            CancellationToken.None, true).Task).Audio;
        try
        {
            foreach (string phase in new[] { "recover-502", "recover-503-twice", "recover-timeout", "recover-rate-limit",
                "quota", "retry-after-long", "auth", "preload-fails", "promotion", "cancel-backoff", "disconnect-backoff", "local-backoff" })
            {
                TtsModeSettings.NetworkProbe = () => true;
                TtsModeSettings.SetOfflineMode(false);
                using var fixture = new LocalCloudFixture(wav);
                fixture.SpeechStatusCodes = phase == "recover-502" ? new[] { 502, 200 }
                    : phase == "recover-503-twice" ? new[] { 503, 503, 200 }
                    : phase == "recover-rate-limit" ? new[] { 429, 200 }
                    : phase == "recover-timeout" ? new[] { 200 }
                    : phase == "auth" ? new[] { 401 }
                    : phase == "quota" || phase == "retry-after-long" ? new[] { 429 } : new[] { 503 };
                fixture.RetryAfter = phase == "recover-rate-limit" ? "1" : phase == "retry-after-long" ? "60" : null;
                fixture.FirstSpeechDelayMs = phase == "recover-timeout" ? 1400 : 0;
                Require(await TtsModeSettings.TrySelectCloudAsync(fixture.Url), "Retry test cloud selection failed.");
                var root = new GameObject("Cloud retry validation");
                var speech = root.AddComponent<DialogueTtsController>();
                var controls = Instantiate(Resources.Load<GameObject>("UI/Audio/TtsModeControls")).GetComponent<TtsModeControls>();
                try
                {
                    speech.PreloadOnly = true;
                    speech.ttsEndpoint = fixture.Url;
                    speech.requestTimeoutSeconds = 1;
                    speech.SetTtsEnabled(true);
                    object[] args = { line.Speaker, line.Text, line.LineId, null };
                    typeof(DialogueTtsController).GetMethod("TryCreateTtsLineData", Private).Invoke(speech, args);
                    var start = typeof(DialogueTtsController).GetMethod("GetOrStartSpeechRequest", Private);
                    bool preload = phase == "preload-fails" || phase == "promotion";
                    object pending = start.Invoke(speech, new[] { args[3], preload ? "yarn-preload" : "runtime" });
                    bool immediate = phase == "quota" || phase == "retry-after-long" || phase == "auth";
                    if (!immediate)
                    {
                        await WaitUntil(() => (float)pending.GetType().GetField("CloudRetryDelay").GetValue(pending) >= 0f);
                        Require(TtsModeSettings.CanUseCloud && TtsModeSettings.CloudFailure == CloudVoiceFailure.None
                            && controls.backendDropdown.value == 1, "A single transient failure disabled cloud.");
                        if (phase == "promotion")
                            Require(ReferenceEquals(pending, start.Invoke(speech, new[] { args[3], "runtime" })), "Promotion duplicated the retry request.");
                        else if (phase == "cancel-backoff") speech.SetTtsEnabled(false);
                        else if (phase == "local-backoff") TtsModeSettings.SetOfflineMode(true);
                        else if (phase == "disconnect-backoff")
                        {
                            TtsModeSettings.NetworkProbe = () => false;
                            TtsModeSettings.NotifyConnectionChanged();
                        }
                    }
                    AudioClip clip = await WaitForClip(pending);
                    await Task.Delay(50);
                    bool recovered = phase.StartsWith("recover-", StringComparison.Ordinal);
                    bool cancelled = phase == "cancel-backoff" || phase == "local-backoff";
                    bool expectCloud = recovered || phase == "preload-fails" || phase == "cancel-backoff";
                    Require(TtsModeSettings.CanUseCloud == expectCloud && (clip != null) == (!cancelled && phase != "preload-fails"),
                        "Retry completion used the wrong backend/audio: " + phase);
                    int attempts = phase == "recover-503-twice" || phase == "preload-fails" || phase == "promotion" ? 3 : recovered ? 2 : 1;
                    Require(fixture.Requests == attempts, "Retry duplicated or leaked requests: " + phase);
                    if (recovered)
                    {
                        var cache = (Dictionary<string, AudioClip>)typeof(DialogueTtsController).GetField("clipCache", Private).GetValue(speech);
                        Require(new List<string>(cache.Keys).TrueForAll(key => key.StartsWith("cloud|", StringComparison.Ordinal)),
                            "Successful retry stored local fallback audio.");
                    }
                    if (phase == "preload-fails")
                    {
                        fixture.SpeechStatusCodes = new[] { 200 };
                        object runtime = start.Invoke(speech, new[] { args[3], "runtime" });
                        Require(!ReferenceEquals(pending, runtime) && await WaitForClip(runtime) != null
                            && TtsModeSettings.CanUseCloud && fixture.Requests == 4,
                            "Failed speculative preload poisoned the subsequent spoken line.");
                    }
                    UnityEngine.Debug.Log("CLOUD_RETRY_PASS phase=" + phase + " bounded=true noEarlyGlobalFallback=true");
                }
                finally
                {
                    speech.SetTtsEnabled(false);
                    controls.gameObject.SetActive(false);
                    Destroy(controls.gameObject);
                    Destroy(root);
                }
            }
        }
        finally
        {
            TtsModeSettings.SetOfflineMode(true);
            PlayerPrefs.DeleteKey(TtsModeSettings.CloudFailureKey);
            TtsModeSettings.NetworkProbe = originalProbe;
        }
    }

    private async Task TestCloudFallback()
    {
        var originalNetworkProbe = TtsModeSettings.NetworkProbe;
        bool hadVoice = PlayerPrefs.HasKey(GameAudioSettingsPanel.TtsEnabledKey);
        int oldVoice = PlayerPrefs.GetInt(GameAudioSettingsPanel.TtsEnabledKey);
        var line = YarnTtsText.Resolve(openingTestProject, "line:buffer_alpha");
        var voice = RoomTtsPreloadPlan.VoiceFor(line.Speaker);
        byte[] wav = (await KokoroSpeechService.RequestSpeech(line.Text, voice.speakerId, voice.speed,
            CancellationToken.None, true).Task).Audio;
        try
        {
            foreach (string phase in new[] { "service", "server-stopped", "rate-limit", "invalid-audio", "invalid-json", "timeout",
                "first-line-timeout", "disconnect", "no-network", "voice-off" })
            {
                TtsModeSettings.NetworkProbe = () => true;
                TtsModeSettings.SetOfflineMode(false);
                PlayerPrefs.SetInt(GameAudioSettingsPanel.TtsEnabledKey, 1);
                var scene = UnityEngine.SceneManagement.SceneManager.CreateScene("CloudFallback_" + phase);
                using (var fixture = new LocalCloudFixture(wav))
                {
                    fixture.StatusCode = phase == "service" ? 503 : phase == "rate-limit" ? 429 : 200;
                    fixture.ResponseBody = phase == "invalid-audio" ? Encoding.ASCII.GetBytes("not audio")
                        : phase == "invalid-json" ? Encoding.ASCII.GetBytes("{invalid") : null;
                    fixture.ContentType = phase == "invalid-json" ? "application/json" : "audio/wav";
                    fixture.DelayResponse = phase == "timeout" || phase == "first-line-timeout"
                        || phase == "disconnect" || phase == "voice-off";
                    Require(await TtsModeSettings.TrySelectCloudAsync(fixture.Url), "Fallback test cloud selection failed.");
                    if (phase == "server-stopped") fixture.Dispose();
                    try
                    {
                        var root = new GameObject("Cloud fallback dialogue");
                        UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(root, scene);
                        var typing = root.AddComponent<DialogueTypingSfx>();
                        typing.audioSource = root.AddComponent<AudioSource>();
                        typing.audioSource.playOnAwake = false;
                        typing.audioSource.Stop();
                        typing.typingClip = WavUtility.ToAudioClip(wav, "legacy_typing_test");
                        typing.fallbackOnly = false;
                        typing.SetFallbackTypingActive(true);
                        typing.PlayFallbackCue();
                        Require(!typing.fallbackTypingActive && !typing.audioSource.isPlaying,
                            $"Legacy keyboard fallback still played: active={typing.fallbackTypingActive}, playing={typing.audioSource.isPlaying}.");
                        var runner = root.AddComponent<Yarn.Unity.DialogueRunner>();
                        runner.SetProject(openingTestProject);
                        var speech = root.AddComponent<DialogueTtsController>();
                        speech.ttsEndpoint = fixture.Url;
                        speech.preloadPossibleNextLines = false;
                        speech.requestTimeoutSeconds = phase == "timeout" ? 1 : 15;
                        speech.firstLineSpeechTimeoutSeconds = phase == "first-line-timeout" ? 0.4f : 60f;
                        speech.SetTtsEnabled(true);
                        var probe = root.AddComponent<OfflineTtsOpeningProbe>();
                        probe.Speech = speech;
                        runner.DialoguePresenters = new Yarn.Unity.DialoguePresenterBase[] { speech, probe };
                        var controls = Instantiate(Resources.Load<GameObject>("UI/Audio/TtsModeControls")).GetComponent<TtsModeControls>();
                        controls.CloudEndpointOverride = fixture.Url;
                        UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(controls.gameObject, scene);
                        Require(controls.retryCloudButton != null, "Retry cloud control was not bundled.");
                        int initialCloud = DialogueTtsController.CloudRequestsStarted;
                        if (phase == "no-network")
                        {
                            TtsModeSettings.NetworkProbe = () => false;
                            TtsModeSettings.NotifyConnectionChanged();
                        }
                        await runner.StartDialogue("Buffer_Resume");
                        if (phase == "disconnect" || phase == "voice-off")
                        {
                            await WaitUntil(() => fixture.Requests == 1);
                            if (phase == "disconnect")
                            {
                                TtsModeSettings.NetworkProbe = () => false;
                                TtsModeSettings.NotifyConnectionChanged();
                            }
                            else speech.SetTtsEnabled(false);
                        }
                        await WaitUntil(() => probe.LinesSeen == 1);
                        controls.Refresh();
                        if (phase == "voice-off")
                        {
                            Require(!probe.SpeechReadyAtFirstLine && TtsModeSettings.CloudFailure == CloudVoiceFailure.None,
                                "User cancellation was treated as a cloud fault.");
                        }
                        else
                        {
                            Require(probe.SpeechReadyAtFirstLine && probe.FirstText == line.Text,
                                "Fallback did not prepare the same Yarn line before displaying it: " + phase);
                            Require(TtsModeSettings.EffectiveBackend == TtsBackend.Kokoro && !controls.backendDropdown.interactable,
                                "Unavailable cloud was still selectable: " + phase);
                            Require(TtsModeSettings.PreferredBackend == TtsBackend.Kokoro
                                && PlayerPrefs.GetInt(TtsModeSettings.BackendKey, -1) == (int)TtsBackend.Kokoro
                                && PlayerPrefs.GetInt(TtsModeSettings.CloudFailureKey, 0) != 0,
                                "Fault did not persist the local selection and recovery state.");
                            Require(controls.statusLabel.text == TtsModeSettings.AvailabilityMessage
                                && controls.retryCloudButton.gameObject.activeSelf, "Fallback reason or retry action missing.");
                            var notice = FindFirstObjectByType<TtsAvailabilityNotice>();
                            Require(notice != null && notice.canvasGroup.alpha > 0 && !notice.canvasGroup.blocksRaycasts,
                                "Nonblocking fallback notification was not visible.");
                            Require(HasCachedSpeech(speech, line), "Local result was not cached under the local provider key.");
                            var cache = (Dictionary<string, AudioClip>)typeof(DialogueTtsController).GetField("clipCache", Private).GetValue(speech);
                            Require(!new List<string>(cache.Keys).Exists(key => key.StartsWith("cloud|", StringComparison.Ordinal)),
                                "Offline fallback polluted the cloud cache.");
                            int expectedAttempts = phase == "no-network" ? 0
                                : phase == "service" || phase == "server-stopped" || phase == "timeout" ? TtsCloudRetryPolicy.MaxAttempts : 1;
                            Require(DialogueTtsController.CloudRequestsStarted - initialCloud == expectedAttempts,
                                "Fallback duplicated or leaked cloud traffic.");
                            if (phase == "timeout" || phase == "first-line-timeout")
                                Require(TtsModeSettings.CloudFailure == CloudVoiceFailure.Timeout, "Timeout reason was lost.");
                            AssertFailureClassification(controls, phase == "disconnect" || phase == "no-network",
                                phase == "timeout" || phase == "first-line-timeout", phase);
                            TtsModeSettings.NetworkProbe = () => true;
                            TtsModeSettings.NotifyConnectionChanged();
                            Require(TtsModeSettings.EffectiveBackend == TtsBackend.Kokoro, "Network return silently switched back to cloud.");
                            fixture.DelayResponse = false;
                            fixture.StatusCode = 200;
                            fixture.ResponseBody = null;
                            fixture.ContentType = "audio/wav";
                            await runner.Stop();
                            using var restarted = phase == "server-stopped" ? new LocalCloudFixture(wav) : null;
                            if (restarted != null) speech.ttsEndpoint = controls.CloudEndpointOverride = restarted.Url;
                            controls.Refresh();
                            controls.retryCloudButton.onClick.Invoke();
                            Require(TtsModeSettings.IsCheckingCloud && TtsModeSettings.PreferredBackend == TtsBackend.Kokoro,
                                "Retry selected cloud before validating the connection.");
                            await WaitUntil(() => !TtsModeSettings.IsCheckingCloud);
                            Require(TtsModeSettings.CanUseCloud && controls.backendDropdown.interactable, "Explicit retry did not unlock cloud.");
                            int beforeRetry = DialogueTtsController.CloudRequestsStarted;
                            object[] args = { line.Speaker, line.Text, line.LineId, null };
                            typeof(DialogueTtsController).GetMethod("TryCreateTtsLineData", Private).Invoke(speech, args);
                            object retry = typeof(DialogueTtsController).GetMethod("GetOrStartSpeechRequest", Private)
                                .Invoke(speech, new[] { args[3], "runtime" });
                            Require(await WaitForClip(retry) != null && DialogueTtsController.CloudRequestsStarted == beforeRetry + 1,
                                "Cloud retry reused the local voice instead of requesting cloud audio.");
                        }
                        Require(!typing.audioSource.isPlaying, "Cloud fallback produced keyboard audio.");
                        if (runner.IsDialogueRunning) await runner.Stop();
                        Destroy(typing.typingClip);
                        UnityEngine.Debug.Log("CLOUD_FALLBACK_PASS phase=" + phase
                            + " sameLine=true localCacheSeparated=true keyboardSilent=true networkAndServiceSeparated=true");
                    }
                    finally
                    {
                        var unload = UnityEngine.SceneManagement.SceneManager.UnloadSceneAsync(scene);
                        await WaitUntil(() => unload.isDone);
                    }
                }
            }
        }
        finally
        {
            TtsModeSettings.NetworkProbe = () => true;
            TtsModeSettings.SetOfflineMode(true);
            TtsModeSettings.NetworkProbe = originalNetworkProbe;
            if (hadVoice) PlayerPrefs.SetInt(GameAudioSettingsPanel.TtsEnabledKey, oldVoice);
            else PlayerPrefs.DeleteKey(GameAudioSettingsPanel.TtsEnabledKey);
        }
    }

    private static void AssertFailureClassification(TtsModeControls controls, bool noNetwork, bool timedOut, string phase)
    {
        var expected = noNetwork ? CloudVoiceFailure.NoConnection : timedOut ? CloudVoiceFailure.Timeout : CloudVoiceFailure.Service;
        // A stopped listener can be rejected immediately or hit the client's connection timeout.
        bool expectedFailure = TtsModeSettings.CloudFailure == expected
            || (phase == "server-stopped" && TtsModeSettings.CloudFailure == CloudVoiceFailure.Timeout);
        Require(expectedFailure && TtsModeSettings.NetworkAvailable == !noNetwork
            && TtsModeSettings.IsOfflineForced == noNetwork && TtsModeSettings.OfflineMode == noNetwork
            && !TtsModeSettings.OfflineModePreference, "Network and server failures were conflated: " + phase);
        Require(controls.offlineToggle.isOn == noNetwork && controls.offlineToggle.interactable == !noNetwork
            && controls.retryCloudButton.interactable == !noNetwork, "Server failure incorrectly forced or locked Offline mode: " + phase);
        Require(controls.statusLabel.text == TtsModeSettings.AvailabilityMessage
            && controls.statusLabel.text.StartsWith("No connection.", StringComparison.Ordinal) == noNetwork,
            "Server failure displayed a no-network message: " + phase);
    }

    private static string TestSpeechCachePath(string text, string speaker = "")
    {
        var voice = KokoroVoiceCatalog.Resolve(speaker);
        return Path.Combine(Application.persistentDataPath, "TTS/Kokoro-v1", KokoroCacheKey.Compute(text, voice.speakerId, voice.speed) + ".wav");
    }

    private static async Task StartTestDialogue(Yarn.Unity.DialogueRunner runner, string node) => await runner.StartDialogue(node);
    private static async Task WaitForTestOpening(DialogueTtsController speech) => await speech.OnDialogueStartedAsync();

    private static async Task TestPriorityQueue()
    {
        var queue = new KokoroSynthesisQueue<int>();
        var started = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
        var release = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
        var order = new List<int>();
        var active = queue.Enqueue(async () => { started.SetResult(true); await release.Task; order.Add(1); return 1; }, false, CancellationToken.None);
        await started.Task;
        var room = queue.Enqueue(() => { order.Add(6); return Task.FromResult(6); }, KokoroSpeechPriority.Room, CancellationToken.None);
        var background = queue.Enqueue(() => { order.Add(2); return Task.FromResult(2); }, false, CancellationToken.None);
        var promoted = queue.Enqueue(() => { order.Add(3); return Task.FromResult(3); }, false, CancellationToken.None);
        var foreground = queue.Enqueue(() => { order.Add(4); return Task.FromResult(4); }, true, CancellationToken.None);
        using (var cancellation = new CancellationTokenSource())
        {
            var skipped = queue.Enqueue(() => { order.Add(5); return Task.FromResult(5); }, true, cancellation.Token);
            cancellation.Cancel();
            promoted.Promote();
            release.SetResult(true);
            await Task.WhenAll(active.Task, background.Task, promoted.Task, foreground.Task, room.Task);
            Require(skipped.Task.IsCanceled, "Cancelled preload was not skipped.");
            Require(string.Join(",", order) == "1,3,4,2,6", "Priority queue execution order was wrong.");
        }
        UnityEngine.Debug.Log("PRIORITY_QUEUE_PASS: active job finishes, promoted/current lines precede pending preload, cancelled job skipped.");
    }

    private object MakeLine(string speaker, string text)
    {
        object[] args = { speaker, text, "smoke", null };
        Require((bool)typeof(DialogueTtsController).GetMethod("TryCreateTtsLineData", Private).Invoke(controller, args), "Could not resolve the line.");
        return args[3];
    }
    private object StartRequest(object line) => typeof(DialogueTtsController).GetMethod("GetOrStartSpeechRequest", Private)
        .Invoke(controller, new[] { line, "smoke" });
    private static async Task<AudioClip> WaitForClip(object request)
    {
        FieldInfo complete = request.GetType().GetField("IsComplete");
        await WaitUntil(() => (bool)complete.GetValue(request));
        return (AudioClip)request.GetType().GetField("Clip").GetValue(request);
    }
    private static async Task WaitUntil(Func<bool> predicate)
    {
        var timer = Stopwatch.StartNew();
        while (!predicate())
        {
            if (timer.ElapsedMilliseconds > 110000) throw new TimeoutException("Speech test timed out.");
            await Task.Delay(20);
        }
    }
    private static void Require(bool value, string message) { if (!value) throw new InvalidOperationException(message); }

    private sealed class LocalCloudFixture : IDisposable
    {
        private readonly TcpListener listener = new TcpListener(IPAddress.Loopback, 0);
        private readonly CancellationTokenSource cancellation = new CancellationTokenSource();
        private readonly byte[] wav;
        public volatile int Requests;
        public volatile int HealthRequests;
        public volatile bool DelayHealthResponse;
        public volatile int HealthStatusCode = 200;
        public string HealthBody = "{\"ok\":true}";
        public volatile bool DelayResponse;
        public volatile int StatusCode = 200;
        public int[] SpeechStatusCodes;
        public int FirstSpeechDelayMs;
        public string RetryAfter;
        public byte[] ResponseBody;
        public string ContentType = "audio/wav";
        public string Url { get; }
        public LocalCloudFixture(byte[] audio)
        {
            wav = audio;
            listener.Start();
            Url = "http://127.0.0.1:" + ((IPEndPoint)listener.LocalEndpoint).Port + "/tts";
            _ = Serve();
        }
        private async Task Serve()
        {
            try
            {
                while (!cancellation.IsCancellationRequested)
                {
                    using (TcpClient client = await listener.AcceptTcpClientAsync())
                    using (NetworkStream stream = client.GetStream())
                    {
                        byte[] buffer = new byte[8192];
                        int received = await stream.ReadAsync(buffer, 0, buffer.Length);
                        if (received == 0) continue;
                        bool health = Encoding.ASCII.GetString(buffer, 0, received).StartsWith("GET /health ", StringComparison.Ordinal);
                        if (health) Interlocked.Increment(ref HealthRequests);
                        else Interlocked.Increment(ref Requests);
                        int speechNumber = Requests;
                        if (!health && speechNumber == 1 && FirstSpeechDelayMs > 0) await Task.Delay(FirstSpeechDelayMs);
                        while ((health ? DelayHealthResponse : DelayResponse) && !cancellation.IsCancellationRequested) await Task.Delay(20);
                        if (cancellation.IsCancellationRequested) break;
                        byte[] body = health ? Encoding.UTF8.GetBytes(HealthBody) : ResponseBody ?? wav;
                        int status = health ? HealthStatusCode : SpeechStatusCodes == null ? StatusCode
                            : SpeechStatusCodes[Math.Min(speechNumber - 1, SpeechStatusCodes.Length - 1)];
                        byte[] header = Encoding.ASCII.GetBytes("HTTP/1.1 " + status
                            + " Fixture\r\nContent-Type: " + (health ? "application/json" : ContentType)
                            + (!health && RetryAfter != null ? "\r\nRetry-After: " + RetryAfter : string.Empty)
                            + "\r\nContent-Length: " + body.Length + "\r\nConnection: close\r\n\r\n");
                        try
                        {
                            await stream.WriteAsync(header, 0, header.Length);
                            await stream.WriteAsync(body, 0, body.Length);
                        }
                        catch (IOException) { } // A cancelled cloud request may close before the delayed response.
                    }
                }
            }
            catch (Exception) when (cancellation.IsCancellationRequested) { }
        }
        public void Dispose() { cancellation.Cancel(); listener.Stop(); }
    }
}

public sealed class OfflineTtsOpeningProbe : Yarn.Unity.DialoguePresenterBase
{
    public int LinesSeen;
    public int OptionsSeen;
    public string FirstText;
    public DialogueTtsController Speech;
    public bool SpeechReadyAtFirstLine;
    public Yarn.Unity.DialogueOption FirstOption;
    public Yarn.Unity.DialogueOption ChosenOption;
    public override async Yarn.Unity.YarnTask RunLineAsync(Yarn.Unity.LocalizedLine line, Yarn.Unity.LineCancellationToken token)
    {
        if (LinesSeen == 0)
        {
            FirstText = line.TextWithoutCharacterName.Text;
            SpeechReadyAtFirstLine = Speech != null && Speech.voiceAudioSource.clip != null;
        }
        LinesSeen++;
        while (!token.IsNextContentRequested) await Yarn.Unity.YarnTask.Yield();
    }
    public override async Yarn.Unity.YarnTask<Yarn.Unity.DialogueOption> RunOptionsAsync(
        Yarn.Unity.DialogueOption[] options, Yarn.Unity.LineCancellationToken token)
    {
        OptionsSeen++;
        FirstOption = options[0];
        while (!token.IsNextContentRequested && ChosenOption == null) await Yarn.Unity.YarnTask.Yield();
        return ChosenOption;
    }
    public override Yarn.Unity.YarnTask OnDialogueStartedAsync() => Yarn.Unity.YarnTask.CompletedTask;
    public override Yarn.Unity.YarnTask OnDialogueCompleteAsync() => Yarn.Unity.YarnTask.CompletedTask;
}
