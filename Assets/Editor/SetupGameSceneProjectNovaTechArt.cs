using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Rebuilds GameSceneProject as NovaTech's Week 2 project-practice floor while
/// preserving the existing player, Marry, scene transitions, result flow, and
/// ObjectBlinker-driven progression contract.
/// </summary>
public static class SetupGameSceneProjectNovaTechArt
{
    private const string ScenePath = "Assets/Scenes/GameSceneProject.unity";
    private const string VisualRootName = "NovaTechProjectPracticeArt";
    private const string RejectedDraftRootName = "ProductDesignStudioVisuals";
    private const string BackgroundPath =
        "Assets/Art/ProductDesignHall/Backgrounds/GameSceneProject_CreativeStudio_SteppedHall_Background.png";
    private const string GuidancePath =
        "Assets/Art/ProductDesignHall/VFX/CreativeStudioFloorGuidance.png";
    private const string StatusFramePrefix =
        "Assets/Art/ProductDesignHall/VFX/CreativeStudioProjectStatus_";
    private const string StatusClipPath =
        "Assets/Art/ProductDesignHall/Animations/CreativeStudioProjectStatusLoop.anim";
    private const string StatusControllerPath =
        "Assets/Art/ProductDesignHall/Animations/CreativeStudioProjectStatusLoop.controller";
    private const string DoorPulseClipPath =
        "Assets/Art/ProductDesignHall/Animations/CreativeStudioDoorIdlePulse.anim";
    private const string DoorPulseControllerPath =
        "Assets/Art/ProductDesignHall/Animations/CreativeStudioDoorIdlePulse.controller";
    private const string FontPath =
        "Assets/TextMesh Pro/Resources/Fonts & Materials/LiberationSans SDF.asset";

    private static readonly Color SignCharcoal = Hex("40372F");
    private static readonly Color ProjectTerracotta = Hex("D86C3C");
    private static readonly Color RequirementOchre = Hex("C7933E");
    private static readonly Color FunctionSage = Hex("6E8B54");
    private static readonly Color ConceptClay = Hex("9A6B57");
    private static readonly Color TestingSienna = Hex("B8583D");
    private static readonly Color ReviewAmber = Hex("D79A32");

    private sealed class StageSpec
    {
        public string TriggerName;
        public string Label;
        public Vector2 TriggerPosition;
        public Vector2 LabelPosition;
        public float MarkerRotation;
        public Color Color;
        public float AmbientSpeed;
    }

    private static readonly StageSpec[] Stages =
    {
        new StageSpec
        {
            TriggerName = "EnterProjectIntroductionTrigger",
            Label = "DAY 06\nPROJECT INTRODUCTION",
            TriggerPosition = new Vector2(-5.05f, 2.82f),
            LabelPosition = new Vector2(-5.05f, 3.56f),
            MarkerRotation = 90f,
            Color = ProjectTerracotta,
            AmbientSpeed = 0.86f
        },
        new StageSpec
        {
            TriggerName = "EnterRequirementGenerationTrigger",
            Label = "DAY 07\nREQUIREMENTS",
            TriggerPosition = new Vector2(0f, 2.82f),
            LabelPosition = new Vector2(0f, 3.56f),
            MarkerRotation = 90f,
            Color = RequirementOchre,
            AmbientSpeed = 0.94f
        },
        new StageSpec
        {
            TriggerName = "EnterFunctionModelingTrigger",
            Label = "DAY 08\nFUNCTION MODELING",
            TriggerPosition = new Vector2(5.05f, 2.82f),
            LabelPosition = new Vector2(5.05f, 3.56f),
            MarkerRotation = 90f,
            Color = FunctionSage,
            AmbientSpeed = 1.02f
        },
        new StageSpec
        {
            TriggerName = "EnterConceptDevelopmentTrigger",
            Label = "DAY 09\nCONCEPT DEVELOPMENT",
            TriggerPosition = new Vector2(4.86f, -2.13f),
            LabelPosition = new Vector2(4.86f, -1.15f),
            MarkerRotation = 0f,
            Color = ConceptClay,
            AmbientSpeed = 1.10f
        },
        new StageSpec
        {
            TriggerName = "EnterConceptTestingTrigger",
            Label = "DAY 10\nTEST & REVIEW",
            TriggerPosition = new Vector2(-4.86f, -2.13f),
            LabelPosition = new Vector2(-4.86f, -1.15f),
            MarkerRotation = 180f,
            Color = TestingSienna,
            AmbientSpeed = 1.18f
        }
    };

    private static Sprite panelSprite;
    private static TMP_FontAsset fontAsset;
    private static Sprite backgroundSprite;
    private static Sprite guidanceSprite;
    private static Sprite[] statusFrames;
    private static AnimatorController statusController;
    private static AnimatorController doorPulseController;

    [MenuItem("Tools/Product Design/Install Creative Studio Project Practice Art")]
    public static void Execute()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
        {
            Debug.LogError("SetupGameSceneProjectNovaTechArt: Exit Play Mode before rebuilding the scene art.");
            return;
        }

        Scene scene = SceneManager.GetActiveScene();
        if (!scene.IsValid() || !string.Equals(scene.path, ScenePath, StringComparison.OrdinalIgnoreCase))
        {
            Debug.LogError(
                "SetupGameSceneProjectNovaTechArt: Open Assets/Scenes/GameSceneProject.unity first. " +
                "The tool will not switch scenes because that could discard unsaved work.");
            return;
        }

        if (!ValidateProtectedObjects(scene))
            return;

        ConfigureImageAssets();
        LoadAssets();
        if (backgroundSprite == null || guidanceSprite == null || statusFrames.Length != 4 ||
            panelSprite == null || fontAsset == null)
        {
            Debug.LogError("SetupGameSceneProjectNovaTechArt: One or more required art assets failed to import.");
            return;
        }

        CreateOrUpdateAnimationAssets();
        // Keep a user-edited review sign out of the environment tree before it
        // is rebuilt. The sign belongs to Marry's visibility/movement root.
        AttachExistingMarryReviewSign(scene, FindUnique(scene, "ResultTrigger").transform);
        RemoveAgentDraft(scene);
        RemoveLegacyEnvironment(scene);

        Transform root = RecreateVisualRoot(scene);
        Transform backgroundRoot = EnsureChild(root, "Background");
        Transform signageRoot = EnsureChild(root, "CorporateSignage");
        Transform displayRoot = EnsureChild(root, "AnimatedDisplays");
        Transform guidanceRoot = EnsureChild(root, "GuidanceSystem");
        Transform colliderRoot = EnsureChild(root, "NavigationColliders");

        CreateBackground(backgroundRoot);
        CreateProjectStatusDisplay(displayRoot);

        foreach (StageSpec stage in Stages)
        {
            GameObject trigger = FindUnique(scene, stage.TriggerName);
            ConfigureGuidanceTarget(
                trigger,
                stage.TriggerPosition,
                stage.TriggerPosition,
                stage.MarkerRotation,
                stage.Color,
                hideOwnerRenderer: true);
            CreateDoorSign(signageRoot, guidanceRoot, stage);
        }

        ConfigureMarry(scene, signageRoot);
        ConfigureExit(scene, signageRoot, guidanceRoot);
        ConfigurePlayer(scene);
        CreateNavigationColliders(colliderRoot);
        TuneGlobalLighting(scene);

        EditorUtility.SetDirty(root.gameObject);
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        AssetDatabase.SaveAssets();

        Debug.Log(
            "SetupGameSceneProjectNovaTechArt: Installed the warm C-style creative-studio floor. " +
            "Player and Marry art, five level transitions, result flow, exit flow, and blink routing were preserved.");
    }

    public static void OpenPreview()
    {
        SceneView sceneView = EditorWindow.GetWindow<SceneView>();
        sceneView.in2DMode = true;
        GameObject background = GameObject.Find(VisualRootName + "/Background/NovaTechProjectFloor");
        if (background != null)
        {
            Selection.activeGameObject = background;
            SceneView.FrameLastActiveSceneView();
        }

        sceneView.Repaint();
    }

    public static void CaptureGameCameraPreview()
    {
        Camera camera = Camera.main;
        if (camera == null)
        {
            Debug.LogError("SetupGameSceneProjectNovaTechArt: Main Camera was not found for preview capture.");
            return;
        }

        const int width = 1920;
        const int height = 1080;
        RenderTexture target = new RenderTexture(width, height, 24, RenderTextureFormat.ARGB32);
        RenderTexture previousTarget = camera.targetTexture;
        RenderTexture previousActive = RenderTexture.active;
        try
        {
            camera.targetTexture = target;
            camera.Render();
            RenderTexture.active = target;
            Texture2D image = new Texture2D(width, height, TextureFormat.RGBA32, false);
            image.ReadPixels(new Rect(0, 0, width, height), 0, 0);
            image.Apply();

            string projectRoot = Directory.GetParent(Application.dataPath).FullName;
            string outputDirectory = Path.Combine(projectRoot, "Temp", "Coplay");
            Directory.CreateDirectory(outputDirectory);
            string outputPath = Path.Combine(outputDirectory, "GameSceneProject_C_camera.png");
            File.WriteAllBytes(outputPath, image.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(image);
            Debug.Log("SetupGameSceneProjectNovaTechArt: Camera preview saved to " + outputPath);
        }
        finally
        {
            camera.targetTexture = previousTarget;
            RenderTexture.active = previousActive;
            target.Release();
            UnityEngine.Object.DestroyImmediate(target);
        }
    }

    [MenuItem("Tools/Product Design/Upgrade Corporate Signage Editing")]
    public static void UpgradeCorporateSignageEditing()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
        {
            Debug.LogError("SetupGameSceneProjectNovaTechArt: Exit Play Mode before upgrading corporate signage.");
            return;
        }

        Scene scene = SceneManager.GetActiveScene();
        if (!scene.IsValid() || !string.Equals(scene.path, ScenePath, StringComparison.OrdinalIgnoreCase))
        {
            Debug.LogError("SetupGameSceneProjectNovaTechArt: Open GameSceneProject before upgrading corporate signage.");
            return;
        }

        GameObject signageObject = GameObject.Find(VisualRootName + "/CorporateSignage");
        if (signageObject == null)
        {
            Debug.LogError("SetupGameSceneProjectNovaTechArt: CorporateSignage was not found.");
            return;
        }

        Transform signageRoot = signageObject.transform;
        foreach (StageSpec stage in Stages)
        {
            UpgradeExistingSign(
                signageRoot,
                stage.TriggerName + "_CorporateSign",
                "SignPanel",
                "SignText",
                new Vector2(2.48f, 0.72f),
                new Vector2(2.32f, 0.60f),
                42f,
                0.038f);
        }

        Transform marryRoot = FindUnique(scene, "ResultTrigger").transform;
        AttachExistingMarryReviewSign(scene, marryRoot);
        UpgradeExistingSign(
            marryRoot,
            "MarryReviewSign",
            "ReviewPanel",
            "ReviewText",
            new Vector2(2.62f, 0.66f),
            new Vector2(2.46f, 0.54f),
            40f,
            0.035f);
        UpgradeExistingSign(
            signageRoot,
            "MainOfficeExitSign",
            "ExitPanel",
            "ExitText",
            new Vector2(2.08f, 0.64f),
            new Vector2(1.92f, 0.52f),
            40f,
            0.037f);

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        Debug.Log(
            "SetupGameSceneProjectNovaTechArt: Corporate signage upgraded. " +
            "Each text object is now a child of its panel, and default text sizing is more readable.");
    }

    [MenuItem("Tools/Product Design/Preview Creative Studio Entrance Blink")]
    public static void PreviewProjectIntroductionBlink()
    {
        if (!EditorApplication.isPlaying)
        {
            Debug.LogError("SetupGameSceneProjectNovaTechArt: Enter Play Mode before previewing the entrance blink.");
            return;
        }

        Scene scene = SceneManager.GetActiveScene();
        if (!scene.IsValid() || !string.Equals(scene.path, ScenePath, StringComparison.OrdinalIgnoreCase))
        {
            Debug.LogError("SetupGameSceneProjectNovaTechArt: Open GameSceneProject before previewing the entrance blink.");
            return;
        }

        foreach (ObjectBlinker blinker in UnityEngine.Object.FindObjectsByType<ObjectBlinker>(FindObjectsSortMode.None))
            blinker.StopBlink();

        GameObject entrance = FindUnique(scene, "EnterProjectIntroductionTrigger");
        entrance.GetComponent<ObjectBlinker>().StartBlink();
        Debug.Log(
            "SetupGameSceneProjectNovaTechArt: Runtime preview started on EnterProjectIntroductionTrigger. " +
            "The generated warm studio floor marker is the visual target; Yarn and registry routing are unchanged.");
    }

    private static bool ValidateProtectedObjects(Scene scene)
    {
        string[] entranceNames = Stages.Select(stage => stage.TriggerName).ToArray();
        string[] allProtectedNames = entranceNames.Concat(new[] { "ResultTrigger", "ExitTrigger", "Engineer" }).ToArray();

        foreach (string objectName in allProtectedNames)
        {
            List<GameObject> matches = scene.GetRootGameObjects()
                .SelectMany(root => root.GetComponentsInChildren<Transform>(true))
                .Where(transform => transform.name == objectName)
                .Select(transform => transform.gameObject)
                .ToList();

            if (matches.Count != 1)
            {
                Debug.LogError(
                    $"SetupGameSceneProjectNovaTechArt: Expected exactly one object named '{objectName}', " +
                    $"but found {matches.Count}. No scene changes were applied.");
                return false;
            }
        }

        foreach (string entranceName in entranceNames)
        {
            GameObject entrance = FindUnique(scene, entranceName);
            if (!entrance.activeInHierarchy || entrance.GetComponent<ObjectBlinker>() == null ||
                entrance.GetComponent<SceneControl>() == null || entrance.GetComponent<Collider2D>() == null)
            {
                Debug.LogError(
                    $"SetupGameSceneProjectNovaTechArt: Protected entrance '{entranceName}' is missing a required " +
                    "ObjectBlinker, SceneControl, or Collider2D component.");
                return false;
            }
        }

        GameObject result = FindUnique(scene, "ResultTrigger");
        if (result.GetComponent<ObjectBlinker>() == null || result.GetComponent<ProductDesignResultTrigger>() == null ||
            result.GetComponent<SpriteRenderer>() == null)
        {
            Debug.LogError("SetupGameSceneProjectNovaTechArt: ResultTrigger must keep Marry, ObjectBlinker, and ProductDesignResultTrigger.");
            return false;
        }

        GameObject exit = FindUnique(scene, "ExitTrigger");
        if (exit.GetComponent<ObjectBlinker>() == null || exit.GetComponent<SceneControl>() == null)
        {
            Debug.LogError("SetupGameSceneProjectNovaTechArt: ExitTrigger must keep ObjectBlinker and SceneControl.");
            return false;
        }

        GameObject engineer = FindUnique(scene, "Engineer");
        if (engineer.GetComponent<PlayerController2D>() == null || engineer.GetComponent<Animator>() == null ||
            engineer.GetComponent<SpriteRenderer>() == null)
        {
            Debug.LogError("SetupGameSceneProjectNovaTechArt: Engineer must keep the existing player renderer, animator, and controller.");
            return false;
        }

        return true;
    }

    private static void ConfigureImageAssets()
    {
        ConfigureSingleSprite(BackgroundPath, 100f, false);
        ConfigureSingleSprite(GuidancePath, 100f, true);
        for (int index = 1; index <= 4; index++)
            ConfigureSingleSprite(StatusFramePrefix + index.ToString("00") + ".png", 100f, true);
    }

    private static void ConfigureSingleSprite(string path, float pixelsPerUnit, bool alphaIsTransparency)
    {
        AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
        TextureImporter importer = AssetImporter.GetAtPath(path) as TextureImporter;
        if (importer == null)
            return;

        bool changed = importer.textureType != TextureImporterType.Sprite ||
                       importer.spriteImportMode != SpriteImportMode.Single ||
                       !Mathf.Approximately(importer.spritePixelsPerUnit, pixelsPerUnit) ||
                       importer.alphaIsTransparency != alphaIsTransparency ||
                       importer.mipmapEnabled;

        importer.textureType = TextureImporterType.Sprite;
        importer.spriteImportMode = SpriteImportMode.Single;
        importer.spritePixelsPerUnit = pixelsPerUnit;
        importer.alphaIsTransparency = alphaIsTransparency;
        importer.mipmapEnabled = false;
        importer.filterMode = FilterMode.Bilinear;
        importer.textureCompression = TextureImporterCompression.Uncompressed;
        importer.maxTextureSize = 4096;

        if (changed)
            importer.SaveAndReimport();
    }

    private static void LoadAssets()
    {
        panelSprite = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UISprite.psd");
        fontAsset = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FontPath);
        backgroundSprite = AssetDatabase.LoadAssetAtPath<Sprite>(BackgroundPath);
        guidanceSprite = AssetDatabase.LoadAssetAtPath<Sprite>(GuidancePath);
        statusFrames = Enumerable.Range(1, 4)
            .Select(index => AssetDatabase.LoadAssetAtPath<Sprite>(StatusFramePrefix + index.ToString("00") + ".png"))
            .Where(sprite => sprite != null)
            .ToArray();
    }

    private static void CreateOrUpdateAnimationAssets()
    {
        AnimationClip statusClip = LoadOrCreateClip(StatusClipPath, "Creative Studio Project Status Loop");
        statusClip.frameRate = 4f;
        AnimationUtility.SetObjectReferenceCurve(
            statusClip,
            EditorCurveBinding.PPtrCurve(string.Empty, typeof(SpriteRenderer), "m_Sprite"),
            new[]
            {
                new ObjectReferenceKeyframe { time = 0f, value = statusFrames[0] },
                new ObjectReferenceKeyframe { time = 0.65f, value = statusFrames[1] },
                new ObjectReferenceKeyframe { time = 1.30f, value = statusFrames[2] },
                new ObjectReferenceKeyframe { time = 1.95f, value = statusFrames[3] },
                new ObjectReferenceKeyframe { time = 2.60f, value = statusFrames[0] }
            });
        SetClipLooping(statusClip, true);
        statusController = LoadOrCreateController(StatusControllerPath, statusClip, "StatusLoop");

        AnimationClip doorPulseClip = LoadOrCreateClip(DoorPulseClipPath, "Creative Studio Door Idle Pulse");
        doorPulseClip.frameRate = 30f;
        AnimationUtility.SetEditorCurve(
            doorPulseClip,
            EditorCurveBinding.FloatCurve(string.Empty, typeof(SpriteRenderer), "m_Color.a"),
            new AnimationCurve(
                new Keyframe(0f, 0.28f),
                new Keyframe(0.75f, 0.72f),
                new Keyframe(1.50f, 0.28f)));
        SetClipLooping(doorPulseClip, true);
        doorPulseController = LoadOrCreateController(DoorPulseControllerPath, doorPulseClip, "IdlePulse");
    }

    private static AnimationClip LoadOrCreateClip(string path, string name)
    {
        AnimationClip clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(path);
        if (clip != null)
            return clip;

        clip = new AnimationClip { name = name };
        AssetDatabase.CreateAsset(clip, path);
        return clip;
    }

    private static AnimatorController LoadOrCreateController(string path, AnimationClip clip, string stateName)
    {
        AnimatorController controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(path);
        if (controller == null)
            controller = AnimatorController.CreateAnimatorControllerAtPath(path);

        AnimatorStateMachine stateMachine = controller.layers[0].stateMachine;
        AnimatorState state = stateMachine.states
            .Select(child => child.state)
            .FirstOrDefault(candidate => candidate.name == stateName);
        if (state == null)
            state = stateMachine.AddState(stateName);

        state.motion = clip;
        stateMachine.defaultState = state;
        EditorUtility.SetDirty(controller);
        return controller;
    }

    private static void SetClipLooping(AnimationClip clip, bool loop)
    {
        SerializedObject serializedClip = new SerializedObject(clip);
        SerializedProperty settings = serializedClip.FindProperty("m_AnimationClipSettings");
        SerializedProperty loopTime = settings == null ? null : settings.FindPropertyRelative("m_LoopTime");
        if (loopTime != null)
        {
            loopTime.boolValue = loop;
            serializedClip.ApplyModifiedPropertiesWithoutUndo();
        }
        EditorUtility.SetDirty(clip);
    }

    private static void RemoveAgentDraft(Scene scene)
    {
        GameObject rejectedDraft = scene.GetRootGameObjects().FirstOrDefault(root => root.name == RejectedDraftRootName);
        if (rejectedDraft != null)
            Undo.DestroyObjectImmediate(rejectedDraft);
    }

    private static void RemoveLegacyEnvironment(Scene scene)
    {
        string[] legacyRootNames = { "Floor_0", "Square", "Square (1)", "Square (2)", "Square (3)" };
        foreach (string rootName in legacyRootNames)
        {
            GameObject target = scene.GetRootGameObjects().FirstOrDefault(root => root.name == rootName);
            if (target != null)
            {
                if (target.GetComponentInChildren<ObjectBlinker>(true) != null)
                {
                    Debug.LogError(
                        $"SetupGameSceneProjectNovaTechArt: Refused to remove legacy root '{rootName}' " +
                        "because it unexpectedly contains an ObjectBlinker.");
                    continue;
                }

                Undo.DestroyObjectImmediate(target);
            }
        }

        Dictionary<string, string> roomTriggers = new Dictionary<string, string>
        {
            { "ProjectIntroduction", "EnterProjectIntroductionTrigger" },
            { "RequirementGeneration", "EnterRequirementGenerationTrigger" },
            { "FunctionModeling", "EnterFunctionModelingTrigger" },
            { "ConceptDevelopment", "EnterConceptDevelopmentTrigger" },
            { "ConceptTesting", "EnterConceptTestingTrigger" }
        };
        foreach (KeyValuePair<string, string> roomTrigger in roomTriggers)
        {
            GameObject room = scene.GetRootGameObjects().FirstOrDefault(root => root.name == roomTrigger.Key);
            if (room == null)
                continue;

            for (int index = room.transform.childCount - 1; index >= 0; index--)
            {
                Transform child = room.transform.GetChild(index);
                if (child.name == roomTrigger.Value)
                    continue;

                if (IsLegacyRoomVisualName(child.name))
                    Undo.DestroyObjectImmediate(child.gameObject);
                else
                    Debug.LogWarning(
                        $"SetupGameSceneProjectNovaTechArt: Preserved unexpected child " +
                        $"'{roomTrigger.Key}/{child.name}' during legacy cleanup.");
            }
        }

        GameObject result = FindUnique(scene, "ResultTrigger");
        for (int index = result.transform.childCount - 1; index >= 0; index--)
        {
            Transform child = result.transform.GetChild(index);
            if (child.GetComponent<TMP_Text>() != null)
                Undo.DestroyObjectImmediate(child.gameObject);
        }
    }

    private static bool IsLegacyRoomVisualName(string objectName)
    {
        return objectName == "Square" || objectName == "Text (TMP)" ||
               objectName.StartsWith("Square (", StringComparison.Ordinal);
    }

    private static Transform RecreateVisualRoot(Scene scene)
    {
        GameObject existing = scene.GetRootGameObjects().FirstOrDefault(root => root.name == VisualRootName);
        if (existing != null)
            Undo.DestroyObjectImmediate(existing);

        GameObject created = new GameObject(VisualRootName);
        Undo.RegisterCreatedObjectUndo(created, "Create NovaTech project-practice art root");
        SceneManager.MoveGameObjectToScene(created, scene);
        created.transform.position = Vector3.zero;
        return created.transform;
    }

    private static void CreateBackground(Transform parent)
    {
        GameObject created = new GameObject("NovaTechProjectFloor", typeof(SpriteRenderer));
        created.transform.SetParent(parent, false);
        created.transform.position = Vector3.zero;
        created.transform.localScale = Vector3.one * (10f / backgroundSprite.bounds.size.y);

        SpriteRenderer renderer = created.GetComponent<SpriteRenderer>();
        renderer.sprite = backgroundSprite;
        renderer.sortingOrder = -100;
        renderer.color = Color.white;
    }

    private static void CreateProjectStatusDisplay(Transform parent)
    {
        GameObject created = new GameObject("ProjectStatusDisplay", typeof(SpriteRenderer), typeof(Animator));
        created.transform.SetParent(parent, false);
        created.transform.position = new Vector3(0f, 0.42f, 0f);

        SpriteRenderer renderer = created.GetComponent<SpriteRenderer>();
        renderer.sprite = statusFrames[0];
        renderer.sortingOrder = -8;
        renderer.color = new Color(1f, 1f, 1f, 0.94f);
        SetWorldSpriteWidth(created.transform, renderer.sprite, 1.10f);

        Animator animator = created.GetComponent<Animator>();
        animator.runtimeAnimatorController = statusController;
        animator.speed = 0.78f;
    }

    private static void CreateDoorSign(Transform signageParent, Transform guidanceParent, StageSpec stage)
    {
        Transform signRoot = EnsureChild(signageParent, stage.TriggerName + "_CorporateSign");
        GameObject panel = CreatePanel(
            signRoot,
            "SignPanel",
            new Vector3(stage.LabelPosition.x, stage.LabelPosition.y, 0f),
            new Vector2(2.48f, 0.72f),
            new Color(SignCharcoal.r, SignCharcoal.g, SignCharcoal.b, 0.86f),
            -10);
        CreateWorldText(
            panel.transform,
            "SignText",
            stage.Label,
            Vector3.zero,
            new Vector2(2.32f, 0.60f),
            42f,
            0.038f,
            Color.white,
            -8);

        GameObject pulse = CreatePanel(
            guidanceParent,
            stage.TriggerName + "_AmbientStatusBar",
            new Vector3(stage.LabelPosition.x, stage.LabelPosition.y - 0.285f, 0f),
            new Vector2(1.22f, 0.05f),
            new Color(stage.Color.r, stage.Color.g, stage.Color.b, 0.36f),
            -7);
        Animator animator = pulse.AddComponent<Animator>();
        animator.runtimeAnimatorController = doorPulseController;
        animator.speed = stage.AmbientSpeed;
    }

    private static void ConfigureMarry(Scene scene, Transform signageParent)
    {
        GameObject result = FindUnique(scene, "ResultTrigger");
        Vector2 marryPosition = new Vector2(1.65f, -0.15f);
        Vector2 markerPosition = new Vector2(1.65f, -0.95f);
        ConfigureGuidanceTarget(
            result,
            marryPosition,
            markerPosition,
            90f,
            ReviewAmber,
            hideOwnerRenderer: false);

        SpriteRenderer marryRenderer = result.GetComponent<SpriteRenderer>();
        marryRenderer.sortingOrder = 12;
        EditorUtility.SetDirty(marryRenderer);

        EnsureMarryReviewSign(scene, result.transform, signageParent);
    }

    private static Transform AttachExistingMarryReviewSign(Scene scene, Transform marryRoot)
    {
        Transform existing = scene.GetRootGameObjects()
            .SelectMany(root => root.GetComponentsInChildren<Transform>(true))
            .Where(transform => transform.name == "MarryReviewSign")
            .SingleOrDefault();
        if (existing != null && existing.parent != marryRoot)
            Undo.SetTransformParent(existing, marryRoot, "Attach Marry review sign");
        return existing;
    }

    private static void EnsureMarryReviewSign(Scene scene, Transform marryRoot, Transform signageParent)
    {
        // Repeated installs must reuse the nested sign, including manual text
        // and layout edits, rather than creating an independent duplicate.
        if (AttachExistingMarryReviewSign(scene, marryRoot) != null)
            return;

        // Create at the original world scale before parenting: Marry's root
        // currently has scale 4, so SetParent(..., false) would enlarge the sign.
        Transform signRoot = EnsureChild(signageParent, "MarryReviewSign");
        GameObject panel = CreatePanel(
            signRoot,
            "ReviewPanel",
            new Vector3(1.65f, -1.46f, 0f),
            new Vector2(2.62f, 0.66f),
            new Color(SignCharcoal.r, SignCharcoal.g, SignCharcoal.b, 0.84f),
            -10);
        CreateWorldText(
            panel.transform,
            "ReviewText",
            "MARRY · PROJECT REVIEW",
            Vector3.zero,
            new Vector2(2.46f, 0.54f),
            40f,
            0.035f,
            Color.white,
            -8);
        Undo.SetTransformParent(signRoot, marryRoot, "Attach Marry review sign");
    }

    private static void ConfigureExit(Scene scene, Transform signageParent, Transform guidanceParent)
    {
        GameObject exit = FindUnique(scene, "ExitTrigger");
        Vector2 exitPosition = new Vector2(0f, -4.02f);
        ConfigureGuidanceTarget(
            exit,
            exitPosition,
            exitPosition,
            -90f,
            ProjectTerracotta,
            hideOwnerRenderer: true);

        Transform signRoot = EnsureChild(signageParent, "MainOfficeExitSign");
        GameObject panel = CreatePanel(
            signRoot,
            "ExitPanel",
            new Vector3(0f, -3.35f, 0f),
            new Vector2(2.08f, 0.64f),
            new Color(SignCharcoal.r, SignCharcoal.g, SignCharcoal.b, 0.86f),
            -10);
        CreateWorldText(
            panel.transform,
            "ExitText",
            "MAIN OFFICE",
            Vector3.zero,
            new Vector2(1.92f, 0.52f),
            40f,
            0.037f,
            Color.white,
            -8);

        GameObject pulse = CreatePanel(
            guidanceParent,
            "MainOfficeExit_AmbientStatusBar",
            new Vector3(0f, -3.56f, 0f),
            new Vector2(1.18f, 0.055f),
            new Color(ProjectTerracotta.r, ProjectTerracotta.g, ProjectTerracotta.b, 0.34f),
            -7);
        Animator animator = pulse.AddComponent<Animator>();
        animator.runtimeAnimatorController = doorPulseController;
        animator.speed = 0.82f;
    }

    private static void ConfigurePlayer(Scene scene)
    {
        GameObject engineer = FindUnique(scene, "Engineer");
        engineer.transform.position = new Vector3(-0.85f, -2.72f, engineer.transform.position.z);
        SpriteRenderer renderer = engineer.GetComponent<SpriteRenderer>();
        renderer.sortingOrder = 12;
        EditorUtility.SetDirty(engineer.transform);
        EditorUtility.SetDirty(renderer);
    }

    private static void ConfigureGuidanceTarget(
        GameObject owner,
        Vector2 ownerPosition,
        Vector2 visualPosition,
        float markerRotation,
        Color accentColor,
        bool hideOwnerRenderer)
    {
        owner.transform.position = new Vector3(ownerPosition.x, ownerPosition.y, owner.transform.position.z);

        Transform oldVisual = owner.transform.Find("NovaTechGuidanceVisual");
        if (oldVisual != null)
            Undo.DestroyObjectImmediate(oldVisual.gameObject);

        GameObject visual = new GameObject("NovaTechGuidanceVisual", typeof(SpriteRenderer));
        visual.transform.SetParent(owner.transform, false);
        visual.transform.position = new Vector3(visualPosition.x, visualPosition.y, 0f);
        visual.transform.rotation = Quaternion.Euler(0f, 0f, markerRotation);

        SpriteRenderer visualRenderer = visual.GetComponent<SpriteRenderer>();
        visualRenderer.sprite = guidanceSprite;
        visualRenderer.sortingOrder = 4;
        visualRenderer.color = new Color(1f, 1f, 1f, 0.80f);
        SetWorldSpriteWidth(visual.transform, guidanceSprite, 0.58f);

        SpriteRenderer ownerRenderer = owner.GetComponent<SpriteRenderer>();
        if (hideOwnerRenderer && ownerRenderer != null)
            Undo.DestroyObjectImmediate(ownerRenderer);

        ObjectBlinker blinker = owner.GetComponent<ObjectBlinker>();
        SerializedObject serializedBlinker = new SerializedObject(blinker);
        SetObjectReference(serializedBlinker, "visualTarget", visualRenderer);
        SetFloat(serializedBlinker, "blinkSpeed", 2.05f);
        SetColor(serializedBlinker, "highlightColor", Color.white);
        SetFloat(serializedBlinker, "highlightAmount", 0.96f);
        SetColor(serializedBlinker, "glowColor", accentColor);
        SetFloat(serializedBlinker, "minGlowAlpha", 0.04f);
        SetFloat(serializedBlinker, "maxGlowAlpha", 0.85f);
        SetFloat(serializedBlinker, "glowScale", 1.50f);
        SetFloat(serializedBlinker, "pulseScaleAmount", 0.18f);
        SetFloat(serializedBlinker, "minLightIntensity", 0.08f);
        SetFloat(serializedBlinker, "maxLightIntensity", 2.00f);
        SetFloat(serializedBlinker, "lightInnerRadius", 0.18f);
        SetFloat(serializedBlinker, "lightOuterRadius", 1.55f);
        serializedBlinker.ApplyModifiedPropertiesWithoutUndo();

        EditorUtility.SetDirty(owner.transform);
        EditorUtility.SetDirty(blinker);
    }

    private static void CreateNavigationColliders(Transform parent)
    {
        CreateBoxCollider(parent, "Boundary_Top", new Vector2(0f, 4.82f), new Vector2(17.4f, 0.42f));
        CreateBoxCollider(parent, "Boundary_Bottom", new Vector2(0f, -4.82f), new Vector2(17.4f, 0.42f));
        CreateBoxCollider(parent, "Boundary_Left", new Vector2(-8.66f, 0f), new Vector2(0.42f, 9.7f));
        CreateBoxCollider(parent, "Boundary_Right", new Vector2(8.66f, 0f), new Vector2(0.42f, 9.7f));

        CreateBoxCollider(parent, "SharedProjectTable", new Vector2(0f, -0.02f), new Vector2(2.48f, 1.02f));
        AddMissingWallColliders(parent, parent.parent.Find("Background/NovaTechProjectFloor").GetComponent<SpriteRenderer>());
    }

    [MenuItem("Tools/Product Design/Add Missing GameSceneProject Wall Colliders")]
    public static void AddMissingWallColliders()
    {
        Scene scene = SceneManager.GetActiveScene();
        if (EditorApplication.isPlayingOrWillChangePlaymode || scene.path != ScenePath)
            throw new InvalidOperationException("Open GameSceneProject in Edit Mode first.");
        Transform art = scene.GetRootGameObjects().Single(root => root.name == VisualRootName).transform;
        Transform navigation = art.Find("NavigationColliders");
        SpriteRenderer background = art.Find("Background/NovaTechProjectFloor").GetComponent<SpriteRenderer>();
        if (navigation == null || background == null || background.sprite == null)
            throw new InvalidOperationException("Existing background and navigation root are required.");

        Directory.CreateDirectory("Temp/SceneBackups");
        if (!EditorSceneManager.SaveScene(scene,
            "Temp/SceneBackups/GameSceneProject_before_wall_colliders_" + DateTime.Now.ToString("yyyyMMdd_HHmmss") + ".unity", true))
            throw new IOException("Could not back up the current editor scene.");

        // Keep all original objects and settings. Only the navigation root's child list changes.
        var snapshot = scene.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<Component>(true))
            .Where(component => component != null && component != navigation && component != navigation.Find("Walls"))
            .ToDictionary(component => component, component => EditorJsonUtility.ToJson(component));
        Undo.IncrementCurrentGroup();
        int group = Undo.GetCurrentGroup();
        Undo.SetCurrentGroupName("Add missing project hall wall colliders");
        try
        {
            int added = AddMissingWallColliders(navigation, background);
            foreach (var entry in snapshot)
                if (entry.Key == null || EditorJsonUtility.ToJson(entry.Key) != entry.Value)
                    throw new InvalidOperationException("An existing component changed: " + entry.Key);
            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene)) throw new IOException("Could not save GameSceneProject.");
            Undo.CollapseUndoOperations(group);
            Debug.Log($"GameSceneProject: added {added} wall colliders; preserved {snapshot.Count} existing components and all entrance triggers.");
        }
        catch { Undo.RevertAllDownToGroup(group); throw; }
    }

    private static int AddMissingWallColliders(Transform navigation, SpriteRenderer background)
    {
        if (AssetDatabase.GetAssetPath(background.sprite) != BackgroundPath ||
            Quaternion.Angle(background.transform.rotation, Quaternion.identity) > 0.01f)
            throw new InvalidOperationException("Wall defaults require the current unrotated SteppedHall background.");

        // Rectangles follow solid wall faces in the 1672 x 941 reference image (top-left origin).
        // Gaps are intentional: three north entrances, two side doors and the main-office exit.
        var walls = new (string name, Rect pixels)[]
        {
            ("NorthWall_West", Rect.MinMaxRect(24, 28, 269, 222)),
            ("NorthWall_Project_Requirements", Rect.MinMaxRect(453, 28, 744, 222)),
            ("NorthWall_Requirements_Function", Rect.MinMaxRect(923, 28, 1216, 222)),
            ("NorthWall_East", Rect.MinMaxRect(1404, 28, 1648, 222)),
            ("TestReview_TopWall", Rect.MinMaxRect(0, 404, 401, 555)),
            ("TestReview_InnerWall_Upper", Rect.MinMaxRect(377, 404, 403, 613)),
            ("TestReview_InnerWall_Lower", Rect.MinMaxRect(377, 732, 399, 914)),
            ("ConceptDevelopment_TopWall", Rect.MinMaxRect(1270, 404, 1672, 555)),
            ("ConceptDevelopment_InnerWall_Upper", Rect.MinMaxRect(1267, 404, 1297, 613)),
            ("ConceptDevelopment_InnerWall_Lower", Rect.MinMaxRect(1267, 732, 1297, 914)),
            ("SouthWall_WestOfExit", Rect.MinMaxRect(0, 866, 713, 914)),
            ("SouthWall_EastOfExit", Rect.MinMaxRect(954, 866, 1672, 914)),
        };
        Transform wallRoot = navigation.Find("Walls");
        if (wallRoot == null)
        {
            var created = new GameObject("Walls");
            Undo.RegisterCreatedObjectUndo(created, "Add wall collision group");
            created.transform.SetParent(navigation, false);
            wallRoot = created.transform;
        }
        Bounds bounds = background.bounds;
        int added = 0;
        foreach (var wall in walls)
        {
            // Re-running this incremental command never resets hand-edited wall values.
            if (wallRoot.Find(wall.name) != null) continue;
            Rect pixels = wall.pixels;
            var go = new GameObject(wall.name, typeof(BoxCollider2D));
            Undo.RegisterCreatedObjectUndo(go, "Add missing wall segment");
            go.transform.SetParent(wallRoot, false);
            go.transform.position = new Vector3(
                bounds.min.x + pixels.center.x / 1672f * bounds.size.x,
                bounds.max.y - pixels.center.y / 941f * bounds.size.y, background.transform.position.z);
            go.transform.rotation = Quaternion.identity;
            var collider = go.GetComponent<BoxCollider2D>();
            collider.isTrigger = false;
            collider.size = new Vector2(
                pixels.width / 1672f * bounds.size.x / Mathf.Abs(go.transform.lossyScale.x),
                pixels.height / 941f * bounds.size.y / Mathf.Abs(go.transform.lossyScale.y));
            added++;
        }
        return added;
    }

    private static void CreateBoxCollider(Transform parent, string name, Vector2 position, Vector2 size)
    {
        GameObject created = new GameObject(name, typeof(BoxCollider2D));
        created.transform.SetParent(parent, false);
        created.transform.position = new Vector3(position.x, position.y, 0f);
        BoxCollider2D collider = created.GetComponent<BoxCollider2D>();
        collider.size = size;
        collider.isTrigger = false;
    }

    private static void TuneGlobalLighting(Scene scene)
    {
        GameObject lightObject = scene.GetRootGameObjects().FirstOrDefault(root => root.name == "Global Light 2D");
        UnityEngine.Rendering.Universal.Light2D light =
            lightObject == null ? null : lightObject.GetComponent<UnityEngine.Rendering.Universal.Light2D>();
        if (light == null)
            return;

        light.intensity = 0.96f;
        light.color = new Color(1f, 0.97f, 0.91f, 1f);
        EditorUtility.SetDirty(light);
    }

    private static GameObject CreatePanel(
        Transform parent,
        string name,
        Vector3 position,
        Vector2 size,
        Color color,
        int sortingOrder)
    {
        GameObject created = new GameObject(name, typeof(SpriteRenderer));
        created.transform.SetParent(parent, false);
        created.transform.position = position;
        SpriteRenderer renderer = created.GetComponent<SpriteRenderer>();
        renderer.sprite = panelSprite;
        renderer.drawMode = SpriteDrawMode.Sliced;
        renderer.size = size;
        renderer.color = color;
        renderer.sortingOrder = sortingOrder;
        return created;
    }

    private static void CreateWorldText(
        Transform parent,
        string name,
        string text,
        Vector3 localPosition,
        Vector2 worldSize,
        float fontSize,
        float textScale,
        Color color,
        int sortingOrder)
    {
        GameObject created = new GameObject(name, typeof(RectTransform), typeof(TextMeshPro));
        RectTransform rect = created.GetComponent<RectTransform>();
        rect.SetParent(parent, false);
        rect.localPosition = localPosition;
        rect.localScale = Vector3.one * textScale;
        rect.sizeDelta = worldSize / textScale;

        TextMeshPro label = created.GetComponent<TextMeshPro>();
        label.font = fontAsset;
        label.text = text;
        label.fontSize = fontSize;
        label.fontStyle = FontStyles.Bold;
        label.alignment = TextAlignmentOptions.Center;
        label.color = color;
        label.sortingOrder = sortingOrder;
        label.raycastTarget = false;
        label.overflowMode = TextOverflowModes.Ellipsis;
    }

    private static void UpgradeExistingSign(
        Transform signageRoot,
        string signRootName,
        string panelName,
        string textName,
        Vector2 panelSize,
        Vector2 textWorldSize,
        float fontSize,
        float textScale)
    {
        Transform signRoot = signageRoot.Find(signRootName);
        if (signRoot == null)
            throw new InvalidOperationException("Missing corporate sign root: " + signRootName);

        Transform panel = signRoot.Find(panelName);
        if (panel == null)
            throw new InvalidOperationException("Missing corporate sign panel: " + signRootName + "/" + panelName);

        Transform textTransform = panel.Find(textName) ?? signRoot.Find(textName);
        if (textTransform == null)
            throw new InvalidOperationException("Missing corporate sign text: " + signRootName + "/" + textName);

        SpriteRenderer panelRenderer = panel.GetComponent<SpriteRenderer>();
        RectTransform textRect = textTransform.GetComponent<RectTransform>();
        TextMeshPro label = textTransform.GetComponent<TextMeshPro>();
        if (panelRenderer == null || textRect == null || label == null)
            throw new InvalidOperationException("Corporate sign components are incomplete: " + signRootName);

        Undo.RecordObject(panelRenderer, "Resize corporate sign panel");
        panelRenderer.size = panelSize;
        EditorUtility.SetDirty(panelRenderer);

        if (textTransform.parent != panel)
            Undo.SetTransformParent(textTransform, panel, "Nest corporate sign text under panel");

        Undo.RecordObject(textRect, "Resize corporate sign text");
        textRect.localPosition = Vector3.zero;
        textRect.localRotation = Quaternion.identity;
        textRect.localScale = Vector3.one * textScale;
        textRect.sizeDelta = textWorldSize / textScale;
        EditorUtility.SetDirty(textRect);

        Undo.RecordObject(label, "Increase corporate sign font size");
        label.fontSize = fontSize;
        label.overflowMode = TextOverflowModes.Ellipsis;
        EditorUtility.SetDirty(label);
    }

    private static Transform EnsureChild(Transform parent, string name)
    {
        GameObject created = new GameObject(name);
        created.transform.SetParent(parent, false);
        return created.transform;
    }

    private static void SetWorldSpriteWidth(Transform transform, Sprite sprite, float desiredWorldWidth)
    {
        if (sprite == null || sprite.bounds.size.x <= 0f)
            return;

        float parentScale = transform.parent == null ? 1f : Mathf.Abs(transform.parent.lossyScale.x);
        if (parentScale <= 0.0001f)
            parentScale = 1f;

        float localScale = desiredWorldWidth / (sprite.bounds.size.x * parentScale);
        transform.localScale = new Vector3(localScale, localScale, 1f);
    }

    private static GameObject FindUnique(Scene scene, string objectName)
    {
        return scene.GetRootGameObjects()
            .SelectMany(root => root.GetComponentsInChildren<Transform>(true))
            .Where(transform => transform.name == objectName)
            .Select(transform => transform.gameObject)
            .Single();
    }

    private static void SetObjectReference(SerializedObject target, string propertyName, UnityEngine.Object value)
    {
        SerializedProperty property = target.FindProperty(propertyName);
        if (property != null)
            property.objectReferenceValue = value;
    }

    private static void SetFloat(SerializedObject target, string propertyName, float value)
    {
        SerializedProperty property = target.FindProperty(propertyName);
        if (property != null)
            property.floatValue = value;
    }

    private static void SetColor(SerializedObject target, string propertyName, Color value)
    {
        SerializedProperty property = target.FindProperty(propertyName);
        if (property != null)
            property.colorValue = value;
    }

    private static Color Hex(string hex)
    {
        if (ColorUtility.TryParseHtmlString("#" + hex, out Color color))
            return color;
        return Color.white;
    }
}
