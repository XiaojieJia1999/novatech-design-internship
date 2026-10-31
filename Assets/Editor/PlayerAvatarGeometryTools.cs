using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.U2D.Sprites;
using UnityEngine;

/// <summary>Changes sprite pivots in place without regenerating slices, clips or controllers.</summary>
public static class PlayerAvatarGeometryTools
{
    private const string SheetFolder = "Assets/Resources/Avatars/Directional/RuntimeSheets";
    private const string AnimationFolder = "Assets/Resources/Avatars/Animation";
    private const byte FootAlphaThreshold = 128;

    [MenuItem("Tools/Avatar/Align Directional Sprite Feet")]
    public static void AlignFeetMenu()
    {
        Debug.Log(AlignFeet());
    }

    public static string AlignFeet()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
            throw new InvalidOperationException("Align sprite feet in Edit Mode.");

        var changedSheets = 0;
        foreach (var path in Directory.GetFiles(SheetFolder, "*.png").OrderBy(p => p))
        {
            var assetPath = path.Replace('\\', '/');
            var importer = (TextureImporter)AssetImporter.GetAtPath(assetPath);
            var factory = new SpriteDataProviderFactories();
            factory.Init();
            var provider = factory.GetSpriteEditorDataProviderFromObject(importer);
            provider.InitSpriteEditorDataProvider();
            var rects = provider.GetSpriteRects();
            var oldPivots = rects.Select(r => r.pivot).ToArray();
            var oldAlignments = rects.Select(r => r.alignment).ToArray();
            AlignSpriteRects(assetPath, rects);
            if (rects.Select((r, i) => r.pivot != oldPivots[i] || r.alignment != oldAlignments[i]).All(same => !same))
                continue;

            var idsBefore = SpriteFileIds(assetPath);
            var originalMeta = File.ReadAllBytes(assetPath + ".meta");
            try
            {
                // Retain each existing rect, spriteID, name and name/file-ID table.
                provider.SetSpriteRects(rects);
                provider.Apply();
                importer.SaveAndReimport();
                var idsAfter = SpriteFileIds(assetPath);
                if (idsBefore.Count != idsAfter.Count ||
                    idsBefore.Any(pair => !idsAfter.TryGetValue(pair.Key, out var id) || id != pair.Value))
                    throw new InvalidOperationException("Sprite file IDs changed: " + assetPath);
            }
            catch
            {
                File.WriteAllBytes(assetPath + ".meta", originalMeta);
                AssetDatabase.ImportAsset(assetPath, ImportAssetOptions.ForceUpdate);
                throw;
            }
            changedSheets++;
        }

        SceneView.RepaintAll();
        return "Aligned " + changedSheets + " sprite sheets; names and sprite file IDs preserved.\n" + ValidateFeet();
    }

    // Also used by the full animation generator so a later rebuild retains this alignment.
    public static void AlignSpriteRects(string sheetPath, SpriteRect[] rects)
    {
        WithSourcePixels(sheetPath, (pixels, width, height) =>
        {
            foreach (var rect in rects)
            {
                var visible = VisiblePixels(pixels, width, height, rect.rect);
                rect.alignment = SpriteAlignment.Custom;
                // Bottom edge of the lowest opaque shoe pixel is local y=0.
                // Keep x unchanged: centering each silhouette would shift the walk cycle sideways.
                rect.pivot = new Vector2(rect.pivot.x, visible.yMin / rect.rect.height);
            }
        });
    }

    [MenuItem("Tools/Avatar/Validate Directional Sprite Feet")]
    public static void ValidateFeetMenu()
    {
        Debug.Log(ValidateFeet());
    }

    public static string ValidateFeet()
    {
        var frameCount = 0;
        var maxFootError = 0f;
        var measuredSprites = new HashSet<Sprite>();
        var report = new StringBuilder();
        report.AppendLine("name,width,height,footErrorPixels");
        foreach (var path in Directory.GetFiles(SheetFolder, "*.png").OrderBy(p => p))
        {
            var assetPath = path.Replace('\\', '/');
            WithSourcePixels(assetPath, (pixels, width, height) =>
            {
                foreach (var sprite in AssetDatabase.LoadAllAssetsAtPath(assetPath).OfType<Sprite>())
                {
                    var visible = VisiblePixels(pixels, width, height, sprite.rect);
                    var error = Mathf.Abs(visible.yMin - sprite.pivot.y);
                    maxFootError = Mathf.Max(maxFootError, error);
                    measuredSprites.Add(sprite);
                    frameCount++;
                    report.AppendLine(string.Format(System.Globalization.CultureInfo.InvariantCulture,
                        "{0},{1:F6},{2:F6},{3:F6}", sprite.name,
                        visible.width / sprite.pixelsPerUnit, visible.height / sprite.pixelsPerUnit, error));
                }
            });
        }

        var clips = 0;
        var keys = 0;
        var expectedClipKeys = new Dictionary<string, int>(StringComparer.Ordinal);
        for (var avatar = 1; avatar <= 5; avatar++)
        foreach (var direction in new[] { "Down", "Up", "Side" })
        {
            expectedClipKeys.Add($"InternEngineer_{avatar:00}_Idle_{direction}", 12);
            expectedClipKeys.Add($"InternEngineer_{avatar:00}_Walk_{direction}", direction == "Side" ? 8 : 10);
        }
        foreach (var guid in AssetDatabase.FindAssets("t:AnimationClip", new[] { AnimationFolder }))
        {
            var clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(AssetDatabase.GUIDToAssetPath(guid));
            if (!expectedClipKeys.TryGetValue(clip.name, out var expectedKeys))
                throw new InvalidOperationException("Unexpected or duplicate avatar clip: " + clip.name);
            var spriteBindings = AnimationUtility.GetObjectReferenceCurveBindings(clip)
                .Where(binding => binding.type == typeof(SpriteRenderer) && binding.propertyName == "m_Sprite")
                .ToArray();
            if (spriteBindings.Length != 1)
                throw new InvalidOperationException("Expected exactly one sprite curve in " + clip.name);
            var curve = AnimationUtility.GetObjectReferenceCurve(clip, spriteBindings[0]);
            if (curve == null || curve.Length != expectedKeys)
                throw new InvalidOperationException(
                    $"Expected {expectedKeys} sprite keys in {clip.name}, found {curve?.Length ?? 0}.");
            var spritePrefix = "Avatar_" + clip.name + "_";
            foreach (var key in curve)
            {
                if (!(key.value is Sprite sprite))
                    throw new InvalidOperationException("Missing sprite key in " + clip.name);
                if (!sprite.name.StartsWith(spritePrefix, StringComparison.Ordinal))
                    throw new InvalidOperationException("Wrong avatar, animation or direction in " + clip.name + ": " + sprite.name);
                // Every key must use a sheet sprite included in the foot-alignment measurements above.
                if (!measuredSprites.Contains(sprite))
                    throw new InvalidOperationException("Unmeasured sprite key in " + clip.name + ": " + sprite.name);
                keys++;
            }
            expectedClipKeys.Remove(clip.name);
            clips++;
        }
        if (frameCount != 195 || clips != 30 || keys != 320 || expectedClipKeys.Count != 0 || maxFootError > 0.01f)
            throw new InvalidOperationException(
                $"Avatar geometry validation failed: {frameCount} frames, {clips} clips, {keys} keys, foot error {maxFootError} px.");

        Directory.CreateDirectory("Temp/AvatarGeometry");
        File.WriteAllText("Temp/AvatarGeometry/frame-measurements.csv", report.ToString());
        return $"PASS: {frameCount} sprites, {clips} clips, {keys} sprite keys; maximum foot error {maxFootError:F6} pixels.";
    }

    private static Dictionary<string, long> SpriteFileIds(string path)
    {
        return AssetDatabase.LoadAllAssetsAtPath(path).OfType<Sprite>().ToDictionary(s => s.name, s =>
        {
            AssetDatabase.TryGetGUIDAndLocalFileIdentifier(s, out string guid, out long id);
            return id;
        });
    }

    private static void WithSourcePixels(string path, Action<Color32[], int, int> inspect)
    {
        var texture = new Texture2D(2, 2, TextureFormat.RGBA32, false);
        try
        {
            if (!ImageConversion.LoadImage(texture, File.ReadAllBytes(path)))
                throw new InvalidOperationException("Cannot decode sprite sheet: " + path);
            inspect(texture.GetPixels32(), texture.width, texture.height);
        }
        finally
        {
            UnityEngine.Object.DestroyImmediate(texture);
        }
    }

    private static RectInt VisiblePixels(Color32[] pixels, int width, int height, Rect rect)
    {
        var x0 = Mathf.RoundToInt(rect.x);
        var y0 = Mathf.RoundToInt(rect.y);
        var w = Mathf.RoundToInt(rect.width);
        var h = Mathf.RoundToInt(rect.height);
        if (x0 < 0 || y0 < 0 || x0 + w > width || y0 + h > height)
            throw new InvalidOperationException("Sprite rect outside source texture: " + rect);
        var minX = w;
        var minY = h;
        var maxX = -1;
        var maxY = -1;
        for (var y = 0; y < h; y++)
        for (var x = 0; x < w; x++)
        {
            if (pixels[(y0 + y) * width + x0 + x].a < FootAlphaThreshold) continue;
            minX = Mathf.Min(minX, x);
            minY = Mathf.Min(minY, y);
            maxX = Mathf.Max(maxX, x);
            maxY = Mathf.Max(maxY, y);
        }
        if (maxY < 0) throw new InvalidOperationException("Sprite contains no opaque pixels: " + rect);
        return new RectInt(minX, minY, maxX - minX + 1, maxY - minY + 1);
    }
}
