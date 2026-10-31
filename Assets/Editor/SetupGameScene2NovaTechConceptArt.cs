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
/// Rebuilds only the editable environment art for GameScene2 as NovaTech's
/// concept-learning center. The player, Marry result flow, room transitions,
/// dialogue system, and ObjectBlinker routing remain on their original objects.
/// </summary>
public static class SetupGameScene2NovaTechConceptArt
{
    private const string ScenePath = "Assets/Scenes/GameScene2.unity";
    private const string VisualRootName = "NovaTechConceptLearningCenterArt";
    private const string BackgroundPath =
        "Assets/Art/ConceptLearningHall/Backgrounds/GameScene2_ConceptLearningCenter_Partitioned_Background.png";
    private const string GuidancePath =
        "Assets/Art/ConceptLearningHall/VFX/ConceptLearningGuidance.png";
    private const string PanelPath =
        "Assets/Art/ConceptLearningHall/VFX/ConceptLearningPanel.png";
    private const string NetworkFramePrefix =
        "Assets/Art/ConceptLearningHall/VFX/ConceptNetworkDisplay_";
    private const string NetworkClipPath =
        "Assets/Art/ConceptLearningHall/Animations/ConceptNetworkDisplayLoop.anim";
    private const string NetworkControllerPath =
        "Assets/Art/ConceptLearningHall/Animations/ConceptNetworkDisplay.controller";
    private const string FontPath =
        "Assets/TextMesh Pro/Resources/Fonts & Materials/LiberationSans SDF.asset";

    private static readonly Color SignCharcoal = Hex("40372F");
    private static readonly Color Cream = Hex("FFF4DF");
    private static readonly Color CpsTerracotta = Hex("C96B4A");
    private static readonly Color IotSage = Hex("728B63");
    private static readonly Color MechatronicsAmber = Hex("D59A32");
    private static readonly Color BigDataPlum = Hex("80607A");
    private static readonly Color ReviewOchre = Hex("D7A33C");
    private static readonly Color ExitClay = Hex("B85F45");

    private sealed class RoomSpec
    {
        public string RootName;
        public string TriggerName;
        public string DestinationScene;
        public string Label;
        public Vector2 TriggerPosition;
        public Vector2 SignPosition;
        public Vector2 SignSize;
        public float FontSize;
        public Color Accent;
    }

    private static readonly RoomSpec[] Rooms =
    {
        new RoomSpec
        {
            RootName = "CPsRoom (1)",
            TriggerName = "EnterCPSRoomTrigger",
            DestinationScene = "RoomCPS",
            Label = "CPS\nSIMULATION LAB",
            TriggerPosition = new Vector2(-3.46f, 2.32f),
            SignPosition = new Vector2(-5.70f, 4.12f),
            SignSize = new Vector2(2.95f, 0.78f),
            FontSize = 42f,
            Accent = CpsTerracotta
        },
        new RoomSpec
        {
            RootName = "IoTRoom (2)",
            TriggerName = "EnterIoTRoomTrigger",
            DestinationScene = "RoomIoT",
            Label = "IOT\nSENSING LAB",
            TriggerPosition = new Vector2(3.46f, 2.32f),
            SignPosition = new Vector2(5.70f, 4.12f),
            SignSize = new Vector2(2.95f, 0.78f),
            FontSize = 42f,
            Accent = IotSage
        },
        new RoomSpec
        {
            RootName = "MechantronicsRoom",
            TriggerName = "EnterMechantronicsRoomTrigger",
            DestinationScene = "RoomMechantronics",
            Label = "MECHATRONICS\nASSEMBLY LAB",
            TriggerPosition = new Vector2(-3.46f, -1.66f),
            SignPosition = new Vector2(-5.55f, 0.72f),
            SignSize = new Vector2(3.45f, 0.82f),
            FontSize = 40f,
            Accent = MechatronicsAmber
        },
        new RoomSpec
        {
            RootName = "BigDataRoom",
            TriggerName = "EnterBigDataRoomTrigger",
            DestinationScene = "RoomBigData",
            Label = "BIG DATA\nANALYTICS LAB",
            TriggerPosition = new Vector2(3.46f, -1.66f),
            SignPosition = new Vector2(5.55f, 0.72f),
            SignSize = new Vector2(3.25f, 0.82f),
            FontSize = 40f,
            Accent = BigDataPlum
        }
    };

    private static Sprite backgroundSprite;
    private static Sprite guidanceSprite;
    private static Sprite[] networkFrames;
    private static Sprite panelSprite;
    private static TMP_FontAsset fontAsset;
    private static AnimatorController networkController;

    [MenuItem("Tools/Concept Learning/Install GameScene2 Concept Learning Center Art")]
    public static void Execute()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
        {
            Debug.LogError("SetupGameScene2NovaTechConceptArt: Exit Play Mode before rebuilding the scene art.");
            return;
        }

        Scene scene = SceneManager.GetActiveScene();
        if (!scene.IsValid() || !string.Equals(scene.path, ScenePath, StringComparison.OrdinalIgnoreCase))
        {
            Debug.LogError(
                "SetupGameScene2NovaTechConceptArt: Open Assets/Scenes/GameScene2.unity first. " +
                "The tool will not switch scenes because that could discard unsaved work.");
            return;
        }

        if (!ValidateProtectedObjects(scene))
            return;

        ConfigureImageAssets();
        LoadAssets();
        if (backgroundSprite == null || guidanceSprite == null || networkFrames.Length != 4 ||
            panelSprite == null || fontAsset == null)
        {
            Debug.LogError("SetupGameScene2NovaTechConceptArt: One or more required art assets failed to import.");
            return;
        }

        CreateOrUpdateAnimationAssets();

        Transform visualRoot = RecreateVisualRoot(scene);
        Transform backgroundRoot = CreateEmptyChild(visualRoot, "Background");
        Transform signageRoot = CreateEmptyChild(visualRoot, "CorporateSignage");
        Transform displayRoot = CreateEmptyChild(visualRoot, "AnimatedDisplays");
        Transform guidanceRoot = CreateEmptyChild(visualRoot, "GuidanceSystem");
        Transform colliderRoot = CreateEmptyChild(visualRoot, "NavigationColliders");

        CreateBackground(backgroundRoot);
        CreateCenterHeader(signageRoot);
        CreateConceptNetworkDisplay(displayRoot);

        foreach (RoomSpec room in Rooms)
        {
            GameObject trigger = FindUnique(scene, room.TriggerName);
            ConfigureGuidanceTarget(
                trigger,
                room.TriggerPosition,
                room.TriggerPosition,
                room.Accent,
                0.78f,
                hideOwnerRenderer: true);
            CreateRoomSign(signageRoot, guidanceRoot, room);
        }

        ConfigureMarry(scene, signageRoot);
        ConfigureExit(scene, signageRoot);
        ConfigurePlayer(scene);
        CreateNavigationColliders(colliderRoot);
        TuneGlobalLighting(scene);

        // The new environment and replacement colliders exist before old scene
        // visuals are removed, so a failed cleanup never leaves a wall-less scene.
        RemoveLegacyEnvironment(scene);

        EditorUtility.SetDirty(visualRoot.gameObject);
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        AssetDatabase.SaveAssets();

        Debug.Log(
            "SetupGameScene2NovaTechConceptArt: Installed the warm NovaTech concept-learning center. " +
            "Engineer and Marry art, four room transitions, result flow, exit flow, dialogue, and six blink routes were preserved.");
    }

    [MenuItem("Tools/Concept Learning/Validate GameScene2 Concept Learning Center")]
    public static void ValidateCurrentScene()
    {
        Scene scene = SceneManager.GetActiveScene();
        if (!scene.IsValid() || !string.Equals(scene.path, ScenePath, StringComparison.OrdinalIgnoreCase))
        {
            Debug.LogError("SetupGameScene2NovaTechConceptArt: GameScene2 is not the active scene.");
            return;
        }

        bool valid = ValidateProtectedObjects(scene);
        GameObject visualRoot = scene.GetRootGameObjects().FirstOrDefault(root => root.name == VisualRootName);
        if (visualRoot == null)
        {
            Debug.LogError("SetupGameScene2NovaTechConceptArt: The concept-learning art root is missing.");
            valid = false;
        }
        else
        {
            Transform signage = visualRoot.transform.Find("CorporateSignage");
            Transform colliders = visualRoot.transform.Find("NavigationColliders");
            if (signage == null || colliders == null || colliders.GetComponentsInChildren<Collider2D>(true).Length < 24)
            {
                Debug.LogError("SetupGameScene2NovaTechConceptArt: Signage or replacement navigation colliders are incomplete.");
                valid = false;
            }

            if (signage != null)
            {
                foreach (TextMeshPro label in signage.GetComponentsInChildren<TextMeshPro>(true))
                {
                    if (label.fontSize < 40f || label.transform.parent == signage)
                    {
                        Debug.LogError(
                            $"SetupGameScene2NovaTechConceptArt: Sign '{label.name}' must remain nested under its panel " +
                            "and use at least 40-point type.");
                        valid = false;
                    }
                }
            }
        }

        List<Transform> marrySigns = FindAll(scene, "MarryReviewSign");
        if (marrySigns.Count != 1 || marrySigns[0].parent != FindUnique(scene, "ResultTrigger").transform)
        {
            Debug.LogError("SetupGameScene2NovaTechConceptArt: Exactly one MarryReviewSign must be nested under ResultTrigger.");
            valid = false;
        }
        else
        {
            foreach (TextMeshPro label in marrySigns[0].GetComponentsInChildren<TextMeshPro>(true))
            {
                if (label.fontSize < 40f || label.transform.parent == marrySigns[0])
                {
                    Debug.LogError("SetupGameScene2NovaTechConceptArt: Marry's label must remain nested under its panel and use at least 40-point type.");
                    valid = false;
                }
            }
        }

        string[] removedLegacyRoots = { "Floor_0", "Square", "Square (1)", "Square (2)", "Square (3)" };
        foreach (string rootName in removedLegacyRoots)
        {
            if (scene.GetRootGameObjects().Any(root => root.name == rootName))
            {
                Debug.LogError($"SetupGameScene2NovaTechConceptArt: Legacy root '{rootName}' is still present.");
                valid = false;
            }
        }

        foreach (string targetName in Rooms.Select(room => room.TriggerName).Concat(new[] { "ResultTrigger", "ExitTrigger" }))
        {
            ObjectBlinker blinker = FindUnique(scene, targetName).GetComponent<ObjectBlinker>();
            SerializedObject serializedBlinker = new SerializedObject(blinker);
            SpriteRenderer target = serializedBlinker.FindProperty("visualTarget")?.objectReferenceValue as SpriteRenderer;
            if (target == null || target.name != "ConceptLearningGuidanceVisual")
            {
                Debug.LogError($"SetupGameScene2NovaTechConceptArt: '{targetName}' has no bound concept-learning guidance visual.");
                valid = false;
            }
        }

        if (valid)
            Debug.Log("SetupGameScene2NovaTechConceptArt: Validation passed for layout, protected functions, signage, colliders, and six guidance routes.");
    }

    [MenuItem("Tools/Concept Learning/Capture GameScene2 Concept Center Preview")]
    public static void CaptureGameCameraPreview()
    {
        Camera camera = Camera.main;
        if (camera == null)
        {
            Debug.LogError("SetupGameScene2NovaTechConceptArt: Main Camera was not found for preview capture.");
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
            string outputPath = Path.Combine(outputDirectory, "GameScene2_ConceptLearningCenter_camera.png");
            File.WriteAllBytes(outputPath, image.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(image);
            Debug.Log("SetupGameScene2NovaTechConceptArt: Camera preview saved to " + outputPath);
        }
        finally
        {
            camera.targetTexture = previousTarget;
            RenderTexture.active = previousActive;
            target.Release();
            UnityEngine.Object.DestroyImmediate(target);
        }
    }

    [MenuItem("Tools/Concept Learning/Preview All GameScene2 Guidance")]
    public static void PreviewAllGuidance()
    {
        if (!EditorApplication.isPlaying)
        {
            Debug.LogError("SetupGameScene2NovaTechConceptArt: Enter Play Mode before previewing guidance.");
            return;
        }

        ObjectBlinker[] blinkers = UnityEngine.Object.FindObjectsByType<ObjectBlinker>(FindObjectsSortMode.None);
        if (blinkers.Length != 6)
        {
            Debug.LogError(
                $"SetupGameScene2NovaTechConceptArt: Expected six ObjectBlinkers for runtime preview, found {blinkers.Length}.");
            return;
        }

        foreach (ObjectBlinker blinker in blinkers)
            blinker.StartBlink();

        Debug.Log("SetupGameScene2NovaTechConceptArt: Runtime preview started for all six guidance targets.");
    }

    private static bool ValidateProtectedObjects(Scene scene)
    {
        string[] uniqueProtectedNames =
        {
            "Engineer", "ResultTrigger", "ExitTrigger", "Dialogue System", "EventSystem",
            "Main Camera", "Global Light 2D", "EnterCPSRoomTrigger", "EnterIoTRoomTrigger",
            "EnterMechantronicsRoomTrigger", "EnterBigDataRoomTrigger"
        };

        foreach (string objectName in uniqueProtectedNames)
        {
            int count = FindAll(scene, objectName).Count;
            if (count != 1)
            {
                Debug.LogError(
                    $"SetupGameScene2NovaTechConceptArt: Expected exactly one object named '{objectName}', found {count}.");
                return false;
            }
        }

        GameObject engineer = FindUnique(scene, "Engineer");
        if (!engineer.CompareTag("Player") || engineer.GetComponent<SpriteRenderer>() == null ||
            engineer.GetComponent<Animator>() == null || engineer.GetComponent<PlayerController2D>() == null ||
            engineer.GetComponent<Rigidbody2D>() == null || engineer.GetComponent<Collider2D>() == null)
        {
            Debug.LogError("SetupGameScene2NovaTechConceptArt: Engineer is missing a protected player component.");
            return false;
        }

        foreach (RoomSpec room in Rooms)
        {
            GameObject trigger = FindUnique(scene, room.TriggerName);
            SceneControl sceneControl = trigger.GetComponent<SceneControl>();
            if (trigger.GetComponent<ObjectBlinker>() == null || trigger.GetComponent<Collider2D>() == null ||
                sceneControl == null || sceneControl.sceneName != room.DestinationScene)
            {
                Debug.LogError(
                    $"SetupGameScene2NovaTechConceptArt: Protected room trigger '{room.TriggerName}' is incomplete " +
                    $"or no longer targets '{room.DestinationScene}'.");
                return false;
            }
        }

        GameObject result = FindUnique(scene, "ResultTrigger");
        ConceptRoomResultTrigger resultFlow = result.GetComponent<ConceptRoomResultTrigger>();
        if (result.GetComponent<SpriteRenderer>() == null || result.GetComponent<ObjectBlinker>() == null ||
            result.GetComponent<Collider2D>() == null || resultFlow == null || resultFlow.triggerOnce ||
            resultFlow.startNode != "ConceptRoom_Result")
        {
            Debug.LogError("SetupGameScene2NovaTechConceptArt: ResultTrigger must keep Marry and the repeatable concept-result flow.");
            return false;
        }

        GameObject exit = FindUnique(scene, "ExitTrigger");
        SceneControl exitControl = exit.GetComponent<SceneControl>();
        if (exit.GetComponent<ObjectBlinker>() == null || exit.GetComponent<Collider2D>() == null ||
            exitControl == null || exitControl.sceneName != "GameScene")
        {
            Debug.LogError("SetupGameScene2NovaTechConceptArt: ExitTrigger must keep the GameScene return flow.");
            return false;
        }

        if (FindUnique(scene, "Dialogue System").GetComponent<Yarn.Unity.DialogueRunner>() == null)
        {
            Debug.LogError("SetupGameScene2NovaTechConceptArt: Dialogue System lost its DialogueRunner.");
            return false;
        }

        int blinkCount = UnityEngine.Object.FindObjectsByType<ObjectBlinker>(FindObjectsSortMode.None).Length;
        if (blinkCount != 6)
        {
            Debug.LogError($"SetupGameScene2NovaTechConceptArt: Expected six ObjectBlinkers, found {blinkCount}.");
            return false;
        }

        return true;
    }

    private static void ConfigureImageAssets()
    {
        ConfigureSingleSprite(BackgroundPath, 100f, false);
        ConfigureSingleSprite(GuidancePath, 100f, true);
        ConfigureSingleSprite(PanelPath, 100f, true);
        for (int index = 1; index <= 4; index++)
            ConfigureSingleSprite(NetworkFramePrefix + index.ToString("00") + ".png", 100f, false);
    }

    private static void ConfigureSingleSprite(string path, float pixelsPerUnit, bool alphaIsTransparency)
    {
        AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
        TextureImporter importer = AssetImporter.GetAtPath(path) as TextureImporter;
        if (importer == null)
            return;

        importer.textureType = TextureImporterType.Sprite;
        importer.spriteImportMode = SpriteImportMode.Single;
        importer.spritePixelsPerUnit = pixelsPerUnit;
        importer.alphaIsTransparency = alphaIsTransparency;
        TextureImporterSettings textureSettings = new TextureImporterSettings();
        importer.ReadTextureSettings(textureSettings);
        textureSettings.spriteMeshType = SpriteMeshType.FullRect;
        importer.SetTextureSettings(textureSettings);
        importer.mipmapEnabled = false;
        importer.filterMode = FilterMode.Bilinear;
        importer.textureCompression = TextureImporterCompression.Uncompressed;
        importer.maxTextureSize = 4096;
        importer.SaveAndReimport();
    }

    private static void LoadAssets()
    {
        panelSprite = AssetDatabase.LoadAssetAtPath<Sprite>(PanelPath);
        fontAsset = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FontPath);
        backgroundSprite = AssetDatabase.LoadAssetAtPath<Sprite>(BackgroundPath);
        guidanceSprite = AssetDatabase.LoadAssetAtPath<Sprite>(GuidancePath);
        networkFrames = Enumerable.Range(1, 4)
            .Select(index => AssetDatabase.LoadAssetAtPath<Sprite>(NetworkFramePrefix + index.ToString("00") + ".png"))
            .Where(sprite => sprite != null)
            .ToArray();
    }

    private static void CreateOrUpdateAnimationAssets()
    {
        AnimationClip clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(NetworkClipPath);
        if (clip == null)
        {
            clip = new AnimationClip { name = "Concept Network Display Loop", frameRate = 4f };
            AssetDatabase.CreateAsset(clip, NetworkClipPath);
        }

        AnimationUtility.SetObjectReferenceCurve(
            clip,
            EditorCurveBinding.PPtrCurve(string.Empty, typeof(SpriteRenderer), "m_Sprite"),
            new[]
            {
                new ObjectReferenceKeyframe { time = 0f, value = networkFrames[0] },
                new ObjectReferenceKeyframe { time = 0.72f, value = networkFrames[1] },
                new ObjectReferenceKeyframe { time = 1.44f, value = networkFrames[2] },
                new ObjectReferenceKeyframe { time = 2.16f, value = networkFrames[3] },
                new ObjectReferenceKeyframe { time = 2.88f, value = networkFrames[0] }
            });
        SetClipLooping(clip, true);

        networkController = AssetDatabase.LoadAssetAtPath<AnimatorController>(NetworkControllerPath);
        if (networkController == null)
            networkController = AnimatorController.CreateAnimatorControllerAtPath(NetworkControllerPath);

        AnimatorStateMachine stateMachine = networkController.layers[0].stateMachine;
        AnimatorState state = stateMachine.states.Select(child => child.state)
            .FirstOrDefault(candidate => candidate.name == "ConceptLoop");
        if (state == null)
            state = stateMachine.AddState("ConceptLoop");
        state.motion = clip;
        stateMachine.defaultState = state;
        EditorUtility.SetDirty(networkController);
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

    private static Transform RecreateVisualRoot(Scene scene)
    {
        GameObject existing = scene.GetRootGameObjects().FirstOrDefault(root => root.name == VisualRootName);
        if (existing != null)
            Undo.DestroyObjectImmediate(existing);

        GameObject created = new GameObject(VisualRootName);
        Undo.RegisterCreatedObjectUndo(created, "Create NovaTech concept-learning art root");
        SceneManager.MoveGameObjectToScene(created, scene);
        created.transform.position = Vector3.zero;
        return created.transform;
    }

    private static void CreateBackground(Transform parent)
    {
        GameObject created = new GameObject("ConceptLearningCenterFloor", typeof(SpriteRenderer));
        created.transform.SetParent(parent, false);
        created.transform.position = Vector3.zero;
        created.transform.localScale = Vector3.one * (10f / backgroundSprite.bounds.size.y);

        SpriteRenderer renderer = created.GetComponent<SpriteRenderer>();
        renderer.sprite = backgroundSprite;
        renderer.sortingOrder = -100;
        renderer.color = Color.white;
    }

    private static void CreateCenterHeader(Transform signageParent)
    {
        Transform root = CreateEmptyChild(signageParent, "ConceptLearningCenterSign");
        GameObject panel = CreatePanel(
            root,
            "SignPanel",
            new Vector3(0f, 4.46f, 0f),
            new Vector2(4.45f, 0.70f),
            new Color(SignCharcoal.r, SignCharcoal.g, SignCharcoal.b, 0.88f),
            6);
        CreateWorldText(
            panel.transform,
            "SignText",
            "CONCEPT LEARNING CENTER",
            Vector3.zero,
            new Vector2(4.22f, 0.56f),
            44f,
            0.036f,
            Cream,
            7);
    }

    private static void CreateConceptNetworkDisplay(Transform parent)
    {
        GameObject created = new GameObject("ConceptNetworkDisplay", typeof(SpriteRenderer), typeof(Animator));
        created.transform.SetParent(parent, false);
        created.transform.position = new Vector3(0f, 2.47f, 0f);

        SpriteRenderer renderer = created.GetComponent<SpriteRenderer>();
        renderer.sprite = networkFrames[0];
        renderer.sortingOrder = -5;
        renderer.color = new Color(1f, 1f, 1f, 0.96f);
        SetWorldSpriteWidth(created.transform, renderer.sprite, 0.98f);

        Animator animator = created.GetComponent<Animator>();
        animator.runtimeAnimatorController = networkController;
        animator.speed = 0.82f;
    }

    private static void CreateRoomSign(Transform signageParent, Transform guidanceParent, RoomSpec room)
    {
        Transform root = CreateEmptyChild(signageParent, room.TriggerName + "_CorporateSign");
        GameObject panel = CreatePanel(
            root,
            "SignPanel",
            new Vector3(room.SignPosition.x, room.SignPosition.y, 0f),
            room.SignSize,
            new Color(SignCharcoal.r, SignCharcoal.g, SignCharcoal.b, 0.88f),
            6);
        CreateWorldText(
            panel.transform,
            "SignText",
            room.Label,
            Vector3.zero,
            room.SignSize - new Vector2(0.18f, 0.12f),
            room.FontSize,
            0.035f,
            Cream,
            7);

        CreatePanel(
            guidanceParent,
            room.TriggerName + "_AccentBar",
            new Vector3(room.SignPosition.x, room.SignPosition.y - room.SignSize.y * 0.46f, 0f),
            new Vector2(room.SignSize.x * 0.54f, 0.055f),
            new Color(room.Accent.r, room.Accent.g, room.Accent.b, 0.72f),
            8);
    }

    private static void ConfigureMarry(Scene scene, Transform signageParent)
    {
        GameObject result = FindUnique(scene, "ResultTrigger");
        ConfigureGuidanceTarget(
            result,
            new Vector2(1.28f, -1.28f),
            new Vector2(1.28f, -2.10f),
            ReviewOchre,
            0.66f,
            hideOwnerRenderer: false);

        SpriteRenderer marryRenderer = result.GetComponent<SpriteRenderer>();
        marryRenderer.sortingOrder = 12;
        EditorUtility.SetDirty(marryRenderer);

        EnsureMarryReviewSign(scene, result.transform, signageParent);
    }

    private static void EnsureMarryReviewSign(Scene scene, Transform marryRoot, Transform signageParent)
    {
        // A nested sign survives RecreateVisualRoot. Reuse it rather than creating
        // another independent sign, preserving its user-edited layout and content.
        Transform existing = FindAll(scene, "MarryReviewSign").SingleOrDefault();
        if (existing != null)
        {
            if (existing.parent != marryRoot)
                Undo.SetTransformParent(existing, marryRoot, "Attach Marry review sign");
            return;
        }

        // Build at the original world scale, then parent with world transforms
        // preserved: ResultTrigger can have a non-unit scale (currently 4).
        Transform signRoot = CreateEmptyChild(signageParent, "MarryReviewSign");
        GameObject panel = CreatePanel(
            signRoot,
            "SignPanel",
            new Vector3(0.55f, -0.28f, 0f),
            new Vector2(2.62f, 0.76f),
            new Color(SignCharcoal.r, SignCharcoal.g, SignCharcoal.b, 0.86f),
            6);
        CreateWorldText(
            panel.transform,
            "SignText",
            "MARRY\nREVIEW & SIGN-OFF",
            Vector3.zero,
            new Vector2(2.44f, 0.63f),
            40f,
            0.034f,
            Cream,
            7);
        Undo.SetTransformParent(signRoot, marryRoot, "Attach Marry review sign");
    }

    private static void ConfigureExit(Scene scene, Transform signageParent)
    {
        GameObject exit = FindUnique(scene, "ExitTrigger");
        ConfigureGuidanceTarget(
            exit,
            new Vector2(0f, -4.15f),
            new Vector2(0f, -4.15f),
            ExitClay,
            0.74f,
            hideOwnerRenderer: true);

        Transform signRoot = CreateEmptyChild(signageParent, "MainOfficeExitSign");
        GameObject panel = CreatePanel(
            signRoot,
            "SignPanel",
            new Vector3(0f, -3.36f, 0f),
            new Vector2(2.36f, 0.66f),
            new Color(SignCharcoal.r, SignCharcoal.g, SignCharcoal.b, 0.88f),
            6);
        CreateWorldText(
            panel.transform,
            "SignText",
            "MAIN OFFICE",
            Vector3.zero,
            new Vector2(2.16f, 0.52f),
            44f,
            0.036f,
            Cream,
            7);
    }

    private static void ConfigurePlayer(Scene scene)
    {
        GameObject engineer = FindUnique(scene, "Engineer");
        engineer.transform.position = new Vector3(-1.18f, -2.46f, engineer.transform.position.z);
        SpriteRenderer renderer = engineer.GetComponent<SpriteRenderer>();
        renderer.sortingOrder = 12;
        EditorUtility.SetDirty(engineer.transform);
        EditorUtility.SetDirty(renderer);
    }

    private static void ConfigureGuidanceTarget(
        GameObject owner,
        Vector2 ownerPosition,
        Vector2 visualPosition,
        Color accentColor,
        float desiredWorldWidth,
        bool hideOwnerRenderer)
    {
        owner.transform.position = new Vector3(ownerPosition.x, ownerPosition.y, owner.transform.position.z);

        Transform oldVisual = owner.transform.Find("ConceptLearningGuidanceVisual");
        if (oldVisual != null)
            Undo.DestroyObjectImmediate(oldVisual.gameObject);

        GameObject visual = new GameObject("ConceptLearningGuidanceVisual", typeof(SpriteRenderer));
        visual.transform.SetParent(owner.transform, false);
        visual.transform.position = new Vector3(visualPosition.x, visualPosition.y, 0f);

        SpriteRenderer visualRenderer = visual.GetComponent<SpriteRenderer>();
        visualRenderer.sprite = guidanceSprite;
        visualRenderer.sortingOrder = 3;
        visualRenderer.color = new Color(1f, 1f, 1f, 0.78f);
        SetWorldSpriteWidth(visual.transform, guidanceSprite, desiredWorldWidth);

        SpriteRenderer ownerRenderer = owner.GetComponent<SpriteRenderer>();
        if (hideOwnerRenderer && ownerRenderer != null)
            Undo.DestroyObjectImmediate(ownerRenderer);

        ObjectBlinker blinker = owner.GetComponent<ObjectBlinker>();
        SerializedObject serializedBlinker = new SerializedObject(blinker);
        SetObjectReference(serializedBlinker, "visualTarget", visualRenderer);
        SetFloat(serializedBlinker, "blinkSpeed", 1.95f);
        SetColor(serializedBlinker, "highlightColor", Cream);
        SetFloat(serializedBlinker, "highlightAmount", 0.95f);
        SetColor(serializedBlinker, "glowColor", accentColor);
        SetFloat(serializedBlinker, "minGlowAlpha", 0.04f);
        SetFloat(serializedBlinker, "maxGlowAlpha", 0.82f);
        SetFloat(serializedBlinker, "glowScale", 1.45f);
        SetFloat(serializedBlinker, "pulseScaleAmount", 0.16f);
        SetFloat(serializedBlinker, "minLightIntensity", 0.08f);
        SetFloat(serializedBlinker, "maxLightIntensity", 1.85f);
        SetFloat(serializedBlinker, "lightInnerRadius", 0.16f);
        SetFloat(serializedBlinker, "lightOuterRadius", 1.42f);
        serializedBlinker.ApplyModifiedPropertiesWithoutUndo();

        EditorUtility.SetDirty(owner.transform);
        EditorUtility.SetDirty(blinker);
    }

    private static void CreateNavigationColliders(Transform parent)
    {
        CreateBoxCollider(parent, "Boundary_Top", new Vector2(0f, 4.88f), new Vector2(17.45f, 0.30f));
        CreateBoxCollider(parent, "Boundary_Left", new Vector2(-8.72f, 0f), new Vector2(0.30f, 9.78f));
        CreateBoxCollider(parent, "Boundary_Right", new Vector2(8.72f, 0f), new Vector2(0.30f, 9.78f));
        CreateBoxCollider(parent, "BottomWall_Left", new Vector2(-4.96f, -4.52f), new Vector2(7.48f, 0.34f));
        CreateBoxCollider(parent, "BottomWall_Right", new Vector2(4.96f, -4.52f), new Vector2(7.48f, 0.34f));

        CreateBoxCollider(parent, "CPS_BottomWall", new Vector2(-6.17f, 1.38f), new Vector2(5.45f, 0.32f));
        CreateBoxCollider(parent, "CPS_InnerWall_Upper", new Vector2(-3.46f, 3.94f), new Vector2(0.30f, 2.12f));
        CreateBoxCollider(parent, "IoT_BottomWall", new Vector2(6.17f, 1.38f), new Vector2(5.45f, 0.32f));
        CreateBoxCollider(parent, "IoT_InnerWall_Upper", new Vector2(3.46f, 3.94f), new Vector2(0.30f, 2.12f));

        CreateBoxCollider(parent, "Mechatronics_TopWall", new Vector2(-6.17f, 0.02f), new Vector2(5.45f, 0.32f));
        CreateBoxCollider(parent, "Mechatronics_InnerWall_Upper", new Vector2(-3.46f, -0.42f), new Vector2(0.30f, 1.36f));
        CreateBoxCollider(parent, "Mechatronics_InnerWall_Lower", new Vector2(-3.46f, -3.34f), new Vector2(0.30f, 2.12f));
        CreateBoxCollider(parent, "BigData_TopWall", new Vector2(6.17f, 0.02f), new Vector2(5.45f, 0.32f));
        CreateBoxCollider(parent, "BigData_InnerWall_Upper", new Vector2(3.46f, -0.42f), new Vector2(0.30f, 1.36f));
        CreateBoxCollider(parent, "BigData_InnerWall_Lower", new Vector2(3.46f, -3.34f), new Vector2(0.30f, 2.12f));

        CreateBoxCollider(parent, "ConceptMapKiosk", new Vector2(0f, 2.42f), new Vector2(2.05f, 0.86f));
        CreateBoxCollider(parent, "CPS_Console", new Vector2(-6.22f, 3.55f), new Vector2(2.72f, 1.02f));
        CreateBoxCollider(parent, "IoT_SensorBench", new Vector2(5.84f, 3.67f), new Vector2(2.42f, 0.94f));
        CreateBoxCollider(parent, "IoT_NetworkRack", new Vector2(7.42f, 3.58f), new Vector2(0.62f, 1.30f));
        CreateBoxCollider(parent, "Mechatronics_Workbench", new Vector2(-6.30f, -0.90f), new Vector2(2.82f, 1.18f));
        CreateBoxCollider(parent, "BigData_Desk", new Vector2(6.12f, -0.98f), new Vector2(2.86f, 1.24f));
        CreateBoxCollider(parent, "BigData_ServerRack", new Vector2(8.18f, -0.90f), new Vector2(0.66f, 1.45f));
        CreateBoxCollider(parent, "ExitPlanter_Left", new Vector2(-1.85f, -4.18f), new Vector2(0.76f, 0.68f));
        CreateBoxCollider(parent, "ExitPlanter_Right", new Vector2(1.85f, -4.18f), new Vector2(0.76f, 0.68f));
    }

    private static void CreateBoxCollider(
        Transform parent,
        string name,
        Vector2 position,
        Vector2 size,
        float rotation = 0f)
    {
        GameObject created = new GameObject(name, typeof(BoxCollider2D));
        created.transform.SetParent(parent, false);
        created.transform.position = new Vector3(position.x, position.y, 0f);
        created.transform.rotation = Quaternion.Euler(0f, 0f, rotation);
        BoxCollider2D collider = created.GetComponent<BoxCollider2D>();
        collider.size = size;
        collider.isTrigger = false;
    }

    private static void TuneGlobalLighting(Scene scene)
    {
        GameObject lightObject = FindUnique(scene, "Global Light 2D");
        UnityEngine.Rendering.Universal.Light2D light =
            lightObject.GetComponent<UnityEngine.Rendering.Universal.Light2D>();
        if (light == null)
            return;

        light.intensity = 0.96f;
        light.color = new Color(1f, 0.968f, 0.91f, 1f);
        EditorUtility.SetDirty(light);
    }

    private static void RemoveLegacyEnvironment(Scene scene)
    {
        string[] legacyRootNames = { "Floor_0", "Square", "Square (1)", "Square (2)", "Square (3)" };
        foreach (string rootName in legacyRootNames)
        {
            GameObject target = scene.GetRootGameObjects().FirstOrDefault(root => root.name == rootName);
            if (target == null)
                continue;

            if (target.GetComponentInChildren<ObjectBlinker>(true) != null || target.CompareTag("Player"))
            {
                Debug.LogError(
                    $"SetupGameScene2NovaTechConceptArt: Refused to remove legacy root '{rootName}' because it contains protected behavior.");
                continue;
            }
            Undo.DestroyObjectImmediate(target);
        }

        foreach (RoomSpec room in Rooms)
        {
            GameObject roomRoot = scene.GetRootGameObjects().FirstOrDefault(root => root.name == room.RootName);
            if (roomRoot == null)
                continue;

            for (int index = roomRoot.transform.childCount - 1; index >= 0; index--)
            {
                Transform child = roomRoot.transform.GetChild(index);
                if (child.name == room.TriggerName)
                    continue;

                if (IsLegacyRoomVisualName(child.name) && child.GetComponentInChildren<ObjectBlinker>(true) == null)
                    Undo.DestroyObjectImmediate(child.gameObject);
                else
                    Debug.LogWarning(
                        $"SetupGameScene2NovaTechConceptArt: Preserved unexpected child '{room.RootName}/{child.name}'.");
            }
        }

        GameObject result = FindUnique(scene, "ResultTrigger");
        for (int index = result.transform.childCount - 1; index >= 0; index--)
        {
            Transform child = result.transform.GetChild(index);
            if (child.name == "ConceptLearningGuidanceVisual")
                continue;
            if (child.GetComponent<TMP_Text>() != null)
                Undo.DestroyObjectImmediate(child.gameObject);
        }
    }

    private static bool IsLegacyRoomVisualName(string objectName)
    {
        return objectName == "Square" || objectName == "Text (TMP)" ||
               objectName.StartsWith("Square (", StringComparison.Ordinal);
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
        rect.localRotation = Quaternion.identity;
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
        label.enableAutoSizing = false;
        label.overflowMode = TextOverflowModes.Truncate;
        label.lineSpacing = -8f;
    }

    private static Transform CreateEmptyChild(Transform parent, string name)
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

    private static List<Transform> FindAll(Scene scene, string objectName)
    {
        return scene.GetRootGameObjects()
            .SelectMany(root => root.GetComponentsInChildren<Transform>(true))
            .Where(transform => transform.name == objectName)
            .ToList();
    }

    private static GameObject FindUnique(Scene scene, string objectName)
    {
        return FindAll(scene, objectName).Single().gameObject;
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
