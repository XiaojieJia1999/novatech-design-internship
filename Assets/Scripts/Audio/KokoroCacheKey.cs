using System;
using System.IO;
using System.Security.Cryptography;
using System.Text;

// Shared with the standalone worker so Unity can read audio without starting the model.
public static class KokoroCacheKey
{
    public const string ModelVersion = "kokoro-int8-v1.0-en-2";

    public static string Compute(string text, int speakerId, float speed)
    {
        using (var buffer = new MemoryStream())
        {
            using (var writer = new BinaryWriter(buffer, Encoding.UTF8, true))
            {
                writer.Write(ModelVersion);
                writer.Write(speakerId);
                writer.Write(speed);
                writer.Write(text);
            }
            using (var sha = SHA256.Create())
                return BitConverter.ToString(sha.ComputeHash(buffer.ToArray())).Replace("-", string.Empty);
        }
    }

    public static bool IsWave(byte[] bytes)
    {
        return bytes != null && bytes.Length > 44
            && Encoding.ASCII.GetString(bytes, 0, 4) == "RIFF"
            && Encoding.ASCII.GetString(bytes, 8, 4) == "WAVE"
            && BitConverter.ToUInt32(bytes, 4) == bytes.Length - 8;
    }
}
