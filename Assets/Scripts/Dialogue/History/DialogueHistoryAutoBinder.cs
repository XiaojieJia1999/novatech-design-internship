#nullable enable
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.SceneManagement;
using Yarn.Unity;

/// <summary>
/// Keeps every DialogueRunner in the active scene connected to the global
/// DialogueHistoryManager.
/// </summary>
[DefaultExecutionOrder(-10000)]
public sealed class DialogueHistoryAutoBinder : MonoBehaviour
{
    private const float RebindIntervalSeconds = 0.5f;
    private static DialogueHistoryAutoBinder? activeBinder;

    [SerializeField] private DialogueHistoryManager? historyManager;
    private float nextRebindTime;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStaticState()
    {
        SceneManager.sceneLoaded -= HandleSceneLoaded;
        activeBinder = null;
    }

    void Awake()
    {
        if (!TryResolveAuthoritativeManager())
        {
            enabled = false;
            return;
        }

        DontDestroyOnLoad(gameObject);
    }

    void OnEnable()
    {
        if (!TryResolveAuthoritativeManager())
        {
            enabled = false;
            return;
        }

        activeBinder = this;
        SubscribeToSceneLoaded();
        BindAllDialogueRunners();
        StartCoroutine(RebindForSeveralFrames());
    }

    void OnDisable()
    {
        StopAllCoroutines();
        UnsubscribeFromSceneLoaded();
    }

    void OnDestroy()
    {
        StopAllCoroutines();
        UnsubscribeFromSceneLoaded();
    }

    void Update()
    {
        if (Time.unscaledTime < nextRebindTime)
            return;

        nextRebindTime = Time.unscaledTime + RebindIntervalSeconds;
        BindAllDialogueRunners();
    }

    static void HandleSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        DialogueHistoryAutoBinder? binder = activeBinder;
        if (binder == null)
        {
            SceneManager.sceneLoaded -= HandleSceneLoaded;
            activeBinder = null;
            return;
        }

        binder.OnSceneLoaded(scene, mode);
    }

    void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        if (!TryResolveAuthoritativeManager())
        {
            UnsubscribeFromSceneLoaded();
            return;
        }

        BindAllDialogueRunners();
        StartCoroutine(RebindForSeveralFrames());
    }

    IEnumerator RebindForSeveralFrames()
    {
        for (int i = 0; i < 10; i++)
        {
            yield return null;
            BindAllDialogueRunners();
        }
    }

    public void BindAllDialogueRunners()
    {
        if (!TryResolveAuthoritativeManager())
        {
            Debug.LogWarning("DialogueHistoryAutoBinder: No DialogueHistoryManager found.");
            return;
        }

        var runners = Object.FindObjectsByType<DialogueRunner>(FindObjectsSortMode.None);
        foreach (var runner in runners)
            BindRunner(runner);
    }

    void BindRunner(DialogueRunner runner)
    {
        if (runner == null)
            return;

        var presenters = runner.DialoguePresenters
            .Where(presenter => presenter != null && presenter is not DialogueHistoryPresenter)
            .ToList();

        var historyPresenter = runner.GetComponent<DialogueHistoryPresenter>();
        if (historyPresenter == null)
            historyPresenter = runner.gameObject.AddComponent<DialogueHistoryPresenter>();

        historyPresenter.historyManager = historyManager!;
        presenters.Add(historyPresenter);
        runner.DialoguePresenters = presenters;
        historyPresenter.BindInputGuards();
    }

    bool TryResolveAuthoritativeManager()
    {
        DialogueHistoryManager? localManager = GetComponent<DialogueHistoryManager>();
        if (localManager == null)
            localManager = GetComponentInChildren<DialogueHistoryManager>(true);

        DialogueHistoryManager? activeManager = DialogueHistoryManager.Instance;
        if (localManager != null)
        {
            if (activeManager != null && localManager != activeManager)
                return false;

            historyManager = localManager;
            return true;
        }

        if (activeManager == null)
            return false;

        historyManager = activeManager;
        return true;
    }

    void SubscribeToSceneLoaded()
    {
        SceneManager.sceneLoaded -= HandleSceneLoaded;
        SceneManager.sceneLoaded += HandleSceneLoaded;
    }

    void UnsubscribeFromSceneLoaded()
    {
        if (activeBinder != this)
            return;

        activeBinder = null;
        SceneManager.sceneLoaded -= HandleSceneLoaded;
    }
}
