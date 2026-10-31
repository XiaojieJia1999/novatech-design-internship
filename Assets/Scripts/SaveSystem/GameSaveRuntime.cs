using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

public sealed class GameSaveRuntime : MonoBehaviour
{
    private const string RuntimeObjectName = "GameSaveRuntime";
    private static GameSaveRuntime instance;
    private bool loadInProgress;
    private static readonly Dictionary<int, int> pendingSceneRestores = new Dictionary<int, int>();

    public static bool IsSceneRestorePending => pendingSceneRestores.ContainsKey(SceneManager.GetActiveScene().handle);

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStaticState()
    {
        instance = null;
        pendingSceneRestores.Clear();
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void EnsureRuntime()
    {
        if (instance != null)
            return;

        GameObject existing = GameObject.Find(RuntimeObjectName);
        if (existing != null && existing.TryGetComponent(out instance))
        {
            DontDestroyOnLoad(existing);
            return;
        }

        var runtimeObject = new GameObject(RuntimeObjectName);
        DontDestroyOnLoad(runtimeObject);
        instance = runtimeObject.AddComponent<GameSaveRuntime>();
    }

    public static bool BeginLoadSlot(string slotId)
    {
        EnsureRuntime();
        if (instance == null)
        {
            Debug.LogError("GameSaveRuntime: Could not create the persistent save runtime.");
            return false;
        }

        return instance.StartLoadSlot(slotId);
    }

    private bool StartLoadSlot(string slotId)
    {
        if (loadInProgress
            || GameSaveService.IsLoadingSavedGame
            || GameSaveService.RestoreState == GameSaveRestoreState.Loading)
        {
            Debug.LogWarning("GameSaveRuntime: A saved game is already being loaded.");
            return false;
        }

        loadInProgress = true;
        StartCoroutine(RunLoadSlot(slotId));
        return true;
    }

    private IEnumerator RunLoadSlot(string slotId)
    {
        try
        {
            yield return GameSaveService.LoadSlotRoutine(slotId);
        }
        finally
        {
            loadInProgress = false;
        }
    }

    private void OnEnable()
    {
        SceneManager.sceneLoaded += OnSceneLoaded;
        StartCoroutine(RestoreAfterSceneLoad(SceneManager.GetActiveScene()));
    }

    private void OnDisable()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
    }

    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        StartCoroutine(RestoreAfterSceneLoad(scene));
    }

    private IEnumerator RestoreAfterSceneLoad(Scene scene)
    {
        int handle = scene.handle;
        pendingSceneRestores.TryGetValue(handle, out int count);
        pendingSceneRestores[handle] = count + 1;
        try
        {
            yield return null;
            yield return null;

            if (GameSaveService.IsLoadingSavedGame || !scene.isLoaded
                || scene != SceneManager.GetActiveScene())
                yield break;
            if (!GameSaveService.ShouldAutoRestoreInScene(scene.name))
                yield break;

            GameSaveService.RestoreActiveSlotRuntimeState();
        }
        finally
        {
            if (pendingSceneRestores.TryGetValue(handle, out int remaining) && remaining > 1)
                pendingSceneRestores[handle] = remaining - 1;
            else
                pendingSceneRestores.Remove(handle);
        }
    }

    private void OnApplicationPause(bool pauseStatus)
    {
        if (pauseStatus)
            GameSaveService.SaveCurrentGame();
    }

    private void OnApplicationQuit()
    {
        GameSaveService.SaveCurrentGame();
    }
}
