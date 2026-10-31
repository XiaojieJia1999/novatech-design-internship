using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Threading.Tasks;
using Unity.Collections;
using UnityEditor;
using UnityEditor.Media;
using UnityEngine;

// Run externally through Coplay execute_script; keep outside Assets to avoid
// importing scripts or changing the project. All graphics are temporary objects.
public static class PresentationComposition
{
    const string Key = "NovaTech.PresentationComposition.";
    const int Width = 1920, Height = 1080, Fps = 30, SampleRate = 48000, Channels = 2;
    const int ValuesPerFrame = SampleRate * Channels / Fps;
    static string DefaultManifest => Path.GetFullPath(Path.Combine(Application.dataPath, "..", "output", "recordings", "presentation-20261026", "manifest.json"));

    public static string Execute() { return Start(); }
    public static string Start() { return StartFromManifest(DefaultManifest); }
    public static string StartTrial() { return StartFromManifest(Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Tools", "PresentationRecording", "Composition", "trial-manifest.json"))); }
    public static string StartFromManifest(string manifestPath)
    {
        if (SessionState.GetBool(Key + "running", false)) return Status();
        manifestPath = Path.GetFullPath(manifestPath);
        if (!File.Exists(manifestPath)) throw new FileNotFoundException("Composition manifest is missing", manifestPath);
        var manifest = (Manifest)ReadJson(File.ReadAllText(manifestPath), typeof(Manifest));
        if (manifest == null || manifest.clips == null || manifest.clips.Length == 0) throw new InvalidOperationException("Manifest contains no clips.");
        var run = new Run(manifestPath, manifest);
        run.Begin();
        return Status();
    }

    public static string Status()
    {
        string path = SessionState.GetString(Key + "report", "");
        return File.Exists(path) ? File.ReadAllText(path) : "No composition has started.";
    }

    public static string Stop()
    {
        SessionState.SetBool(Key + "stop", true);
        return "Stop requested. The active update will close the partial video safely.";
    }

    static object ReadJson(string json, Type type)
    {
        return SimpleJson.ConvertTo(new SimpleJson(json).Parse(), type);
    }
    static string WriteJson(object value)
    {
        return SimpleJson.Serialize(value);
    }

    // Coplay's external assembly does not share Unity's JsonUtility type registry.
    // This small strict JSON reader/writer uses only standard-library primitives.
    sealed class SimpleJson
    {
        readonly string text;
        int position;
        public SimpleJson(string text) { this.text = text; }
        void White() { while (position < text.Length && char.IsWhiteSpace(text[position])) position++; }
        char Take() { if (position >= text.Length) throw new FormatException("Unexpected JSON end."); return text[position++]; }
        void Expect(char expected) { White(); if (Take() != expected) throw new FormatException("Expected JSON '" + expected + "' near " + position); }
        public object Parse() { var value = Value(0); White(); if (position != text.Length) throw new FormatException("Trailing JSON content."); return value; }
        object Value(int depth)
        {
            if (depth > 64) throw new FormatException("JSON nesting too deep.");
            White(); if (position >= text.Length) throw new FormatException("Missing JSON value.");
            char c = text[position];
            if (c == '"') return String();
            if (c == '{') {
                position++; var map = new Dictionary<string, object>(); White();
                if (position < text.Length && text[position] == '}') { position++; return map; }
                while (true) { White(); string key = String(); Expect(':'); map.Add(key, Value(depth + 1)); White(); c = Take(); if (c == '}') return map; if (c != ',') throw new FormatException("Expected JSON object comma."); }
            }
            if (c == '[') {
                position++; var list = new List<object>(); White();
                if (position < text.Length && text[position] == ']') { position++; return list; }
                while (true) { list.Add(Value(depth + 1)); White(); c = Take(); if (c == ']') return list; if (c != ',') throw new FormatException("Expected JSON array comma."); }
            }
            int start = position;
            while (position < text.Length && !char.IsWhiteSpace(text[position]) && text[position] != ',' && text[position] != ']' && text[position] != '}') position++;
            string token = text.Substring(start, position - start);
            if (token == "null") return null;
            if (token == "true") return true;
            if (token == "false") return false;
            double number;
            if (double.TryParse(token, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out number)) return number;
            throw new FormatException("Invalid JSON value: " + token);
        }
        string String()
        {
            Expect('"'); var result = new System.Text.StringBuilder();
            while (true) {
                char c = Take(); if (c == '"') return result.ToString();
                if (c < 32) throw new FormatException("Control character in JSON string.");
                if (c != '\\') { result.Append(c); continue; }
                c = Take();
                switch (c) {
                    case '"': case '\\': case '/': result.Append(c); break;
                    case 'b': result.Append('\b'); break;
                    case 'f': result.Append('\f'); break;
                    case 'n': result.Append('\n'); break;
                    case 'r': result.Append('\r'); break;
                    case 't': result.Append('\t'); break;
                    case 'u':
                        if (position + 4 > text.Length) throw new FormatException("Incomplete JSON Unicode escape.");
                        result.Append((char)int.Parse(text.Substring(position, 4), System.Globalization.NumberStyles.HexNumber, System.Globalization.CultureInfo.InvariantCulture)); position += 4; break;
                    default: throw new FormatException("Invalid JSON escape.");
                }
            }
        }
        public static object ConvertTo(object value, Type type)
        {
            if (value == null) return null;
            if (type.IsArray) {
                var list = value as List<object>; if (list == null) throw new FormatException("Expected JSON array for " + type.Name);
                var result = Array.CreateInstance(type.GetElementType(), list.Count);
                for (int i = 0; i < list.Count; i++) result.SetValue(ConvertTo(list[i], type.GetElementType()), i);
                return result;
            }
            var map = value as Dictionary<string, object>;
            if (map != null) {
                var result = Activator.CreateInstance(type);
                foreach (var field in type.GetFields(BindingFlags.Public | BindingFlags.Instance)) {
                    object fieldValue;
                    if (map.TryGetValue(field.Name, out fieldValue)) field.SetValue(result, ConvertTo(fieldValue, field.FieldType));
                }
                return result;
            }
            return Convert.ChangeType(value, type, System.Globalization.CultureInfo.InvariantCulture);
        }
        public static string Serialize(object value) { var result = new System.Text.StringBuilder(); Write(result, value); return result.ToString(); }
        static void Quote(System.Text.StringBuilder result, string value)
        {
            result.Append('"');
            foreach (char c in value) {
                switch (c) {
                    case '"': result.Append("\\\""); break;
                    case '\\': result.Append("\\\\"); break;
                    case '\n': result.Append("\\n"); break;
                    case '\r': result.Append("\\r"); break;
                    case '\t': result.Append("\\t"); break;
                    default: if (c < 32) result.Append("\\u").Append(((int)c).ToString("x4")); else result.Append(c); break;
                }
            }
            result.Append('"');
        }
        static void Write(System.Text.StringBuilder result, object value)
        {
            if (value == null) { result.Append("null"); return; }
            if (value is string) { Quote(result, (string)value); return; }
            if (value is bool) { result.Append((bool)value ? "true" : "false"); return; }
            if (value.GetType().IsPrimitive || value is decimal) { result.Append(Convert.ToString(value, System.Globalization.CultureInfo.InvariantCulture)); return; }
            var values = value as System.Collections.IEnumerable;
            bool comma = false;
            if (values != null) {
                result.Append('[');
                foreach (var item in values) { if (comma) result.Append(','); Write(result, item); comma = true; }
                result.Append(']'); return;
            }
            result.Append('{');
            foreach (var field in value.GetType().GetFields(BindingFlags.Public | BindingFlags.Instance)) {
                if (comma) result.Append(','); Quote(result, field.Name); result.Append(':'); Write(result, field.GetValue(value)); comma = true;
            }
            result.Append('}');
        }
    }

    [Serializable] public class Manifest
    {
        public string output;
        public Clip[] clips;
        public int framesPerUpdate = 8;
        public int targetBitRate = 10000000;
        public int cpuWorkers = 8;
        public bool verifyOutput = true;
        public bool writeSubtitles = true;
        public double playbackSpeed = 1;
        public float sourceAudioGain = 1f;
        public float sourceAudioFadeSeconds = 0f;
        public string backgroundMusicPath;
        public float backgroundMusicGain = .14f;
        public float backgroundMusicDuckGain = .22f;
        public float backgroundMusicDuckThreshold = .004f;
        public float backgroundMusicFadeSeconds = 2f;
    }

    [Serializable] public class Clip
    {
        public string id, path, title, sgda, description, category, captionPath;
        public int trimStartFrame;
        public int trimEndFrame;
        public int sourceFrameCount;
        public float musicGain = 1f;
    }

    [Serializable] public class ClipResult
    {
        public string id, path, title, sgda, description, preview, previewMiddle, previewLast;
        public int decodedFrames, keptFrames, firstOutputFrame, trimStartFrame, trimEndFrame;
        public int audioPrepassDecodedFrames, videoPassDecodedFrames;
        public long decodedAudioValues, writtenAudioValues, silencePaddingValues, preparedAudioValues;
        public int outputFrameCount;
        public double firstFramePixelDifference, sourceLumaStdDev, composedGameplayLumaStdDev;
        public float musicGain, sourceAudioPeak, adjustedSourceAudioPeak, addedMusicPeak, mixedAudioPeak;
        public float originalBoundaryJumpPeak, adjustedBoundaryJumpPeak, mixedBoundaryJumpPeak;
        public float adjustedFirstSamplePeak, adjustedLastSamplePeak;
        public double sourceAudioRms, adjustedSourceAudioRms, addedMusicRms, mixedAudioRms;
    }

    [Serializable] public class Report
    {
        public string status, phase, manifest, output, partialOutput, startedUtc, updatedUtc, finishedUtc, error;
        public string layout = "1920x1080; header 1920x108 at top; uncropped 1728x972 gameplay at x96,y108; 30fps; stereo 48000Hz";
        public string renderer = "CPU bilinear resize; reusable buffers; no per-frame GPU texture uploads";
        public int totalClips, currentClip, outputFrames, expectedFrames, verifiedFrames, verifiedWidth, verifiedHeight;
        public int targetBitRate;
        public long audioValuesWritten, verifiedAudioValues, bytes;
        public float verifiedAudioPeak;
        public double verifiedAudioRms, durationSeconds, elapsedSeconds;
        public bool verificationPassed;
        public double playbackSpeed;
        public float sourceAudioGain, sourceAudioFadeSeconds;
        public string sourceAudioProcessing;
        public string backgroundMusicPath;
        public float backgroundMusicGain, backgroundMusicDuckGain;
        public long backgroundMusicValuesMixed, musicLimitedValues;
        public float addedMusicPeak, mixedAudioPeak;
        public float originalBoundaryJumpPeak, adjustedBoundaryJumpPeak, mixedBoundaryJumpPeak;
        public double addedMusicRms;
        public string[] warnings;
        public ClipResult[] clips;
    }

    // BEGIN PURE PCM TIME STRETCH
    // Kept free of Unity APIs so timing, pitch, channel coherence and silence
    // can be verified outside the editor with the same production algorithm.
    public static class PitchPreservingAudio
    {
        const int Stereo = 2, Window = 1920, Hop = 960, Search = 480;

        public static float[] Compress(float[] input, double speed, int outputValues)
        {
            if (input == null || input.Length % Stereo != 0 || outputValues < 0 || outputValues % Stereo != 0 || speed < 1 || speed > 2 || double.IsNaN(speed))
                throw new ArgumentException("Expected stereo PCM, 1..2 speed, and an even output sample count.");
            int inputFrames = input.Length / Stereo, outputFrames = outputValues / Stereo;
            var output = new float[checked(outputValues + Window * Stereo)];
            if (inputFrames == 0 || outputFrames == 0) return new float[outputValues];
            if (speed == 1) {
                Array.Copy(input, output, Math.Min(input.Length, outputValues));
                Array.Resize(ref output, outputValues); return output;
            }
            var blend = new double[Hop];
            for (int i = 0; i < Hop; i++) blend[i] = .5 - .5 * Math.Cos(Math.PI * i / (Hop - 1));
            Array.Copy(input, output, Math.Min(input.Length, Window * Stereo));
            for (int position = Hop; position < outputFrames; position += Hop) {
                int nominal = Math.Min(Math.Max(0, inputFrames - Hop), (int)Math.Round(position * speed));
                int lower = Math.Max(0, nominal - Search), upper = Math.Min(Math.Max(0, inputFrames - Hop), nominal + Search);
                // Correlating both channels avoids cancellation of stereo
                // material. The same offset is then used for both channels.
                double referencePower = 0;
                for (int i = 0; i < Hop; i += 4) {
                    int offset = (position + i) * Stereo;
                    referencePower += (double)output[offset] * output[offset] + (double)output[offset + 1] * output[offset + 1];
                }
                int best = nominal;
                if (referencePower > 1e-10 && upper > lower) {
                    double bestScore = -2;
                    for (int candidate = lower; candidate <= upper; candidate += 4) {
                        double score = Similarity(input, output, position, candidate, referencePower, nominal);
                        if (score > bestScore) { best = candidate; bestScore = score; }
                    }
                    int fineLow = Math.Max(lower, best - 3), fineHigh = Math.Min(upper, best + 3);
                    for (int candidate = fineLow; candidate <= fineHigh; candidate++) {
                        double score = Similarity(input, output, position, candidate, referencePower, nominal);
                        if (score > bestScore) { best = candidate; bestScore = score; }
                    }
                }
                for (int i = 0; i < Window; i++) {
                    int from = (best + i) * Stereo, to = (position + i) * Stereo;
                    for (int channel = 0; channel < Stereo; channel++) {
                        float value = from + channel < input.Length ? input[from + channel] : 0;
                        output[to + channel] = i < Hop ? (float)(output[to + channel] * (1 - blend[i]) + value * blend[i]) : value;
                    }
                }
            }
            Array.Resize(ref output, outputValues);
            return output;
        }

        static double Similarity(float[] input, float[] output, int position, int candidate, double referencePower, int nominal)
        {
            double cross = 0, candidatePower = 0;
            for (int i = 0; i < Hop; i += 4) {
                int from = (candidate + i) * Stereo, to = (position + i) * Stereo;
                for (int channel = 0; channel < Stereo; channel++) {
                    double value = from + channel < input.Length ? input[from + channel] : 0;
                    cross += value * output[to + channel]; candidatePower += value * value;
                }
            }
            // A tiny offset preference makes equally correlated periodic or
            // quiet regions deterministic without accumulating timing drift.
            return cross / Math.Sqrt(referencePower * candidatePower + 1e-30) - .00005 * Math.Abs(candidate - nominal) / Search;
        }
    }
    // END PURE PCM TIME STRETCH

    sealed class Run
    {
        readonly Manifest manifest;
        readonly string baseDirectory, reportPath;
        readonly Type decoderType;
        readonly MethodInfo getFrame, getSamples;
        readonly Report report;
        readonly List<ClipResult> results = new List<ClipResult>();
        readonly List<string> warnings = new List<string>();
        readonly List<float> audio = new List<float>(1600000);
        readonly float[] previousSourceSample = new float[Channels], previousAdjustedSample = new float[Channels], previousMixedSample = new float[Channels];
        readonly DateTime started = DateTime.UtcNow;
        object decoder;
        object[] frameArgs, audioArgs;
        MediaEncoder encoder;
        Texture2D source, composed, caption;
        Color32[] sourceCpu, outputCpu;
        int[] sampleX0, sampleX1, weightX, rowY0, rowY1, weightY;
        ParallelOptions parallelOptions;
        int cpuWorkers;
        NativeArray<float> audioBuffer;
        ClipResult current;
        int clipIndex = -1, sourceFrame;
        long clipAudioWritten;
        bool disposed, verifying, preparingAudio;
        double nextReportTime, audioSquares;
        float[] musicSamples, preparedAudio;
        double musicEnvelopePower, musicDuck = 1, musicClipGain;
        double clipSourceSquares, clipAdjustedSourceSquares, clipMusicSquares, clipMixedSquares, allMusicSquares;

        public Run(string manifestPath, Manifest manifest)
        {
            this.manifest = manifest;
            baseDirectory = Path.GetDirectoryName(manifestPath);
            reportPath = Path.Combine(baseDirectory, "composition-report.json");
            string output = Resolve(string.IsNullOrEmpty(manifest.output) ? "NovaTech_SGDA_Presentation.mp4" : manifest.output);
            if (!output.EndsWith(".mp4", StringComparison.OrdinalIgnoreCase)) throw new InvalidOperationException("Output must be an MP4 file.");
            if (File.Exists(output) || File.Exists(Path.ChangeExtension(output, ".partial.mp4"))) throw new IOException("Output or partial output already exists: " + output);
            decoderType = typeof(MediaEncoder).Assembly.GetType("UnityEditorInternal.Media.MediaDecoder", true);
            getFrame = decoderType.GetMethod("GetNextFrame");
            getSamples = decoderType.GetMethod("GetNextSamples");
            report = new Report {
                status = "running", phase = "preparing", manifest = manifestPath, output = output,
                partialOutput = Path.ChangeExtension(output, ".partial.mp4"), totalClips = manifest.clips.Length,
                startedUtc = started.ToString("o"), targetBitRate = manifest.targetBitRate,
                playbackSpeed = manifest.playbackSpeed, sourceAudioGain = manifest.sourceAudioGain,
                sourceAudioFadeSeconds = manifest.sourceAudioFadeSeconds,
                sourceAudioProcessing = manifest.playbackSpeed == 1 ? "original PCM with optional gain and clip-edge fades" : "pitch-preserving stereo WSOLA; 40 ms windows, 20 ms overlap, +/-10 ms alignment"
            };
            if (manifest.targetBitRate < 1000000 || manifest.targetBitRate > 50000000) throw new InvalidOperationException("targetBitRate must be between 1 and 50 Mbps, in bits per second.");
            if (double.IsNaN(manifest.playbackSpeed) || double.IsInfinity(manifest.playbackSpeed) || manifest.playbackSpeed < 1 || manifest.playbackSpeed > 2)
                throw new InvalidOperationException("playbackSpeed must be between 1 and 2.");
            if (manifest.sourceAudioGain < 0 || manifest.sourceAudioGain > 1 || manifest.sourceAudioFadeSeconds < 0 || manifest.sourceAudioFadeSeconds > .5f)
                throw new InvalidOperationException("sourceAudioGain must be 0..1 and sourceAudioFadeSeconds must be 0..0.5.");
            int expected = 0;
            bool allKnown = true;
            foreach (var clip in manifest.clips) {
                if (clip == null || string.IsNullOrWhiteSpace(clip.path) || string.IsNullOrWhiteSpace(clip.captionPath)) throw new InvalidOperationException("Every clip needs path and captionPath. Run prepare_captions.py first.");
                clip.path = Resolve(clip.path); clip.captionPath = Resolve(clip.captionPath);
                if (!File.Exists(clip.path)) throw new FileNotFoundException("Source clip is missing", clip.path);
                if (!File.Exists(clip.captionPath)) throw new FileNotFoundException("Caption is missing", clip.captionPath);
                if (clip.trimStartFrame < 0 || (clip.trimEndFrame != 0 && clip.trimEndFrame <= clip.trimStartFrame)) throw new InvalidOperationException("Invalid frame range for " + clip.id);
                int end = clip.trimEndFrame > 0 ? clip.trimEndFrame : clip.sourceFrameCount;
                if (end > clip.trimStartFrame) expected += OutputFrames(end - clip.trimStartFrame); else allKnown = false;
            }
            report.expectedFrames = allKnown ? expected : 0;
            if (!allKnown && (manifest.playbackSpeed != 1 || manifest.sourceAudioFadeSeconds > 0)) throw new InvalidOperationException("Speed changes and clip-edge fades require known clip frame ranges.");
            if (!string.IsNullOrWhiteSpace(manifest.backgroundMusicPath)) {
                if (!allKnown) throw new InvalidOperationException("Music fade-out requires known clip frame ranges.");
                if (manifest.backgroundMusicGain < 0 || manifest.backgroundMusicGain > 1 || manifest.backgroundMusicDuckGain < 0 || manifest.backgroundMusicDuckGain > 1 || manifest.backgroundMusicDuckThreshold <= 0 || manifest.backgroundMusicFadeSeconds < 0)
                    throw new InvalidOperationException("Invalid background music gain, ducking, or fade setting.");
                foreach (var clip in manifest.clips) if (clip.musicGain < 0 || clip.musicGain > 1) throw new InvalidOperationException("Clip musicGain must be between 0 and 1.");
                manifest.backgroundMusicPath = Resolve(manifest.backgroundMusicPath);
                musicSamples = ReadMusicWave(manifest.backgroundMusicPath);
                report.backgroundMusicPath = manifest.backgroundMusicPath;
                report.backgroundMusicGain = manifest.backgroundMusicGain;
                report.backgroundMusicDuckGain = manifest.backgroundMusicDuckGain;
            }
        }

        string Resolve(string path) { return Path.GetFullPath(Path.IsPathRooted(path) ? path : Path.Combine(baseDirectory, path)); }
        int OutputFrames(int sourceFrames) { return (int)Math.Ceiling(sourceFrames / manifest.playbackSpeed); }

        public void Begin()
        {
            try {
                Directory.CreateDirectory(Path.GetDirectoryName(report.output));
                Directory.CreateDirectory(Path.Combine(baseDirectory, "previews"));
                SessionState.SetString(Key + "manifest", report.manifest);
                SessionState.SetString(Key + "report", reportPath);
                SessionState.SetBool(Key + "stop", false);
                SessionState.SetBool(Key + "running", true);
                source = new Texture2D(Width, Height, TextureFormat.RGBA32, false) { hideFlags = HideFlags.HideAndDontSave, filterMode = FilterMode.Bilinear };
                composed = new Texture2D(Width, Height, TextureFormat.RGBA32, false) { hideFlags = HideFlags.HideAndDontSave };
                InitializeCpuComposition();
                audioBuffer = new NativeArray<float>(96000, Allocator.Persistent);
                frameArgs = new object[] {source, default(MediaTime)};
                audioArgs = new object[] {(ushort)0, audioBuffer};
                encoder = new MediaEncoder(report.partialOutput,
                    new VideoTrackEncoderAttributes(new H264EncoderAttributes {gopSize = 60, numConsecutiveBFrames = 2, profile = VideoEncodingProfile.H264High}) {
                        width = Width, height = Height, frameRate = new MediaRational(Fps), includeAlpha = false,
                        bitRateMode = VideoBitrateMode.High, targetBitRate = (uint)manifest.targetBitRate
                    },
                    new AudioTrackAttributes {channelCount = Channels, sampleRate = new MediaRational(SampleRate), language = "en"});
                OpenNextClip();
                EditorApplication.update += Tick;
                AssemblyReloadEvents.beforeAssemblyReload += BeforeReload;
                WriteReport();
            } catch (Exception ex) { Fail(ex); throw; }
        }

        void OpenNextClip()
        {
            clipIndex++;
            if (clipIndex >= manifest.clips.Length) { CompleteEncoding(); return; }
            var clip = manifest.clips[clipIndex];
            decoder = Activator.CreateInstance(decoderType, new object[] {clip.path});
            caption = new Texture2D(2, 2, TextureFormat.RGB24, false) { hideFlags = HideFlags.HideAndDontSave, filterMode = FilterMode.Bilinear };
            if (!caption.LoadImage(File.ReadAllBytes(clip.captionPath)) || caption.width != Width || caption.height != 108) throw new InvalidOperationException("Caption must be 1920x108: " + clip.captionPath);
            var captionPixels = caption.GetPixels32();
            for (int row = 0; row < 108; row++) Array.Copy(captionPixels, row * Width, outputCpu, (972 + row) * Width, Width);
            current = new ClipResult { id = clip.id, path = clip.path, title = clip.title, sgda = clip.sgda, description = clip.description,
                firstOutputFrame = report.outputFrames, trimStartFrame = clip.trimStartFrame, trimEndFrame = clip.trimEndFrame, musicGain = musicSamples == null ? 0 : clip.musicGain,
                outputFrameCount = OutputFrames(Math.Max(0, (clip.trimEndFrame > 0 ? clip.trimEndFrame : clip.sourceFrameCount) - clip.trimStartFrame)) };
            results.Add(current);
            sourceFrame = 0; clipAudioWritten = 0; audio.Clear();
            preparedAudio = null; preparingAudio = manifest.playbackSpeed != 1;
            clipSourceSquares = clipAdjustedSourceSquares = clipMusicSquares = clipMixedSquares = 0;
            report.currentClip = clipIndex + 1;
            report.phase = preparingAudio ? "preparing pitch-preserved audio" : "composing";
            WriteReport();
        }

        void Tick()
        {
            if (disposed) return;
            try {
                if (SessionState.GetBool(Key + "stop", false)) { Finish("stopped", "Stopped by request; partial output retained."); return; }
                // Limit work per editor update. The callback remains alive even if
                // a later Coplay Status call is compiled into another assembly.
                double deadline = EditorApplication.timeSinceStartup + 0.06;
                int budget = Math.Max(1, Math.Min(8, manifest.framesPerUpdate));
                for (int i = 0; i < budget && !disposed; i++) {
                    if (verifying) VerifyFrame(); else ComposeFrame();
                    if (EditorApplication.timeSinceStartup >= deadline) break;
                }
                if (!disposed && EditorApplication.timeSinceStartup >= nextReportTime) WriteReport();
            } catch (Exception ex) { Fail(ex); }
        }

        void ComposeFrame()
        {
            if (preparingAudio) { PrepareAudioFrame(); return; }
            bool found = (bool)getFrame.Invoke(decoder, frameArgs);
            DrainAudio(false);
            if (!found) {
                CompleteCurrentClip();
                return;
            }
            if (source.width != Width || source.height != Height) throw new InvalidOperationException("Expected a 1920x1080 source: " + current.path);
            var clip = manifest.clips[clipIndex];
            int selectedSourceFrame = clip.trimStartFrame + (int)Math.Floor(current.keptFrames * manifest.playbackSpeed);
            bool keep = sourceFrame == selectedSourceFrame && (clip.trimEndFrame == 0 || sourceFrame < clip.trimEndFrame);
            if (keep) {
                DrawFrame();
                if (current.keptFrames == 0) {
                    current.preview = Path.Combine(baseDirectory, "previews", "clip_" + (clipIndex + 1).ToString("D2") + ".png");
                    File.WriteAllBytes(current.preview, composed.EncodeToPNG());
                    CheckGameplayPixels();
                }
                // Let the native encoder assign the exact configured constant
                // frame interval, independent of editor update wall-clock time.
                if (!encoder.AddFrame(Width, Height, 0, TextureFormat.RGBA32, composed.GetRawTextureData<byte>())) throw new InvalidOperationException("MediaEncoder rejected video frame.");
                current.keptFrames++; report.outputFrames++;
                int expectedEnd = clip.trimEndFrame > 0 ? clip.trimEndFrame : clip.sourceFrameCount;
                if (expectedEnd > clip.trimStartFrame && current.keptFrames == Math.Max(1, OutputFrames(expectedEnd - clip.trimStartFrame) / 2)) {
                    current.previewMiddle = Path.Combine(baseDirectory, "previews", "clip_" + (clipIndex + 1).ToString("D2") + "_middle.png");
                    File.WriteAllBytes(current.previewMiddle, composed.EncodeToPNG());
                }
            }
            sourceFrame++;
            current.videoPassDecodedFrames = sourceFrame;
            current.decodedFrames = preparedAudio != null ? current.audioPrepassDecodedFrames : sourceFrame;
            if (sourceFrame > 18000) throw new InvalidOperationException("Source exceeded the 10-minute safety limit: " + current.id);
            FlushAudio(false);
            // The audio prepass has already read and validated the whole
            // source. Video after the selected range cannot affect any output
            // frame; close this second decoder at the end-exclusive trim.
            int selectedEnd = clip.trimEndFrame > 0 ? clip.trimEndFrame : current.audioPrepassDecodedFrames;
            if (preparedAudio != null && sourceFrame >= selectedEnd) CompleteCurrentClip();
        }

        void CompleteCurrentClip()
        {
            if (current.keptFrames == 0) throw new InvalidOperationException("No frames in selected range for " + current.id);
            var completedClip = manifest.clips[clipIndex];
            int verifiedSourceFrames = preparedAudio != null ? current.audioPrepassDecodedFrames : sourceFrame;
            if (completedClip.sourceFrameCount > 0 && completedClip.sourceFrameCount != verifiedSourceFrames)
                warnings.Add(current.id + ": source frame count was " + verifiedSourceFrames + ", manifest expected " + completedClip.sourceFrameCount + ".");
            if (completedClip.trimEndFrame > verifiedSourceFrames) throw new InvalidOperationException("trimEndFrame exceeds source length for " + current.id);
            int selectedEnd = completedClip.trimEndFrame > 0 ? completedClip.trimEndFrame : verifiedSourceFrames;
            if (preparedAudio != null && sourceFrame < selectedEnd) throw new InvalidOperationException("Video pass ended before selected trim for " + current.id);
            if (preparedAudio != null && preparedAudio.Length != (long)current.keptFrames * ValuesPerFrame)
                throw new InvalidOperationException("Prepared audio and selected video duration differ for " + current.id);
            current.decodedFrames = verifiedSourceFrames;
            current.previewLast = Path.Combine(baseDirectory, "previews", "clip_" + (clipIndex + 1).ToString("D2") + "_last.png");
            File.WriteAllBytes(current.previewLast, composed.EncodeToPNG());
            FlushAudio(true);
            CloseDecoder(); DestroyCaption();
            OpenNextClip();
        }

        // Decode audio incrementally before faster playback. This keeps WSOLA
        // independent of packet boundaries and keeps audio/video interleaved
        // when the native encoder receives the actual presentation frames.
        void PrepareAudioFrame()
        {
            bool found = (bool)getFrame.Invoke(decoder, frameArgs);
            DrainAudio(false);
            if (found) {
                sourceFrame++;
                if (sourceFrame > 18000) throw new InvalidOperationException("Source exceeded the 10-minute safety limit: " + current.id);
                return;
            }
            var clip = manifest.clips[clipIndex];
            int end = clip.trimEndFrame > 0 ? clip.trimEndFrame : sourceFrame;
            if (end > sourceFrame || end <= clip.trimStartFrame) throw new InvalidOperationException("Invalid source trim for " + current.id);
            current.audioPrepassDecodedFrames = sourceFrame;
            current.decodedFrames = sourceFrame;
            int sourceValues = checked((end - clip.trimStartFrame) * ValuesPerFrame);
            int sourceStart = checked(clip.trimStartFrame * ValuesPerFrame);
            var trimmed = new float[sourceValues];
            int available = Math.Max(0, Math.Min(sourceValues, audio.Count - sourceStart));
            if (available > 0) audio.CopyTo(sourceStart, trimmed, 0, available);
            current.silencePaddingValues += sourceValues - available;
            current.outputFrameCount = OutputFrames(end - clip.trimStartFrame);
            preparedAudio = PitchPreservingAudio.Compress(trimmed, manifest.playbackSpeed, checked(current.outputFrameCount * ValuesPerFrame));
            current.preparedAudioValues = preparedAudio.Length;
            audio.Clear();
            CloseDecoder();
            decoder = Activator.CreateInstance(decoderType, new object[] {clip.path});
            sourceFrame = 0;
            preparingAudio = false;
            report.phase = "composing";
            WriteReport();
        }

        void InitializeCpuComposition()
        {
            sourceCpu = new Color32[Width * Height];
            outputCpu = new Color32[Width * Height];
            var sidebar = new Color32(44, 52, 66, 255);
            for (int i = 0; i < outputCpu.Length; i++) outputCpu[i] = sidebar;
            sampleX0 = new int[1728]; sampleX1 = new int[1728]; weightX = new int[1728];
            rowY0 = new int[972]; rowY1 = new int[972]; weightY = new int[972];
            for (int x = 0; x < 1728; x++) {
                double position = (x + 0.5) * Width / 1728.0 - 0.5;
                int lower = Math.Max(0, Math.Min(Width - 1, (int)Math.Floor(position)));
                sampleX0[x] = lower; sampleX1[x] = Math.Min(Width - 1, lower + 1);
                weightX[x] = Math.Max(0, Math.Min(256, (int)Math.Round((position - lower) * 256)));
            }
            for (int y = 0; y < 972; y++) {
                double position = (y + 0.5) * Height / 972.0 - 0.5;
                int lower = Math.Max(0, Math.Min(Height - 1, (int)Math.Floor(position)));
                rowY0[y] = lower * Width; rowY1[y] = Math.Min(Height - 1, lower + 1) * Width;
                weightY[y] = Math.Max(0, Math.Min(256, (int)Math.Round((position - lower) * 256)));
            }
            cpuWorkers = Math.Max(1, Math.Min(Math.Min(8, manifest.cpuWorkers), Math.Max(1, Environment.ProcessorCount - 2)));
            parallelOptions = new ParallelOptions {MaxDegreeOfParallelism = cpuWorkers};
        }

        void DrawFrame()
        {
            // MediaDecoder already provides CPU pixels. Do not call Apply,
            // Graphics, or ReadPixels: the earlier GPU path encountered a
            // DX12 device reset during a long native transcode.
            source.GetRawTextureData<Color32>().CopyTo(sourceCpu);
            Parallel.For(0, cpuWorkers, parallelOptions, worker => {
                for (int y = worker; y < 972; y += cpuWorkers) {
                    int upperRow = rowY0[y], lowerRow = rowY1[y], fy = weightY[y];
                    int destination = y * Width + 96;
                    for (int x = 0; x < 1728; x++) {
                        int x0 = sampleX0[x], x1 = sampleX1[x], fx = weightX[x];
                        Color32 a = sourceCpu[upperRow + x0], b = sourceCpu[upperRow + x1];
                        Color32 c = sourceCpu[lowerRow + x0], d = sourceCpu[lowerRow + x1];
                        int topR = (a.r << 8) + (b.r - a.r) * fx, bottomR = (c.r << 8) + (d.r - c.r) * fx;
                        int topG = (a.g << 8) + (b.g - a.g) * fx, bottomG = (c.g << 8) + (d.g - c.g) * fx;
                        int topB = (a.b << 8) + (b.b - a.b) * fx, bottomB = (c.b << 8) + (d.b - c.b) * fx;
                        outputCpu[destination + x] = new Color32(
                            (byte)(((topR << 8) + (bottomR - topR) * fy + 32768) >> 16),
                            (byte)(((topG << 8) + (bottomG - topG) * fy + 32768) >> 16),
                            (byte)(((topB << 8) + (bottomB - topB) * fy + 32768) >> 16), 255);
                    }
                }
            });
            NativeArray<Color32>.Copy(outputCpu, composed.GetRawTextureData<Color32>());
        }

        void CheckGameplayPixels()
        {
            double difference = 0, sourceSum = 0, sourceSquared = 0, outputSum = 0, outputSquared = 0;
            const int columns = 12, rows = 8, count = columns * rows;
            for (int row = 0; row < rows; row++) for (int column = 0; column < columns; column++) {
                int x = (int)((column + 0.5) * Width / columns);
                int y = (int)((row + 0.5) * Height / rows);
                Color a = source.GetPixel(x, y);
                // Texture2D CPU rows are bottom-up: gameplay starts at y=0,
                // whereas the header occupies the top 108 rows.
                Color b = composed.GetPixel(96 + Mathf.RoundToInt(x * 0.9f), Mathf.RoundToInt(y * 0.9f));
                difference += (Math.Abs(a.r - b.r) + Math.Abs(a.g - b.g) + Math.Abs(a.b - b.b)) / 3;
                double luminanceA = a.r * .2126 + a.g * .7152 + a.b * .0722;
                double luminanceB = b.r * .2126 + b.g * .7152 + b.b * .0722;
                sourceSum += luminanceA; sourceSquared += luminanceA * luminanceA;
                outputSum += luminanceB; outputSquared += luminanceB * luminanceB;
            }
            current.firstFramePixelDifference = difference / count;
            current.sourceLumaStdDev = Math.Sqrt(Math.Max(0, sourceSquared / count - Math.Pow(sourceSum / count, 2)));
            current.composedGameplayLumaStdDev = Math.Sqrt(Math.Max(0, outputSquared / count - Math.Pow(outputSum / count, 2)));
            if (current.firstFramePixelDifference > 0.08 || (current.sourceLumaStdDev > 0.03 && current.composedGameplayLumaStdDev < current.sourceLumaStdDev * 0.25))
                throw new InvalidOperationException("Composed gameplay differs from source pixels for " + current.id + "; inspect orientation, color, and GPU upload. Mean difference=" + current.firstFramePixelDifference);
        }

        void DrainAudio(bool verify)
        {
            for (int chunk = 0; chunk < 100; chunk++) {
                int count = (int)getSamples.Invoke(decoder, audioArgs);
                if (count <= 0) return;
                if (count > audioBuffer.Length) throw new InvalidOperationException("Decoder audio count exceeded the provided buffer.");
                if (count % Channels != 0) throw new InvalidOperationException("Decoder returned an incomplete stereo audio frame.");
                for (int i = 0; i < count; i++) {
                    float value = audioBuffer[i];
                    if (verify) {
                        report.verifiedAudioPeak = Mathf.Max(report.verifiedAudioPeak, Mathf.Abs(value));
                        audioSquares += (double)value * value;
                    } else if (preparedAudio == null) audio.Add(value);
                }
                if (verify) report.verifiedAudioValues += count; else if (preparedAudio == null) current.decodedAudioValues += count;
            }
            throw new InvalidOperationException("Unexpectedly large audio packet queue.");
        }

        void FlushAudio(bool final)
        {
            long wanted = (long)current.keptFrames * ValuesPerFrame;
            long sourceStart = preparedAudio == null ? (long)current.trimStartFrame * ValuesPerFrame : 0;
            long sourceCount = preparedAudio == null ? audio.Count : preparedAudio.Length;
            long available = Math.Max(0, sourceCount - sourceStart);
            long limit = final ? wanted : Math.Min(wanted, available);
            while (clipAudioWritten < limit) {
                int count = (int)Math.Min(audioBuffer.Length, limit - clipAudioWritten);
                for (int i = 0; i < count; i++) {
                    long sourceIndex = sourceStart + clipAudioWritten + i;
                    if (sourceIndex < sourceCount) audioBuffer[i] = preparedAudio == null ? audio[(int)sourceIndex] : preparedAudio[(int)sourceIndex];
                    else { audioBuffer[i] = 0; current.silencePaddingValues++; }
                }
                ProcessAudio(count);
                if (!encoder.AddSamples(audioBuffer.GetSubArray(0, count))) throw new InvalidOperationException("MediaEncoder rejected audio samples.");
                clipAudioWritten += count;
                current.writtenAudioValues += count;
                report.audioValuesWritten += count;
                current.sourceAudioRms = Math.Sqrt(clipSourceSquares / current.writtenAudioValues);
                current.adjustedSourceAudioRms = Math.Sqrt(clipAdjustedSourceSquares / current.writtenAudioValues);
                current.addedMusicRms = Math.Sqrt(clipMusicSquares / current.writtenAudioValues);
                current.mixedAudioRms = Math.Sqrt(clipMixedSquares / current.writtenAudioValues);
                report.addedMusicRms = Math.Sqrt(allMusicSquares / report.audioValuesWritten);
            }
            if (final && current.silencePaddingValues > 4096) warnings.Add(current.id + ": padded " + current.silencePaddingValues + " missing audio values with silence.");
        }

        // Music is prepared once as a seamless 48 kHz stereo PCM16 loop. Mixing
        // follows the exact output sample clock, not editor update timing. The
        // duck detector sees the unattenuated, pitch-preserved recording before
        // source gain/fades. Music itself is never accelerated or pitched.
        void ProcessAudio(int count)
        {
            if (count % Channels != 0 || report.audioValuesWritten % Channels != 0)
                throw new InvalidOperationException("Music mixing requires complete stereo frames.");
            long totalFrames = (long)report.expectedFrames * SampleRate / Fps;
            long startFrame = report.audioValuesWritten / Channels;
            int loopFrames = musicSamples == null ? 0 : musicSamples.Length / Channels;
            double powerAttack = 1 - Math.Exp(-1.0 / (SampleRate * .01));
            double powerRelease = 1 - Math.Exp(-1.0 / (SampleRate * .08));
            double duckAttack = 1 - Math.Exp(-1.0 / (SampleRate * .05));
            double duckRelease = 1 - Math.Exp(-1.0 / (SampleRate * .80));
            double clipStep = 1.0 / (SampleRate * .60);
            double fadeFrames = manifest.backgroundMusicFadeSeconds * SampleRate;
            double sourceFadeFrames = manifest.sourceAudioFadeSeconds * SampleRate;
            long clipFrames = (long)current.outputFrameCount * SampleRate / Fps;
            double targetClipGain = manifest.clips[clipIndex].musicGain;
            for (int i = 0; i < count; i += Channels) {
                double left = audioBuffer[i], right = audioBuffer[i + 1];
                double power = (left * left + right * right) * .5;
                musicEnvelopePower += (power - musicEnvelopePower) * (power > musicEnvelopePower ? powerAttack : powerRelease);
                double targetDuck = musicEnvelopePower > manifest.backgroundMusicDuckThreshold * manifest.backgroundMusicDuckThreshold ? manifest.backgroundMusicDuckGain : 1;
                musicDuck += (targetDuck - musicDuck) * (targetDuck < musicDuck ? duckAttack : duckRelease);
                if (musicClipGain < targetClipGain) musicClipGain = Math.Min(targetClipGain, musicClipGain + clipStep);
                else if (musicClipGain > targetClipGain) musicClipGain = Math.Max(targetClipGain, musicClipGain - clipStep);
                long frame = startFrame + i / Channels;
                double fade = fadeFrames <= 0 ? 1 : Math.Max(0, Math.Min(1, Math.Min(frame / fadeFrames, (totalFrames - 1 - frame) / fadeFrames)));
                double gain = musicSamples == null ? 0 : manifest.backgroundMusicGain * musicDuck * musicClipGain * fade;
                int musicIndex = musicSamples == null ? 0 : (int)(frame % loopFrames) * Channels;
                long clipFrame = (clipAudioWritten + i) / Channels;
                double edge = sourceFadeFrames <= 0 ? 1 : Math.Max(0, Math.Min(1, Math.Min(clipFrame / sourceFadeFrames, (clipFrames - 1 - clipFrame) / sourceFadeFrames)));
                double sourceGain = manifest.sourceAudioGain * (.5 - .5 * Math.Cos(Math.PI * edge));
                for (int channel = 0; channel < Channels; channel++) {
                    float original = audioBuffer[i + channel];
                    float adjusted = (float)(original * sourceGain);
                    float added = musicSamples == null ? 0 : (float)(musicSamples[musicIndex + channel] * gain);
                    float mixed = adjusted + added;
                    // This soft knee is normally inactive for the quiet bed; it
                    // protects unexpected peaks without hard digital clipping.
                    if (Math.Abs(mixed) > .95f) {
                        mixed = (float)(Math.Sign(mixed) * (.95 + .03 * Math.Tanh((Math.Abs(mixed) - .95) / .03)));
                        report.musicLimitedValues++;
                    }
                    audioBuffer[i + channel] = mixed;
                    if (clipFrame == 0) {
                        current.adjustedFirstSamplePeak = Math.Max(current.adjustedFirstSamplePeak, Math.Abs(adjusted));
                        if (report.audioValuesWritten > 0) {
                            current.originalBoundaryJumpPeak = Math.Max(current.originalBoundaryJumpPeak, Math.Abs(original - previousSourceSample[channel]));
                            current.adjustedBoundaryJumpPeak = Math.Max(current.adjustedBoundaryJumpPeak, Math.Abs(adjusted - previousAdjustedSample[channel]));
                            current.mixedBoundaryJumpPeak = Math.Max(current.mixedBoundaryJumpPeak, Math.Abs(mixed - previousMixedSample[channel]));
                            report.originalBoundaryJumpPeak = Math.Max(report.originalBoundaryJumpPeak, current.originalBoundaryJumpPeak);
                            report.adjustedBoundaryJumpPeak = Math.Max(report.adjustedBoundaryJumpPeak, current.adjustedBoundaryJumpPeak);
                            report.mixedBoundaryJumpPeak = Math.Max(report.mixedBoundaryJumpPeak, current.mixedBoundaryJumpPeak);
                        }
                    }
                    if (clipFrame == clipFrames - 1) current.adjustedLastSamplePeak = Math.Max(current.adjustedLastSamplePeak, Math.Abs(adjusted));
                    previousSourceSample[channel] = original;
                    previousAdjustedSample[channel] = adjusted;
                    previousMixedSample[channel] = mixed;
                    clipSourceSquares += (double)original * original;
                    clipAdjustedSourceSquares += (double)adjusted * adjusted;
                    clipMusicSquares += (double)added * added;
                    clipMixedSquares += (double)mixed * mixed;
                    allMusicSquares += (double)added * added;
                    current.sourceAudioPeak = Math.Max(current.sourceAudioPeak, Math.Abs(original));
                    current.adjustedSourceAudioPeak = Math.Max(current.adjustedSourceAudioPeak, Math.Abs(adjusted));
                    current.addedMusicPeak = Math.Max(current.addedMusicPeak, Math.Abs(added));
                    current.mixedAudioPeak = Math.Max(current.mixedAudioPeak, Math.Abs(mixed));
                    report.addedMusicPeak = Math.Max(report.addedMusicPeak, Math.Abs(added));
                    report.mixedAudioPeak = Math.Max(report.mixedAudioPeak, Math.Abs(mixed));
                }
            }
            if (musicSamples != null) report.backgroundMusicValuesMixed += count;
        }

        static float[] ReadMusicWave(string path)
        {
            if (!File.Exists(path)) throw new FileNotFoundException("Background music WAV is missing", path);
            using (var stream = File.OpenRead(path)) using (var reader = new BinaryReader(stream)) {
                if (new string(reader.ReadChars(4)) != "RIFF") throw new InvalidOperationException("Music must be a RIFF WAV.");
                reader.ReadUInt32();
                if (new string(reader.ReadChars(4)) != "WAVE") throw new InvalidOperationException("Music must be a WAVE file.");
                ushort format = 0, channels = 0, bits = 0;
                uint rate = 0;
                byte[] data = null;
                while (stream.Position + 8 <= stream.Length) {
                    string chunk = new string(reader.ReadChars(4));
                    uint size = reader.ReadUInt32();
                    long end = stream.Position + size;
                    if (end > stream.Length) throw new InvalidOperationException("Truncated music WAV.");
                    if (chunk == "fmt ") {
                        if (size < 16) throw new InvalidOperationException("Invalid WAV format chunk.");
                        format = reader.ReadUInt16(); channels = reader.ReadUInt16(); rate = reader.ReadUInt32();
                        reader.ReadUInt32(); reader.ReadUInt16(); bits = reader.ReadUInt16();
                    } else if (chunk == "data") {
                        if (size > SampleRate * Channels * 2 * 600) throw new InvalidOperationException("Music loop exceeds 10 minutes.");
                        data = reader.ReadBytes((int)size);
                    }
                    stream.Position = end + (size & 1);
                }
                if (format != 1 || channels != Channels || rate != SampleRate || bits != 16 || data == null || data.Length < SampleRate * Channels * 2 || data.Length % 4 != 0)
                    throw new InvalidOperationException("Music must be at least one second of 48 kHz stereo PCM16 WAV; run prepare_background_music.py.");
                var samples = new float[data.Length / 2];
                for (int i = 0; i < samples.Length; i++) samples[i] = (short)(data[i * 2] | data[i * 2 + 1] << 8) / 32768f;
                return samples;
            }
        }

        void CompleteEncoding()
        {
            encoder.Dispose(); encoder = null;
            File.Move(report.partialOutput, report.output);
            report.bytes = new FileInfo(report.output).Length;
            if (report.expectedFrames > 0 && report.expectedFrames != report.outputFrames) warnings.Add("Actual output frame count differs from manifest expectation.");
            WriteSrt();
            if (!manifest.verifyOutput) { warnings.Add("Full output decoding was disabled in manifest."); Finish("completed", null); return; }
            verifying = true;
            report.phase = "verifying";
            decoder = Activator.CreateInstance(decoderType, new object[] {report.output});
            WriteReport();
        }

        void VerifyFrame()
        {
            bool found = (bool)getFrame.Invoke(decoder, frameArgs);
            DrainAudio(true);
            if (found) {
                report.verifiedFrames++;
                report.verifiedWidth = source.width; report.verifiedHeight = source.height;
                if (report.verifiedFrames == 1) File.WriteAllBytes(Path.Combine(baseDirectory, "previews", "final_first_frame.png"), source.EncodeToPNG());
                if (report.verifiedFrames == Math.Max(1, report.outputFrames / 2)) File.WriteAllBytes(Path.Combine(baseDirectory, "previews", "final_middle_frame.png"), source.EncodeToPNG());
                if (report.verifiedFrames > report.outputFrames + 2) throw new InvalidOperationException("Final output contains unexpected extra frames.");
                return;
            }
            File.WriteAllBytes(Path.Combine(baseDirectory, "previews", "final_last_frame.png"), source.EncodeToPNG());
            report.verifiedAudioRms = report.verifiedAudioValues > 0 ? Math.Sqrt(audioSquares / report.verifiedAudioValues) : 0;
            long audioDifference = Math.Abs(report.verifiedAudioValues - report.audioValuesWritten);
            report.verificationPassed = report.verifiedFrames == report.outputFrames && report.verifiedWidth == Width && report.verifiedHeight == Height && audioDifference <= 4096;
            if (!report.verificationPassed) throw new InvalidOperationException("Final video validation failed. Check frame count, dimensions, and audio sample totals in report.");
            Finish("completed", null);
        }

        void WriteSrt()
        {
            if (!manifest.writeSubtitles) return;
            var builder = new System.Text.StringBuilder();
            for (int i = 0; i < results.Count; i++) {
                var item = results[i];
                builder.Append(i + 1).AppendLine();
                builder.Append(SrtTime(item.firstOutputFrame)).Append(" --> ").Append(SrtTime(item.firstOutputFrame + item.keptFrames)).AppendLine();
                builder.AppendLine(item.title).AppendLine(item.description);
                if (!string.IsNullOrWhiteSpace(item.sgda)) builder.Append("SGDA: ").AppendLine(item.sgda);
                builder.AppendLine();
            }
            File.WriteAllText(Path.ChangeExtension(report.output, ".en.srt"), builder.ToString());
        }

        static string SrtTime(int frame)
        {
            var time = TimeSpan.FromMilliseconds(Math.Round(frame * 1000.0 / Fps));
            return ((int)time.TotalHours).ToString("D2") + ":" + time.Minutes.ToString("D2") + ":" + time.Seconds.ToString("D2") + "," + time.Milliseconds.ToString("D3");
        }

        void WriteReport()
        {
            report.updatedUtc = DateTime.UtcNow.ToString("o");
            report.elapsedSeconds = (DateTime.UtcNow - started).TotalSeconds;
            report.durationSeconds = report.outputFrames / (double)Fps;
            report.clips = results.ToArray(); report.warnings = warnings.ToArray();
            File.WriteAllText(reportPath, WriteJson(report));
            nextReportTime = EditorApplication.timeSinceStartup + 2;
        }

        void CloseDecoder() { if (decoder != null) { ((IDisposable)decoder).Dispose(); decoder = null; } }
        void DestroyCaption() { if (caption != null) { UnityEngine.Object.DestroyImmediate(caption); caption = null; } }
        void BeforeReload() { Finish("stopped", "Unity assembly reload interrupted composition; partial output retained."); }
        void Fail(Exception ex) { Finish("failed", ex.ToString()); Debug.LogException(ex); }
        void Finish(string status, string error)
        {
            if (disposed) return;
            disposed = true;
            EditorApplication.update -= Tick;
            AssemblyReloadEvents.beforeAssemblyReload -= BeforeReload;
            try {
                CloseDecoder();
                if (encoder != null) { encoder.Dispose(); encoder = null; }
                DestroyCaption();
                if (audioBuffer.IsCreated) audioBuffer.Dispose();
                if (source != null) UnityEngine.Object.DestroyImmediate(source);
                if (composed != null) UnityEngine.Object.DestroyImmediate(composed);
                sourceCpu = null; outputCpu = null;
                musicSamples = preparedAudio = null;
            } catch (Exception cleanup) { error = (error ?? "") + "\nCleanup: " + cleanup; status = "failed"; }
            finally {
                report.status = status; report.error = error; report.finishedUtc = DateTime.UtcNow.ToString("o");
                SessionState.SetBool(Key + "running", false);
                WriteReport();
            }
        }
    }
}
