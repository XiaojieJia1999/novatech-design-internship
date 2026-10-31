using System;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Object = UnityEngine.Object;

/// <summary>Incremental installation: never rebuilds or restyles the existing certificate.</summary>
public static class SetupHRModuleCertificates
{
    public const string ScenePath = "Assets/Scenes/HRDepartment.unity";

    [MenuItem("Tools/Ending/Add Optional HR Module Certificates")]
    public static string Execute()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) throw new InvalidOperationException("Exit Play Mode before installing HR UI.");
        Scene active = SceneManager.GetActiveScene();
        Scene scene = SceneManager.GetSceneByPath(ScenePath);
        bool opened = !scene.isLoaded;
        if (opened) scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Additive);
        try
        {
            var original = scene.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<Component>(true))
                .Where(c => c != null && !(c is HREndingCertificateController) && !(c is AutoStartDialogueOnSceneLoad))
                .ToDictionary(c => c, c => EditorJsonUtility.ToJson(c));
            ApplyToScene(scene);
            foreach (var entry in original)
                if (entry.Key == null || EditorJsonUtility.ToJson(entry.Key) != entry.Value)
                    throw new InvalidOperationException("An existing component changed unexpectedly: " + entry.Key?.name + " / " + entry.Key?.GetType().Name);
            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene)) throw new InvalidOperationException("HR scene could not be saved.");
            return "Installed optional certificates. Preserved " + original.Count + " existing components, including all original layout, colors, text, and signatures.";
        }
        finally
        {
            if (opened) EditorSceneManager.CloseScene(scene, true);
            if (active.IsValid() && active.isLoaded) SceneManager.SetActiveScene(active);
        }
    }

    public static void ApplyToScene(Scene scene)
    {
        var controller = scene.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<HREndingCertificateController>(true)).Single();
        if (controller.certificatePanel == null || controller.certificateCard == null || controller.returnButton == null)
            throw new InvalidOperationException("Assign the existing HR certificate card and buttons before installing services.");
        var auto = controller.GetComponent<AutoStartDialogueOnSceneLoad>();
        if (auto != null)
        {
            auto.startNode = "HR_Reception";
            auto.requireBadge = false;
            auto.waitForSaveRestore = true;
            EditorUtility.SetDirty(auto);
        }
        Transform card = controller.certificateCard;
        TMP_Text titleTemplate = FindText(card, "CertificateTitle");
        TMP_Text bodyTemplate = FindText(card, "CertificateBody");
        TMP_Text nameTemplate = FindText(card, "RecipientName");
        controller.certificateTitleText = titleTemplate;
        controller.certificateBodyText = bodyTemplate;
        controller.recognitionText = FindText(card, "RecognitionText");

        if (controller.backToCertificatesButton == null)
        {
            Transform existing = controller.certificatePanel.transform.Find("BackToCertificatesButton");
            controller.backToCertificatesButton = existing != null ? existing.GetComponent<Button>()
                : CloneButton(controller.returnButton, controller.certificatePanel.transform, "BackToCertificatesButton", "Back to certificates",
                    new Vector2(0.025f, 0.925f), new Vector2(0.23f, 0.98f));
        }
        if (controller.moduleBadgeImage == null)
        {
            Transform existing = card.Find("ModuleBadge");
            controller.moduleBadgeImage = existing != null ? existing.GetComponent<Image>()
                : NewImage(card, "ModuleBadge", Color.white, new Vector2(0.025f, 0.265f), new Vector2(0.115f, 0.365f));
            controller.moduleBadgeImage.preserveAspect = true;
            controller.moduleBadgeImage.raycastTarget = false;
            controller.moduleBadgeImage.gameObject.SetActive(false);
        }

        // Once installed, subsequent runs keep all authored UI and module content untouched.
        if (controller.servicesPanel == null)
        {
            var panel = NewImage(controller.certificatePanel.transform.parent, "HRCertificateServicesPanel",
                controller.certificatePanel.GetComponent<Image>().color, Vector2.zero, Vector2.one);
            controller.servicesPanel = panel.gameObject;
            var menu = NewImage(panel.transform, "ServicesCard", card.GetComponent<Image>().color,
                new Vector2(0.16f, 0.08f), new Vector2(0.84f, 0.92f));
            var outline = menu.gameObject.AddComponent<Outline>();
            var sourceOutline = card.GetComponent<Outline>();
            if (sourceOutline != null) EditorUtility.CopySerialized(sourceOutline, outline);
            var shadow = menu.gameObject.AddComponent<Shadow>();
            var sourceShadow = card.GetComponent<Shadow>();
            if (sourceShadow != null) EditorUtility.CopySerialized(sourceShadow, shadow);
            CloneText(titleTemplate, menu.transform, "ServicesTitle", "NovaTech Human Resources", 40,
                new Vector2(0.06f, 0.87f), new Vector2(0.94f, 0.97f));
            controller.servicesMessageText = CloneText(bodyTemplate, menu.transform, "ServicesMessage",
                "Collect any completed module now or return later, even after your internship. Your next assignment stays the same.", 21,
                new Vector2(0.08f, 0.78f), new Vector2(0.92f, 0.87f));

            string[] ids = { "mechatronics", "iot", "cps", "big_data" };
            string[] names = { "Mechatronics", "IoT", "CPS", "Big Data & Analytics" };
            string[] badges = { "Mechatronics", "IoT", "CPS", "BigData" };
            string[] bodies = {
                "For completing NovaTech's Mechatronics module with approved technical sign-off, covering sensors, actuators, control loops, interfaces, and system testing.",
                "For completing NovaTech's IoT module with approved technical sign-off, covering device connectivity, edge and cloud systems, protocols, and end-to-end data flow.",
                "For completing NovaTech's CPS module with approved technical sign-off, covering cyber-physical integration, state modeling, real-time response, and reliability.",
                "For completing NovaTech's Big Data & Analytics module with approved technical sign-off, covering data pipelines, storage and processing, analytical models, and evaluation."
            };
            string[] recognition = { "Mechatronics - Sensing, Control & Actuation", "IoT - Connected Devices & Data Flow",
                "CPS - Cyber-Physical Systems", "Big Data & Analytics - Evidence from Data" };
            var options = new List<HRModuleCertificateOption>();
            for (int i = 0; i < ids.Length; i++)
            {
                float top = 0.765f - i * 0.12f;
                var row = NewImage(menu.transform, "Module_" + ids[i], new Color(1f, 0.99f, 0.95f, 1f),
                    new Vector2(0.06f, top - 0.103f), new Vector2(0.94f, top));
                var sprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Action Icons/Badges/GameBadge_" + badges[i] + ".png");
                var icon = NewImage(row.transform, "ModuleIcon", Color.white, new Vector2(0.015f, 0.12f), new Vector2(0.095f, 0.88f));
                icon.sprite = sprite;
                icon.preserveAspect = true;
                icon.raycastTarget = false;
                CloneText(nameTemplate, row.transform, "ModuleName", names[i], 26,
                    new Vector2(0.12f, 0.45f), new Vector2(0.76f, 0.94f), TextAlignmentOptions.MidlineLeft);
                var status = CloneText(bodyTemplate, row.transform, "Status", "Requires Marry's module sign-off", 18,
                    new Vector2(0.12f, 0.03f), new Vector2(0.76f, 0.48f), TextAlignmentOptions.MidlineLeft);
                var button = CloneButton(controller.returnButton, row.transform, "CollectButton", "Collect",
                    new Vector2(0.79f, 0.19f), new Vector2(0.975f, 0.81f));
                options.Add(new HRModuleCertificateOption { moduleId = ids[i], displayName = names[i], requiredBadgeNumber = i + 2,
                    certificateBody = bodies[i], recognitionText = recognition[i], badgeSprite = sprite,
                    button = button, statusText = status, actionText = button.GetComponentInChildren<TMP_Text>(true) });
            }
            controller.moduleCertificates = options.ToArray();
            controller.finalCertificateButton = CloneButton(controller.returnButton, menu.transform, "FinalCertificateButton",
                "Internship Completion Certificate", new Vector2(0.18f, 0.195f), new Vector2(0.82f, 0.263f));
            controller.finalCertificateStatusText = CloneText(bodyTemplate, menu.transform, "FinalCertificateStatus",
                "Requires Marry's final technical sign-off - view requirements", 18,
                new Vector2(0.08f, 0.15f), new Vector2(0.92f, 0.19f));
            controller.servicesReturnButton = CloneButton(controller.returnButton, menu.transform, "ReturnToMainOfficeButton",
                "Return to Main Office", new Vector2(0.29f, 0.045f), new Vector2(0.71f, 0.115f));
            panel.gameObject.SetActive(false);
        }
        EditorUtility.SetDirty(controller);
    }

    private static TMP_Text FindText(Transform root, string name)
    { return root.GetComponentsInChildren<TMP_Text>(true).Single(t => t.name == name); }

    private static Image NewImage(Transform parent, string name, Color color, Vector2 min, Vector2 max)
    {
        var obj = new GameObject(name, typeof(RectTransform), typeof(Image));
        obj.transform.SetParent(parent, false);
        SetRect(obj.GetComponent<RectTransform>(), min, max);
        var image = obj.GetComponent<Image>();
        image.color = color;
        return image;
    }

    private static TMP_Text CloneText(TMP_Text template, Transform parent, string name, string text, float size,
        Vector2 min, Vector2 max, TextAlignmentOptions alignment = TextAlignmentOptions.Center)
    {
        TMP_Text label = Object.Instantiate(template, parent, false);
        label.name = name;
        SetRect(label.rectTransform, min, max);
        label.text = text;
        label.fontSize = size;
        label.enableAutoSizing = false;
        label.alignment = alignment;
        label.raycastTarget = false;
        return label;
    }

    private static Button CloneButton(Button template, Transform parent, string name, string text, Vector2 min, Vector2 max)
    {
        Button button = Object.Instantiate(template, parent, false);
        button.name = name;
        button.onClick = new Button.ButtonClickedEvent();
        button.targetGraphic = button.GetComponent<Image>();
        // Button tint already carries the original navy palette; do not multiply it by navy twice.
        button.GetComponent<Image>().color = Color.white;
        SetRect(button.GetComponent<RectTransform>(), min, max);
        var label = button.GetComponentInChildren<TMP_Text>(true);
        if (label != null) { label.text = text; label.fontSize = 20; label.raycastTarget = false; }
        button.gameObject.SetActive(true);
        return button;
    }

    private static void SetRect(RectTransform rect, Vector2 min, Vector2 max)
    {
        rect.anchorMin = min;
        rect.anchorMax = max;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
        rect.localScale = Vector3.one;
    }
}
