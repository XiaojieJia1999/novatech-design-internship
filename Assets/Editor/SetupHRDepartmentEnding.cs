using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Yarn.Unity;

public static class SetupHRDepartmentEnding
{
    private const string HRScenePath = "Assets/Scenes/HRDepartment.unity";
    private const string GameScenePath = "Assets/Scenes/GameScene.unity";
    private const string GameSceneProjectPath = "Assets/Scenes/GameSceneProject.unity";
    private const string DialogueSourceScenePath = "Assets/Scenes/RoomMechantronics.unity";
    private const string YarnProjectPath = "Assets/Yarn/ProductDesignResult/Project.yarnproject";
    private const string BackgroundPath = "Assets/Background/hr_department_office_game.png";
    private const string PlayerPrefabPath = "Assets/Prefab/Engineer.prefab";
    private const string SofiaSpritePath = "Assets/Resources/Avatars/NPCs/Npc_Sofia_HR.png";
    private const string MarrySignaturePath = "Assets/Resources/Certificates/Signatures/Signature_Marry.png";
    private const string SofiaSignaturePath = "Assets/Resources/Certificates/Signatures/Signature_Sofia.png";
    private const string EnterRoomTriggerPrefabPath = "Assets/Prefab/EnterRoomTrigger.prefab";
    private static readonly Vector2 ReturnButtonAnchorMin = new Vector2(0.21f, 0.005f);
    private static readonly Vector2 ReturnButtonAnchorMax = new Vector2(0.46f, 0.065f);
    private static readonly Vector2 SavePdfButtonAnchorMin = new Vector2(0.54f, 0.005f);
    private static readonly Vector2 SavePdfButtonAnchorMax = new Vector2(0.79f, 0.065f);

    [MenuItem("Tools/Ending/Setup HR Department Ending")]
    public static void Execute()
    {
        AssetDatabase.Refresh();
        ConfigureSpriteImporter(BackgroundPath, 2048, 100f);
        ConfigureSpriteImporter(SofiaSpritePath, 512, 600f);
        ConfigureSpriteImporter(MarrySignaturePath, 512, 100f);
        ConfigureSpriteImporter(SofiaSignaturePath, 512, 100f);

        if (AssetDatabase.LoadAssetAtPath<SceneAsset>(HRScenePath) == null)
            CreateHRDepartmentScene();
        else
            UpdateHRDepartmentScene();
        ConfigureMainHubTrigger();
        RemoveLegacyProjectHubTrigger();

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();

        Debug.Log("SetupHRDepartmentEnding: HR Department ending scene and GameScene trigger configured without rebuilding an existing HR scene.");
    }

    private static void CreateHRDepartmentScene()
    {
        Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        scene.name = "HRDepartment";

        Camera camera = CreateCamera();
        AddEscapeReturn(camera.gameObject);
        CreateBackground(camera);
        GameObject player = CreatePlayerAvatar(scene);
        GameObject sofia = CreateSofiaNpc();
        Canvas canvas = CreateCanvas();
        GameObject dialogueSystem = EnsureDialogueSystem(scene);
        DialogueRunner runner = dialogueSystem == null ? null : dialogueSystem.GetComponent<DialogueRunner>();

        if (runner != null)
            ConfigureDialogueRunner(runner);

        ConfigureSpeakerPositioning(dialogueSystem, runner, player, sofia);
        EnsureSingleEventSystem(scene, dialogueSystem);

        GameObject certificatePanel = CreateCertificatePanel(
            canvas.transform,
            out CanvasGroup certificateCanvasGroup,
            out RectTransform certificateCard,
            out Button returnButton,
            out Button savePdfButton);

        ConfigureEndingControllers(scene, runner, certificatePanel, certificateCanvasGroup, certificateCard, returnButton, savePdfButton);

        EditorSceneManager.SaveScene(scene, HRScenePath);
        AddSceneToBuildSettings(HRScenePath);
    }

    private static void UpdateHRDepartmentScene()
    {
        Scene scene = EditorSceneManager.OpenScene(HRScenePath, OpenSceneMode.Single);
        EditorSceneManager.SetActiveScene(scene);

        Camera camera = Object.FindFirstObjectByType<Camera>(FindObjectsInactive.Include);
        if (camera == null)
            camera = CreateCamera();
        AddEscapeReturn(camera.gameObject);

        GameObject player = FindSceneObjectInScene(scene, "Engineer");
        if (player == null)
            player = CreatePlayerAvatar(scene);

        GameObject sofia = FindSceneObjectInScene(scene, "Sofia");
        if (sofia == null)
            sofia = CreateSofiaNpc();
        else
            EnsureSpriteRendererIfMissing(sofia, SofiaSpritePath, -1);

        Canvas canvas = Object.FindFirstObjectByType<Canvas>(FindObjectsInactive.Include);
        if (canvas == null)
            canvas = CreateCanvas();

        GameObject dialogueSystem = FindSceneObjectInScene(scene, "Dialogue System");
        if (dialogueSystem == null)
            dialogueSystem = EnsureDialogueSystem(scene);

        DialogueRunner runner = dialogueSystem == null ? null : dialogueSystem.GetComponent<DialogueRunner>();
        if (runner != null)
            ConfigureDialogueRunner(runner);

        ConfigureSpeakerPositioning(dialogueSystem, runner, player, sofia);
        EnsureSingleEventSystem(scene, dialogueSystem);

        GameObject certificatePanel = EnsureCertificatePanel(
            canvas.transform,
            out CanvasGroup certificateCanvasGroup,
            out RectTransform certificateCard,
            out Button returnButton,
            out Button savePdfButton);

        ConfigureEndingControllers(scene, runner, certificatePanel, certificateCanvasGroup, certificateCard, returnButton, savePdfButton);

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        AddSceneToBuildSettings(HRScenePath);
    }

    private static void ConfigureEndingControllers(
        Scene scene,
        DialogueRunner runner,
        GameObject certificatePanel,
        CanvasGroup certificateCanvasGroup,
        RectTransform certificateCard,
        Button returnButton,
        Button savePdfButton)
    {
        GameObject controllerObject = FindSceneObjectInScene(scene, "HREndingSceneController");
        if (controllerObject == null)
            controllerObject = new GameObject("HREndingSceneController");

        var autoStart = controllerObject.GetComponent<AutoStartDialogueOnSceneLoad>();
        if (autoStart == null)
            autoStart = controllerObject.AddComponent<AutoStartDialogueOnSceneLoad>();

        autoStart.dialogueRunner = runner;
        autoStart.startNode = "HR_Reception";
        autoStart.lockedNode = "HR_AccessDenied";
        autoStart.startDelay = 0.2f;
        autoStart.requireBadge = false;
        autoStart.waitForSaveRestore = true;
        autoStart.requiredBadgeNumber = 10;
        EditorUtility.SetDirty(autoStart);

        var certificateController = controllerObject.GetComponent<HREndingCertificateController>();
        if (certificateController == null)
            certificateController = controllerObject.AddComponent<HREndingCertificateController>();

        certificateController.dialogueRunner = runner;
        certificateController.certificatePanel = certificatePanel;
        certificateController.certificateCanvasGroup = certificateCanvasGroup;
        certificateController.certificateCard = certificateCard;
        certificateController.pdfCaptureTarget = certificateCard;
        certificateController.returnButton = returnButton;
        certificateController.savePdfButton = savePdfButton;
        certificateController.recipientNameText = FindTextInChildren(certificatePanel, "RecipientName");
        certificateController.recipientFallbackName = "NovaTech Engineering Intern";
        certificateController.certificatePdfDefaultName = "NovaTech_Internship_Certificate.pdf";
        certificateController.returnSceneName = "GameScene";
        certificateController.requireBadge = true;
        certificateController.requiredBadgeNumber = 10;
        certificateController.showDelay = 0.35f;
        certificateController.fadeDuration = 0.45f;
        EditorUtility.SetDirty(certificateController);
        EditorUtility.SetDirty(controllerObject);
        SetupHRModuleCertificates.ApplyToScene(scene);
    }

    private static Camera CreateCamera()
    {
        var cameraObject = new GameObject("Main Camera");
        cameraObject.tag = "MainCamera";
        cameraObject.transform.position = new Vector3(0f, 0f, -10f);
        cameraObject.AddComponent<AudioListener>();

        var camera = cameraObject.AddComponent<Camera>();
        camera.clearFlags = CameraClearFlags.SolidColor;
        camera.backgroundColor = new Color(0.08f, 0.10f, 0.12f, 1f);
        camera.orthographic = true;
        camera.orthographicSize = 5f;
        return camera;
    }

    private static void AddEscapeReturn(GameObject target)
    {
        var escape = target.GetComponent<Escape>() ?? target.AddComponent<Escape>();
        escape.sceneName = "GameScene";
        EditorUtility.SetDirty(escape);
    }

    private static void CreateBackground(Camera camera)
    {
        Sprite sprite = AssetDatabase.LoadAssetAtPath<Sprite>(BackgroundPath);
        if (sprite == null)
        {
            Debug.LogError($"SetupHRDepartmentEnding: Missing background sprite at {BackgroundPath}.");
            return;
        }

        var background = new GameObject("HR Department Background");
        var renderer = background.AddComponent<SpriteRenderer>();
        renderer.sprite = sprite;
        renderer.sortingOrder = -20;

        float worldHeight = camera.orthographicSize * 2f;
        float worldWidth = worldHeight * (16f / 9f);
        Vector2 spriteSize = sprite.bounds.size;
        float scale = Mathf.Max(worldWidth / spriteSize.x, worldHeight / spriteSize.y);
        background.transform.localScale = Vector3.one * scale;
    }

    private static GameObject CreatePlayerAvatar(Scene scene)
    {
        GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PlayerPrefabPath);
        GameObject engineer = prefab == null
            ? new GameObject("Engineer")
            : (GameObject)PrefabUtility.InstantiatePrefab(prefab, scene);

        engineer.name = "Engineer";
        engineer.tag = "Player";
        engineer.transform.position = new Vector3(-2.25f, -2.55f, 0f);
        engineer.transform.localScale = Vector3.one * 1.5f;

        SpriteRenderer renderer = engineer.GetComponent<SpriteRenderer>();
        if (renderer == null)
            renderer = engineer.AddComponent<SpriteRenderer>();
        renderer.sortingOrder = -2;

        return engineer;
    }

    private static void EnsureSpriteRendererIfMissing(GameObject target, string spritePath, int sortingOrder)
    {
        if (target == null)
            return;

        SpriteRenderer renderer = target.GetComponent<SpriteRenderer>();
        if (renderer == null)
        {
            renderer = target.AddComponent<SpriteRenderer>();
            renderer.sortingOrder = sortingOrder;
        }

        if (renderer.sprite == null)
        {
            Sprite sprite = AssetDatabase.LoadAssetAtPath<Sprite>(spritePath);
            if (sprite != null)
                renderer.sprite = sprite;
        }

        EditorUtility.SetDirty(target);
    }

    private static GameObject CreateSofiaNpc()
    {
        var sofia = new GameObject("Sofia");
        sofia.name = "Sofia";
        sofia.tag = "Untagged";
        sofia.transform.position = new Vector3(2.25f, -2.25f, 0f);
        sofia.transform.localScale = Vector3.one * 1.5f;

        SpriteRenderer renderer = sofia.AddComponent<SpriteRenderer>();
        renderer.sortingOrder = -1;

        Sprite sprite = AssetDatabase.LoadAssetAtPath<Sprite>(SofiaSpritePath);
        if (sprite != null)
            renderer.sprite = sprite;

        EditorUtility.SetDirty(sofia);
        return sofia;
    }

    private static Canvas CreateCanvas()
    {
        var canvasObject = new GameObject("Canvas");
        var canvas = canvasObject.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 40;

        var scaler = canvasObject.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
        scaler.matchWidthOrHeight = 0.5f;

        canvasObject.AddComponent<GraphicRaycaster>();
        return canvas;
    }

    private static GameObject CreateCertificatePanel(
        Transform canvas,
        out CanvasGroup canvasGroup,
        out RectTransform cardRect,
        out Button returnButton,
        out Button savePdfButton)
    {
        var panel = new GameObject("CompletionCertificatePanel", typeof(RectTransform), typeof(Image), typeof(CanvasGroup));
        panel.transform.SetParent(canvas, false);

        RectTransform rect = panel.GetComponent<RectTransform>();
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;

        Image overlay = panel.GetComponent<Image>();
        overlay.color = new Color(0.02f, 0.04f, 0.06f, 0.62f);

        canvasGroup = panel.GetComponent<CanvasGroup>();
        canvasGroup.alpha = 1f;
        canvasGroup.interactable = false;
        canvasGroup.blocksRaycasts = false;

        var card = new GameObject("CertificateCard", typeof(RectTransform), typeof(Image), typeof(Shadow), typeof(Outline));
        card.transform.SetParent(panel.transform, false);
        cardRect = card.GetComponent<RectTransform>();
        cardRect.anchorMin = new Vector2(0.18f, 0.1f);
        cardRect.anchorMax = new Vector2(0.82f, 0.9f);
        cardRect.offsetMin = Vector2.zero;
        cardRect.offsetMax = Vector2.zero;

        Image cardImage = card.GetComponent<Image>();
        cardImage.color = new Color(0.97f, 0.94f, 0.84f, 0.98f);

        Shadow shadow = card.GetComponent<Shadow>();
        shadow.effectColor = new Color(0f, 0f, 0f, 0.35f);
        shadow.effectDistance = new Vector2(0f, -8f);

        Outline outline = card.GetComponent<Outline>();
        outline.effectColor = new Color(0.72f, 0.58f, 0.28f, 1f);
        outline.effectDistance = new Vector2(4f, 4f);

        CreateCertificateText(card.transform, "CompanyName", "NovaTech", 42, FontStyles.Bold, new Color(0.09f, 0.18f, 0.28f, 1f), new Vector2(0.08f, 0.86f), new Vector2(0.92f, 0.96f));
        CreateCertificateText(card.transform, "ProgramLabel", "ENGINEERING INTERNSHIP PROGRAM", 18, FontStyles.UpperCase, new Color(0.42f, 0.34f, 0.18f, 1f), new Vector2(0.08f, 0.8f), new Vector2(0.92f, 0.86f));

        CreateRule(card.transform, "TopRule", new Vector2(0.12f, 0.785f), new Vector2(0.88f, 0.79f), new Color(0.72f, 0.58f, 0.28f, 1f));

        CreateCertificateText(card.transform, "CertificateTitle", "Certificate of Completion", 54, FontStyles.Bold, new Color(0.1f, 0.12f, 0.16f, 1f), new Vector2(0.08f, 0.68f), new Vector2(0.92f, 0.78f));
        CreateCertificateText(card.transform, "AwardedToLabel", "This certificate is formally awarded to", 22, FontStyles.Normal, new Color(0.26f, 0.26f, 0.24f, 1f), new Vector2(0.08f, 0.6f), new Vector2(0.92f, 0.66f));
        CreateCertificateText(card.transform, "RecipientName", "Player Avatar Name", 38, FontStyles.Bold, new Color(0.08f, 0.18f, 0.28f, 1f), new Vector2(0.12f, 0.51f), new Vector2(0.88f, 0.6f));

        CreateRule(card.transform, "RecipientRule", new Vector2(0.23f, 0.505f), new Vector2(0.77f, 0.51f), new Color(0.72f, 0.58f, 0.28f, 0.75f));

        CreateCertificateText(
            card.transform,
            "CertificateBody",
            "For successfully completing NovaTech's onboarding, concept training, and full data-driven product design workflow with approved technical sign-off.",
            23,
            FontStyles.Normal,
            new Color(0.18f, 0.2f, 0.22f, 1f),
            new Vector2(0.15f, 0.37f),
            new Vector2(0.85f, 0.49f));

        var recognition = new GameObject("RecognitionBand", typeof(RectTransform), typeof(Image));
        recognition.transform.SetParent(card.transform, false);
        RectTransform recognitionRect = recognition.GetComponent<RectTransform>();
        recognitionRect.anchorMin = new Vector2(0.12f, 0.27f);
        recognitionRect.anchorMax = new Vector2(0.88f, 0.35f);
        recognitionRect.offsetMin = Vector2.zero;
        recognitionRect.offsetMax = Vector2.zero;
        recognition.GetComponent<Image>().color = new Color(0.08f, 0.18f, 0.28f, 0.94f);

        CreateCertificateText(
            recognition.transform,
            "RecognitionText",
            "Recognized as a confident data-driven systems engineer",
            24,
            FontStyles.Bold,
            Color.white,
            Vector2.zero,
            Vector2.one);

        CreateSeal(card.transform);
        CreateSignatureBlock(card.transform, "TechnicalSignature", "Marry", "Technical Reviewer", MarrySignaturePath, new Vector2(0.16f, 0.11f), new Vector2(0.4f, 0.23f));
        CreateSignatureBlock(card.transform, "HrSignature", "Sofia", "Human Resources", SofiaSignaturePath, new Vector2(0.6f, 0.11f), new Vector2(0.84f, 0.23f));

        returnButton = CreateReturnButton(card.transform);
        savePdfButton = CreateSavePdfButton(card.transform);
        SetEditablePreview(panel, canvasGroup);
        return panel;
    }

    private static GameObject EnsureCertificatePanel(
        Transform canvas,
        out CanvasGroup canvasGroup,
        out RectTransform cardRect,
        out Button returnButton,
        out Button savePdfButton)
    {
        GameObject panel = FindPreferredCertificatePanel(canvas);
        if (panel == null)
            return CreateCertificatePanel(canvas, out canvasGroup, out cardRect, out returnButton, out savePdfButton);

        RemoveDuplicateNamedChildrenExcept(canvas, "CompletionCertificatePanel", panel.transform);

        canvasGroup = panel.GetComponent<CanvasGroup>();
        if (canvasGroup == null)
            canvasGroup = panel.AddComponent<CanvasGroup>();

        Transform card = FindChildRecursive(panel.transform, "CertificateCard");
        cardRect = card == null
            ? panel.GetComponent<RectTransform>()
            : card.GetComponent<RectTransform>();

        Transform buttonParent = card == null ? panel.transform : card;
        RemoveDuplicateNamedChildren(buttonParent, "ReturnToMainOfficeButton");
        RemoveDuplicateNamedChildren(buttonParent, "SaveCertificatePdfButton");

        returnButton = FindChildRecursive(buttonParent, "ReturnToMainOfficeButton")?.GetComponent<Button>();
        if (returnButton == null)
            returnButton = CreateReturnButton(buttonParent);
        else
            ConfigureCertificateButton(returnButton, "Return to Main Office", ReturnButtonAnchorMin, ReturnButtonAnchorMax);

        savePdfButton = FindChildRecursive(buttonParent, "SaveCertificatePdfButton")?.GetComponent<Button>();
        if (savePdfButton == null)
            savePdfButton = CreateSavePdfButton(buttonParent);
        else
            ConfigureCertificateButton(savePdfButton, "Save PDF", SavePdfButtonAnchorMin, SavePdfButtonAnchorMax);

        Transform signatureRoot = card == null ? panel.transform : card;
        EnsureSignatureBlock(signatureRoot, "TechnicalSignature", "Marry", "Technical Reviewer", MarrySignaturePath);
        EnsureSignatureBlock(signatureRoot, "HrSignature", "Sofia", "Human Resources", SofiaSignaturePath);

        TMP_Text recipientName = FindTextInChildren(panel, "RecipientName");
        if (recipientName != null && recipientName.text == "NovaTech Engineering Intern")
        {
            recipientName.text = "Player Avatar Name";
            EditorUtility.SetDirty(recipientName);
        }

        SetEditablePreview(panel, canvasGroup);
        EditorUtility.SetDirty(panel);
        return panel;
    }

    private static TextMeshProUGUI CreateCertificateText(
        Transform parent,
        string objectName,
        string textValue,
        float fontSize,
        FontStyles fontStyle,
        Color color,
        Vector2 anchorMin,
        Vector2 anchorMax)
    {
        var textObject = new GameObject(objectName, typeof(RectTransform));
        textObject.transform.SetParent(parent, false);
        RectTransform rect = textObject.GetComponent<RectTransform>();
        rect.anchorMin = anchorMin;
        rect.anchorMax = anchorMax;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;

        var text = textObject.AddComponent<TextMeshProUGUI>();
        text.text = textValue;
        text.fontSize = fontSize;
        text.fontStyle = fontStyle;
        text.alignment = TextAlignmentOptions.Center;
        text.color = color;
        text.textWrappingMode = TextWrappingModes.Normal;
        text.raycastTarget = false;
        return text;
    }

    private static void CreateRule(Transform parent, string objectName, Vector2 anchorMin, Vector2 anchorMax, Color color)
    {
        var rule = new GameObject(objectName, typeof(RectTransform), typeof(Image));
        rule.transform.SetParent(parent, false);
        RectTransform rect = rule.GetComponent<RectTransform>();
        rect.anchorMin = anchorMin;
        rect.anchorMax = anchorMax;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
        rule.GetComponent<Image>().color = color;
    }

    private static void CreateSeal(Transform parent)
    {
        var seal = new GameObject("NovaTechSeal", typeof(RectTransform), typeof(Image), typeof(Outline));
        seal.transform.SetParent(parent, false);
        RectTransform rect = seal.GetComponent<RectTransform>();
        rect.anchorMin = new Vector2(0.44f, 0.08f);
        rect.anchorMax = new Vector2(0.56f, 0.22f);
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;

        Image image = seal.GetComponent<Image>();
        image.color = new Color(0.72f, 0.58f, 0.28f, 0.96f);

        Outline outline = seal.GetComponent<Outline>();
        outline.effectColor = new Color(0.45f, 0.31f, 0.08f, 1f);
        outline.effectDistance = new Vector2(3f, 3f);

        CreateCertificateText(seal.transform, "SealText", "NT\nHR", 24, FontStyles.Bold, Color.white, Vector2.zero, Vector2.one);
    }

    private static void CreateSignatureBlock(Transform parent, string objectName, string name, string role, string signaturePath, Vector2 anchorMin, Vector2 anchorMax)
    {
        var block = new GameObject(objectName, typeof(RectTransform));
        block.transform.SetParent(parent, false);
        RectTransform rect = block.GetComponent<RectTransform>();
        rect.anchorMin = anchorMin;
        rect.anchorMax = anchorMax;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;

        CreateSignatureImage(block.transform, signaturePath);
        CreateRule(block.transform, "SignatureLine", new Vector2(0f, 0.42f), new Vector2(1f, 0.45f), new Color(0.18f, 0.2f, 0.22f, 0.85f));
        CreateCertificateText(block.transform, "SignatureName", name, 18, FontStyles.Bold, new Color(0.1f, 0.12f, 0.16f, 1f), new Vector2(0f, 0.18f), new Vector2(1f, 0.4f));
        CreateCertificateText(block.transform, "SignatureRole", role, 15, FontStyles.Normal, new Color(0.33f, 0.31f, 0.27f, 1f), new Vector2(0f, 0f), new Vector2(1f, 0.18f));
    }

    private static void EnsureSignatureBlock(Transform parent, string objectName, string name, string role, string signaturePath)
    {
        Transform block = FindChildRecursive(parent, objectName);
        if (block == null)
            return;

        EnsureSignatureImage(block, signaturePath);
        TMP_Text typedName = FindTextInChildren(block.gameObject, "SignatureName");
        if (typedName != null)
        {
            typedName.text = name;
            typedName.fontSize = 18f;
            EditorUtility.SetDirty(typedName);
        }

        TMP_Text roleText = FindTextInChildren(block.gameObject, "SignatureRole");
        if (roleText != null)
        {
            roleText.text = role;
            roleText.fontSize = 15f;
            EditorUtility.SetDirty(roleText);
        }

        Transform line = FindChildRecursive(block, "SignatureLine");
        if (line != null)
        {
            RectTransform lineRect = line.GetComponent<RectTransform>();
            if (lineRect != null)
            {
                lineRect.anchorMin = new Vector2(0f, 0.42f);
                lineRect.anchorMax = new Vector2(1f, 0.45f);
                lineRect.offsetMin = Vector2.zero;
                lineRect.offsetMax = Vector2.zero;
                EditorUtility.SetDirty(lineRect);
            }
        }

        EditorUtility.SetDirty(block.gameObject);
    }

    private static void CreateSignatureImage(Transform parent, string signaturePath)
    {
        var imageObject = new GameObject("SignatureImage", typeof(RectTransform), typeof(Image));
        imageObject.transform.SetParent(parent, false);
        RectTransform rect = imageObject.GetComponent<RectTransform>();
        rect.anchorMin = new Vector2(0.02f, 0.42f);
        rect.anchorMax = new Vector2(0.98f, 1.08f);
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;

        Image image = imageObject.GetComponent<Image>();
        image.sprite = AssetDatabase.LoadAssetAtPath<Sprite>(signaturePath);
        image.preserveAspect = true;
        image.raycastTarget = false;
    }

    private static void EnsureSignatureImage(Transform parent, string signaturePath)
    {
        Transform existing = FindChildRecursive(parent, "SignatureImage");
        Image image = existing == null ? null : existing.GetComponent<Image>();
        if (image == null)
        {
            CreateSignatureImage(parent, signaturePath);
            return;
        }

        RectTransform rect = image.GetComponent<RectTransform>();
        rect.anchorMin = new Vector2(0.02f, 0.42f);
        rect.anchorMax = new Vector2(0.98f, 1.08f);
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
        image.sprite = AssetDatabase.LoadAssetAtPath<Sprite>(signaturePath);
        image.preserveAspect = true;
        image.raycastTarget = false;
        EditorUtility.SetDirty(image);
    }

    private static Button CreateReturnButton(Transform parent)
    {
        return CreateCertificateButton(
            parent,
            "ReturnToMainOfficeButton",
            "Return to Main Office",
            ReturnButtonAnchorMin,
            ReturnButtonAnchorMax);
    }

    private static Button CreateSavePdfButton(Transform parent)
    {
        return CreateCertificateButton(
            parent,
            "SaveCertificatePdfButton",
            "Save PDF",
            SavePdfButtonAnchorMin,
            SavePdfButtonAnchorMax);
    }

    private static Button CreateCertificateButton(Transform parent, string objectName, string label, Vector2 anchorMin, Vector2 anchorMax)
    {
        Transform existing = FindChildRecursive(parent, objectName);
        GameObject buttonObject;
        if (existing == null)
        {
            buttonObject = new GameObject(objectName, typeof(RectTransform), typeof(Image), typeof(Button));
            buttonObject.transform.SetParent(parent, false);
        }
        else
        {
            buttonObject = existing.gameObject;
            if (buttonObject.GetComponent<Image>() == null)
                buttonObject.AddComponent<Image>();
            if (buttonObject.GetComponent<Button>() == null)
                buttonObject.AddComponent<Button>();
        }

        Button button = buttonObject.GetComponent<Button>();
        ConfigureCertificateButton(button, label, anchorMin, anchorMax);
        return button;
    }

    private static void ConfigureCertificateButton(Button button, string label, Vector2 anchorMin, Vector2 anchorMax)
    {
        if (button == null)
            return;

        RectTransform rect = button.GetComponent<RectTransform>();
        rect.anchorMin = anchorMin;
        rect.anchorMax = anchorMax;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;

        Image image = button.GetComponent<Image>();
        if (image == null)
            image = button.gameObject.AddComponent<Image>();
        image.color = new Color(0.08f, 0.18f, 0.28f, 1f);

        ColorBlock colors = button.colors;
        colors.normalColor = new Color(0.08f, 0.18f, 0.28f, 1f);
        colors.highlightedColor = new Color(0.12f, 0.27f, 0.42f, 1f);
        colors.pressedColor = new Color(0.05f, 0.12f, 0.2f, 1f);
        colors.selectedColor = colors.highlightedColor;
        button.colors = colors;
        button.targetGraphic = image;

        TMP_Text labelText = FindTextInChildren(button.gameObject, "ButtonText");
        if (labelText == null)
            labelText = CreateCertificateText(button.transform, "ButtonText", label, 18, FontStyles.Bold, Color.white, Vector2.zero, Vector2.one);
        else
        {
            labelText.text = label;
            labelText.fontSize = 18f;
            labelText.fontStyle = FontStyles.Bold;
            labelText.alignment = TextAlignmentOptions.Center;
            labelText.color = Color.white;
        }

        EditorUtility.SetDirty(rect);
        EditorUtility.SetDirty(image);
        EditorUtility.SetDirty(button);
        EditorUtility.SetDirty(labelText);
    }

    private static GameObject EnsureDialogueSystem(Scene targetScene)
    {
        Scene sourceScene = EditorSceneManager.OpenScene(DialogueSourceScenePath, OpenSceneMode.Additive);
        GameObject sourceDialogueSystem = FindSceneObjectInScene(sourceScene, "Dialogue System");
        if (sourceDialogueSystem == null)
        {
            Debug.LogError("SetupHRDepartmentEnding: Could not find Dialogue System in source scene.");
            EditorSceneManager.CloseScene(sourceScene, true);
            EditorSceneManager.SetActiveScene(targetScene);
            return null;
        }

        GameObject copy = Object.Instantiate(sourceDialogueSystem);
        copy.name = "Dialogue System";
        SceneManager.MoveGameObjectToScene(copy, targetScene);
        EditorSceneManager.CloseScene(sourceScene, true);
        EditorSceneManager.SetActiveScene(targetScene);
        return copy;
    }

    private static void ConfigureDialogueRunner(DialogueRunner runner)
    {
        YarnProject yarnProject = AssetDatabase.LoadAssetAtPath<YarnProject>(YarnProjectPath);
        if (yarnProject == null)
        {
            Debug.LogError($"SetupHRDepartmentEnding: Missing Yarn project at {YarnProjectPath}.");
            return;
        }

        var serializedRunner = new SerializedObject(runner);
        SerializedProperty projectProperty = serializedRunner.FindProperty("yarnProject");
        if (projectProperty != null)
            projectProperty.objectReferenceValue = yarnProject;

        SerializedProperty autoStartProperty = serializedRunner.FindProperty("autoStart");
        if (autoStartProperty != null)
            autoStartProperty.boolValue = false;

        serializedRunner.ApplyModifiedPropertiesWithoutUndo();
        EditorUtility.SetDirty(runner);
    }

    private static void ConfigureSpeakerPositioning(GameObject dialogueSystem, DialogueRunner runner, GameObject player, GameObject sofia)
    {
        if (dialogueSystem == null)
            return;

        ChangeDialoguePosition positioner = dialogueSystem.GetComponent<ChangeDialoguePosition>();
        if (positioner == null)
            return;

        positioner.dialogueRunner = runner;
        if (positioner.speakers == null)
            positioner.speakers = new List<SpeakerEntry>();

        EnsureSpeaker(positioner.speakers, "You", player.transform);
        EnsureSpeaker(positioner.speakers, "Sofia", sofia.transform);
        EditorUtility.SetDirty(positioner);
    }

    private static void EnsureSpeaker(List<SpeakerEntry> speakers, string speakerName, Transform speakerTransform)
    {
        SpeakerEntry speaker = speakers.Find(entry => entry != null && entry.speakerName == speakerName);
        if (speaker == null)
        {
            speaker = new SpeakerEntry { speakerName = speakerName };
            speakers.Add(speaker);
        }

        speaker.speakerTransform = speakerTransform;
    }

    private static void EnsureSingleEventSystem(Scene scene, GameObject preferredRoot)
    {
        EventSystem primary = preferredRoot == null
            ? null
            : preferredRoot.GetComponentInChildren<EventSystem>(true);

        var eventSystems = new List<EventSystem>();
        foreach (EventSystem eventSystem in Resources.FindObjectsOfTypeAll<EventSystem>())
        {
            if (eventSystem == null || eventSystem.gameObject.scene != scene)
                continue;

            eventSystems.Add(eventSystem);
        }

        if (primary == null && eventSystems.Count > 0)
            primary = eventSystems[0];

        if (primary == null)
        {
            GameObject eventSystemObject = new GameObject("EventSystem");
            SceneManager.MoveGameObjectToScene(eventSystemObject, scene);
            primary = eventSystemObject.AddComponent<EventSystem>();
        }

        primary.gameObject.SetActive(true);
        primary.enabled = true;

        BaseInputModule inputModule = primary.GetComponent<BaseInputModule>();
        if (inputModule == null)
            inputModule = primary.gameObject.AddComponent<StandaloneInputModule>();
        inputModule.enabled = true;

        foreach (EventSystem eventSystem in eventSystems)
        {
            if (eventSystem == null || eventSystem == primary)
                continue;

            Object.DestroyImmediate(eventSystem.gameObject);
        }

        EditorUtility.SetDirty(primary.gameObject);
    }

    private static void ConfigureMainHubTrigger()
    {
        Scene scene = EditorSceneManager.OpenScene(GameScenePath, OpenSceneMode.Single);
        EditorSceneManager.SetActiveScene(scene);

        GameObject trigger = FindSceneObjectInScene(scene, "EnterHRDepartmentTrigger");
        if (trigger == null)
        {
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(EnterRoomTriggerPrefabPath);
            trigger = prefab == null
                ? new GameObject("EnterHRDepartmentTrigger")
                : (GameObject)PrefabUtility.InstantiatePrefab(prefab, scene);
            trigger.name = "EnterHRDepartmentTrigger";
        }

        trigger.transform.position = new Vector3(1.35f, 2.69f, 0f);
        trigger.transform.localScale = new Vector3(0.22f, 0.22f, 0.22f);

        SceneControl sceneControl = trigger.GetComponent<SceneControl>();
        if (sceneControl == null)
            sceneControl = trigger.AddComponent<SceneControl>();
        sceneControl.sceneName = "HRDepartment";
        sceneControl.playerTag = "Player";
        sceneControl.requiredBadgeNumber = 10;
        sceneControl.requiredBadgeNumbers = new[] { 10 };
        sceneControl.lockedInstruction = "Complete Concept Test and have Marry approve the final product design report before going to NovaTech Human Resources.";
        sceneControl.lockedBlinkObjectName = "EnterProjectRoomTrigger";
        sceneControl.allowPersistentResultFallback = false;
        sceneControl.enforceBadgeGate = false;
        EditorUtility.SetDirty(sceneControl);

        ObjectBlinker blinker = trigger.GetComponent<ObjectBlinker>();
        if (blinker == null)
            blinker = trigger.AddComponent<ObjectBlinker>();
        EditorUtility.SetDirty(blinker);

        Collider2D collider = trigger.GetComponent<Collider2D>();
        if (collider != null)
            collider.isTrigger = true;

        SpriteRenderer renderer = trigger.GetComponent<SpriteRenderer>();
        if (renderer != null)
        {
            renderer.sortingOrder = 4;
            renderer.color = new Color(0.45f, 0.85f, 1f, 1f);
            EditorUtility.SetDirty(renderer);
        }

        TMP_Text label = trigger.GetComponentInChildren<TMP_Text>(true);
        if (label != null)
        {
            label.text = "HR";
            EditorUtility.SetDirty(label);
        }

        EditorUtility.SetDirty(trigger);
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
    }

    private static void RemoveLegacyProjectHubTrigger()
    {
        Scene scene = EditorSceneManager.OpenScene(GameSceneProjectPath, OpenSceneMode.Single);
        EditorSceneManager.SetActiveScene(scene);

        GameObject trigger = FindSceneObjectInScene(scene, "EnterHRDepartmentTrigger");
        if (trigger != null)
        {
            Object.DestroyImmediate(trigger);
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
        }
    }

    private static void ConfigureSpriteImporter(string path, int maxTextureSize, float pixelsPerUnit)
    {
        AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
        var importer = AssetImporter.GetAtPath(path) as TextureImporter;
        if (importer == null)
        {
            Debug.LogError($"SetupHRDepartmentEnding: Missing texture importer for {path}");
            return;
        }

        importer.textureType = TextureImporterType.Sprite;
        importer.spriteImportMode = SpriteImportMode.Single;
        importer.mipmapEnabled = false;
        importer.alphaIsTransparency = true;
        importer.spritePixelsPerUnit = pixelsPerUnit;
        importer.maxTextureSize = maxTextureSize;
        importer.SaveAndReimport();
    }

    private static void AddSceneToBuildSettings(string scenePath)
    {
        var scenes = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
        foreach (EditorBuildSettingsScene existing in scenes)
        {
            if (existing.path == scenePath)
            {
                existing.enabled = true;
                EditorBuildSettings.scenes = scenes.ToArray();
                return;
            }
        }

        scenes.Add(new EditorBuildSettingsScene(scenePath, true));
        EditorBuildSettings.scenes = scenes.ToArray();
    }

    private static GameObject FindPreferredCertificatePanel(Transform canvas)
    {
        HREndingCertificateController controller =
            Object.FindFirstObjectByType<HREndingCertificateController>(FindObjectsInactive.Include);
        if (controller != null &&
            controller.certificatePanel != null &&
            controller.certificatePanel.scene == canvas.gameObject.scene)
        {
            return controller.certificatePanel;
        }

        return FindChildRecursive(canvas, "CompletionCertificatePanel")?.gameObject;
    }

    private static void SetEditablePreview(GameObject panel, CanvasGroup canvasGroup)
    {
        if (panel == null)
            return;

        panel.SetActive(true);
        panel.transform.SetAsLastSibling();
        if (canvasGroup != null)
        {
            canvasGroup.alpha = 1f;
            canvasGroup.interactable = false;
            canvasGroup.blocksRaycasts = false;
            EditorUtility.SetDirty(canvasGroup);
        }

        EditorUtility.SetDirty(panel);
    }

    private static Transform FindChildRecursive(Transform parent, string objectName)
    {
        if (parent == null)
            return null;

        if (parent.name == objectName)
            return parent;

        foreach (Transform child in parent)
        {
            Transform result = FindChildRecursive(child, objectName);
            if (result != null)
                return result;
        }

        return null;
    }

    private static TMP_Text FindTextInChildren(GameObject root, string objectName)
    {
        if (root == null)
            return null;

        foreach (TMP_Text text in root.GetComponentsInChildren<TMP_Text>(true))
        {
            if (text != null && text.name == objectName)
                return text;
        }

        return null;
    }

    private static GameObject FindSceneObjectInScene(Scene scene, string objectName)
    {
        foreach (GameObject candidate in Resources.FindObjectsOfTypeAll<GameObject>())
        {
            if (candidate == null || candidate.scene != scene)
                continue;

            if (candidate.name == objectName)
                return candidate;
        }

        return null;
    }

    private static void RemoveDuplicateNamedChildren(Transform parent, string objectName)
    {
        var matches = new List<Transform>();
        CollectChildrenByName(parent, objectName, matches);

        for (int i = 1; i < matches.Count; i++)
        {
            if (matches[i] != null)
                Object.DestroyImmediate(matches[i].gameObject);
        }
    }

    private static void RemoveDuplicateNamedChildrenExcept(Transform parent, string objectName, Transform keep)
    {
        var matches = new List<Transform>();
        CollectChildrenByName(parent, objectName, matches);

        foreach (Transform match in matches)
        {
            if (match == null || match == keep)
                continue;

            Object.DestroyImmediate(match.gameObject);
        }
    }

    private static void CollectChildrenByName(Transform parent, string objectName, List<Transform> matches)
    {
        if (parent == null)
            return;

        if (parent.name == objectName)
            matches.Add(parent);

        foreach (Transform child in parent)
            CollectChildrenByName(child, objectName, matches);
    }
}
