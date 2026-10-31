using System.Linq;
using GameBasedLearning.Avatar;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using Yarn.Unity;

public static class SetupFunctionModelingDialogue
{
    private const string ScenePath = "Assets/Scenes/FunctionModelingRoom.unity";
    private const string DialogueSourceScenePath = "Assets/Scenes/RoomMechantronics.unity";
    private const string FunctionModelingYarnProjectPath = "Assets/Yarn/FunctionModeling/Project.yarnproject";
    private const string OpeningNode = "ProductDesign_FunctionModeling_Open";
    private const string OverallToSubfunctionsNode = "ProductDesign_FunctionModeling_AfterOverallFunction";
    private const string SubfunctionsToConnectionsNode = "ProductDesign_FunctionModeling_AfterSubfunctions";
    private const string ClosingNode = "ProductDesign_FunctionModeling_Close";
    private const string BigPortraitSheetPath = "Assets/Resources/Avatars/BigPortraits/InternEngineerBig.png";
    private const string DefaultBigPortraitName = "Big_InternEngineer_01";

    [MenuItem("Tools/Product Design/Bind Function Modeling Dialogue")]
    public static void Execute()
    {
        AssetDatabase.Refresh();

        Scene scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        EditorSceneManager.SetActiveScene(scene);

        GameObject root = FindSceneObjectInScene(scene, "FunctionModelingRoot");
        GameObject panel = FindSceneObjectInScene(scene, "FunctionModelingPanel");
        if (root == null || panel == null)
        {
            Debug.LogError("SetupFunctionModelingDialogue: FunctionModelingRoot and FunctionModelingPanel must exist in the scene.");
            return;
        }

        GameObject dialogueSystem = EnsureDialogueSystem(scene);
        EnsureSingleEventSystem(scene, dialogueSystem);
        EnsureEngineerAvatar(scene);

        FunctionModelingSessionCoordinator coordinator = root.GetComponent<FunctionModelingSessionCoordinator>();
        if (coordinator == null)
            coordinator = root.AddComponent<FunctionModelingSessionCoordinator>();

        coordinator.dialogueRunner = dialogueSystem == null ? null : dialogueSystem.GetComponent<DialogueRunner>();
        coordinator.openingNode = OpeningNode;
        coordinator.overallToSubfunctionsNode = OverallToSubfunctionsNode;
        coordinator.subfunctionsToConnectionsNode = SubfunctionsToConnectionsNode;
        coordinator.closingNode = ClosingNode;
        coordinator.functionModelingPanel = panel;
        coordinator.functionModelingController = root.GetComponent<FunctionModelingMinigameController>();
        coordinator.activeInstruction = "Function Modeling: transform requirements into an overall function, subfunctions, and connected flows.";
        coordinator.completionInstruction = "Press ESC to return to the Project area, then check in with Marry.";
        coordinator.requiredPreviousBadgeNumber = 7;
        coordinator.previousLevelName = "Requirement Generation";
        coordinator.prerequisiteMissingNode = "ProductDesign_FunctionModeling_PrerequisiteMissing";
        coordinator.prerequisiteMissingInstruction = "Finish Requirement Generation with Marry first, then come back to Function Modeling.";

        panel.SetActive(false);

        EditorUtility.SetDirty(root);
        EditorUtility.SetDirty(panel);
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();

        Debug.Log("SetupFunctionModelingDialogue: Opening Yarn dialogue is bound and FunctionModelingPanel starts hidden.");
    }

    private static void EnsureEngineerAvatar(Scene scene)
    {
        GameObject engineer = FindSceneObjectInScene(scene, "Engineer");
        if (engineer == null)
        {
            engineer = new GameObject("Engineer");
            SceneManager.MoveGameObjectToScene(engineer, scene);
        }

        engineer.transform.position = new Vector3(-5.65f, -2.9f, 0f);
        engineer.transform.localScale = new Vector3(0.7f, 0.7f, 0.7f);

        SpriteRenderer renderer = engineer.GetComponent<SpriteRenderer>();
        if (renderer == null)
            renderer = engineer.AddComponent<SpriteRenderer>();
        renderer.sortingOrder = -4;

        Sprite defaultSprite = LoadDefaultBigPortrait();
        if (defaultSprite != null)
            renderer.sprite = defaultSprite;

        PlayerBigAvatarApplier applier = engineer.GetComponent<PlayerBigAvatarApplier>();
        if (applier == null)
            applier = engineer.AddComponent<PlayerBigAvatarApplier>();

        var serializedApplier = new SerializedObject(applier);
        SerializedProperty targetRendererProperty = serializedApplier.FindProperty("targetRenderer");
        if (targetRendererProperty != null)
            targetRendererProperty.objectReferenceValue = renderer;
        serializedApplier.ApplyModifiedPropertiesWithoutUndo();

        EditorUtility.SetDirty(engineer);
        EditorUtility.SetDirty(renderer);
        EditorUtility.SetDirty(applier);
    }

    private static Sprite LoadDefaultBigPortrait()
    {
        return AssetDatabase.LoadAllAssetsAtPath(BigPortraitSheetPath)
            .OfType<Sprite>()
            .FirstOrDefault(sprite => sprite.name == DefaultBigPortraitName);
    }

    private static GameObject EnsureDialogueSystem(Scene targetScene)
    {
        GameObject existing = FindSceneObjectInScene(targetScene, "Dialogue System");
        if (existing != null)
            Object.DestroyImmediate(existing);

        Scene sourceScene = EditorSceneManager.OpenScene(DialogueSourceScenePath, OpenSceneMode.Additive);
        GameObject sourceDialogueSystem = FindSceneObjectInScene(sourceScene, "Dialogue System");
        if (sourceDialogueSystem == null)
        {
            Debug.LogError("SetupFunctionModelingDialogue: Could not find Dialogue System in RoomMechantronics scene.");
            EditorSceneManager.CloseScene(sourceScene, true);
            EditorSceneManager.SetActiveScene(targetScene);
            return null;
        }

        GameObject copy = Object.Instantiate(sourceDialogueSystem);
        copy.name = "Dialogue System";
        SceneManager.MoveGameObjectToScene(copy, targetScene);
        BindFunctionModelingYarnProject(copy);

        EditorSceneManager.CloseScene(sourceScene, true);
        EditorSceneManager.SetActiveScene(targetScene);
        return copy;
    }

    private static void BindFunctionModelingYarnProject(GameObject dialogueSystem)
    {
        DialogueRunner runner = dialogueSystem.GetComponent<DialogueRunner>();
        if (runner == null)
        {
            Debug.LogError("SetupFunctionModelingDialogue: Copied Dialogue System is missing DialogueRunner.");
            return;
        }

        YarnProject yarnProject = AssetDatabase.LoadAssetAtPath<YarnProject>(FunctionModelingYarnProjectPath);
        if (yarnProject == null)
        {
            Debug.LogError($"SetupFunctionModelingDialogue: Could not load {FunctionModelingYarnProjectPath}.");
            return;
        }

        var serializedRunner = new SerializedObject(runner);
        SerializedProperty yarnProjectProperty = serializedRunner.FindProperty("yarnProject");
        if (yarnProjectProperty == null)
        {
            Debug.LogError("SetupFunctionModelingDialogue: DialogueRunner serialized field 'yarnProject' was not found.");
            return;
        }

        yarnProjectProperty.objectReferenceValue = yarnProject;
        serializedRunner.ApplyModifiedPropertiesWithoutUndo();
        EditorUtility.SetDirty(runner);
    }

    private static void EnsureSingleEventSystem(Scene scene, GameObject preferredRoot)
    {
        EventSystem primary = preferredRoot == null
            ? null
            : preferredRoot.GetComponentInChildren<EventSystem>(true);

        var eventSystems = new System.Collections.Generic.List<EventSystem>();
        foreach (EventSystem eventSystem in Resources.FindObjectsOfTypeAll<EventSystem>())
        {
            if (eventSystem == null || eventSystem.gameObject.scene != scene)
                continue;

            eventSystems.Add(eventSystem);
        }

        if (primary == null && eventSystems.Count > 0)
            primary = eventSystems[0];

        if (primary == null)
        {
            GameObject eventSystemObject = new GameObject("EventSystem");
            SceneManager.MoveGameObjectToScene(eventSystemObject, scene);
            primary = eventSystemObject.AddComponent<EventSystem>();
        }

        primary.gameObject.SetActive(true);
        primary.enabled = true;

        BaseInputModule inputModule = primary.GetComponent<BaseInputModule>();
        if (inputModule == null)
            inputModule = primary.gameObject.AddComponent<StandaloneInputModule>();
        inputModule.enabled = true;

        foreach (EventSystem eventSystem in eventSystems)
        {
            if (eventSystem == null || eventSystem == primary)
                continue;

            Object.DestroyImmediate(eventSystem.gameObject);
        }

        EditorUtility.SetDirty(primary.gameObject);
    }

    private static GameObject FindSceneObjectInScene(Scene scene, string objectName)
    {
        foreach (GameObject candidate in Resources.FindObjectsOfTypeAll<GameObject>())
        {
            if (candidate == null || candidate.scene != scene)
                continue;

            if (candidate.name == objectName)
                return candidate;
        }

        return null;
    }
}
