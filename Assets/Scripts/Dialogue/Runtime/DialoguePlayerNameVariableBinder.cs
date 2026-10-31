using System.Collections;
using GameBasedLearning.Avatar;
using UnityEngine;
using UnityEngine.SceneManagement;
using Yarn.Unity;

/// <summary>
/// Keeps Yarn's player-facing display-name variable in sync with the avatar
/// name entered at the start of the game.
/// </summary>
[DefaultExecutionOrder(-10000)]
public sealed class DialoguePlayerNameVariableBinder : MonoBehaviour
{
    public const string PlayerDisplayNameVariable = "$playerDisplayName";

    [SerializeField] private string fallbackDisplayName = "Intern";

    private static DialoguePlayerNameVariableBinder instance;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        instance = null;
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Install()
    {
        if (instance != null)
        {
            return;
        }

        GameObject host = new GameObject("Dialogue Player Name Variable Binder");
        instance = host.AddComponent<DialoguePlayerNameVariableBinder>();
        DontDestroyOnLoad(host);
    }

    private void OnEnable()
    {
        SceneManager.sceneLoaded += OnSceneLoaded;
        RefreshAllDialogueRunners();
        StartCoroutine(RefreshForSeveralFrames());
    }

    private void OnDisable()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
    }

    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        RefreshAllDialogueRunners();
        StartCoroutine(RefreshForSeveralFrames());
    }

    private IEnumerator RefreshForSeveralFrames()
    {
        for (int i = 0; i < 10; i++)
        {
            yield return null;
            RefreshAllDialogueRunners();
        }
    }

    public static void RefreshAll()
    {
        if (instance == null)
        {
            Install();
        }

        if (instance != null)
        {
            instance.RefreshAllDialogueRunners();
        }
    }

    public void RefreshAllDialogueRunners()
    {
        string displayName = ResolveDisplayName(fallbackDisplayName);
        DialogueRunner[] runners = Object.FindObjectsByType<DialogueRunner>(
            FindObjectsInactive.Include,
            FindObjectsSortMode.None);

        for (int i = 0; i < runners.Length; i++)
        {
            ApplyToRunner(runners[i], displayName);
        }
    }

    private static void ApplyToRunner(DialogueRunner runner, string displayName)
    {
        if (runner == null || runner.VariableStorage == null)
        {
            return;
        }

        runner.VariableStorage.SetValue(PlayerDisplayNameVariable, displayName);
        // Tagged room previews and final speech both resolve their text from Yarn.
    }

    private static string ResolveDisplayName(string fallback)
    {
        string displayName = PlayerAvatarProfile.PlayerDisplayName;
        if (string.IsNullOrWhiteSpace(displayName))
        {
            displayName = fallback;
        }

        return string.IsNullOrWhiteSpace(displayName) ? "Intern" : displayName.Trim();
    }
}
