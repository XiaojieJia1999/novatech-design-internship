using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class SetupProductDesignDashboardScores
{
    private const string ScenePath = "Assets/Scenes/GameScene.unity";
    private static readonly string[] AbilityScoreLabels =
    {
        "1. Onboarding Readiness: ",
        "2. Mechatronics Understanding: ",
        "3. IoT Connectivity Thinking: ",
        "4. Cyber-Physical Systems Thinking: ",
        "5. Big Data Analysis: ",
        "6. Project Framing: ",
        "7. Requirement Analysis: ",
        "8. Function Modeling: ",
        "9. Concept Design: ",
        "10. Verification Thinking: "
    };

    [MenuItem("Tools/UI/Setup Product Design Dashboard Scores")]
    public static void Execute()
    {
        var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        var manager = GameObject.Find("GameManager")?.GetComponent<GameManager>();
        var texts = Object.FindObjectsByType<TMP_Text>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        var scoreHeader = texts.FirstOrDefault(text => text.gameObject.name == "Scores_label");
        var level1 = texts.FirstOrDefault(text => text.gameObject.name == "Level1");
        var level2 = texts.FirstOrDefault(text => text.gameObject.name == "Level2");
        var level3 = texts.FirstOrDefault(text => text.gameObject.name == "Level3");
        var level4 = texts.FirstOrDefault(text => text.gameObject.name == "Level4");
        var level5 = texts.FirstOrDefault(text => text.gameObject.name == "Level5");
        var level6 = texts.FirstOrDefault(text => text.gameObject.name == "Level6");
        var level7 = texts.FirstOrDefault(text => text.gameObject.name == "Level7");
        var level8 = texts.FirstOrDefault(text => text.gameObject.name == "Level8");
        var level9 = texts.FirstOrDefault(text => text.gameObject.name == "Level9");
        var level10 = texts.FirstOrDefault(text => text.gameObject.name == "Level10");

        if (manager == null || level1 == null || level2 == null || level3 == null || level4 == null || level5 == null || level6 == null || level7 == null || level8 == null)
        {
            Debug.LogError("SetupProductDesignDashboardScores: Could not find GameManager or Level1-Level8 score text objects.");
            return;
        }

        if (level9 == null)
        {
            level9 = CreateScoreTextFromTemplate(level8, "Level9", AbilityScoreLabels[8]);
        }
        else
        {
            level9.text = AbilityScoreLabels[8];
            EditorUtility.SetDirty(level9);
        }

        if (level10 == null)
        {
            level10 = CreateScoreTextFromTemplate(level9, "Level10", AbilityScoreLabels[9]);
        }
        else
        {
            level10.text = AbilityScoreLabels[9];
            EditorUtility.SetDirty(level10);
        }

        if (scoreHeader != null)
        {
            scoreHeader.text = "Ability Scores:";
            EditorUtility.SetDirty(scoreHeader);
        }

        TMP_Text[] scoreTexts =
        {
            level1,
            level2,
            level3,
            level4,
            level5,
            level6,
            level7,
            level8,
            level9,
            level10
        };

        for (int i = 0; i < scoreTexts.Length; i++)
        {
            if (scoreTexts[i] == null)
                continue;

            scoreTexts[i].text = AbilityScoreLabels[i];
            EditorUtility.SetDirty(scoreTexts[i]);
        }

        manager.score1Text = level1;
        manager.conceptScore1Text = level2;
        manager.conceptScore2Text = level3;
        manager.conceptScore3Text = level4;
        manager.conceptScore4Text = level5;
        manager.conceptScore5Text = null;
        manager.projectIntroductionScoreText = level6;
        manager.requirementGenerationScoreText = level7;
        manager.functionModelingScoreText = level8;
        manager.conceptDevelopmentScoreText = level9;
        manager.conceptTestScoreText = level10;

        EditorUtility.SetDirty(manager);
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        AssetDatabase.SaveAssets();

        Debug.Log("SetupProductDesignDashboardScores: Bound ScorePanel rows to 10 ability score labels.");
    }

    private static TMP_Text CreateScoreTextFromTemplate(TMP_Text template, string name, string label)
    {
        var clone = Object.Instantiate(template.gameObject, template.transform.parent);
        clone.name = name;

        var rect = clone.GetComponent<RectTransform>();
        var templateRect = template.GetComponent<RectTransform>();
        if (rect != null && templateRect != null)
        {
            rect.anchorMin = templateRect.anchorMin;
            rect.anchorMax = templateRect.anchorMax;
            rect.pivot = templateRect.pivot;
            rect.sizeDelta = templateRect.sizeDelta;
            rect.anchoredPosition = templateRect.anchoredPosition + new Vector2(0f, -42f);
        }

        var text = clone.GetComponent<TMP_Text>();
        text.text = label;
        EditorUtility.SetDirty(text);
        return text;
    }
}
