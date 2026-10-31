using TMPro;
using UnityEngine;

// Retain serialized bindings for existing scenes and setup tools; dialogue typing audio is retired.
public class DialogueTypingSfx : MonoBehaviour
{
    public TMP_Text dialogueText;
    public AudioSource audioSource;
    public AudioClip typingClip;
    public int charactersPerSound = 3;
    public float volume = 0.35f;
    public float minimumInterval = 0.035f;
    public Vector2 pitchRange = new Vector2(0.95f, 1.05f);
    public bool fallbackOnly = true;
    public bool fallbackTypingActive;

    private void Awake()
    {
        fallbackTypingActive = false;
        enabled = false;
    }

    public void SetFallbackTypingActive(bool active) => fallbackTypingActive = false;
    public void PlayFallbackCue() { }
}
