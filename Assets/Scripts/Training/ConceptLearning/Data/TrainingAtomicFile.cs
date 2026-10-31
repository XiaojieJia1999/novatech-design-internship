using System.IO;
using System.Text;

/// <summary>Keep the previous complete save if writing a new question set/result fails.</summary>
public static class TrainingAtomicFile
{
    public static void Write(string path, string json)
    {
        string temporary = path + ".tmp";
        byte[] bytes = Encoding.UTF8.GetBytes(json);
        using (var stream = new FileStream(temporary, FileMode.Create, FileAccess.Write, FileShare.None))
        {
            stream.Write(bytes, 0, bytes.Length);
            stream.Flush(true);
        }
        if (File.Exists(path)) File.Replace(temporary, path, null);
        else File.Move(temporary, path);
    }
}
