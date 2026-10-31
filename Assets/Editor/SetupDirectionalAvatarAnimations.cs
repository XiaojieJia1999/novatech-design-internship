using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.U2D.Sprites;
using UnityEngine;

public static class SetupDirectionalAvatarAnimations
{
    private const string SheetFolder = "Assets/Resources/Avatars/Directional/RuntimeSheets";
    private const string AnimationFolder = "Assets/Resources/Avatars/Animation";
    private const int Columns = 13;
    private const int Rows = 3;
    private const int IdleFrameCount = 3;
    private const int WalkStartColumn = 3;
    private const float PixelsPerUnit = 900f;
    private const float IdleClipFrameRate = 4f;
    private const float WalkClipFrameRate = 12f;
    private const string IsMovingParameter = "isMoving";
    private const string FacingDirectionParameter = "facingDirection";

    private static readonly string[] TexturePlatforms =
    {
        "DefaultTexturePlatform",
        "Standalone",
        "WebGL"
    };

    private static readonly int[] IdleColumns =
    {
        0, 0, 2, 2, 0, 0, 2, 2, 0, 1, 0, 2
    };

    private static readonly int[] CardinalWalkColumns =
    {
        3, 4, 5, 6, 7, 8, 9, 10, 11, 12
    };

    private static readonly int[] SideWalkColumns =
    {
        3, 4, 5, 6, 7, 6, 5, 4
    };

    private static readonly string[] AvatarIds =
    {
        "InternEngineer_01",
        "InternEngineer_02",
        "InternEngineer_03",
        "InternEngineer_04",
        "InternEngineer_05"
    };

    [MenuItem("Tools/Avatar/Generate Directional Avatar Animations")]
    public static void Execute()
    {
        EnsureFolder(AnimationFolder);
        AssetDatabase.Refresh();

        foreach (var avatarId in AvatarIds)
        {
            var sheetPath = $"{SheetFolder}/{avatarId}_Directional_sheet.png";
            if (!System.IO.File.Exists(sheetPath))
            {
                Debug.LogError($"SetupDirectionalAvatarAnimations: Missing sheet at {sheetPath}.");
                continue;
            }

            ConfigureSpriteSheet(sheetPath, avatarId);
            var sprites = AssetDatabase.LoadAllAssetsAtPath(sheetPath)
                .OfType<Sprite>()
                .ToDictionary(sprite => sprite.name, sprite => sprite);

            var clips = CreateClips(avatarId, sprites);
            CreateController(avatarId, clips);
        }

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Debug.Log("SetupDirectionalAvatarAnimations: generated directional sprite slices, clips, and controllers.");
    }

    private static void ConfigureSpriteSheet(string sheetPath, string avatarId)
    {
        var importer = AssetImporter.GetAtPath(sheetPath) as TextureImporter;
        if (importer == null)
        {
            Debug.LogError($"SetupDirectionalAvatarAnimations: Could not load TextureImporter for {sheetPath}.");
            return;
        }

        importer.textureType = TextureImporterType.Sprite;
        importer.spriteImportMode = SpriteImportMode.Multiple;
        importer.spritePixelsPerUnit = PixelsPerUnit;
        importer.mipmapEnabled = false;
        importer.alphaIsTransparency = true;
        importer.filterMode = FilterMode.Bilinear;
        importer.textureCompression = TextureImporterCompression.Uncompressed;
        importer.maxTextureSize = 8192;
        ApplyPlatformTextureSettings(importer);
        importer.SaveAndReimport();

        var factory = new SpriteDataProviderFactories();
        factory.Init();
        var dataProvider = factory.GetSpriteEditorDataProviderFromObject(importer);
        dataProvider.InitSpriteEditorDataProvider();

        var textureProvider = dataProvider.GetDataProvider<ITextureDataProvider>();
        textureProvider.GetTextureActualWidthAndHeight(out var width, out var height);

        var cellWidth = width / Columns;
        var cellHeight = height / Rows;
        var existingSpriteRects = dataProvider.GetSpriteRects()
            .ToDictionary(spriteRect => spriteRect.name, spriteRect => spriteRect);
        var spriteRects = new List<SpriteRect>(Columns * Rows);

        for (var row = 0; row < Rows; row++)
        {
            for (var column = 0; column < Columns; column++)
            {
                var spriteName = GetSpriteName(avatarId, row, column);
                if (!existingSpriteRects.TryGetValue(spriteName, out var spriteRect))
                {
                    spriteRect = new SpriteRect
                    {
                        name = spriteName,
                        spriteID = GUID.Generate(),
                        rect = new Rect(column * cellWidth, height - ((row + 1) * cellHeight), cellWidth, cellHeight),
                        alignment = SpriteAlignment.Custom,
                        pivot = new Vector2(0.5f, 0f)
                    };
                }

                // Preserve existing slices and IDs so prefab and animation references remain valid.
                spriteRects.Add(spriteRect);
            }
        }

        var alignedSpriteRects = spriteRects.ToArray();
        PlayerAvatarGeometryTools.AlignSpriteRects(sheetPath, alignedSpriteRects);
        dataProvider.SetSpriteRects(alignedSpriteRects);

        var nameFileIdDataProvider = dataProvider.GetDataProvider<ISpriteNameFileIdDataProvider>();
        nameFileIdDataProvider.SetNameFileIdPairs(spriteRects
            .Select(spriteRect => new SpriteNameFileIdPair(spriteRect.name, spriteRect.spriteID))
            .ToList());

        dataProvider.Apply();
        importer.SaveAndReimport();
        RewriteInternalNameTable(sheetPath);
        AssetDatabase.ImportAsset(sheetPath, ImportAssetOptions.ForceUpdate);
    }

    private static void RewriteInternalNameTable(string sheetPath)
    {
        var metaPath = $"{sheetPath}.meta";
        if (!File.Exists(metaPath))
        {
            return;
        }

        var lines = File.ReadAllLines(metaPath);
        var spriteEntries = ReadSpriteNameTable(lines);
        if (spriteEntries.Count == 0)
        {
            return;
        }

        var tableStart = Array.FindIndex(lines, line => line == "  internalIDToNameTable:");
        if (tableStart < 0)
        {
            return;
        }

        var tableEnd = Array.FindIndex(lines, tableStart + 1, line => line.StartsWith("  externalObjects:", StringComparison.Ordinal));
        if (tableEnd < 0)
        {
            return;
        }

        var output = new List<string>(lines.Length + spriteEntries.Count * 3);
        output.AddRange(lines.Take(tableStart + 1));

        foreach (var entry in spriteEntries)
        {
            output.Add("  - first:");
            output.Add($"      213: {entry.InternalId}");
            output.Add($"    second: {entry.Name}");
        }

        output.AddRange(lines.Skip(tableEnd));
        File.WriteAllLines(metaPath, output, new UTF8Encoding(false));
    }

    private static List<SpriteNameTableEntry> ReadSpriteNameTable(IReadOnlyList<string> lines)
    {
        var entries = new List<SpriteNameTableEntry>(Columns * Rows);

        for (var i = 0; i < lines.Count; i++)
        {
            const string namePrefix = "      name: ";
            if (!lines[i].StartsWith(namePrefix, StringComparison.Ordinal))
            {
                continue;
            }

            var spriteName = lines[i].Substring(namePrefix.Length);
            if (!spriteName.StartsWith("Avatar_", StringComparison.Ordinal))
            {
                continue;
            }

            for (var j = i + 1; j < Math.Min(lines.Count, i + 32); j++)
            {
                const string internalIdPrefix = "      internalID: ";
                if (!lines[j].StartsWith(internalIdPrefix, StringComparison.Ordinal))
                {
                    continue;
                }

                if (long.TryParse(lines[j].Substring(internalIdPrefix.Length), out var internalId))
                {
                    entries.Add(new SpriteNameTableEntry(spriteName, internalId));
                }

                break;
            }
        }

        return entries;
    }

    private static void ApplyPlatformTextureSettings(TextureImporter importer)
    {
        foreach (var platform in TexturePlatforms)
        {
            importer.SetPlatformTextureSettings(new TextureImporterPlatformSettings
            {
                name = platform,
                overridden = platform != "DefaultTexturePlatform",
                maxTextureSize = 8192,
                format = TextureImporterFormat.Automatic,
                textureCompression = TextureImporterCompression.Uncompressed,
                compressionQuality = 50
            });
        }
    }

    private static Dictionary<string, AnimationClip> CreateClips(string avatarId, IReadOnlyDictionary<string, Sprite> sprites)
    {
        var clips = new Dictionary<string, AnimationClip>
        {
            ["Idle_Down"] = CreateClip(avatarId, "Idle_Down", GetSprites(sprites, avatarId, 0, IdleColumns), IdleClipFrameRate),
            ["Idle_Up"] = CreateClip(avatarId, "Idle_Up", GetSprites(sprites, avatarId, 1, IdleColumns), IdleClipFrameRate),
            ["Idle_Side"] = CreateClip(avatarId, "Idle_Side", GetSprites(sprites, avatarId, 2, IdleColumns), IdleClipFrameRate),
            ["Walk_Down"] = CreateClip(avatarId, "Walk_Down", GetSprites(sprites, avatarId, 0, CardinalWalkColumns), WalkClipFrameRate),
            ["Walk_Up"] = CreateClip(avatarId, "Walk_Up", GetSprites(sprites, avatarId, 1, CardinalWalkColumns), WalkClipFrameRate),
            ["Walk_Side"] = CreateClip(avatarId, "Walk_Side", GetSprites(sprites, avatarId, 2, SideWalkColumns), WalkClipFrameRate)
        };

        return clips;
    }

    private static AnimationClip CreateClip(string avatarId, string clipName, Sprite[] frames, float frameRate)
    {
        var clipPath = $"{AnimationFolder}/{avatarId}_{clipName}.anim";
        var clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(clipPath);
        if (clip == null)
        {
            clip = new AnimationClip();
            AssetDatabase.CreateAsset(clip, clipPath);
        }
        else
        {
            clip.ClearCurves();
        }

        clip.name = $"{avatarId}_{clipName}";
        clip.frameRate = frameRate;

        var binding = new EditorCurveBinding
        {
            type = typeof(SpriteRenderer),
            path = string.Empty,
            propertyName = "m_Sprite"
        };

        var keyframes = new ObjectReferenceKeyframe[frames.Length];
        for (var i = 0; i < frames.Length; i++)
        {
            keyframes[i] = new ObjectReferenceKeyframe
            {
                time = i / frameRate,
                value = frames[i]
            };
        }

        AnimationUtility.SetObjectReferenceCurve(clip, binding, keyframes);

        var settings = AnimationUtility.GetAnimationClipSettings(clip);
        settings.loopTime = true;
        AnimationUtility.SetAnimationClipSettings(clip, settings);

        EditorUtility.SetDirty(clip);
        return clip;
    }

    private static void CreateController(string avatarId, IReadOnlyDictionary<string, AnimationClip> clips)
    {
        var controllerPath = $"{AnimationFolder}/{avatarId}.controller";
        var controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(controllerPath);
        if (controller == null)
        {
            controller = AnimatorController.CreateAnimatorControllerAtPath(controllerPath);
        }

        ResetController(controller);
        controller.AddParameter(IsMovingParameter, AnimatorControllerParameterType.Bool);
        controller.AddParameter(FacingDirectionParameter, AnimatorControllerParameterType.Int);

        var layer = controller.layers[0];
        layer.defaultWeight = 1f;
        var stateMachine = layer.stateMachine;
        stateMachine.name = "Base Layer";
        stateMachine.entryPosition = new Vector3(40f, 120f, 0f);
        stateMachine.anyStatePosition = new Vector3(40f, 20f, 0f);

        var idleDown = AddState(stateMachine, "Idle_Down", clips["Idle_Down"], new Vector3(300f, -80f, 0f));
        var idleUp = AddState(stateMachine, "Idle_Up", clips["Idle_Up"], new Vector3(520f, -80f, 0f));
        var idleSide = AddState(stateMachine, "Idle_Side", clips["Idle_Side"], new Vector3(740f, -80f, 0f));
        var walkDown = AddState(stateMachine, "Walk_Down", clips["Walk_Down"], new Vector3(300f, 140f, 0f));
        var walkUp = AddState(stateMachine, "Walk_Up", clips["Walk_Up"], new Vector3(520f, 140f, 0f));
        var walkSide = AddState(stateMachine, "Walk_Side", clips["Walk_Side"], new Vector3(740f, 140f, 0f));

        stateMachine.defaultState = idleDown;
        AddAnyStateTransition(stateMachine, idleDown, false, 0);
        AddAnyStateTransition(stateMachine, idleUp, false, 1);
        AddAnyStateTransition(stateMachine, idleSide, false, 2);
        AddAnyStateTransition(stateMachine, walkDown, true, 0);
        AddAnyStateTransition(stateMachine, walkUp, true, 1);
        AddAnyStateTransition(stateMachine, walkSide, true, 2);

        var layers = controller.layers;
        layers[0] = layer;
        controller.layers = layers;
        EditorUtility.SetDirty(controller);
    }

    private static void ResetController(AnimatorController controller)
    {
        foreach (var parameter in controller.parameters.ToArray())
        {
            controller.RemoveParameter(parameter);
        }

        if (controller.layers.Length == 0)
        {
            controller.AddLayer("Base Layer");
        }

        var layers = controller.layers;
        if (layers.Length > 1)
        {
            Array.Resize(ref layers, 1);
            controller.layers = layers;
            layers = controller.layers;
        }

        var stateMachine = layers[0].stateMachine;
        foreach (var transition in stateMachine.anyStateTransitions.ToArray())
        {
            stateMachine.RemoveAnyStateTransition(transition);
        }

        foreach (var transition in stateMachine.entryTransitions.ToArray())
        {
            stateMachine.RemoveEntryTransition(transition);
        }

        foreach (var childState in stateMachine.states.ToArray())
        {
            stateMachine.RemoveState(childState.state);
        }

        foreach (var childStateMachine in stateMachine.stateMachines.ToArray())
        {
            stateMachine.RemoveStateMachine(childStateMachine.stateMachine);
        }
    }

    private static AnimatorState AddState(AnimatorStateMachine stateMachine, string name, Motion motion, Vector3 position)
    {
        var state = stateMachine.AddState(name, position);
        state.motion = motion;
        state.writeDefaultValues = true;
        return state;
    }

    private static void AddAnyStateTransition(AnimatorStateMachine stateMachine, AnimatorState target, bool isMoving, int direction)
    {
        var transition = stateMachine.AddAnyStateTransition(target);
        transition.hasExitTime = false;
        transition.hasFixedDuration = true;
        transition.duration = 0.05f;
        transition.canTransitionToSelf = false;
        transition.AddCondition(isMoving ? AnimatorConditionMode.If : AnimatorConditionMode.IfNot, 0f, IsMovingParameter);
        transition.AddCondition(AnimatorConditionMode.Equals, direction, FacingDirectionParameter);
    }

    private static Sprite[] GetSprites(IReadOnlyDictionary<string, Sprite> sprites, string avatarId, int row, IReadOnlyList<int> columns)
    {
        var result = new Sprite[columns.Count];
        for (var i = 0; i < columns.Count; i++)
        {
            var spriteName = GetSpriteName(avatarId, row, columns[i]);
            if (!sprites.TryGetValue(spriteName, out var sprite))
            {
                throw new InvalidOperationException($"Missing sprite '{spriteName}' for {avatarId}.");
            }

            result[i] = sprite;
        }

        return result;
    }

    private static string GetSpriteName(string avatarId, int row, int column)
    {
        var direction = row == 0 ? "Down" : row == 1 ? "Up" : "Side";
        return column < IdleFrameCount
            ? $"Avatar_{avatarId}_Idle_{direction}_{column}"
            : $"Avatar_{avatarId}_Walk_{direction}_{column - WalkStartColumn}";
    }

    private readonly struct SpriteNameTableEntry
    {
        public SpriteNameTableEntry(string name, long internalId)
        {
            Name = name;
            InternalId = internalId;
        }

        public string Name { get; }
        public long InternalId { get; }
    }

    private static void EnsureFolder(string path)
    {
        var parts = path.Split('/');
        var current = parts[0];
        for (var i = 1; i < parts.Length; i++)
        {
            var next = $"{current}/{parts[i]}";
            if (!AssetDatabase.IsValidFolder(next))
            {
                AssetDatabase.CreateFolder(current, parts[i]);
            }

            current = next;
        }
    }
}
