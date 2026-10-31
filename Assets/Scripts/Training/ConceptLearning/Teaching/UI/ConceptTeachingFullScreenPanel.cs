using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Scene-authored shell for large Concept Learning teaching pages.
/// Bind it through ConceptTeachingPlayer instead of constructing the outer UI at runtime.
/// </summary>
public sealed class ConceptTeachingFullScreenPanel : MonoBehaviour
{
    [Tooltip("Keep authored anchors and sizes. Runtime will only show/hide areas and place the teaching page prefab into Table Root.")]
    public bool preserveSceneLayout = true;

    [Header("Roots")]
    public RectTransform rootRect;
    public CanvasGroup rootCanvasGroup;
    public RectTransform panelRect;
    public RectTransform controlsRect;
    public CanvasGroup controlsCanvasGroup;

    [Header("Dialogue")]
    public TMP_Text speakerNameText;
    public TMP_Text dialogueText;
    public Image speakerImage;

    [Header("Content")]
    public TMP_Text titleText;
    public TMP_Text subtitleText;
    public RectTransform visualFrame;
    public Image visualImage;
    public RectTransform tableRoot;

    [Header("Controls")]
    public Button toggleButton;
    public TMP_Text toggleButtonText;
    public Button nextButton;
    public TMP_Text nextButtonText;

    public void ResolveMissingReferences()
    {
        if (rootRect == null)
        {
            rootRect = GetComponent<RectTransform>();
        }

        if (rootCanvasGroup == null && rootRect != null)
        {
            rootCanvasGroup = rootRect.GetComponent<CanvasGroup>();
        }

        if (panelRect == null)
        {
            panelRect = FindRect("TablePanel");
        }

        if (controlsRect == null)
        {
            controlsRect = FindRect("ConceptTeachingFullScreenControls");
        }

        if (controlsCanvasGroup == null && controlsRect != null)
        {
            controlsCanvasGroup = controlsRect.GetComponent<CanvasGroup>();
        }

        if (speakerNameText == null)
        {
            speakerNameText = FindComponent<TMP_Text>("SpeakerName");
        }

        if (dialogueText == null)
        {
            dialogueText = FindComponent<TMP_Text>("DialogueText");
        }

        if (speakerImage == null)
        {
            speakerImage = FindComponent<Image>("SpeakerImage");
        }

        if (titleText == null)
        {
            titleText = FindComponent<TMP_Text>("Title");
        }

        if (subtitleText == null)
        {
            subtitleText = FindComponent<TMP_Text>("Subtitle");
        }

        if (visualFrame == null)
        {
            visualFrame = FindRect("SensorExampleImageFrame");
        }

        if (visualImage == null)
        {
            visualImage = FindComponent<Image>("SensorExampleImage");
        }

        if (tableRoot == null)
        {
            tableRoot = FindRect("TableContent");
        }

        if (toggleButton == null)
        {
            toggleButton = FindComponent<Button>("FullScreenDiagramToggleButton");
        }

        if (toggleButtonText == null && toggleButton != null)
        {
            toggleButtonText = toggleButton.GetComponentInChildren<TMP_Text>(true);
        }

        if (nextButton == null)
        {
            nextButton = FindComponent<Button>("NextButton");
        }

        if (nextButtonText == null && nextButton != null)
        {
            nextButtonText = nextButton.GetComponentInChildren<TMP_Text>(true);
        }
    }

    public bool HasRequiredBindings(out string missing)
    {
        ResolveMissingReferences();

        if (rootRect == null)
        {
            missing = nameof(rootRect);
            return false;
        }

        if (rootCanvasGroup == null)
        {
            missing = nameof(rootCanvasGroup);
            return false;
        }

        if (panelRect == null)
        {
            missing = nameof(panelRect);
            return false;
        }

        if (speakerNameText == null)
        {
            missing = nameof(speakerNameText);
            return false;
        }

        if (dialogueText == null)
        {
            missing = nameof(dialogueText);
            return false;
        }

        if (speakerImage == null)
        {
            missing = nameof(speakerImage);
            return false;
        }

        if (tableRoot == null)
        {
            missing = nameof(tableRoot);
            return false;
        }

        if (controlsRect == null)
        {
            missing = nameof(controlsRect);
            return false;
        }

        if (controlsCanvasGroup == null)
        {
            missing = nameof(controlsCanvasGroup);
            return false;
        }

        if (toggleButton == null)
        {
            missing = nameof(toggleButton);
            return false;
        }

        if (toggleButtonText == null)
        {
            missing = nameof(toggleButtonText);
            return false;
        }

        if (nextButton == null)
        {
            missing = nameof(nextButton);
            return false;
        }

        if (nextButtonText == null)
        {
            missing = nameof(nextButtonText);
            return false;
        }

        if (controlsRect.IsChildOf(rootRect))
        {
            missing = "controlsRect must remain outside rootRect so Show stays available after Hide";
            return false;
        }

        missing = string.Empty;
        return true;
    }

    private RectTransform FindRect(string objectName)
    {
        Transform searchRoot = transform.parent != null ? transform.parent : transform;
        Transform child = FindChildRecursive(searchRoot, objectName);
        return child != null ? child.GetComponent<RectTransform>() : null;
    }

    private T FindComponent<T>(string objectName) where T : Component
    {
        Transform searchRoot = transform.parent != null ? transform.parent : transform;
        Transform child = FindChildRecursive(searchRoot, objectName);
        return child != null ? child.GetComponent<T>() : null;
    }

    private static Transform FindChildRecursive(Transform parent, string objectName)
    {
        if (parent == null || string.IsNullOrWhiteSpace(objectName))
        {
            return null;
        }

        if (parent.name == objectName)
        {
            return parent;
        }

        for (int i = 0; i < parent.childCount; i++)
        {
            Transform result = FindChildRecursive(parent.GetChild(i), objectName);
            if (result != null)
            {
                return result;
            }
        }

        return null;
    }

    private void OnValidate()
    {
        ResolveMissingReferences();
    }
}
