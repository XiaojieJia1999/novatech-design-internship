using System;
using System.Linq;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.SceneManagement;
public static class SpeechSceneCapture
{
    public static string ArmNextScene()
    {
        var type = AppDomain.CurrentDomain.GetAssemblies().Select(a => a.GetType("SpeechCaptureActions")).Last(t => t != null);
        var install = type.GetMethod("Install");
        UnityAction<Scene, LoadSceneMode> callback = null;
        callback = (scene, mode) => { SceneManager.sceneLoaded -= callback; install.Invoke(null, null); };
        SceneManager.sceneLoaded += callback;
        return "Speech observer will install once, when the next native scene loads.";
    }
}
