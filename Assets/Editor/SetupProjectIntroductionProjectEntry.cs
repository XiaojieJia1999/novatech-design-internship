using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class SetupProjectIntroductionProjectEntry
{
    private const string ScenePath = "Assets/Scenes/GameSceneProject.unity";
    private const string SourceEntryName = "RequirementGeneration";
    private const string EntryName = "ProjectIntroduction";
    private const string TriggerName = "EnterProjectIntroductionTrigger";

    [MenuItem("Tools/Product Design/Setup Project Introduction Project Entry")]
    public static void Execute()
    {
        AssetDatabase.Refresh();
        var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);

        GameObject existing = GameObject.Find(EntryName);
        if (existing != null)
            Object.DestroyImmediate(existing);

        GameObject source = GameObject.Find(SourceEntryName);
        if (source == null)
        {
            Debug.LogError($"SetupProjectIntroductionProjectEntry: Could not find {SourceEntryName} in {ScenePath}.");
            return;
        }

        GameObject entry = Object.Instantiate(source);
        entry.name = EntryName;
        entry.transform.position = new Vector3(3.68f, -1.49f, 0f);

        TMP_Text label = entry.GetComponentsInChildren<TMP_Text>(true).FirstOrDefault();
        if (label != null)
        {
            label.text = "Project\nIntro";
            EditorUtility.SetDirty(label);
        }

        SceneControl trigger = entry.GetComponentInChildren<SceneControl>(true);
        if (trigger != null)
        {
            trigger.gameObject.name = TriggerName;
            trigger.sceneName = "ProjectIntroductionRoom";
            trigger.requiredBadgeNumber = 0;
            trigger.requiredBadgeNumbers = new int[0];
            trigger.lockedInstruction = "Complete all four concept understanding tasks, then check in with Marry before starting Project Introduction.";
            trigger.lockedBlinkObjectName = string.Empty;
            trigger.allowPersistentResultFallback = false;
            trigger.enforceBadgeGate = false;
            EditorUtility.SetDirty(trigger);
        }
        else
        {
            Debug.LogWarning("SetupProjectIntroductionProjectEntry: Duplicated entry has no SceneControl trigger.");
        }

        EditorUtility.SetDirty(entry);
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();

        Debug.Log("SetupProjectIntroductionProjectEntry: Added Project Introduction entry to GameSceneProject.");
    }
}
