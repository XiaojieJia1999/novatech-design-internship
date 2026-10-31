using UnityEngine;
using UnityEngine.UIElements;
public class ScorePresentInMain : MonoBehaviour
{

    public UIDocument uiDocument;
    public GameObject badge1;
    public float badge1Threshold = 1f;

    private Label scoreText;
    private Label InstructionText;
    private float score;
    private string Instruction;

    void Start()
    {
        if (uiDocument != null)
        {scoreText = uiDocument.rootVisualElement.Q<Label>("ScoreLabel");
        InstructionText = uiDocument.rootVisualElement.Q<Label>("InstructionLabel");
        }
    }

    // Update is called once per frame
    void Update()
    {
        score = GameManager.Instance.Score1+GameManager.Instance.Score2;
        Instruction = GameManager.Instance.nextInstruction;
        if (scoreText != null)
        {
            //scoreText.text = "Score: " + score;
        }

        if (InstructionText != null)
        {
            InstructionText.text = Instruction;
        }


        if (badge1 != null)
        {
            badge1.SetActive(GameManager.Instance.Score1 >= badge1Threshold);
        }
    }
}
