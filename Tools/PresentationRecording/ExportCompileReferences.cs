using System;
using System.IO;
using System.Linq;
using UnityEngine;
public static class ExportCompileReferences
{
    public static string Execute()
    {
        string path = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "output", "recordings", "speech-compile.rsp"));
        var paths = AppDomain.CurrentDomain.GetAssemblies().Where(a => !a.IsDynamic).Select(a => a.Location).Where(p => File.Exists(p)).Distinct().ToArray();
        File.WriteAllLines(path, new[] { "/target:library", "/noconfig", "/nostdlib+", "/out:\"" + Path.Combine(Path.GetDirectoryName(path), "speech-compile.dll") + "\"" }.Concat(paths.Select(p => "/reference:\"" + p + "\"" )).Concat(new[] { "\"" + Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Tools", "PresentationRecording", "SpeechCaptureActions.cs")) + "\"" }));
        return path;
    }
}
