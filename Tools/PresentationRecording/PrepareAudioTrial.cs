using System;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class PreparePresentationAudioTrial
{
    public static string Execute()
    {
        if (!EditorApplication.isPlaying || SceneManager.GetActiveScene().name != "MainMenu")
            throw new InvalidOperationException("Start Play Mode in MainMenu first.");
        var menu = UnityEngine.Object.FindFirstObjectByType<MainMenuSaveSlotController>();
        if (menu == null) throw new InvalidOperationException("Main menu controller is missing.");
        menu.StartCoroutine(GameSaveService.StartNewGameRoutine("Presentation Recording"));
        return "Starting a separate new game slot for the audio trial.";
    }

    public static string Inspect()
    {
        return SceneManager.GetActiveScene().name + "\n" + string.Join("\n",
            UnityEngine.Object.FindObjectsByType<AudioSource>(FindObjectsInactive.Include, FindObjectsSortMode.None)
            .Select(s => s.name + ": playing=" + s.isPlaying + ", volume=" + s.volume + ", mute=" + s.mute + ", clip=" + (s.clip == null ? "none" : s.clip.name)))
            + "\nAudioListener: pause=" + AudioListener.pause + ", volume=" + AudioListener.volume;
    }

    public static string ConfirmDefaultAvatar()
    {
        var button = UnityEngine.Object.FindObjectsByType<UnityEngine.UI.Button>(FindObjectsInactive.Exclude, FindObjectsSortMode.None)
            .Single(b => b.name == "ConfirmButton" && b.IsInteractable());
        button.onClick.Invoke();
        return "Confirmed the displayed default avatar through the game's existing Confirm button.";
    }

    public static string AdvanceDialogue()
    {
        EnterToAdvanceDialogue.AdvanceCurrentDialogueImmediately();
        return "Advanced the current dialogue using the same handler as the game's Next control.";
    }
}
