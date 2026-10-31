using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Yarn.Unity;

public class InternshipDayTransitionController : MonoBehaviour
{
    private const string GameSceneName = "GameScene";
    private const string ConceptHallTrigger = "EnterRoom2Trigger";
    private const string ProjectHallTrigger = "EnterProjectRoomTrigger";
    private const string HrHallTrigger = "EnterHRDepartmentTrigger";

    [SerializeField] private float fadeOutDuration = 0.65f;
    [SerializeField] private float holdDuration = 0.45f;
    [SerializeField] private float fadeInDuration = 0.65f;
    [SerializeField] private string arrivalDialogueNode = "InternshipDay_Arrival";
    [SerializeField] private float arrivalDialogueDelay = 0.15f;
    [SerializeField] private float arrivalDialogueWaitTimeout = 2f;

    private static InternshipDayTransitionController instance;

    private CanvasGroup canvasGroup;
    private GameObject canvasRoot;
    private TMP_Text transitionText;
    private Coroutine activeTransition;

    [YarnCommand("EndInternshipDay")]
    public static void EndInternshipDay(string routeKey)
    {
        EnsureInstance().BeginTransition(routeKey);
    }

    private static InternshipDayTransitionController EnsureInstance()
    {
        if (instance != null)
            return instance;

        instance = FindFirstObjectByType<InternshipDayTransitionController>();
        if (instance != null)
            return instance;

        var controllerObject = new GameObject("InternshipDayTransitionController");
        instance = controllerObject.AddComponent<InternshipDayTransitionController>();
        return instance;
    }

    private void Awake()
    {
        if (instance != null && instance != this)
        {
            Destroy(gameObject);
            return;
        }

        instance = this;
        DontDestroyOnLoad(gameObject);
    }

    private void BeginTransition(string routeKey)
    {
        string normalizedRoute = NormalizeRoute(routeKey);
        RequestHallBlink(normalizedRoute);
        GameManager.Instance?.HoldHallCalendarUntilDayTransitionCompletes();
        EnsureOverlay();
        transitionText.text = BuildTransitionText(normalizedRoute);

        if (activeTransition != null)
            StopCoroutine(activeTransition);

        activeTransition = StartCoroutine(TransitionRoutine());
    }

    private IEnumerator TransitionRoutine()
    {
        canvasRoot.SetActive(true);
        yield return FadeCanvas(0f, 1f, fadeOutDuration);

        yield return LoadGameScene();
        GameManager.Instance?.CommitHallCalendarAfterDayTransition();
        yield return new WaitForSecondsRealtime(holdDuration);
        yield return FadeCanvas(1f, 0f, fadeInDuration);

        canvasRoot.SetActive(false);
        yield return StartArrivalDialogueIfReady();
        activeTransition = null;
    }

    private IEnumerator StartArrivalDialogueIfReady()
    {
        if (string.IsNullOrWhiteSpace(arrivalDialogueNode) || SceneManager.GetActiveScene().name != GameSceneName)
            yield break;

        if (arrivalDialogueDelay > 0f)
            yield return new WaitForSecondsRealtime(arrivalDialogueDelay);

        float elapsed = 0f;
        DialogueRunner dialogueRunner = null;

        while (elapsed <= arrivalDialogueWaitTimeout)
        {
            dialogueRunner = FindFirstObjectByType<DialogueRunner>();
            if (dialogueRunner != null && dialogueRunner.VariableStorage != null && !dialogueRunner.IsDialogueRunning)
                break;

            elapsed += Time.unscaledDeltaTime;
            yield return null;
        }

        if (dialogueRunner == null || dialogueRunner.VariableStorage == null || dialogueRunner.IsDialogueRunning)
            yield break;

        GameManager.Instance?.PopulateInternshipArrivalDialogueVariables(dialogueRunner.VariableStorage);
        GameManager.Instance?.PreloadInternshipArrivalSpeech(dialogueRunner);

        dialogueRunner.StartDialogue(arrivalDialogueNode);
    }

    private IEnumerator LoadGameScene()
    {
        if (SceneManager.GetActiveScene().name == GameSceneName)
            yield break;

        AsyncOperation loadOperation = SceneManager.LoadSceneAsync(GameSceneName);
        while (loadOperation != null && !loadOperation.isDone)
            yield return null;
    }

    private IEnumerator FadeCanvas(float from, float to, float duration)
    {
        canvasGroup.alpha = from;

        if (duration <= 0f)
        {
            canvasGroup.alpha = to;
            yield break;
        }

        float elapsed = 0f;
        while (elapsed < duration)
        {
            elapsed += Time.unscaledDeltaTime;
            canvasGroup.alpha = Mathf.Lerp(from, to, Mathf.Clamp01(elapsed / duration));
            yield return null;
        }

        canvasGroup.alpha = to;
    }

    private void RequestHallBlink(string routeKey)
    {
        string targetName = routeKey switch
        {
            "project_start" => ProjectHallTrigger,
            "project_continue" => ProjectHallTrigger,
            "go_to_hr" => HrHallTrigger,
            _ => ConceptHallTrigger
        };

        BlinkRequestRegistry.Request(GameSceneName, targetName);
    }

    private string BuildTransitionText(string routeKey)
    {
        string dateLine = GameManager.Instance != null
            ? GameManager.Instance.BuildInternshipTransitionLabel()
            : "Next Working Day";

        return routeKey switch
        {
            "project_start" => $"Weekend Break\n{dateLine}",
            "go_to_hr" => GameManager.Instance != null
                ? $"Technical Sign-off Complete\n{GameManager.Instance.BuildInternshipCurrentDateLabel()}"
                : "Technical Sign-off Complete\nReturn to Main Hall",
            _ => dateLine
        };
    }

    private static string NormalizeRoute(string routeKey)
    {
        return string.IsNullOrWhiteSpace(routeKey)
            ? string.Empty
            : routeKey.Trim().ToLowerInvariant();
    }

    private void EnsureOverlay()
    {
        if (canvasRoot != null)
            return;

        canvasRoot = new GameObject("InternshipDayTransitionCanvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster), typeof(CanvasGroup));
        canvasRoot.transform.SetParent(transform, false);

        var canvas = canvasRoot.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 32760;

        var scaler = canvasRoot.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;

        canvasGroup = canvasRoot.GetComponent<CanvasGroup>();
        canvasGroup.alpha = 0f;
        canvasGroup.blocksRaycasts = true;

        var backgroundObject = new GameObject("FadeBackground", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        backgroundObject.transform.SetParent(canvasRoot.transform, false);
        var backgroundRect = (RectTransform)backgroundObject.transform;
        backgroundRect.anchorMin = Vector2.zero;
        backgroundRect.anchorMax = Vector2.one;
        backgroundRect.offsetMin = Vector2.zero;
        backgroundRect.offsetMax = Vector2.zero;

        var background = backgroundObject.GetComponent<Image>();
        background.color = Color.black;
        background.raycastTarget = true;

        var textObject = new GameObject("TransitionText", typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
        textObject.transform.SetParent(canvasRoot.transform, false);
        var textRect = (RectTransform)textObject.transform;
        textRect.anchorMin = new Vector2(0.2f, 0.35f);
        textRect.anchorMax = new Vector2(0.8f, 0.65f);
        textRect.offsetMin = Vector2.zero;
        textRect.offsetMax = Vector2.zero;

        transitionText = textObject.GetComponent<TMP_Text>();
        transitionText.alignment = TextAlignmentOptions.Center;
        transitionText.color = new Color(0.92f, 0.98f, 1f, 1f);
        transitionText.enableAutoSizing = true;
        transitionText.fontSizeMin = 26f;
        transitionText.fontSizeMax = 52f;
        transitionText.fontSize = 44f;
        transitionText.textWrappingMode = TextWrappingModes.Normal;
        transitionText.raycastTarget = false;

        var shadow = textObject.AddComponent<Shadow>();
        shadow.effectColor = new Color(0f, 0f, 0f, 0.7f);
        shadow.effectDistance = new Vector2(2f, -2f);
        shadow.useGraphicAlpha = true;

        canvasRoot.SetActive(false);
    }
}
