using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>Validates and previews the existing concept-learning hall.</summary>
public static class SetupGameScene2NovaTechConceptArt
{
    private const string ScenePath = "Assets/Scenes/GameScene2.unity";
    private const string VisualRootName = "NovaTechConceptLearningCenterArt";

    private static readonly (string TriggerName, string DestinationScene)[] Rooms =
    {
        ("EnterCPSRoomTrigger", "RoomCPS"),
        ("EnterIoTRoomTrigger", "RoomIoT"),
        ("EnterMechantronicsRoomTrigger", "RoomMechantronics"),
        ("EnterBigDataRoomTrigger", "RoomBigData")
    };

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

        foreach (var room in Rooms)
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
}
