using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public static class SetupConferenceRoomScene
{
    private const string ScenePath = "Assets/Scenes/ConferenceRoom.unity";
    private const string BackgroundPath = "Assets/Background/airport_conference_room.png";

    [MenuItem("Tools/Product Design/Setup Conference Room Scene")]
    public static void Execute()
    {
        AssetDatabase.ImportAsset(BackgroundPath, ImportAssetOptions.ForceUpdate);
        ConfigureBackgroundImporter();

        Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        scene.name = "ConferenceRoom";

        Camera camera = CreateCamera();
        CreateBackground(camera);
        CreateFutureInteractionRoot();
        CreateCanvas();
        CreateEventSystem();

        EditorSceneManager.SaveScene(scene, ScenePath);
        AddSceneToBuildSettings(ScenePath);
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();

        Debug.Log($"SetupConferenceRoomScene: Created {ScenePath} with generated airport conference room background.");
    }

    private static void ConfigureBackgroundImporter()
    {
        var importer = AssetImporter.GetAtPath(BackgroundPath) as TextureImporter;
        if (importer == null)
        {
            Debug.LogError($"SetupConferenceRoomScene: Missing texture importer for {BackgroundPath}");
            return;
        }

        importer.textureType = TextureImporterType.Sprite;
        importer.spriteImportMode = SpriteImportMode.Single;
        importer.mipmapEnabled = false;
        importer.alphaIsTransparency = true;
        importer.spritePixelsPerUnit = 100f;
        importer.maxTextureSize = 2048;
        importer.SaveAndReimport();
    }

    private static Camera CreateCamera()
    {
        var cameraObject = new GameObject("Main Camera");
        cameraObject.tag = "MainCamera";
        cameraObject.transform.position = new Vector3(0f, 0f, -10f);

        var camera = cameraObject.AddComponent<Camera>();
        camera.clearFlags = CameraClearFlags.SolidColor;
        camera.backgroundColor = new Color(0.1f, 0.12f, 0.15f, 1f);
        camera.orthographic = true;
        camera.orthographicSize = 5f;
        return camera;
    }

    private static void CreateBackground(Camera camera)
    {
        Sprite sprite = AssetDatabase.LoadAssetAtPath<Sprite>(BackgroundPath);
        if (sprite == null)
        {
            Debug.LogError($"SetupConferenceRoomScene: Could not load sprite at {BackgroundPath}");
            return;
        }

        var backgroundObject = new GameObject("Conference Room Background");
        backgroundObject.transform.position = Vector3.zero;

        var renderer = backgroundObject.AddComponent<SpriteRenderer>();
        renderer.sprite = sprite;
        renderer.sortingOrder = -10;

        float worldHeight = camera.orthographicSize * 2f;
        float worldWidth = worldHeight * (16f / 9f);
        Vector2 spriteSize = sprite.bounds.size;
        float scale = Mathf.Max(worldWidth / spriteSize.x, worldHeight / spriteSize.y);
        backgroundObject.transform.localScale = Vector3.one * scale;
    }

    private static void CreateFutureInteractionRoot()
    {
        var root = new GameObject("RequirementGenerationRoot");
        root.transform.position = Vector3.zero;

        var speakerMarkers = new GameObject("StakeholderSpeakerAnchors");
        speakerMarkers.transform.SetParent(root.transform, false);

        CreateAnchor(speakerMarkers.transform, "OperationsManagerAnchor", -4.1f, 1.3f);
        CreateAnchor(speakerMarkers.transform, "PassengerRepresentativeAnchor", -2.4f, 1.9f);
        CreateAnchor(speakerMarkers.transform, "BaggageHandlerAnchor", -0.6f, 2.1f);
        CreateAnchor(speakerMarkers.transform, "MaintenanceEngineerAnchor", 1.1f, 2.0f);
        CreateAnchor(speakerMarkers.transform, "AirlineRepresentativeAnchor", 2.8f, 1.6f);
        CreateAnchor(speakerMarkers.transform, "SecurityOfficerAnchor", 4.1f, 1.1f);
    }

    private static void CreateAnchor(Transform parent, string name, float x, float y)
    {
        var anchor = new GameObject(name);
        anchor.transform.SetParent(parent, false);
        anchor.transform.position = new Vector3(x, y, 0f);
    }

    private static void CreateCanvas()
    {
        var canvasObject = new GameObject("Canvas");
        var canvas = canvasObject.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvasObject.AddComponent<CanvasScaler>();
        canvasObject.AddComponent<GraphicRaycaster>();

        var panel = new GameObject("RequirementGenerationPanel");
        panel.transform.SetParent(canvasObject.transform, false);
        panel.SetActive(false);

        var rect = panel.AddComponent<RectTransform>();
        rect.anchorMin = new Vector2(0.05f, 0.07f);
        rect.anchorMax = new Vector2(0.95f, 0.39f);
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;

        var image = panel.AddComponent<Image>();
        image.color = new Color(0.06f, 0.08f, 0.1f, 0.82f);
    }

    private static void CreateEventSystem()
    {
        var eventSystemObject = new GameObject("EventSystem");
        eventSystemObject.AddComponent<EventSystem>();
        eventSystemObject.AddComponent<StandaloneInputModule>();
    }

    private static void AddSceneToBuildSettings(string scenePath)
    {
        var scenes = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
        foreach (var existing in scenes)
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
}
