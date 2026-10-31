using System;

/// <summary>Captured once when a Yarn conversation starts, before sign-off can advance its day.</summary>
[Serializable]
public sealed class DialogueHistoryContext
{
    public int storyDay;
    public string sceneName;
    public string activityId;
    public string activityName;
    public string sessionId;
    public string nodeName;

    public static DialogueHistoryContext Capture(string sceneName, string sessionId, string nodeName)
    {
        var context = new DialogueHistoryContext
        {
            storyDay = GameManager.Instance != null ? GameManager.Instance.StoryDay : 0,
            sceneName = sceneName ?? string.Empty,
            sessionId = sessionId ?? string.Empty,
            nodeName = nodeName ?? string.Empty
        };

        // Scene identity stays correct when an earlier room is replayed during a later main task.
        // Result conversations in shared halls may override this with their Yarn result variables.
        switch (sceneName)
        {
            case "Room1":
            case "dialogue1":
                context.SetActivity("onboarding", "Intro Quiz"); break;
            case "RoomMechantronics":
                context.SetActivity("mechatronics", "Mechatronics"); break;
            case "RoomIoT":
                context.SetActivity("iot", "IoT"); break;
            case "RoomCPS":
                context.SetActivity("cps", "CPS"); break;
            case "RoomBigData":
                context.SetActivity("big_data", "Big Data & Analytics"); break;
            case "ProjectIntroductionRoom":
                context.SetActivity("project_intro", "Project Introduction"); break;
            case "ConferenceRoom":
                context.SetActivity("requirement_generation", "Requirement Generation"); break;
            case "FunctionModelingRoom":
                context.SetActivity("function_modeling", "Function Modeling"); break;
            case "ConceptDevelopmentRoom":
                context.SetActivity("concept_development", "Concept Development"); break;
            case "ConceptTestRoom":
                context.SetActivity("concept_test", "Concept Test"); break;
            case "GameScene":
                context.SetActivity("main_hall", "Main Hall"); break;
            case "GameScene2":
                context.SetActivity("concept_hall", "Concept Training Hall"); break;
            case "GameSceneProject":
                context.SetActivity("project_hall", "Project Design Hall"); break;
            case "HRDepartment":
                context.SetActivity("hr_certification", "Internship Certification"); break;
            default:
                if (!string.IsNullOrWhiteSpace(sceneName))
                    context.SetActivity("scene:" + sceneName, sceneName);
                break;
        }
        return context;
    }

    private void SetActivity(string activityId, string activityName)
    {
        this.activityId = activityId;
        this.activityName = activityName;
    }
}
