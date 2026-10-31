using System.IO;
using UnityEngine;
using UnityEngine.UI;
using Yarn.Unity;

public class QuestionImageDisplay : MonoBehaviour
{
    [Header("Image Reference")]
    public Image displayImage;

    [Header("Dialogue Runner (for reading $imagePath variable)")]
    public DialogueRunner dialogueRunner;

    void Awake()
    {
        SetVisible(false);
    }

    /// <<ShowPicture Room1Picture>>
    /// Reads $imagePath from the DialogueRunner's VariableStorage directly.
    [YarnCommand("ShowPicture")]
    public void ShowPicture()
    {
        if (dialogueRunner == null)
        {
            Debug.LogWarning("QuestionImageDisplay: DialogueRunner not assigned.");
            return;
        }

        string imagePath = string.Empty;
        dialogueRunner.VariableStorage.TryGetValue<string>("$imagePath", out imagePath);

        if (string.IsNullOrEmpty(imagePath))
        {
            SetVisible(false);
            return;
        }

        Sprite sprite = LoadSprite(imagePath);
        if (sprite == null)
        {
            Debug.LogWarning($"QuestionImageDisplay: Could not load sprite at '{imagePath}' (checked persistentDataPath and Resources)");
            SetVisible(false);
            return;
        }

        displayImage.sprite = sprite;
        displayImage.preserveAspect = true;
        SetVisible(true);
    }

    /// <<HidePicture Room1Picture>>
    [YarnCommand("HidePicture")]
    public void HidePicture()
    {
        SetVisible(false);
    }

    private void SetVisible(bool visible)
    {
        Image bgImage = GetComponent<Image>();
        if (bgImage != null) bgImage.enabled = visible;
        if (displayImage != null) displayImage.enabled = visible;
    }

    /// <summary>
    /// Loads a sprite for the given imagePath key.
    /// Checks persistentDataPath/images/<imagePath>.png first, then falls back to Resources.
    /// </summary>
    public static Sprite LoadSprite(string imagePath)
    {
        // 1. Try persistentDataPath/images/<imagePath>.png
        string persistentFile = Path.Combine(Application.persistentDataPath, "images", imagePath + ".png");
        if (File.Exists(persistentFile))
        {
            byte[] bytes = File.ReadAllBytes(persistentFile);
            Texture2D tex = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            if (tex.LoadImage(bytes))
            {
                return Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f));
            }
        }

        // 2. Fall back to Resources
        return Resources.Load<Sprite>(imagePath);
    }
}
