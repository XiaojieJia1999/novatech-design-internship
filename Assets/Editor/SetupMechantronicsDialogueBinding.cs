using UnityEngine;

/// <summary>Reports the current dialogue position component’s speaker bindings.</summary>
public static class SetupMechantronicsDialogueBinding
{
    public static void Validate()
    {
        var dialogueSystem = GameObject.Find("Dialogue System");
        if (dialogueSystem == null)
        {
            Debug.LogError("SetupMechantronicsDialogueBinding.Validate: Could not find 'Dialogue System'.");
            return;
        }

        var component = dialogueSystem.GetComponent<ChangeDialoguePosition>();
        if (component == null)
        {
            Debug.LogError("SetupMechantronicsDialogueBinding.Validate: ChangeDialoguePosition is missing.");
            return;
        }

        int count = component.speakers == null ? 0 : component.speakers.Count;
        Debug.Log($"SetupMechantronicsDialogueBinding.Validate: speakers count = {count}");

        if (component.speakers != null)
        {
            for (int i = 0; i < component.speakers.Count; i++)
            {
                var entry = component.speakers[i];
                string name = entry == null ? "<null-entry>" : entry.speakerName;
                string target = entry == null || entry.speakerTransform == null
                    ? "<null-transform>"
                    : entry.speakerTransform.name;
                Debug.Log($"SetupMechantronicsDialogueBinding.Validate: [{i}] speakerName='{name}', transform='{target}'");
            }
        }
    }
}
