using System;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEditor.Recorder;
using UnityEditor.Recorder.Encoder;
using UnityEditor.Recorder.Input;
using UnityEngine;
using UnityEngine.SceneManagement;

// Coplay entry points. State lives in Unity's RecorderWindow and SessionState,
// so recompiling this external helper between calls does not lose the recording.
public static class PresentationRecorderControl
{
    const string Key = "NovaTech.PresentationRecording.";
    const BindingFlags Flags = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance;

    public static string Execute() { return Status(); }
    public static string StartTest() { return Start("00_capture_test", 15); }
    public static string Start10Seconds() { return Start("clip_10s", 10); }
    public static string Start15Seconds() { return Start("clip_15s", 15); }
    public static string StartPlanned() {
        string root=Path.GetFullPath(Path.Combine(Application.dataPath,"..","output","recordings","presentation-20261026"));
        string[] request=File.ReadAllLines(Path.Combine(root,"capture-request.txt"));
        string result=Start(request[0].Trim(),int.Parse(request[1].Trim()));
        File.AppendAllText(Path.Combine(root,"captures.tsv"),request[0].Trim()+"\t"+SessionState.GetString(Key+"output","")+"\t"+request[1].Trim()+"\n");
        return result;
    }

    static string Start(string label, int seconds)
    {
        if (EditorApplication.isCompiling || EditorApplication.isUpdating)
            throw new InvalidOperationException("Wait for Unity compilation/import to finish.");
        var existing = Resources.FindObjectsOfTypeAll<RecorderWindow>().FirstOrDefault();
        if (existing != null && existing.IsRecording())
            throw new InvalidOperationException("A Unity recording is already active.");
        if (SessionState.GetBool(Key + "pendingRestore", false)) Restore();

        PlayModeWindow.GetRenderingResolution(out uint width, out uint height);
        SessionState.SetInt(Key + "width", (int)width);
        SessionState.SetInt(Key + "height", (int)height);
        var view = GameView();
        var sizeProperty = view == null ? null : view.GetType().GetProperty("selectedSizeIndex", Flags);
        SessionState.SetInt(Key + "sizeIndex", sizeProperty == null ? -1 : (int)sizeProperty.GetValue(view));
        SessionState.SetBool(Key + "background", Application.runInBackground);
        SessionState.SetInt(Key + "targetFps", Application.targetFrameRate);
        SessionState.SetFloat(Key + "captureDelta", Time.captureDeltaTime);
        SessionState.SetBool(Key + "wasPlaying", EditorApplication.isPlaying);

        var directory = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "output", "recordings", "unity-recorder"));
        Directory.CreateDirectory(directory);
        var basename = Path.Combine(directory, label + "_" + DateTime.UtcNow.ToString("yyyyMMdd_HHmmss_fff"));
        SessionState.SetString(Key + "output", basename + ".mp4");
        SessionState.SetString(Key + "scene", SceneManager.GetActiveScene().path);

        var movie = ScriptableObject.CreateInstance<MovieRecorderSettings>();
        movie.name = "NovaTech Game View - MP4 with game audio";
        movie.Enabled = true;
        movie.EncoderSettings = new CoreEncoderSettings {
            EncodingQuality = CoreEncoderSettings.VideoEncodingQuality.High,
            Codec = CoreEncoderSettings.OutputCodec.MP4
        };
        movie.CaptureAlpha = false;
        movie.CaptureAudio = true;
        movie.ImageInputSettings = new GameViewInputSettings { OutputWidth = 1920, OutputHeight = 1080 };
        movie.OutputFile = basename;

        var settings = ScriptableObject.CreateInstance<RecorderControllerSettings>();
        settings.AddRecorderSettings(movie);
        settings.FrameRate = 30;
        settings.FrameRatePlayback = FrameRatePlayback.Constant;
        settings.CapFrameRate = true;
        // Keep the scene alive until the encoder finishes its final GPU readback.
        // Status exits a Play Mode session that this helper started itself.
        settings.ExitPlayMode = false;
        settings.SetRecordModeToFrameInterval(0, seconds * 30 - 1);
        var window = existing != null ? existing : EditorWindow.GetWindow<RecorderWindow>();
        window.SetRecorderControllerSettings(settings);
        window.Show();
        SessionState.SetBool(Key + "pendingRestore", true);
        try { window.StartRecording(); }
        catch { Restore(); throw; }
        return Status();
    }

    public static string Stop()
    {
        var window = Resources.FindObjectsOfTypeAll<RecorderWindow>().FirstOrDefault();
        if (window != null && window.IsRecording()) window.StopRecording();
        return Status();
    }

    public static string Status()
    {
        var window = Resources.FindObjectsOfTypeAll<RecorderWindow>().FirstOrDefault();
        bool recording = window != null && window.IsRecording();
        bool transitioning = EditorApplication.isPlayingOrWillChangePlaymode != EditorApplication.isPlaying;
        if (!recording && !transitioning && SessionState.GetBool(Key + "pendingRestore", false)) {
            if (EditorApplication.isPlaying && !SessionState.GetBool(Key + "wasPlaying", false))
                EditorApplication.isPlaying = false;
            else Restore();
        }
        string path = SessionState.GetString(Key + "output", "");
        return JsonUtility.ToJson(new CaptureStatus {
            recording = recording,
            playMode = EditorApplication.isPlaying,
            output = path,
            bytes = File.Exists(path) ? new FileInfo(path).Length : 0,
            scene = SceneManager.GetActiveScene().path,
            sceneDirty = SceneManager.GetActiveScene().isDirty,
            pendingRestore = SessionState.GetBool(Key + "pendingRestore", false)
        }, true);
    }

    static EditorWindow GameView()
    {
        var type = typeof(EditorWindow).Assembly.GetType("UnityEditor.GameView");
        return type == null ? null : Resources.FindObjectsOfTypeAll(type).OfType<EditorWindow>().FirstOrDefault();
    }

    static void Restore()
    {
        Application.runInBackground = SessionState.GetBool(Key + "background", false);
        Application.targetFrameRate = SessionState.GetInt(Key + "targetFps", -1);
        Time.captureDeltaTime = SessionState.GetFloat(Key + "captureDelta", 0);
        int index = SessionState.GetInt(Key + "sizeIndex", -1);
        var view = GameView();
        var property = view == null ? null : view.GetType().GetProperty("selectedSizeIndex", Flags);
        int width = SessionState.GetInt(Key + "width", 0);
        int height = SessionState.GetInt(Key + "height", 0);
        // Recorder can overwrite an existing custom Recording Resolution entry.
        // Restore its dimensions before selecting the original aspect/size entry.
        if (width > 0 && height > 0)
            PlayModeWindow.SetCustomRenderingResolution((uint)width, (uint)height, "Recording Resolution");
        if (index >= 0 && property != null && property.CanWrite) property.SetValue(view, index);
        if (view != null) view.Repaint();
        SessionState.SetBool(Key + "pendingRestore", false);
    }

    [Serializable]
    class CaptureStatus
    {
        public bool recording;
        public bool playMode;
        public string output;
        public long bytes;
        public string scene;
        public bool sceneDirty;
        public bool pendingRestore;
    }
}
