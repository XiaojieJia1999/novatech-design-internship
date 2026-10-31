using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using GameBasedLearning.Avatar;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class CoplayVoiceCastAudit
{
    private const string Output = "Temp/VoiceCastAudit20261006";

    public static string Inspect()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling)
            throw new InvalidOperationException("Inspect voice casting in idle Edit Mode.");
        Directory.CreateDirectory(Output);
        var report = new StringBuilder("scene\tspeaker\tobject\tasset\tsprite\tpreview\n");
        var exported = new Dictionary<string, string>();
        foreach (var entry in EditorBuildSettings.scenes.Where(s => s.enabled))
        {
            var scene = EditorSceneManager.OpenPreviewScene(entry.path);
            try
            {
                foreach (var root in scene.GetRootGameObjects())
                {
                    foreach (var position in root.GetComponentsInChildren<ChangeDialoguePosition>(true))
                        foreach (var speaker in position.speakers.Where(s => s != null && s.speakerTransform != null))
                        {
                            var renderer = speaker.speakerTransform.GetComponentInChildren<SpriteRenderer>(true);
                            Add(report, exported, entry.path, speaker.speakerName, speaker.speakerTransform.name, renderer?.sprite);
                        }
                    foreach (var speaker in root.GetComponentsInChildren<OfficeSmallTalkSpeaker>(true))
                        Add(report, exported, entry.path, speaker.DisplayName, speaker.Anchor.name,
                            speaker.Anchor.GetComponentInChildren<SpriteRenderer>(true)?.sprite);
                    foreach (var host in root.GetComponentsInChildren<ProductDesignScoringExplanationHost>(true))
                        foreach (var portrait in host.speakerPortraits.Where(p => p != null))
                            Add(report, exported, entry.path, portrait.speakerName, host.name, portrait.portrait);
                }
            }
            finally { EditorSceneManager.ClosePreviewScene(scene); }
        }
        var avatars = AssetDatabase.LoadAllAssetsAtPath("Assets/Resources/Avatars/BigPortraits/InternEngineerBig.png").OfType<Sprite>();
        foreach (var option in PlayerAvatarProfile.Options)
            Add(report, exported, "Avatar selection", option.DisplayName, option.Id,
                avatars.FirstOrDefault(s => s.name == "Big_" + option.Id));
        string path = Output + "/bindings.tsv";
        File.WriteAllText(path, report.ToString());
        return path + "\n" + report;
    }

    private static void Add(StringBuilder report, Dictionary<string, string> exported,
        string scene, string speaker, string owner, Sprite sprite)
    {
        if (sprite == null)
        {
            report.AppendLine($"{scene}\t{speaker}\t{owner}\tNONE\tNONE\tNONE");
            return;
        }
        string asset = AssetDatabase.GetAssetPath(sprite);
        string id = asset + "|" + sprite.name;
        if (!exported.TryGetValue(id, out string preview))
        {
            preview = Output + "/" + exported.Count.ToString("D2") + ".png";
            // Read the source texture without changing import settings or scene objects.
            var source = new Texture2D(2, 2);
            Texture2D crop = null;
            try
            {
                if (!source.LoadImage(File.ReadAllBytes(asset))) throw new IOException("Cannot read " + asset);
                Rect rect = sprite.rect;
                crop = new Texture2D((int)rect.width, (int)rect.height, TextureFormat.RGBA32, false);
                crop.SetPixels(source.GetPixels((int)rect.x, (int)rect.y, crop.width, crop.height));
                crop.Apply();
                File.WriteAllBytes(preview, crop.EncodeToPNG());
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(source);
                if (crop != null) UnityEngine.Object.DestroyImmediate(crop);
            }
            exported.Add(id, preview);
        }
        report.AppendLine($"{scene}\t{speaker}\t{owner}\t{asset}\t{sprite.name}\t{preview}");
    }
}
