using UnityEngine;
using UnityEngine.UI;
using UnityEditor;
using UnityEditor.SceneManagement;

/// <summary>
/// Editor-only setup script. Run via Coplay execute_script to create the
/// Room1Picture UI panel in the currently open Room1 scene.
/// </summary>
public class Room1PictureSetup
{
    public static void Execute()
    {
        // ── 1. Locate the Dialogue System Canvas ──────────────────────────
        var dialogueSystem = GameObject.Find("Dialogue System");
        if (dialogueSystem == null)
        {
            Debug.LogError("Room1PictureSetup: 'Dialogue System' not found in scene.");
            return;
        }

        Transform canvasTransform = dialogueSystem.transform.Find("Canvas");
        if (canvasTransform == null)
        {
            Debug.LogError("Room1PictureSetup: 'Dialogue System/Canvas' not found.");
            return;
        }

        // ── 2. Remove any existing Room1Picture ───────────────────────────
        Transform existing = canvasTransform.Find("Room1Picture");
        if (existing != null)
        {
            UnityEngine.Object.DestroyImmediate(existing.gameObject);
            Debug.Log("Room1PictureSetup: Removed existing Room1Picture.");
        }

        // ── 3. Create the outer panel ─────────────────────────────────────
        //   Position: upper-right quadrant of the canvas (center anchor)
        //   Size: 480 × 360  (4:3, matches common question image ratio)
        //   Background: semi-transparent dark panel for readability
        GameObject panel = new GameObject("Room1Picture");
        panel.transform.SetParent(canvasTransform, false);

        RectTransform panelRT = panel.AddComponent<RectTransform>();
        panelRT.anchorMin        = new Vector2(0.5f, 0.5f);
        panelRT.anchorMax        = new Vector2(0.5f, 0.5f);
        panelRT.pivot            = new Vector2(0.5f, 0.5f);
        panelRT.anchoredPosition = new Vector2(430f, 120f);   // right of centre, above mid
        panelRT.sizeDelta        = new Vector2(480f, 360f);

        Image panelBg = panel.AddComponent<Image>();
        panelBg.color = new Color(0f, 0f, 0f, 0.65f);        // dark, semi-transparent

        // ── 4. Create the inner Image (actual picture) ────────────────────
        //   Stretches to fill the panel with 12 px padding on each side.
        //   preserveAspect is set here and also enforced at runtime.
        GameObject imgObj = new GameObject("DisplayImage");
        imgObj.transform.SetParent(panel.transform, false);

        RectTransform imgRT  = imgObj.AddComponent<RectTransform>();
        imgRT.anchorMin        = Vector2.zero;
        imgRT.anchorMax        = Vector2.one;
        imgRT.anchoredPosition = Vector2.zero;
        imgRT.sizeDelta        = new Vector2(-24f, -24f);     // 12 px padding all sides

        Image img        = imgObj.AddComponent<Image>();
        img.color          = Color.white;
        img.preserveAspect = true;

        // ── 5. Attach the QuestionImageDisplay MonoBehaviour ─────────────
        System.Type displayType =
            System.Type.GetType("QuestionImageDisplay, Assembly-CSharp");

        if (displayType == null)
        {
            // Fallback: search all loaded assemblies
            foreach (var asm in System.AppDomain.CurrentDomain.GetAssemblies())
            {
                displayType = asm.GetType("QuestionImageDisplay");
                if (displayType != null) break;
            }
        }

        if (displayType == null)
        {
            Debug.LogError(
                "Room1PictureSetup: QuestionImageDisplay type not found. " +
                "Wait for Unity to compile the script, then run this setup again.");
            UnityEngine.Object.DestroyImmediate(panel);
            return;
        }

        MonoBehaviour displayComp = (MonoBehaviour)panel.AddComponent(displayType);

        // Wire the Image reference via reflection
        System.Reflection.FieldInfo field =
            displayType.GetField("displayImage",
                System.Reflection.BindingFlags.Public |
                System.Reflection.BindingFlags.Instance);
        if (field != null)
            field.SetValue(displayComp, img);
        else
            Debug.LogWarning("Room1PictureSetup: 'displayImage' field not found on QuestionImageDisplay.");

        // ── 6. Hide panel by default (shown only when a question has an image) ──
        panel.SetActive(false);

        // ── 7. Save the scene ─────────────────────────────────────────────
        EditorSceneManager.MarkSceneDirty(
            UnityEngine.SceneManagement.SceneManager.GetActiveScene());
        EditorSceneManager.SaveScene(
            UnityEngine.SceneManagement.SceneManager.GetActiveScene());

        Debug.Log("Room1PictureSetup: Done! 'Dialogue System/Canvas/Room1Picture' created and scene saved (dialogue1).");
    }
}
