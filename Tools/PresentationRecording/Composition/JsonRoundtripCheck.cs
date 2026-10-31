using System;
using System.IO;
using System.Reflection;

internal static class JsonRoundtripCheck
{
    static int Main(string[] args)
    {
        var assembly = Assembly.LoadFrom(args[0]);
        var type = assembly.GetType("PresentationComposition", true);
        var manifest = assembly.GetType("PresentationComposition+Manifest", true);
        var read = type.GetMethod("ReadJson", BindingFlags.NonPublic | BindingFlags.Static);
        var write = type.GetMethod("WriteJson", BindingFlags.NonPublic | BindingFlags.Static);
        string text = File.ReadAllText(args[1]);
        object value = read.Invoke(null, new object[] {text, manifest});
        var clips = (Array)manifest.GetField("clips").GetValue(value);
        if (clips.Length == 0) throw new Exception("Nested clip array did not parse.");
        string output = (string)write.Invoke(null, new[] {value});
        object roundtrip = read.Invoke(null, new object[] {output, manifest});
        if (((Array)manifest.GetField("clips").GetValue(roundtrip)).Length != clips.Length) throw new Exception("Array did not roundtrip.");
        Console.WriteLine(output);
        return 0;
    }
}
