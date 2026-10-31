using UnityEngine;
using UnityEngine.UIElements;
using Yarn.Unity;

public class ScoreUpdates : MonoBehaviour
{
    public DialogueRunner dialogueRunner;
    public UIDocument uiDocument;

    private Label scoreText;

    private void Start()
    {
        if (uiDocument != null)
            scoreText = uiDocument.rootVisualElement.Q<Label>("ScoreLabel");
    }

    private void Update()
    {
        float currentAttemptScore = GetScore();
        if (scoreText != null)
            scoreText.text = $"Score: {currentAttemptScore:0.#}";
    }

    public float GetScore()
    {
        if (dialogueRunner != null && dialogueRunner.VariableStorage != null
            && dialogueRunner.VariableStorage.TryGetValue<float>("$score", out float score))
        {
            return score;
        }

        return 0f;
    }
}
