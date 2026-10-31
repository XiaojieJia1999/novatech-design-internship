using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class GameAudioSettingsPanel : MonoBehaviour
{
    private const string SceneName = "GameScene";
    private const string PanelName = "AudioSettingsWindow";
    public const string BackgroundVolumeKey = "AudioSettings.BackgroundVolume";
    public const string BackgroundEnabledKey = "AudioSettings.BackgroundEnabled";
    public const string TtsVolumeKey = "AudioSettings.TtsVolume";
    public const string TtsEnabledKey = "AudioSettings.TtsEnabled";
    public static bool DefaultTtsEnabled => GameAudioSettingsDefaults.HumanVoiceEnabled;
    public static bool SavedTtsEnabled => PlayerPrefs.GetInt(TtsEnabledKey, DefaultTtsEnabled ? 1 : 0) == 1;
    public static float SavedTtsVolume => PlayerPrefs.GetFloat(TtsVolumeKey, GameAudioSettingsDefaults.HumanVoiceVolume);

    [Header("References")]
    public GameObject panelRoot;
    public Slider backgroundVolumeSlider;
    public Toggle backgroundEnabledToggle;
    public Slider ttsVolumeSlider;
    public Toggle ttsEnabledToggle;

    private AudioSource backgroundAudioSource;
    private DialogueTtsController ttsController;
    private bool suppressEvents;
    private Coroutine delayedTtsApply;
    private float nextControlsRefresh;

    private void Update()
    {
        if (panelRoot == null || !panelRoot.activeInHierarchy)
        {
            nextControlsRefresh = 0f;
            return;
        }

        if (Time.unscaledTime < nextControlsRefresh) return;
        nextControlsRefresh = Time.unscaledTime + 0.25f;
        // Reflect live playback settings when reopened or changed externally.
        // RefreshControls suppresses callbacks, so observing state never saves it.
        RefreshControls();
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void InstallOnLoad()
    {
        ConfigureScene(SceneManager.GetActiveScene());
        SceneManager.sceneLoaded += (scene, _) => ConfigureScene(scene);
    }

    private static void ConfigureScene(Scene scene)
    {
        if (!string.Equals(scene.name, SceneName, System.StringComparison.OrdinalIgnoreCase))
        {
            return;
        }

        var gameManager = GameManager.Instance != null
            ? GameManager.Instance
            : FindFirstObjectByType<GameManager>();

        if (gameManager == null)
        {
            return;
        }

        var canvas = gameManager.GetComponentInChildren<Canvas>(true);
        if (canvas == null)
        {
            return;
        }

        var panel = canvas.GetComponentInChildren<GameAudioSettingsPanel>(true);
        if (panel == null)
        {
            panel = canvas.gameObject.AddComponent<GameAudioSettingsPanel>();
        }

        panel.Configure(canvas.transform, gameManager);
        panel.ApplySavedSettings();
        panel.ApplySavedTtsSettingsWhenReady();
    }

    public void Configure(Transform canvasTransform, GameManager gameManager)
    {
        backgroundAudioSource = gameManager.GetComponent<AudioSource>();
        ResolveTtsController();

        if (panelRoot == null)
        {
            Transform existing = canvasTransform.Find(PanelName);
            panelRoot = existing == null ? CreatePanel(canvasTransform) : existing.gameObject;
        }

        EnsureMovableDialog();
        EnsureTtsModeControls();
        ResolvePanelControls();
        WireControlEvents();
        panelRoot.SetActive(false);
    }

    private void EnsureTtsModeControls()
    {
        Transform dialog = panelRoot == null ? null : panelRoot.transform.Find("Panel");
        if (dialog == null || dialog.GetComponentInChildren<TtsModeControls>(true) != null) return;
        GameObject prefab = Resources.Load<GameObject>("UI/Audio/TtsModeControls");
        if (prefab == null) return;
        Instantiate(prefab, dialog, false).name = "TtsModeControls";
        foreach (TMP_Text label in dialog.GetComponentsInChildren<TMP_Text>(true))
            if (label.text == "Click outside to close") label.gameObject.SetActive(false);
    }

    private GameObject CreatePanel(Transform canvasTransform)
    {
        var overlay = CreateUIObject(PanelName, canvasTransform);
        var overlayRect = overlay.GetComponent<RectTransform>();
        overlayRect.anchorMin = Vector2.zero;
        overlayRect.anchorMax = Vector2.one;
        overlayRect.offsetMin = Vector2.zero;
        overlayRect.offsetMax = Vector2.zero;

        var overlayImage = overlay.AddComponent<Image>();
        overlayImage.color = new Color(0f, 0f, 0f, 0.45f);

        var overlayButton = overlay.AddComponent<Button>();
        overlayButton.transition = Selectable.Transition.None;

        var dialog = CreateUIObject("Panel", overlay.transform);
        var dialogRect = dialog.GetComponent<RectTransform>();
        dialogRect.anchorMin = new Vector2(0.5f, 0.5f);
        dialogRect.anchorMax = new Vector2(0.5f, 0.5f);
        dialogRect.pivot = new Vector2(0.5f, 0.5f);
        dialogRect.anchoredPosition = Vector2.zero;
        dialogRect.sizeDelta = new Vector2(520f, 360f);

        var dialogImage = dialog.AddComponent<Image>();
        dialogImage.color = new Color(0.08f, 0.09f, 0.11f, 0.96f);

        var floatingPanel = dialog.AddComponent<DashboardFloatingPanel>();
        floatingPanel.bringToFrontOnOpen = false;
        floatingPanel.dragEnabled = true;

        var dialogButton = dialog.AddComponent<Button>();
        dialogButton.transition = Selectable.Transition.None;
        dialogButton.onClick.AddListener(() => { });

        CreateLabel("Audio Settings", dialog.transform, new Vector2(0f, 135f), 30, FontStyles.Bold, TextAlignmentOptions.Center);
        CreateCloseButton(dialog.transform);

        backgroundEnabledToggle = CreateToggle("BackgroundEnabledToggle", "Background Music", dialog.transform, new Vector2(-160f, 70f));
        backgroundVolumeSlider = CreateSlider("BackgroundVolumeSlider", dialog.transform, new Vector2(95f, 70f));

        ttsEnabledToggle = CreateToggle("TtsEnabledToggle", "TTS Voice", dialog.transform, new Vector2(-160f, -15f));
        ttsVolumeSlider = CreateSlider("TtsVolumeSlider", dialog.transform, new Vector2(95f, -15f));

        CreateLabel("Click outside to close", dialog.transform, new Vector2(0f, -135f), 18, FontStyles.Normal, TextAlignmentOptions.Center);

        return overlay;
    }

    private void ResolvePanelControls()
    {
        if (panelRoot == null)
        {
            return;
        }

        if (backgroundEnabledToggle == null)
        {
            backgroundEnabledToggle = FindChildComponent<Toggle>(panelRoot.transform, "BackgroundEnabledToggle");
        }

        if (backgroundVolumeSlider == null)
        {
            backgroundVolumeSlider = FindChildComponent<Slider>(panelRoot.transform, "BackgroundVolumeSlider");
        }

        if (ttsEnabledToggle == null)
        {
            ttsEnabledToggle = FindChildComponent<Toggle>(panelRoot.transform, "TtsEnabledToggle");
        }

        if (ttsVolumeSlider == null)
        {
            ttsVolumeSlider = FindChildComponent<Slider>(panelRoot.transform, "TtsVolumeSlider");
        }
    }

    private void WireControlEvents()
    {
        if (backgroundEnabledToggle != null)
        {
            backgroundEnabledToggle.onValueChanged.RemoveListener(SetBackgroundEnabled);
            backgroundEnabledToggle.onValueChanged.AddListener(SetBackgroundEnabled);
        }

        if (backgroundVolumeSlider != null)
        {
            backgroundVolumeSlider.onValueChanged.RemoveListener(SetBackgroundVolume);
            backgroundVolumeSlider.onValueChanged.AddListener(SetBackgroundVolume);
        }

        if (ttsEnabledToggle != null)
        {
            ttsEnabledToggle.onValueChanged.RemoveListener(SetTtsEnabled);
            ttsEnabledToggle.onValueChanged.AddListener(SetTtsEnabled);
        }

        if (ttsVolumeSlider != null)
        {
            ttsVolumeSlider.onValueChanged.RemoveListener(SetTtsVolume);
            ttsVolumeSlider.onValueChanged.AddListener(SetTtsVolume);
        }
    }

    private T FindChildComponent<T>(Transform root, string childName) where T : Component
    {
        foreach (T component in root.GetComponentsInChildren<T>(true))
        {
            if (string.Equals(component.name, childName, System.StringComparison.OrdinalIgnoreCase))
            {
                return component;
            }
        }

        return null;
    }

    private void EnsureMovableDialog()
    {
        if (panelRoot == null)
        {
            return;
        }

        Transform dialog = panelRoot.transform.Find("Panel");
        if (dialog == null)
        {
            return;
        }

        var floatingPanel = dialog.GetComponent<DashboardFloatingPanel>();
        if (floatingPanel == null)
        {
            floatingPanel = dialog.gameObject.AddComponent<DashboardFloatingPanel>();
        }

        floatingPanel.bringToFrontOnOpen = false;
        floatingPanel.dragEnabled = true;
    }

    private void CreateCloseButton(Transform parent)
    {
        var close = CreateUIObject("Close", parent);
        var rect = close.GetComponent<RectTransform>();
        rect.anchorMin = new Vector2(1f, 1f);
        rect.anchorMax = new Vector2(1f, 1f);
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = new Vector2(-34f, -32f);
        rect.sizeDelta = new Vector2(42f, 42f);

        var image = close.AddComponent<Image>();
        image.color = new Color(0.16f, 0.18f, 0.22f, 1f);

        var button = close.AddComponent<Button>();
        button.targetGraphic = image;

        CreateLabel("X", close.transform, Vector2.zero, 22, FontStyles.Bold, TextAlignmentOptions.Center);
    }

    private Toggle CreateToggle(string objectName, string label, Transform parent, Vector2 position)
    {
        var toggleObject = CreateUIObject(objectName, parent);
        var rect = toggleObject.GetComponent<RectTransform>();
        rect.anchorMin = new Vector2(0.5f, 0.5f);
        rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = position;
        rect.sizeDelta = new Vector2(250f, 46f);

        var toggle = toggleObject.AddComponent<Toggle>();

        var box = CreateUIObject("Box", toggleObject.transform);
        var boxRect = box.GetComponent<RectTransform>();
        boxRect.anchorMin = new Vector2(0f, 0.5f);
        boxRect.anchorMax = new Vector2(0f, 0.5f);
        boxRect.pivot = new Vector2(0.5f, 0.5f);
        boxRect.anchoredPosition = new Vector2(22f, 0f);
        boxRect.sizeDelta = new Vector2(30f, 30f);

        var boxImage = box.AddComponent<Image>();
        boxImage.color = new Color(0.18f, 0.2f, 0.24f, 1f);
        toggle.targetGraphic = boxImage;

        var check = CreateUIObject("Checkmark", box.transform);
        var checkRect = check.GetComponent<RectTransform>();
        checkRect.anchorMin = Vector2.zero;
        checkRect.anchorMax = Vector2.one;
        checkRect.offsetMin = new Vector2(6f, 6f);
        checkRect.offsetMax = new Vector2(-6f, -6f);

        var checkImage = check.AddComponent<Image>();
        checkImage.color = new Color(0.25f, 0.74f, 0.95f, 1f);
        toggle.graphic = checkImage;

        CreateLabel(label, toggleObject.transform, new Vector2(88f, 0f), 22, FontStyles.Normal, TextAlignmentOptions.Left)
            .rectTransform.sizeDelta = new Vector2(170f, 40f);

        return toggle;
    }

    private Slider CreateSlider(string objectName, Transform parent, Vector2 position)
    {
        var sliderObject = CreateUIObject(objectName, parent);
        var rect = sliderObject.GetComponent<RectTransform>();
        rect.anchorMin = new Vector2(0.5f, 0.5f);
        rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = position;
        rect.sizeDelta = new Vector2(250f, 36f);

        var slider = sliderObject.AddComponent<Slider>();
        slider.minValue = 0f;
        slider.maxValue = 1f;
        slider.wholeNumbers = false;

        var background = CreateUIObject("Background", sliderObject.transform);
        var backgroundRect = background.GetComponent<RectTransform>();
        backgroundRect.anchorMin = new Vector2(0f, 0.5f);
        backgroundRect.anchorMax = new Vector2(1f, 0.5f);
        backgroundRect.pivot = new Vector2(0.5f, 0.5f);
        backgroundRect.offsetMin = new Vector2(0f, -5f);
        backgroundRect.offsetMax = new Vector2(0f, 5f);

        var backgroundImage = background.AddComponent<Image>();
        backgroundImage.color = new Color(0.18f, 0.2f, 0.24f, 1f);
        slider.targetGraphic = backgroundImage;

        var fillArea = CreateUIObject("Fill Area", sliderObject.transform);
        var fillAreaRect = fillArea.GetComponent<RectTransform>();
        fillAreaRect.anchorMin = new Vector2(0f, 0f);
        fillAreaRect.anchorMax = new Vector2(1f, 1f);
        fillAreaRect.offsetMin = new Vector2(0f, 0f);
        fillAreaRect.offsetMax = new Vector2(0f, 0f);

        var fill = CreateUIObject("Fill", fillArea.transform);
        var fillRect = fill.GetComponent<RectTransform>();
        fillRect.anchorMin = new Vector2(0f, 0.5f);
        fillRect.anchorMax = new Vector2(1f, 0.5f);
        fillRect.pivot = new Vector2(0.5f, 0.5f);
        fillRect.offsetMin = new Vector2(0f, -5f);
        fillRect.offsetMax = new Vector2(0f, 5f);

        var fillImage = fill.AddComponent<Image>();
        fillImage.color = new Color(0.25f, 0.74f, 0.95f, 1f);
        slider.fillRect = fillRect;

        var handle = CreateUIObject("Handle", sliderObject.transform);
        var handleRect = handle.GetComponent<RectTransform>();
        handleRect.sizeDelta = new Vector2(24f, 24f);

        var handleImage = handle.AddComponent<Image>();
        handleImage.color = Color.white;
        slider.handleRect = handleRect;
        slider.targetGraphic = handleImage;

        return slider;
    }

    private TMP_Text CreateLabel(string text, Transform parent, Vector2 position, int fontSize, FontStyles style, TextAlignmentOptions alignment)
    {
        var labelObject = CreateUIObject(text + " Label", parent);
        var rect = labelObject.GetComponent<RectTransform>();
        rect.anchorMin = new Vector2(0.5f, 0.5f);
        rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = position;
        rect.sizeDelta = new Vector2(440f, 42f);

        var label = labelObject.AddComponent<TextMeshProUGUI>();
        label.text = text;
        label.fontSize = fontSize;
        label.fontStyle = style;
        label.alignment = alignment;
        label.color = Color.white;
        label.raycastTarget = false;
        return label;
    }

    private GameObject CreateUIObject(string objectName, Transform parent)
    {
        var go = new GameObject(objectName, typeof(RectTransform));
        go.layer = parent.gameObject.layer;
        go.transform.SetParent(parent, false);
        return go;
    }

    private void ApplySavedSettings()
    {
        float backgroundVolume = PlayerPrefs.GetFloat(BackgroundVolumeKey, backgroundAudioSource != null ? backgroundAudioSource.volume : 0.6f);
        bool backgroundEnabled = PlayerPrefs.GetInt(BackgroundEnabledKey, 1) == 1;
        float ttsVolume = SavedTtsVolume;
        bool ttsEnabled = SavedTtsEnabled;

        SetBackgroundVolume(backgroundVolume);
        SetBackgroundEnabled(backgroundEnabled);
        SetTtsVolume(ttsVolume);
        SetTtsEnabled(ttsEnabled);
        RefreshControls();
    }

    private void ApplySavedTtsSettingsWhenReady()
    {
        if (delayedTtsApply != null)
        {
            StopCoroutine(delayedTtsApply);
        }

        delayedTtsApply = StartCoroutine(ApplySavedTtsSettingsWhenReadyRoutine());
    }

    private IEnumerator ApplySavedTtsSettingsWhenReadyRoutine()
    {
        for (int i = 0; i < 30; i++)
        {
            ResolveTtsController();
            if (ttsController != null)
            {
                float ttsVolume = SavedTtsVolume;
                bool ttsEnabled = SavedTtsEnabled;

                ttsController.volume = ttsVolume;
                ttsController.enableTts = ttsEnabled;
                if (ttsController.voiceAudioSource != null)
                {
                    ttsController.voiceAudioSource.volume = ttsVolume;
                }

                RefreshControls();
                delayedTtsApply = null;
                yield break;
            }

            yield return null;
        }

        delayedTtsApply = null;
    }

    private void RefreshControls()
    {
        ResolveTtsController();
        suppressEvents = true;

        if (backgroundVolumeSlider != null)
        {
            // Scene transitions temporarily fade/stop music without changing the player's setting.
            backgroundVolumeSlider.value = PlayerPrefs.GetFloat(BackgroundVolumeKey,
                backgroundAudioSource != null ? backgroundAudioSource.volume : 0.6f);
        }

        if (backgroundEnabledToggle != null)
        {
            backgroundEnabledToggle.isOn = PlayerPrefs.GetInt(BackgroundEnabledKey, 1) == 1;
        }

        if (ttsVolumeSlider != null)
        {
            ttsVolumeSlider.value = ttsController != null ? ttsController.volume : SavedTtsVolume;
        }

        if (ttsEnabledToggle != null)
        {
            ttsEnabledToggle.isOn = ttsController != null ? ttsController.enableTts
                : SavedTtsEnabled;
        }

        suppressEvents = false;
    }

    private void SetBackgroundVolume(float value)
    {
        if (suppressEvents)
        {
            return;
        }

        if (backgroundAudioSource != null)
        {
            backgroundAudioSource.volume = value;
        }

        PlayerPrefs.SetFloat(BackgroundVolumeKey, value);
        PlayerPrefs.Save();
        // Cancel/retarget any scene fade that still captures the previous volume.
        // Scene rules keep learning rooms stopped or fading toward silence.
        BackgroundMusicSceneController.RefreshActiveSceneMusicState();
    }

    private void SetBackgroundEnabled(bool enabled)
    {
        if (suppressEvents)
        {
            return;
        }

        PlayerPrefs.SetInt(BackgroundEnabledKey, enabled ? 1 : 0);
        PlayerPrefs.Save();

        if (backgroundAudioSource != null)
        {
            backgroundAudioSource.mute = !enabled;
            if (!enabled)
            {
                backgroundAudioSource.Stop();
            }
        }

        BackgroundMusicSceneController.RefreshActiveSceneMusicState();
    }

    private void SetTtsVolume(float value)
    {
        if (suppressEvents)
        {
            return;
        }

        ResolveTtsController();
        if (ttsController != null)
        {
            ttsController.volume = value;
            if (ttsController.voiceAudioSource != null)
            {
                ttsController.voiceAudioSource.volume = value;
            }
        }

        PlayerPrefs.SetFloat(TtsVolumeKey, value);
        PlayerPrefs.Save();
    }

    private void SetTtsEnabled(bool enabled)
    {
        if (suppressEvents)
        {
            return;
        }

        ResolveTtsController();
        if (ttsController != null)
        {
            ttsController.SetTtsEnabled(enabled);
        }

        PlayerPrefs.SetInt(TtsEnabledKey, enabled ? 1 : 0);
        PlayerPrefs.Save();
    }

    private void ResolveTtsController()
    {
        if (ttsController != null)
        {
            return;
        }

        foreach (var candidate in FindObjectsByType<DialogueTtsController>(FindObjectsInactive.Include, FindObjectsSortMode.InstanceID))
        {
            if (candidate.PreloadOnly) continue;
            ttsController = candidate;
            break;
        }
    }
}
