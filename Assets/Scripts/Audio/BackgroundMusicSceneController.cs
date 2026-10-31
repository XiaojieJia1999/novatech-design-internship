using System;
using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

public class BackgroundMusicSceneController : MonoBehaviour
{
    private static readonly string[] DefaultMutedSceneNames =
    {
        "dialogue1",
        "Room1",
        "RoomMechantronics",
        "RoomIoT",
        "RoomCPS",
        "RoomBigData",
        "ProjectIntroductionRoom",
        "ConferenceRoom",
        "FunctionModelingRoom",
        "ConceptDevelopmentRoom",
        "ConceptTestRoom"
    };

    [Header("References")]
    public AudioSource backgroundAudioSource;

    [Header("Scene Rules")]
    public string[] mutedSceneNames = DefaultMutedSceneNames;

    [Header("Fade")]
    [Min(0f)]
    public float fadeOutDuration = 0.6f;
    [Min(0f)]
    public float fadeInDuration = 0.8f;

    private Coroutine fadeRoutine;
    private float resumeVolume = 0.6f;
    private static bool sceneLoadedSubscribed;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void InstallOnLoad()
    {
        ConfigureScene(SceneManager.GetActiveScene());
        if (sceneLoadedSubscribed)
        {
            return;
        }

        SceneManager.sceneLoaded += OnSceneLoaded;
        sceneLoadedSubscribed = true;
    }

    private static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        ConfigureScene(scene);
    }

    public static void RefreshActiveSceneMusicState()
    {
        ConfigureScene(SceneManager.GetActiveScene());
    }

    private static void ConfigureScene(Scene scene)
    {
        var gameManager = GameManager.Instance != null
            ? GameManager.Instance
            : FindFirstObjectByType<GameManager>(FindObjectsInactive.Include);

        if (gameManager == null)
        {
            return;
        }

        var controller = gameManager.GetComponent<BackgroundMusicSceneController>();
        if (controller == null)
        {
            controller = gameManager.gameObject.AddComponent<BackgroundMusicSceneController>();
        }

        controller.Configure(gameManager.GetComponent<AudioSource>());
        controller.ApplySceneMusicState(scene.name);
    }

    public void Configure(AudioSource audioSource)
    {
        if (backgroundAudioSource == null)
        {
            backgroundAudioSource = audioSource;
        }
    }

    private void ApplySceneMusicState(string sceneName)
    {
        if (backgroundAudioSource == null)
        {
            return;
        }

        if (ShouldMuteInScene(sceneName))
        {
            FadeOutAndStop();
            return;
        }

        FadeInIfEnabled();
    }

    private bool ShouldMuteInScene(string sceneName)
    {
        if (string.IsNullOrWhiteSpace(sceneName) || mutedSceneNames == null)
        {
            return false;
        }

        foreach (string mutedSceneName in mutedSceneNames)
        {
            if (string.Equals(sceneName, mutedSceneName, StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }
        }

        return false;
    }

    private void FadeOutAndStop()
    {
        if (backgroundAudioSource.volume > 0f)
        {
            resumeVolume = backgroundAudioSource.volume;
        }
        else if (PlayerPrefs.HasKey(GameAudioSettingsPanel.BackgroundVolumeKey))
        {
            resumeVolume = PlayerPrefs.GetFloat(GameAudioSettingsPanel.BackgroundVolumeKey, resumeVolume);
        }

        StartFade(0f, fadeOutDuration, true);
    }

    private void FadeInIfEnabled()
    {
        if (!IsBackgroundEnabled())
        {
            StopFade();
            backgroundAudioSource.Stop();
            backgroundAudioSource.mute = true;
            return;
        }

        float targetVolume = PlayerPrefs.GetFloat(GameAudioSettingsPanel.BackgroundVolumeKey, resumeVolume);
        targetVolume = Mathf.Clamp01(targetVolume);

        backgroundAudioSource.mute = false;
        if (!backgroundAudioSource.isPlaying)
        {
            backgroundAudioSource.volume = 0f;
            backgroundAudioSource.Play();
        }

        StartFade(targetVolume, fadeInDuration, false);
    }

    private bool IsBackgroundEnabled()
    {
        return PlayerPrefs.GetInt(
            GameAudioSettingsPanel.BackgroundEnabledKey,
            backgroundAudioSource.mute ? 0 : 1) == 1;
    }

    private void StartFade(float targetVolume, float duration, bool stopAfterFade)
    {
        StopFade();
        fadeRoutine = StartCoroutine(FadeRoutine(targetVolume, duration, stopAfterFade));
    }

    private void StopFade()
    {
        if (fadeRoutine == null)
        {
            return;
        }

        StopCoroutine(fadeRoutine);
        fadeRoutine = null;
    }

    private IEnumerator FadeRoutine(float targetVolume, float duration, bool stopAfterFade)
    {
        float startVolume = backgroundAudioSource.volume;

        if (duration <= 0f)
        {
            backgroundAudioSource.volume = targetVolume;
        }
        else
        {
            float elapsed = 0f;
            while (elapsed < duration)
            {
                if (ConceptRoomPauseController.IsPauseActive)
                {
                    yield return null;
                    continue;
                }

                elapsed += Time.unscaledDeltaTime;
                float t = Mathf.Clamp01(elapsed / duration);
                backgroundAudioSource.volume = Mathf.Lerp(startVolume, targetVolume, t);
                yield return null;
            }
        }

        backgroundAudioSource.volume = targetVolume;
        if (stopAfterFade)
        {
            backgroundAudioSource.Stop();
        }

        fadeRoutine = null;
    }
}
