using System.IO;
using UnityEngine;

public static class InspectTrainingOverride
{
    public static string Execute()
    {
        string path = Path.Combine(Application.persistentDataPath, "training.json");
        return "Persistent training override exists: " + File.Exists(path) + " (" + path + ")";
    }
}
