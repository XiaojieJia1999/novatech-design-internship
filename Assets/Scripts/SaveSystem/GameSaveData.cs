using System;
using System.Collections.Generic;

[Serializable]
public class GameSaveData
{
    public int version = 1;
    public string slotId;
    public string savedAtUtc;
    public string sceneName = "GameScene";

    public bool hasPlayerPosition;
    public float playerX;
    public float playerY;
    public float playerZ;

    public string avatarId;
    public string avatarPresetName;
    public string playerDisplayName;

    public int currentStep;
    public int totalSteps = 10;
    public float allScore;
    public float score1;
    public float score2;
    public float projectIntroductionScore;
    public float requirementGenerationScore;
    public float functionModelingScore;
    public float conceptDevelopmentScore;
    public float conceptTestScore;
    public List<float> conceptScores = new List<float>();

    public bool[] signedOffBadges = new bool[10];
    public bool[] completedTasks = new bool[10];

    public string overallGoal;
    public string currentModuleName;
    public string currentModuleGoal;
    public string currentModuleWhy;
    public string nextInstruction;
    public bool hasPlayedIntroDialogue;
}

[Serializable]
public class SaveSlotMeta
{
    public int version = 1;
    public string slotId;
    public string displayName;
    public string playerDisplayName;
    public string avatarId;
    public string avatarPresetName;
    public string createdAtUtc;
    public string savedAtUtc;
    public string sceneName;
    public string currentTask;
    public string nextInstruction;
    public int signedOffBadgeCount;
    public int internshipDay;
    public float totalScore;
}
