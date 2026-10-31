using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Yarn.Unity;

public static class SetupOfficeSmallTalk
{
    [MenuItem("Tools/GameScene/Bind Staff Small Talk to Existing Yarn")]
    public static void Menu() => Debug.Log(Install());

    public static string Install()
    {
        var scene = SceneManager.GetActiveScene();
        if (scene.path != "Assets/Scenes/GameScene.unity" || EditorApplication.isPlayingOrWillChangePlaymode)
            throw new Exception("Open GameScene in Edit Mode.");
        var player = UnityEngine.Object.FindFirstObjectByType<PlayerController2D>();
        var runner = UnityEngine.Object.FindFirstObjectByType<DialogueRunner>();
        var line = runner.DialoguePresenters.OfType<LinePresenter>().FirstOrDefault();
        var options = runner.DialoguePresenters.OfType<OptionsPresenter>().FirstOrDefault();
        if (player == null || runner == null || line == null)
            throw new Exception("The existing player, Yarn runner and line presenter are required.");

        string dir = "DesignReferences/GameScene/StaffSmallTalk/YarnMigration";
        Directory.CreateDirectory(dir);
        EditorSceneManager.SaveScene(scene, dir + "/BeforeBinding_" + DateTime.Now.ToString("yyyyMMdd_HHmmss") + ".unity", true);
        Undo.IncrementCurrentGroup();
        int undo = Undo.GetCurrentGroup();
        Undo.SetCurrentGroupName("Bind office small talk to existing Yarn");
        try
        {
            var root = GameObject.Find("OfficeSmallTalk");
            if (root == null)
            {
                var staffRoot = GameObject.Find("Arrangement/SittingHuman");
                var staff = staffRoot.GetComponentsInChildren<SpriteRenderer>(true).Select(r => r.transform)
                    .OrderByDescending(t => t.position.y > 0).ThenBy(t => t.position.x).ToArray();
                if (staff.Length != 8) throw new Exception("Expected eight seated staff.");
                root = new GameObject("OfficeSmallTalk");
                Undo.RegisterCreatedObjectUndo(root, "Add proximity bindings");
                root.AddComponent<OfficeSmallTalkController>();
                var profiles = new GameObject("StaffProfiles");
                profiles.transform.SetParent(root.transform, false);
                string[] names = { "Evan", "Leo", "Owen", "Maya", "Zoe", "Sam", "Riley", "Theo" };
                for (int i = 0; i < staff.Length; i++)
                {
                    var go = new GameObject(names[i]);
                    go.transform.SetParent(profiles.transform, false);
                    var profile = new SerializedObject(go.AddComponent<OfficeSmallTalkSpeaker>());
                    profile.FindProperty("speakerAnchor").objectReferenceValue = staff[i];
                    profile.FindProperty("displayName").stringValue = names[i];
                    profile.ApplyModifiedPropertiesWithoutUndo();
                }
            }
            var controller = root.GetComponent<OfficeSmallTalkController>();
            var speakers = root.GetComponentsInChildren<OfficeSmallTalkSpeaker>(true);
            if (controller == null || speakers.Length == 0) throw new Exception("Invalid existing small-talk bindings.");

            var position = UnityEngine.Object.FindFirstObjectByType<ChangeDialoguePosition>();
            if (position == null) position = Undo.AddComponent<ChangeDialoguePosition>(runner.gameObject);
            Undo.RecordObject(position, "Bind existing Yarn presenters");
            if (position.dialogueRunner == null) position.dialogueRunner = runner;
            if (position.linePresenterRect == null) position.linePresenterRect = line.transform as RectTransform;
            if (position.optionsPresenterRect == null && options != null) position.optionsPresenterRect = options.transform as RectTransform;
            if (position.dialogueCanvas == null) position.dialogueCanvas = line.GetComponentInParent<Canvas>();
            if (position.dialogueCanvas != null && position.dialogueCanvas.sortingOrder < 10)
            {
                // Main-office world signs use order 8; keep text above them and below the HUD (100).
                Undo.RecordObject(position.dialogueCanvas, "Keep Yarn subtitles above office signs");
                position.dialogueCanvas.sortingOrder = 10;
                EditorUtility.SetDirty(position.dialogueCanvas);
            }
            foreach (var speaker in speakers)
            {
                var data = new SerializedObject(speaker);
                if (string.IsNullOrWhiteSpace(speaker.StartNode))
                    data.FindProperty("startNode").stringValue = "OfficeSmallTalk_" + speaker.DisplayName;
                data.ApplyModifiedProperties();
                if (!runner.YarnProject.NodeNames.Contains(speaker.StartNode))
                    throw new Exception("Missing compiled Yarn node: " + speaker.StartNode);
                BindSpeaker(position, speaker.DisplayName, speaker.Anchor);
            }
            BindSpeaker(position, "You", player.transform);
            EditorUtility.SetDirty(position);
            var settings = new SerializedObject(controller);
            if (settings.FindProperty("player").objectReferenceValue == null) settings.FindProperty("player").objectReferenceValue = player;
            if (settings.FindProperty("mainDialogueRunner").objectReferenceValue == null) settings.FindProperty("mainDialogueRunner").objectReferenceValue = runner;
            if (settings.FindProperty("dialoguePosition").objectReferenceValue == null) settings.FindProperty("dialoguePosition").objectReferenceValue = position;
            var items = settings.FindProperty("speakers");
            if (items.arraySize == 0)
            {
                items.arraySize = speakers.Length;
                for (int i = 0; i < speakers.Length; i++) items.GetArrayElementAtIndex(i).objectReferenceValue = speakers[i];
            }
            settings.ApplyModifiedProperties();
            // The previous bespoke UI is replaced by the existing Yarn presenters and TTS.
            var oldBubble = root.transform.Find("StaffSpeechBubble");
            if (oldBubble != null) Undo.DestroyObjectImmediate(oldBubble.gameObject);
            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene)) throw new IOException("Could not save GameScene.");
            Undo.CollapseUndoOperations(undo);
            return "Bound " + speakers.Length + " proximity profiles to " + AssetDatabase.GetAssetPath(runner.YarnProject) +
                "; existing Yarn UI and TTS retained. Independent speech bubble removed.";
        }
        catch { Undo.RevertAllDownToGroup(undo); throw; }
    }

    private static void BindSpeaker(ChangeDialoguePosition position, string name, Transform anchor)
    {
        var existing = position.speakers.FirstOrDefault(s => s != null && s.speakerName == name);
        if (existing == null) position.speakers.Add(new SpeakerEntry { speakerName = name, speakerTransform = anchor });
        else if (existing.speakerTransform == null) existing.speakerTransform = anchor;
    }
}

