using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEditor.U2D.Sprites;
using UnityEngine;

public static class SetupGameScenePrinterInteractiveSprite
{
    private const string GameScenePath = "Assets/Scenes/GameScene.unity";
    private const string SheetPath = "Assets/UI/GameScene/Printer/printer_interactive_sheet.png";
    private const string AnimationFolder = "Assets/Animation/Printer";
    private const string ClipPath = AnimationFolder + "/PrinterInteractive_PrintLoop.anim";
    private const string ControllerPath = AnimationFolder + "/PrinterInteractive.controller";
    private const string PrinterNodeName = "printer";
    private const int Columns = 4;
    private const float PixelsPerUnit = 650f;
    private const float FrameRate = 5f;

    private static readonly string[] TexturePlatforms =
    {
        "DefaultTexturePlatform",
        "Standalone",
        "WebGL"
    };

    [MenuItem("Tools/Training/Setup GameScene Interactive Printer Sprite")]
    public static void Execute()
    {
        var scene = EditorSceneManager.OpenScene(GameScenePath, OpenSceneMode.Single);
        var printer = FindSceneObject(PrinterNodeName);
        if (printer == null)
        {
            Debug.LogError("SetupGameScenePrinterInteractiveSprite: printer node was not found in GameScene.");
            return;
        }

        EnsureAssetsAndConfigurePrinter(printer);

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Debug.Log("SetupGameScenePrinterInteractiveSprite: configured GameScene printer sprite and animation.");
    }

    public static void EnsureAssetsAndConfigurePrinter(GameObject printer)
    {
        if (printer == null)
            throw new ArgumentNullException(nameof(printer));

        EnsureFolder(AnimationFolder);
        AssetDatabase.Refresh();
        ConfigureSpriteSheet();

        var sprites = AssetDatabase.LoadAllAssetsAtPath(SheetPath)
            .OfType<Sprite>()
            .Where(sprite => sprite.name.StartsWith("PrinterInteractive_", StringComparison.Ordinal))
            .OrderBy(sprite => sprite.name, StringComparer.Ordinal)
            .ToArray();

        if (sprites.Length != Columns)
            throw new InvalidOperationException($"Expected {Columns} printer sprites in {SheetPath}, found {sprites.Length}.");

        var clip = CreateClip(sprites);
        var controller = CreateController(clip);
        ConfigurePrinterObject(printer, sprites[0], controller);
    }

    private static void ConfigureSpriteSheet()
    {
        if (!System.IO.File.Exists(SheetPath))
            throw new InvalidOperationException($"Missing printer sprite sheet at {SheetPath}.");

        var importer = AssetImporter.GetAtPath(SheetPath) as TextureImporter;
        if (importer == null)
            throw new InvalidOperationException($"Could not load TextureImporter for {SheetPath}.");

        importer.textureType = TextureImporterType.Sprite;
        importer.spriteImportMode = SpriteImportMode.Multiple;
        importer.spritePixelsPerUnit = PixelsPerUnit;
        importer.mipmapEnabled = false;
        importer.alphaIsTransparency = true;
        importer.filterMode = FilterMode.Bilinear;
        importer.textureCompression = TextureImporterCompression.Uncompressed;
        importer.maxTextureSize = 4096;
        ApplyPlatformTextureSettings(importer);
        importer.SaveAndReimport();

        var factory = new SpriteDataProviderFactories();
        factory.Init();
        var dataProvider = factory.GetSpriteEditorDataProviderFromObject(importer);
        dataProvider.InitSpriteEditorDataProvider();

        var textureProvider = dataProvider.GetDataProvider<ITextureDataProvider>();
        textureProvider.GetTextureActualWidthAndHeight(out var width, out var height);
        if (width % Columns != 0)
            throw new InvalidOperationException($"Printer sheet width {width} is not divisible by {Columns}.");

        var cellWidth = width / Columns;
        var spriteRects = new List<SpriteRect>(Columns);
        for (var column = 0; column < Columns; column++)
        {
            spriteRects.Add(new SpriteRect
            {
                name = $"PrinterInteractive_{column}",
                spriteID = GUID.Generate(),
                rect = new Rect(column * cellWidth, 0f, cellWidth, height),
                alignment = SpriteAlignment.Center,
                pivot = new Vector2(0.5f, 0.5f)
            });
        }

        dataProvider.SetSpriteRects(spriteRects.ToArray());

        var nameFileIdDataProvider = dataProvider.GetDataProvider<ISpriteNameFileIdDataProvider>();
        nameFileIdDataProvider.SetNameFileIdPairs(spriteRects
            .Select(spriteRect => new SpriteNameFileIdPair(spriteRect.name, spriteRect.spriteID))
            .ToList());

        dataProvider.Apply();
        importer.SaveAndReimport();
    }

    private static void ApplyPlatformTextureSettings(TextureImporter importer)
    {
        foreach (var platform in TexturePlatforms)
        {
            importer.SetPlatformTextureSettings(new TextureImporterPlatformSettings
            {
                name = platform,
                overridden = platform != "DefaultTexturePlatform",
                maxTextureSize = 4096,
                format = TextureImporterFormat.Automatic,
                textureCompression = TextureImporterCompression.Uncompressed,
                compressionQuality = 50
            });
        }
    }

    private static AnimationClip CreateClip(IReadOnlyList<Sprite> sprites)
    {
        var clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(ClipPath);
        if (clip == null)
        {
            clip = new AnimationClip();
            AssetDatabase.CreateAsset(clip, ClipPath);
        }
        else
        {
            clip.ClearCurves();
        }

        clip.name = "PrinterInteractive_PrintLoop";
        clip.frameRate = FrameRate;

        var binding = new EditorCurveBinding
        {
            type = typeof(SpriteRenderer),
            path = string.Empty,
            propertyName = "m_Sprite"
        };

        var keyframes = new ObjectReferenceKeyframe[sprites.Count + 1];
        for (var i = 0; i < sprites.Count; i++)
        {
            keyframes[i] = new ObjectReferenceKeyframe
            {
                time = i / FrameRate,
                value = sprites[i]
            };
        }

        keyframes[^1] = new ObjectReferenceKeyframe
        {
            time = sprites.Count / FrameRate,
            value = sprites[0]
        };

        AnimationUtility.SetObjectReferenceCurve(clip, binding, keyframes);

        var settings = AnimationUtility.GetAnimationClipSettings(clip);
        settings.loopTime = true;
        AnimationUtility.SetAnimationClipSettings(clip, settings);

        EditorUtility.SetDirty(clip);
        return clip;
    }

    private static AnimatorController CreateController(Motion clip)
    {
        var controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(ControllerPath);
        if (controller == null)
            controller = AnimatorController.CreateAnimatorControllerAtPath(ControllerPath);

        if (controller.layers.Length == 0)
            controller.AddLayer("Base Layer");

        var layer = controller.layers[0];
        layer.defaultWeight = 1f;
        var stateMachine = layer.stateMachine;
        stateMachine.name = "Base Layer";

        foreach (var transition in stateMachine.anyStateTransitions.ToArray())
            stateMachine.RemoveAnyStateTransition(transition);
        foreach (var transition in stateMachine.entryTransitions.ToArray())
            stateMachine.RemoveEntryTransition(transition);
        foreach (var childState in stateMachine.states.ToArray())
            stateMachine.RemoveState(childState.state);
        foreach (var childStateMachine in stateMachine.stateMachines.ToArray())
            stateMachine.RemoveStateMachine(childStateMachine.stateMachine);

        var state = stateMachine.AddState("PrintLoop", new Vector3(300f, 80f, 0f));
        state.motion = clip;
        state.writeDefaultValues = true;
        stateMachine.defaultState = state;

        var layers = controller.layers;
        layers[0] = layer;
        controller.layers = layers;

        EditorUtility.SetDirty(controller);
        return controller;
    }

    private static void ConfigurePrinterObject(GameObject printer, Sprite defaultSprite, RuntimeAnimatorController controller)
    {
        var renderer = printer.GetComponent<SpriteRenderer>();
        if (renderer == null)
            renderer = printer.AddComponent<SpriteRenderer>();

        renderer.sprite = defaultSprite;
        renderer.drawMode = SpriteDrawMode.Simple;
        renderer.sortingOrder = 2;
        EditorUtility.SetDirty(renderer);

        var animator = printer.GetComponent<Animator>();
        if (animator == null)
            animator = printer.AddComponent<Animator>();

        animator.runtimeAnimatorController = controller;
        animator.applyRootMotion = false;
        animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
        animator.updateMode = AnimatorUpdateMode.Normal;
        EditorUtility.SetDirty(animator);

        var collider = printer.GetComponent<BoxCollider2D>();
        if (collider != null)
        {
            collider.isTrigger = true;
            collider.size = new Vector2(1.15f, 1.2f);
            collider.offset = new Vector2(0f, -0.03f);
            EditorUtility.SetDirty(collider);
        }

        EditorUtility.SetDirty(printer);
    }

    private static void EnsureFolder(string path)
    {
        var parts = path.Split('/');
        var current = parts[0];
        for (var i = 1; i < parts.Length; i++)
        {
            var next = $"{current}/{parts[i]}";
            if (!AssetDatabase.IsValidFolder(next))
                AssetDatabase.CreateFolder(current, parts[i]);

            current = next;
        }
    }

    private static GameObject FindSceneObject(string objectName)
    {
        foreach (var root in UnityEngine.SceneManagement.SceneManager.GetActiveScene().GetRootGameObjects())
        {
            var match = FindChildRecursive(root.transform, objectName);
            if (match != null)
                return match.gameObject;
        }

        return null;
    }

    private static Transform FindChildRecursive(Transform root, string objectName)
    {
        if (root == null)
            return null;

        if (root.name == objectName)
            return root;

        foreach (Transform child in root)
        {
            var match = FindChildRecursive(child, objectName);
            if (match != null)
                return match;
        }

        return null;
    }
}
