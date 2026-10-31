using System;
using System.Linq;
using UnityEditor;
using UnityEditor.Media;
public static class InspectPresentationMediaApi
{
    public static string Execute()
    {
        return string.Join("\n", typeof(MediaEncoder).Assembly.GetTypes()
            .Where(t => t.FullName.Contains("MediaDecoder"))
            .Select(t => t.FullName + "\n" + string.Join("\n", t.GetConstructors().Select(x => x.ToString())) + "\n" +
                string.Join("\n", t.GetMethods().Where(m => m.DeclaringType == t).Select(m => m.ToString() + " [" + string.Join(", ", m.GetParameters().Select(p => p.Name)) + "]"))));
    }
}
