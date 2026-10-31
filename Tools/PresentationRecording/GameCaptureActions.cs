using System;
using System.Collections;
using System.IO;
using System.Linq;
using System.Reflection;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Yarn.Unity;

// External Coplay helper: compile and execute in Play Mode, never import into Assets.
// These methods operate the game's real controllers. They never award results or badges.
// Use isolated recording save slots because ordinary gameplay can autosave.
public static class GameCaptureActions
{
    const string Key = "NovaTech.Presentation.GameActions";
    const BindingFlags PrivateStatic = BindingFlags.Static | BindingFlags.NonPublic;
    static T Find<T>() where T : UnityEngine.Object => UnityEngine.Object.FindFirstObjectByType<T>();
    static GameManager Manager => GameManager.Instance ?? throw new InvalidOperationException("Load a gameplay scene first.");
    static DialogueRunner Runner => Find<DialogueRunner>();

    public static string Execute() => Inspect();
    public static string Inspect()
    {
        var player = Find<PlayerController2D>();
        var options = UnityEngine.Object.FindObjectsByType<OptionItem>(FindObjectsSortMode.None)
            .Where(x => x.isActiveAndEnabled && x.interactable).Select(TextOf);
        var buttons = UnityEngine.Object.FindObjectsByType<Button>(FindObjectsSortMode.None)
            .Where(x => x.isActiveAndEnabled && x.interactable).Take(35)
            .Select(x => x.name + " [" + TextOf(x) + "]");
        var triggers = UnityEngine.Object.FindObjectsByType<SceneControl>(FindObjectsSortMode.None)
            .Select(x => x.name + " -> " + x.sceneName + " @ " + x.transform.position);
        return "Scene: " + SceneManager.GetActiveScene().name + "\nJob: " + SessionState.GetString(Key, "idle")
            + "\nPlayer: " + (player == null ? "none" : player.transform.position.ToString())
            + "\nDialogue: " + (Runner != null && Runner.IsDialogueRunning)
            + "\nNext: " + (GameManager.Instance == null ? "" : GameManager.Instance.nextInstruction)
            + "\nOptions: " + string.Join(" | ", options)
            + "\nButtons: " + string.Join(" | ", buttons)
            + "\nDoors: " + string.Join(" | ", triggers);
    }

    static string TextOf(Component item) => string.Join(" ", item.GetComponentsInChildren<TMP_Text>(false).Select(x => x.text));

    public static string AdvanceOnce()
    {
        RequirePlay();
        if (SpeechArmed && SpeechDecision("poll") == "WAIT") return Begin("Wait for complete speech before Next", SpeechAction(() => AdvanceOnce()));
        SpeechBefore("Next:GameCaptureActions");
        EnterToAdvanceDialogue.AdvanceCurrentDialogueImmediately();
        return "Advanced through the native Next handler.";
    }

    // G2: 3 authored story lines, 4 seconds per line (start while intro is running).
    public static string G2Story() => AdvanceLines(3, 4f);
    public static string PrepareStory() => Begin("Prepare authored introduction", PrepareStoryRoutine());
    static IEnumerator PrepareStoryRoutine()
    {
        if (Runner == null || Runner.IsDialogueRunning) throw new InvalidOperationException("Expected idle GameScene dialogue runner.");
        Runner.StartDialogue("Start_Introduction");
        yield return new WaitForSecondsRealtime(.75f);
        EnterToAdvanceDialogue.AdvanceCurrentDialogueImmediately();
        yield return new WaitForSecondsRealtime(.75f);
        EnterToAdvanceDialogue.AdvanceCurrentDialogueImmediately();
        yield return new WaitForSecondsRealtime(.75f);
    }
    public static string AdvanceLines(int count, float secondsPerLine = 4f)
        => Begin("Dialogue: " + count + " lines", AdvanceRoutine(count, secondsPerLine));

    static IEnumerator AdvanceRoutine(int count, float secondsPerLine)
    {
        for (int i = 0; i < count; i++)
        {
            yield return new WaitForSecondsRealtime(Mathf.Max(.25f, secondsPerLine));
            if (Runner == null || !Runner.IsDialogueRunning || ActiveOptions().Length > 0) yield break;
            SpeechBefore("Next:StoryLines");
            EnterToAdvanceDialogue.AdvanceCurrentDialogueImmediately();
        }
    }

    static OptionItem[] ActiveOptions() => UnityEngine.Object.FindObjectsByType<OptionItem>(FindObjectsSortMode.None)
        .Where(x => x.isActiveAndEnabled && x.IsInteractable() && x.OnOptionSelected != null && !x.completionToken.IsCancellationRequested)
        .OrderBy(x => x.transform.GetSiblingIndex()).ToArray();

    public static string ChooseOption(string textContains)
    {
        RequirePlay();
        if (SpeechArmed && SpeechDecision("poll") == "WAIT") return Begin("Wait for complete speech before option", SpeechAction(() => ChooseOption(textContains)));
        SpeechBefore("Action:ChooseOption");
        var matches = ActiveOptions().Where(x => TextOf(x).IndexOf(textContains, StringComparison.OrdinalIgnoreCase) >= 0).ToArray();
        if (matches.Length != 1) throw new InvalidOperationException("Expected one visible option: " + textContains + "; found " + matches.Length);
        string text = TextOf(matches[0]);
        matches[0].InvokeOptionSelected();
        return "Selected authored option: " + text;
    }

    public static string ClickButton(string nameOrExactText)
    {
        RequirePlay();
        if (SpeechArmed && SpeechDecision("poll") == "WAIT") return Begin("Wait for complete speech before button", SpeechAction(() => ClickButton(nameOrExactText)));
        SpeechBefore("Action:Button:" + nameOrExactText);
        var matches = UnityEngine.Object.FindObjectsByType<Button>(FindObjectsSortMode.None)
            .Where(x => x.isActiveAndEnabled && x.interactable && (x.name == nameOrExactText || TextOf(x).Trim() == nameOrExactText)).ToArray();
        if (matches.Length != 1) throw new InvalidOperationException("Expected one visible button: " + nameOrExactText + "; found " + matches.Length);
        matches[0].onClick.Invoke();
        return "Clicked " + nameOrExactText;
    }

    // G3: native onboarding guide. It respects the runtime's tutorial suppression rules.
    public static string G3DashboardGuide() => Begin("Dashboard guide", GuideRoutine());
    static IEnumerator GuideRoutine()
    {
        RequireGuideSlot();
        var guide = Find<DashboardGuideController>();
        if (guide == null) throw new InvalidOperationException("Dashboard guide is absent.");
        // Replaying an existing tutorial for capture must not reset the save or the
        // user's global played flag. Startup suppression is restored synchronously.
        if (GameSaveService.IsLoadingSavedGame) throw new InvalidOperationException("Wait for saved-game restoration to finish.");
        var suppression = typeof(GameSaveService).GetField("suppressStartupTutorialsForCurrentSlot", PrivateStatic);
        bool suppressed = (bool)suppression.GetValue(null);
        try
        {
            suppression.SetValue(null, false);
            guide.ShowGuide();
        }
        finally { suppression.SetValue(null, suppressed); }
        // The first two steps require actual clicks. A direct NextStep would
        // leave the side menu closed and highlight an inactive Dashboard button.
        for (int i = 0; i < 2; i++)
        {
            yield return new WaitForSecondsRealtime(5.7f);
            yield return GuideStepRoutine();
        }
        yield return new WaitForSecondsRealtime(5.7f);
    }
    public static string GuideNext() => Begin("Click authored guide action", GuideStepRoutine());
    public static string GuideFinish() { RequireGuideSlot(); Find<DashboardGuideController>()?.SkipGuide(); return Inspect(); }
    static IEnumerator GuideStepRoutine()
    {
        RequireGuideSlot();
        var guide = Find<DashboardGuideController>();
        var flags = BindingFlags.Instance | BindingFlags.NonPublic;
        if (guide == null || !(bool)typeof(DashboardGuideController).GetField("isRunning", flags).GetValue(guide))
            throw new InvalidOperationException("The authored guide is not running.");
        var indexField = typeof(DashboardGuideController).GetField("currentStepIndex", flags);
        int index = (int)indexField.GetValue(guide);
        var step = guide.steps[index];
        var target = (RectTransform)typeof(DashboardGuideController).GetMethod("GetStepTarget", flags).Invoke(guide, new object[] { step });
        if (target == null || !target.gameObject.activeInHierarchy)
            throw new InvalidOperationException("The authored guide target is hidden; refuse its centered fallback highlight: " + step.title);
        var button = step.waitForTargetClick ? step.clickTarget ?? target.GetComponent<Button>() : guide.nextButton;
        if (button == null || !button.isActiveAndEnabled || !button.IsInteractable() || EventSystem.current == null)
            throw new InvalidOperationException("The native guide click target is not ready: " + step.title);
        SpeechBefore("Action:Guide:" + step.title);
        var rect = button.GetComponent<RectTransform>();
        var canvas = rect.GetComponentInParent<Canvas>();
        var camera = canvas == null || canvas.rootCanvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.rootCanvas.worldCamera;
        var pointer = new PointerEventData(EventSystem.current) { button = PointerEventData.InputButton.Left,
            position = RectTransformUtility.WorldToScreenPoint(camera, rect.TransformPoint(rect.rect.center)) };
        var hits = new System.Collections.Generic.List<RaycastResult>();
        EventSystem.current.RaycastAll(pointer, hits);
        if (hits.Count == 0 || hits[0].gameObject.GetComponentInParent<Button>() != button)
            throw new InvalidOperationException("The native guide button is obstructed: " + step.title);
        ExecuteEvents.Execute(button.gameObject, pointer, ExecuteEvents.pointerDownHandler);
        ExecuteEvents.Execute(button.gameObject, pointer, ExecuteEvents.pointerUpHandler);
        ExecuteEvents.Execute(button.gameObject, pointer, ExecuteEvents.pointerClickHandler);
        float deadline = Time.realtimeSinceStartup + 3f;
        while ((bool)typeof(DashboardGuideController).GetField("isRunning", flags).GetValue(guide) && (int)indexField.GetValue(guide) == index)
        {
            if (Time.realtimeSinceStartup > deadline) throw new TimeoutException("The real guide button did not advance: " + step.title);
            yield return null;
        }
        yield return null;
        Canvas.ForceUpdateCanvases();
    }
    static void RequireGuideSlot()
    {
        RequirePlay();
        string registry = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "output", "recordings", "presentation-20261027-unified", "profile-stages.tsv"));
        var stage = File.Exists(registry) ? File.ReadAllLines(registry).Select(l => l.Split('\t')).SingleOrDefault(p => p.Length > 1 && p[0] == "guide_intro") : null;
        if (stage == null || stage[1] != SaveSlotManager.ActiveSlotId || SessionState.GetString("NovaTech.PresentationRecording.Final.armedSlot", "") != SaveSlotManager.ActiveSlotId)
            throw new InvalidOperationException("Load the registered guide_intro clone for guide replay.");
    }

    // G4/G5: real controller movement, using a temporary Unity Input System gamepad.
    // The caller chooses waypoints from the current scene; no teleport, speed change or bypass.
    public static string WalkTo(string objectName)
    {
        var target = GameObject.Find(objectName);
        if (target == null) throw new InvalidOperationException("Active target not found: " + objectName);
        var collider = target.GetComponent<Collider2D>();
        Vector2 destination = collider == null ? (Vector2)target.transform.position : (Vector2)collider.bounds.center;
        return WalkToPosition(destination.x, destination.y);
    }
    public static string WalkToPosition(float x, float y, float timeout = 15f)
        => Begin("Walk toward " + new Vector2(x, y), WalkRoutine(new Vector2(x, y), timeout));
    public static string G4NavigationToConceptHall() => WalkTo("EnterRoom2Trigger");
    public static string G5SelectIoT() => WalkTo("EnterIoTRoomTrigger");
    public static string G5SelectCPS() => WalkTo("EnterCPSRoomTrigger");
    public static string G5SelectBigData() => WalkTo("EnterBigDataRoomTrigger");
    public static string G5SelectMechatronics() => WalkTo("EnterMechantronicsRoomTrigger");
    public static string WalkToMarry() => WalkTo("ResultTrigger");

    static IEnumerator WalkRoutine(Vector2 target, float timeout)
    {
        var player = Find<PlayerController2D>();
        if (player == null) throw new InvalidOperationException("PlayerController2D not found.");
        if (MovementBlockedByDialogue()) throw new InvalidOperationException("Finish the current dialogue before walking.");
        var original = player.moveAction;
        var pad = InputSystem.AddDevice<Gamepad>("PresentationCapturePad");
        var asset = ScriptableObject.CreateInstance<InputActionAsset>();
        var map = new InputActionMap("Presentation");
        asset.AddActionMap(map);
        var action = map.AddAction("PresentationMove", InputActionType.Value, pad.leftStick.path, expectedControlLayout: "Vector2");
        var reference = InputActionReference.Create(action);
        var scene = SceneManager.GetActiveScene();
        try
        {
            player.moveAction = reference;
            action.Enable();
            float end = Time.realtimeSinceStartup + Mathf.Clamp(timeout, 1, 30);
            while (player != null && SceneManager.GetActiveScene() == scene && Time.realtimeSinceStartup < end)
            {
                if (MovementBlockedByDialogue()) break;
                Vector2 delta = target - (Vector2)player.transform.position;
                if (delta.magnitude < .03f) break;
                // Slow naturally on approach to avoid oscillating around a small destination.
                Vector2 input = delta.normalized * Mathf.Clamp(delta.magnitude / .6f, .4f, 1f);
                InputSystem.QueueStateEvent(pad, new GamepadState { leftStick = input });
                yield return null;
            }
            if (player != null && SceneManager.GetActiveScene() == scene && !MovementBlockedByDialogue()
                && Vector2.Distance(target, player.transform.position) > .15f)
                throw new InvalidOperationException("Walking timed out at " + player.transform.position + ". Choose a clear waypoint around scene colliders.");
        }
        finally
        {
            if (player != null)
            {
                player.moveAction = original;
                var body = player.GetComponent<Rigidbody2D>();
                if (body != null) body.linearVelocity = Vector2.zero;
            }
            action.Disable();
            action.Dispose();
            InputSystem.RemoveDevice(pad);
            UnityEngine.Object.Destroy(reference);
            UnityEngine.Object.Destroy(asset);
        }
    }
    static bool MovementBlockedByDialogue() => Runner != null && Runner.IsDialogueRunning && !OfficeSmallTalkController.AllowsMovement(Runner);

    // Staging only: loading a real scene executes its own prerequisite/session controllers.
    // Use Day 2 or Day 4 for ProjectIntroductionRoom denial. No result values are changed.
    public static string PrepareBlockedProject()
    {
        RequirePlay();
        if (new[] { 2, 3, 4, 5 }.All(Manager.HasBadge)) throw new InvalidOperationException("This slot already qualifies for Project Introduction.");
        SceneManager.LoadSceneAsync("ProjectIntroductionRoom");
        return "Loading the real prerequisite gate. Advance its two lines, then call G6RequestBlockedTask.";
    }
    public static string G6RequestBlockedTask() => ChooseOption("I want to start Project Introduction");
    public static string OpenDashboard()
    {
        RequirePlay();
        var guide = Find<DashboardGuideController>();
        var root = guide == null ? null : guide.dashboardRoot;
        if (root == null) root = Resources.FindObjectsOfTypeAll<Transform>().FirstOrDefault(x => x.name == "Dashboard" && x.gameObject.scene.IsValid())?.gameObject;
        if (root == null) throw new InvalidOperationException("Dashboard root not found.");
        root.SetActive(true);
        Manager.RefreshUI();
        return "Opened the existing Dashboard.";
    }

    public static string G7PauseResume() => Begin("Pause/resume", PauseRoutine());
    static T PauseBinding<T>(ConceptRoomPauseController pause, string name) where T : UnityEngine.Object
        => (T)typeof(ConceptRoomPauseController).GetField(name, BindingFlags.Instance | BindingFlags.NonPublic).GetValue(pause);
    static ConceptRoomPauseController HudPauseController()
    {
        var candidates = UnityEngine.Object.FindObjectsByType<ConceptRoomPauseController>(FindObjectsSortMode.None)
            .Where(p => p.gameObject.scene == SceneManager.GetActiveScene())
            .Where(p => { var button = PauseBinding<Button>(p, "pauseButton"); return button != null && button.name == "PauseButton"; }).ToArray();
        if (candidates.Length != 1) throw new InvalidOperationException("Expected one native HUD PauseButton binding; found " + candidates.Length);
        return candidates[0];
    }
    public static string InspectPauseBindings() => string.Join("\n", UnityEngine.Object.FindObjectsByType<ConceptRoomPauseController>(FindObjectsSortMode.None)
        .Select(p => p.name + " | Pause=" + (PauseBinding<Button>(p, "pauseButton")?.name ?? "none")
            + " | Overlay=" + (PauseBinding<GameObject>(p, "pauseOverlayRoot")?.name ?? "none")
            + " | Resume=" + (PauseBinding<Button>(p, "resumeButton")?.name ?? "none") + " | IsPaused=" + p.IsPaused));
    static IEnumerator PauseRoutine()
    {
        var pause = HudPauseController();
        var pauseButton = PauseBinding<Button>(pause, "pauseButton");
        var resumeButton = PauseBinding<Button>(pause, "resumeButton");
        yield return new WaitForSecondsRealtime(2);
        if (!pauseButton.isActiveAndEnabled || !pauseButton.IsInteractable())
            throw new InvalidOperationException("The native HUD PauseButton is not available.");
        pauseButton.onClick.Invoke();
        if (!pause.IsPaused) throw new InvalidOperationException("The real pause controller declined the request.");
        yield return new WaitForSecondsRealtime(4);
        if (resumeButton == null || !resumeButton.isActiveAndEnabled || !resumeButton.IsInteractable())
            throw new InvalidOperationException("The native ResumeButton is not available.");
        resumeButton.onClick.Invoke();
        if (pause.IsPaused) throw new InvalidOperationException("The real Resume button did not release pause.");
        yield return new WaitForSecondsRealtime(4);
    }
    public static string Resume()
    {
        // Reset and exit confirmations own separate instances of the same pause class.
        // Cleanup must release the actual owner, never an arbitrary first component.
        UnityEngine.Object.FindObjectsByType<ConceptRoomPauseController>(FindObjectsSortMode.None)
            .FirstOrDefault(p => p.IsPaused)?.ResumeGame();
        return Inspect();
    }

    // G8: inspect earned score and badges in a copied progressed save; no score mutation.
    public static string G8ScoresAndBadges()
    {
        OpenDashboard();
        Manager.SetScorePanelVisible(true);
        Manager.SetLearningDetailsPanelVisible(true);
        return "Showing actual saved scores, learning progress and signed-off badges.";
    }

    // G9 must begin with a genuinely completed, first-time unsigned result at Marry.
    // This simply advances the authored review; its EndInternshipDay command owns transition.
    // A previously signed-off save correctly produces no new-day transition.
    public static string G9ContinueMarryReview() => AdvanceLines(12, 3.5f);
    public static string ReturnCompletedConceptHall()
    {
        RequirePlay();
        var session = Find<ConceptRoomSessionRuntime>();
        if (session == null || session.IsTargetedPractice || session.CurrentSession == null
            || session.CurrentSession.status != ConceptRoomSessionStatus.AwaitingReview
            || !TrainingRoomExitGuidance.IsActiveRoomCompleted)
            throw new InvalidOperationException("Complete the official unsigned lab first; its real session must be awaiting review.");
        var exit = Find<Escape>();
        if (exit == null || exit.sceneName != "GameScene2") throw new InvalidOperationException("Expected the authored concept-hall return route.");
        exit.ConfirmExit();
        return "Returned through the authored completed-room exit. Start recording before WalkToMarry: review signs the report at dialogue entry.";
    }

    // G10: normal HR reception and certificate actions; requires an eligible copied slot.
    // Off-camera setup: run only after LoadFinal has fully restored the recording clone.
    public static string PrepareHR() => Begin("Prepare authored HR final reflection", PrepareHRRoutine());
    static IEnumerator PrepareHRRoutine()
    {
        if (GameSaveService.IsLoadingSavedGame || GameSaveRuntime.IsSceneRestorePending)
            throw new InvalidOperationException("Wait for the final recording slot to finish loading.");
        if (!Manager.HasBadge(10)) throw new InvalidOperationException("Final Marry sign-off is required; select the genuine completed recording clone.");
        if (SceneManager.GetActiveScene().name != "HRDepartment")
        {
            var load = SceneManager.LoadSceneAsync("HRDepartment");
            while (!load.isDone) yield return null;
        }
        yield return GameSaveService.WaitForStartupRestoreWindow();
        yield return new WaitForSecondsRealtime(.6f);
        var hr = Find<HREndingCertificateController>();
        if (hr == null) throw new InvalidOperationException("HR certificate controller not found.");
        if (hr.IsCertificateVisible) throw new InvalidOperationException("Certificate is already visible. Re-enter HR for a fresh authored reception.");
        float deadline = Time.realtimeSinceStartup + 60f;
        while (Time.realtimeSinceStartup < deadline)
        {
            if (Runner != null && Runner.IsDialogueRunning && Runner.Dialogue.CurrentNode == hr.finalReviewNode
                && CurrentLineContains("take what I've learned here into my next project"))
                yield break;
            if (hr.IsCertificateVisible) throw new InvalidOperationException("Final reflection advanced too far; re-enter HR before capturing.");
            if (Runner != null && !Runner.IsDialogueRunning)
            {
                if (hr.servicesPanel != null && hr.servicesPanel.activeInHierarchy)
                {
                    if (hr.finalCertificateButton == null || !hr.finalCertificateButton.IsInteractable())
                        throw new InvalidOperationException("The real final-certificate button is unavailable.");
                    hr.finalCertificateButton.onClick.Invoke();
                }
                // AutoStartDialogueOnSceneLoad normally handles this. This fallback
                // starts that same authored reception if its initial idle check raced.
                else if (Time.realtimeSinceStartup > deadline - 58f)
                    Runner.StartDialogue(hr.receptionNode);
            }
            else
            {
                var options = ActiveOptions();
                if (options.Length > 0)
                {
                    var accept = options.SingleOrDefault(x => TextOf(x).IndexOf("Let's take a look", StringComparison.OrdinalIgnoreCase) >= 0);
                    if (accept == null) throw new InvalidOperationException("Unexpected HR options; inspect the actual eligibility explanation.");
                    accept.InvokeOptionSelected();
                }
                else EnterToAdvanceDialogue.AdvanceCurrentDialogueImmediately();
            }
            yield return new WaitForSecondsRealtime(.45f);
        }
        throw new TimeoutException("HR preparation did not reach the final learner reflection.");
    }
    static bool CurrentLineContains(string phrase) => UnityEngine.Object.FindObjectsByType<LinePresenter>(FindObjectsSortMode.None)
        .Any(p => p.lineText != null && p.lineText.text.IndexOf(phrase, StringComparison.OrdinalIgnoreCase) >= 0);

    // Start the 15-second Recorder take first, then invoke this entry point.
    public static string G10CaptureFinale() => Begin("Final reflection, certificate and native PDF", FinishSpeechTakeAfter(FinalCertificateTake()));
    static IEnumerator FinishSpeechTakeAfter(IEnumerator routine)
    {
        yield return routine;
        if (!SpeechArmed) yield break;
        yield return null;
        while (SpeechDecision("poll") == "WAIT") yield return null;
        var finish = AppDomain.CurrentDomain.GetData(SpeechKey + "finish") as Func<IEnumerator>;
        if (finish == null) throw new InvalidOperationException("Armed HR take has no safe Recorder completion hook.");
        yield return finish();
    }
    static IEnumerator FinalCertificateTake()
    {
        var hr = Find<HREndingCertificateController>();
        if (hr == null || Runner == null || !Runner.IsDialogueRunning || Runner.Dialogue.CurrentNode != hr.finalReviewNode
            || !CurrentLineContains("take what I've learned here into my next project"))
            throw new InvalidOperationException("Run PrepareHR and wait for completion before this take.");
        yield return new WaitForSecondsRealtime(3f);
        EnterToAdvanceDialogue.AdvanceCurrentDialogueImmediately();
        yield return new WaitForSecondsRealtime(4f);
        EnterToAdvanceDialogue.AdvanceCurrentDialogueImmediately();
        yield return new WaitForSecondsRealtime(3f);
        EnterToAdvanceDialogue.AdvanceCurrentDialogueImmediately();
        float deadline = Time.realtimeSinceStartup + 5f;
        while (!hr.IsCertificateVisible || (hr.certificateCanvasGroup != null && hr.certificateCanvasGroup.alpha < .99f))
        {
            if (Time.realtimeSinceStartup > deadline) throw new TimeoutException("The real certificate did not become visible.");
            yield return null;
        }
        yield return new WaitForSecondsRealtime(1f);
        var export = ExportPdfRoutine(hr);
        try { while (export.MoveNext()) yield return export.Current; }
        finally { (export as IDisposable)?.Dispose(); }
    }
    public static string G10AcceptCertificates() => ChooseOption("Let's take a look");
    public static string G10FinalCertificate()
    {
        var hr = Find<HREndingCertificateController>();
        if (hr == null || Runner == null || Runner.IsDialogueRunning) throw new InvalidOperationException("Finish HR reception first.");
        hr.SelectFinalCertificate();
        return "Started authored HR final reflection; advance until the certificate appears.";
    }
    public static string G10ModuleCertificate(string moduleId = "mechatronics")
    {
        var hr = Find<HREndingCertificateController>();
        if (hr == null || Runner == null || Runner.IsDialogueRunning) throw new InvalidOperationException("Finish HR reception first.");
        hr.SelectModuleCertificate(moduleId);
        return "Requested actual module certificate: " + moduleId;
    }
    public static string G10ExportPdf()
    {
        var hr = Find<HREndingCertificateController>();
        if (hr == null || !hr.IsCertificateVisible) throw new InvalidOperationException("Show the certificate before exporting.");
        return Begin("Export current certificate PDF", ExportPdfRoutine(hr));
    }

    // The production exporter hardwires a modal OS save dialog. Use the same capture
    // rectangle and PDF writer with an explicit project output path, without OS automation.
    static IEnumerator ExportPdfRoutine(HREndingCertificateController hr)
    {
        var target = hr.pdfCaptureTarget != null ? hr.pdfCaptureTarget : hr.certificateCard;
        if (target == null) throw new InvalidOperationException("Certificate capture target not found.");
        string folder = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "output", "recordings", "certificates"));
        Directory.CreateDirectory(folder);
        string path = Path.Combine(folder, DateTime.UtcNow.ToString("yyyyMMdd_HHmmss_") + hr.GetCertificatePdfFileName());
        var controls = new[] { hr.returnButton, hr.savePdfButton, hr.backToCertificatesButton }.Where(x => x != null).Select(x => x.gameObject).Distinct().ToArray();
        var states = controls.Select(x => x.activeSelf).ToArray();
        Texture2D texture = null;
        try
        {
            foreach (var control in controls) control.SetActive(false);
            Canvas.ForceUpdateCanvases();
            yield return new WaitForEndOfFrame();
            Rect rect = (Rect)typeof(ScreenshotPdfExporter).GetMethod("GetScreenRect", PrivateStatic).Invoke(null, new object[] { target });
            int x = Mathf.RoundToInt(Mathf.Clamp(rect.xMin, 0, Screen.width));
            int y = Mathf.RoundToInt(Mathf.Clamp(rect.yMin, 0, Screen.height));
            int width = Mathf.RoundToInt(Mathf.Clamp(rect.xMax, 0, Screen.width)) - x;
            int height = Mathf.RoundToInt(Mathf.Clamp(rect.yMax, 0, Screen.height)) - y;
            if (width < 1 || height < 1) throw new InvalidOperationException("Certificate is outside the Game View.");
            texture = new Texture2D(width, height, TextureFormat.RGB24, false);
            texture.ReadPixels(new Rect(x, y, width, height), 0, 0, false);
            texture.Apply(false, false);
            typeof(ScreenshotPdfExporter).GetMethod("WriteSingleImagePdf", PrivateStatic)
                .Invoke(null, new object[] { path, texture.EncodeToJPG(95), width, height, false });
            SessionState.SetString(Key + ".pdf", path);
            Debug.Log("Presentation certificate PDF: " + path);
        }
        finally
        {
            for (int i = 0; i < controls.Length; i++) if (controls[i] != null) controls[i].SetActive(states[i]);
            if (texture != null) UnityEngine.Object.Destroy(texture);
        }
    }
    public static string LastPdf() => SessionState.GetString(Key + ".pdf", "No PDF exported by this helper.");

    static void RequirePlay()
    {
        if (!Application.isPlaying) throw new InvalidOperationException("Run in Play Mode.");
    }
    static string Begin(string label, IEnumerator routine)
    {
        RequirePlay();
        Manager.StartCoroutine(Track(label, SpeechSafe(routine)));
        return "Started: " + label + ". Inspect() reports completion.";
    }
    static IEnumerator Track(string label, IEnumerator routine)
    {
        SessionState.SetString(Key, "RUNNING: " + label);
        while (true)
        {
            bool hasNext;
            object current;
            try { hasNext = routine.MoveNext(); current = hasNext ? routine.Current : null; }
            catch (Exception error)
            {
                (routine as IDisposable)?.Dispose();
                SessionState.SetString(Key, "FAILED: " + label + ": " + error.Message);
                Debug.LogException(error);
                throw;
            }
            if (!hasNext) break;
            yield return current;
        }
        (routine as IDisposable)?.Dispose();
        SessionState.SetString(Key, "DONE: " + label);
    }

    // Optional capture-only speech gate, shared across external Coplay assemblies.
    // A missing/broken armed gate fails closed; off-camera behavior is unchanged.
    const string SpeechKey = "NovaTech.PresentationRecording.Speech.";
    static bool SpeechArmed => SessionState.GetBool(SpeechKey + "armed", false);
    static string SpeechDecision(string context)
    {
        if (!SpeechArmed) return "";
        try {
            var callback = AppDomain.CurrentDomain.GetData(SpeechKey + "Gate") as Func<string, string>;
            if (callback == null) throw new InvalidOperationException("Speech take is armed but its shared gate is unavailable.");
            string result = callback(context) ?? "";
            if (result.StartsWith("ERROR", StringComparison.Ordinal)) throw new InvalidOperationException(result);
            if (result != "" && result != "WAIT") throw new InvalidOperationException("Unexpected speech gate response: " + result);
            return result;
        } catch (Exception error) { SpeechFailure(error); throw; }
    }
    static void SpeechFailure(Exception error)
    {
        SessionState.SetString(Key, "FAILED: " + error.Message);
        SessionState.SetString(Key + "status", "FAILED: " + error.Message);
        SessionState.SetString(SpeechKey + "failure", error.ToString());
    }
    static void SpeechBefore(string context)
    {
        if (SpeechDecision(context) == "WAIT") throw new InvalidOperationException("Speech-safe asynchronous wait is required before " + context);
    }
    static IEnumerator SpeechAction(Action action)
    {
        while (SpeechDecision("poll") == "WAIT") yield return null;
        action();
        yield return null; // Let a newly requested Yarn/TTS line enter the gate.
        while (SpeechDecision("poll") == "WAIT") yield return null;
    }
    static IEnumerator SpeechSafe(IEnumerator root)
    {
        var stack = new System.Collections.Generic.Stack<IEnumerator>();
        stack.Push(root);
        try {
            while (stack.Count > 0) {
                while (SpeechDecision("poll") == "WAIT") yield return null;
                var iterator = stack.Peek(); bool moved; object current;
                try { moved = iterator.MoveNext(); current = moved ? iterator.Current : null; }
                catch (Exception error) { SpeechFailure(error); throw; }
                if (!moved) { stack.Pop(); (iterator as IDisposable)?.Dispose(); continue; }
                if (current is IEnumerator nested && !(current is CustomYieldInstruction)) stack.Push(nested);
                else yield return current;
            }
            // A final Submit/Next can launch speech on the following frame.
            if (SpeechArmed) yield return null;
            while (SpeechDecision("poll") == "WAIT") yield return null;
        } finally { while (stack.Count > 0) (stack.Pop() as IDisposable)?.Dispose(); }
    }
}


