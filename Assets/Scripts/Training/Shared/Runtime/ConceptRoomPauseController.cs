using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Playables;
using UnityEngine.UI;
using UnityEngine.Video;
using Yarn.Unity;

/// <summary>
/// Provides the shared temporary room pause used by the Level 2-5 concept HUD and the
/// Level 6-10 product-design HUD. Each room's session runtime owns checkpoint persistence;
/// this component owns only input, time, audio, and presentation freezing.
/// </summary>
[DisallowMultipleComponent]
public sealed class ConceptRoomPauseController : MonoBehaviour
{
    [Header("HUD bindings")]
    [SerializeField] private Button pauseButton;
    [SerializeField] private GameObject pauseOverlayRoot;
    [SerializeField] private Button pauseOverlayBlocker;
    [SerializeField] private Button resumeButton;

    [Header("Pause behaviour")]
    [SerializeField] private bool pauseAudio = true;

    private static ConceptRoomPauseController pauseOwner;
    private static int suppressGameplayInputThroughFrame = -1;

    private readonly Dictionary<Animator, float> animatorSpeeds = new Dictionary<Animator, float>();
    private readonly Dictionary<Canvas, int> adjustedCanvasSortingOrders = new Dictionary<Canvas, int>();
    private readonly List<LineAdvancer> guardedLineAdvancers = new List<LineAdvancer>();
    private readonly Dictionary<ScrollRect, Vector2> scrollVelocities = new Dictionary<ScrollRect, Vector2>();
    private readonly List<ParticleSystem> playingParticleSystems = new List<ParticleSystem>();
    private readonly List<PlayableDirector> playingDirectors = new List<PlayableDirector>();
    private readonly List<VideoPlayer> playingVideos = new List<VideoPlayer>();

    private float previousTimeScale = 1f;
    private bool previousAudioPause;
    private bool pauseButtonWasInteractable = true;
    private bool isPaused;
    private bool inputGuardReleasePending;

    /// <summary>True only while this HUD owns the current manual room pause.</summary>
    public static bool IsPauseActive => pauseOwner != null && pauseOwner.isPaused;

    /// <summary>
    /// Blocks direct gameplay input during pause and for the rest of the resume frame,
    /// preventing the key/click used to resume from reaching Yarn or room controls.
    /// </summary>
    public static bool IsGameplayInputBlocked =>
        IsPauseActive || Time.frameCount <= suppressGameplayInputThroughFrame;

    public bool IsPaused => isPaused;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStaticState()
    {
        pauseOwner = null;
        suppressGameplayInputThroughFrame = -1;
    }

    private void Awake()
    {
        if (pauseButton != null)
            pauseButton.onClick.AddListener(PauseGame);
        if (pauseOverlayBlocker != null)
            pauseOverlayBlocker.onClick.AddListener(KeepResumeSelected);
        if (resumeButton != null)
            resumeButton.onClick.AddListener(ResumeGame);

        if (pauseOverlayRoot != null)
            pauseOverlayRoot.SetActive(false);
    }

    private void OnDisable()
    {
        if (isPaused)
            RestoreSceneState(false);

        ReleaseLineAdvancerGuards(true);
    }

    private void OnDestroy()
    {
        if (pauseButton != null)
            pauseButton.onClick.RemoveListener(PauseGame);
        if (pauseOverlayBlocker != null)
            pauseOverlayBlocker.onClick.RemoveListener(KeepResumeSelected);
        if (resumeButton != null)
            resumeButton.onClick.RemoveListener(ResumeGame);

        if (isPaused)
            RestoreSceneState(false);

        ReleaseLineAdvancerGuards(true);
    }

    private void Update()
    {
        if (isPaused || inputGuardReleasePending)
            BindLineAdvancerGuards();
    }

    private void LateUpdate()
    {
        if (inputGuardReleasePending && !IsGameplayInputBlocked)
            ReleaseLineAdvancerGuards(false);
    }

    /// <summary>Pauses scene time, sound, autonomous visuals, and all input below the overlay.</summary>
    public void PauseGame()
    {
        if (!Application.isPlaying
            || !isActiveAndEnabled
            || isPaused
            || pauseOwner != null
            || Time.timeScale <= 0f
            || pauseOverlayRoot == null
            || resumeButton == null)
        {
            return;
        }

        pauseOwner = this;
        isPaused = true;
        suppressGameplayInputThroughFrame = Mathf.Max(
            suppressGameplayInputThroughFrame,
            Time.frameCount);

        previousTimeScale = Time.timeScale;
        previousAudioPause = AudioListener.pause;
        pauseButtonWasInteractable = pauseButton == null || pauseButton.interactable;

        CaptureAndFreezeSceneVisuals();

        pauseOverlayRoot.SetActive(true);
        if (pauseButton != null)
            pauseButton.interactable = false;

        Time.timeScale = 0f;
        if (pauseAudio)
            AudioListener.pause = true;

        Canvas.ForceUpdateCanvases();
        KeepResumeSelected();
    }

    /// <summary>Restores exactly the time/audio/visual state captured by <see cref="PauseGame"/>.</summary>
    public void ResumeGame()
    {
        if (!isPaused || !ReferenceEquals(pauseOwner, this))
            return;

        RestoreSceneState(true);
    }

    private void RestoreSceneState(bool clearUiSelection)
    {
        // Keep input blocked until every Update in this frame has completed.
        suppressGameplayInputThroughFrame = Mathf.Max(
            suppressGameplayInputThroughFrame,
            Time.frameCount);

        Time.timeScale = previousTimeScale;
        if (pauseAudio)
            AudioListener.pause = previousAudioPause;

        RestoreSceneVisuals();
        inputGuardReleasePending = true;

        isPaused = false;
        if (ReferenceEquals(pauseOwner, this))
            pauseOwner = null;

        if (pauseOverlayRoot != null)
            pauseOverlayRoot.SetActive(false);
        if (pauseButton != null)
            pauseButton.interactable = pauseButtonWasInteractable;

        // Do not leave PauseButton selected: Enter would otherwise submit it again or be
        // swallowed by the global dialogue advance guard. The resume frame remains blocked.
        if (clearUiSelection && EventSystem.current != null)
            EventSystem.current.SetSelectedGameObject(null);
    }

    private void KeepResumeSelected()
    {
        if (EventSystem.current != null && resumeButton != null)
            EventSystem.current.SetSelectedGameObject(resumeButton.gameObject);
    }

    private void CaptureAndFreezeSceneVisuals()
    {
        inputGuardReleasePending = false;
        BindLineAdvancerGuards();

        adjustedCanvasSortingOrders.Clear();
        foreach (Canvas canvas in FindObjectsByType<Canvas>(
                     FindObjectsInactive.Exclude,
                     FindObjectsSortMode.None))
        {
            if (canvas == null
                || IsPartOfPauseOverlay(canvas.transform)
                || canvas.sortingOrder < short.MaxValue)
            {
                continue;
            }

            adjustedCanvasSortingOrders[canvas] = canvas.sortingOrder;
            canvas.sortingOrder = short.MaxValue - 1;
        }

        animatorSpeeds.Clear();
        foreach (Animator animator in FindObjectsByType<Animator>(
                     FindObjectsInactive.Exclude,
                     FindObjectsSortMode.None))
        {
            if (animator == null || IsPartOfPauseOverlay(animator.transform))
                continue;

            animatorSpeeds[animator] = animator.speed;
            animator.speed = 0f;
        }

        scrollVelocities.Clear();
        foreach (ScrollRect scrollRect in FindObjectsByType<ScrollRect>(
                     FindObjectsInactive.Exclude,
                     FindObjectsSortMode.None))
        {
            if (scrollRect == null || IsPartOfPauseOverlay(scrollRect.transform))
                continue;

            scrollVelocities[scrollRect] = scrollRect.velocity;
            scrollRect.StopMovement();
        }

        playingParticleSystems.Clear();
        foreach (ParticleSystem particleSystem in FindObjectsByType<ParticleSystem>(
                     FindObjectsInactive.Exclude,
                     FindObjectsSortMode.None))
        {
            if (particleSystem != null && particleSystem.isPlaying)
            {
                playingParticleSystems.Add(particleSystem);
                particleSystem.Pause(false);
            }
        }

        playingDirectors.Clear();
        foreach (PlayableDirector director in FindObjectsByType<PlayableDirector>(
                     FindObjectsInactive.Exclude,
                     FindObjectsSortMode.None))
        {
            if (director != null && director.state == PlayState.Playing)
            {
                playingDirectors.Add(director);
                director.Pause();
            }
        }

        playingVideos.Clear();
        foreach (VideoPlayer videoPlayer in FindObjectsByType<VideoPlayer>(
                     FindObjectsInactive.Exclude,
                     FindObjectsSortMode.None))
        {
            if (videoPlayer != null && videoPlayer.isPlaying)
            {
                playingVideos.Add(videoPlayer);
                videoPlayer.Pause();
            }
        }
    }

    private void RestoreSceneVisuals()
    {
        foreach (KeyValuePair<Canvas, int> entry in adjustedCanvasSortingOrders)
        {
            if (entry.Key != null)
                entry.Key.sortingOrder = entry.Value;
        }
        adjustedCanvasSortingOrders.Clear();

        foreach (KeyValuePair<Animator, float> entry in animatorSpeeds)
        {
            if (entry.Key != null)
                entry.Key.speed = entry.Value;
        }
        animatorSpeeds.Clear();

        foreach (KeyValuePair<ScrollRect, Vector2> entry in scrollVelocities)
        {
            if (entry.Key != null)
                entry.Key.velocity = entry.Value;
        }
        scrollVelocities.Clear();

        foreach (ParticleSystem particleSystem in playingParticleSystems)
        {
            if (particleSystem != null)
                particleSystem.Play(false);
        }
        playingParticleSystems.Clear();

        foreach (PlayableDirector director in playingDirectors)
        {
            if (director != null)
                director.Resume();
        }
        playingDirectors.Clear();

        foreach (VideoPlayer videoPlayer in playingVideos)
        {
            if (videoPlayer != null)
                videoPlayer.Play();
        }
        playingVideos.Clear();
    }

    private bool BlocksDialogueInput() => IsGameplayInputBlocked;

    private void BindLineAdvancerGuards()
    {
        guardedLineAdvancers.RemoveAll(advancer => advancer == null);
        foreach (LineAdvancer advancer in FindObjectsByType<LineAdvancer>(
                     FindObjectsInactive.Include,
                     FindObjectsSortMode.None))
        {
            if (advancer == null || guardedLineAdvancers.Contains(advancer))
                continue;

            // Yarn skips disabled presenters when a new line starts. Only block
            // input so pause/resume cannot make the advancer miss line state.
            advancer.AddInputBlocker(BlocksDialogueInput);
            guardedLineAdvancers.Add(advancer);
        }
    }

    private void ReleaseLineAdvancerGuards(bool preserveClosingFrame)
    {
        // A disabled/destroyed owner cannot run LateUpdate. Transfer only this
        // frame's protection to an independent guard before removing ours.
        if (preserveClosingFrame && Application.isPlaying
            && Time.frameCount <= suppressGameplayInputThroughFrame
            && guardedLineAdvancers.Count > 0)
        {
            ReleaseClosingFrameGuardAsync(
                guardedLineAdvancers.ToArray(), suppressGameplayInputThroughFrame,
                Application.exitCancellationToken).Forget();
        }

        foreach (LineAdvancer advancer in guardedLineAdvancers)
            if (advancer != null)
                advancer.RemoveInputBlocker(BlocksDialogueInput);

        guardedLineAdvancers.Clear();
        inputGuardReleasePending = false;
    }

    private static async YarnTask ReleaseClosingFrameGuardAsync(
        LineAdvancer[] advancers, int closingFrame, System.Threading.CancellationToken exitToken)
    {
        System.Func<bool> blocker = () => !exitToken.IsCancellationRequested && Time.frameCount <= closingFrame;
        foreach (LineAdvancer advancer in advancers)
            if (advancer != null)
                advancer.AddInputBlocker(blocker);

        try
        {
            while (Application.isPlaying && Time.frameCount <= closingFrame)
                await Awaitable.NextFrameAsync(exitToken);
        }
        catch (System.OperationCanceledException) when (exitToken.IsCancellationRequested)
        {
            // Play Mode can stop before another frame. Cancellation still runs
            // cleanup when domain/scene reload is disabled in the Editor.
        }
        finally
        {
            foreach (LineAdvancer advancer in advancers)
                if (advancer != null)
                    advancer.RemoveInputBlocker(blocker);
        }
    }

    private bool IsPartOfPauseOverlay(Transform candidate)
    {
        return candidate != null
            && pauseOverlayRoot != null
            && candidate.IsChildOf(pauseOverlayRoot.transform);
    }
}
