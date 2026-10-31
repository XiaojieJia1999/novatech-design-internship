using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Security.Cryptography;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Run through Coplay execute_script in MainMenu Edit Mode. All writes are under
// project Temp; the selected slot, live scenes, PlayerPrefs and real saves stay intact.
public static class ValidateSaveUiIsolation
{
    private const BindingFlags PrivateInstance = BindingFlags.Instance | BindingFlags.NonPublic;
    private const BindingFlags PrivateStatic = BindingFlags.Static | BindingFlags.NonPublic;
    private static int checks;

    public static string Execute()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode || GameManager.Instance != null
            || SceneManager.GetActiveScene().name != "MainMenu")
            throw new InvalidOperationException("Run in MainMenu Edit Mode without a live GameManager.");

        var originalManager = GameManager.Instance;
        var slotField = typeof(SaveSlotManager).GetField("activeSlotId", PrivateStatic);
        object originalSlot = slotField.GetValue(null);
        string selectedSlot = PlayerPrefs.GetString("GameSave.ActiveSlotId", string.Empty);
        Dictionary<string, string> realSavesBefore = Fingerprint(SaveSlotManager.SavesRootPath);
        string directory = Path.GetFullPath(Path.Combine("Temp", "SaveUiIsolation", Guid.NewGuid().ToString("N")));
        Directory.CreateDirectory(directory);
        Scene preview = EditorSceneManager.NewPreviewScene();
        var root = new GameObject("Save UI isolation validation");
        root.SetActive(false);
        SceneManager.MoveGameObjectToScene(root, preview);
        checks = 0;

        try
        {
            // A rooted slot ID is a test-only path override via reflection. Never
            // call SetActiveSlot, which would change the real PlayerPrefs selection.
            slotField.SetValue(null, directory);
            Require(Path.GetFullPath(SaveSlotManager.GetActiveSlotPath()) == directory, "All persistence paths are isolated");
            var manager = root.AddComponent<GameManager>();
            GameManager.Instance = manager;
            BindFixtureUi(manager, root.transform);
            WriteResults(directory);
            Dictionary<string, string> sourceResults = Fingerprint(directory);

            Seed(manager);
            GameSaveService.ApplyPersistentResultSnapshots();
            Require(manager.scoreText.text.StartsWith("Score: "), "Ordinary snapshot application still refreshes UI");
            GameSaveData expected = Capture(directory);
            Require(expected.currentStep == 6, "Sign-off count still drives progress");
            Require(expected.completedTasks.All(value => value), "All ten completed tasks restored");
            Require(expected.signedOffBadges.SequenceEqual(new[] { true, true, false, true, false, true, false, true, false, true }),
                "Pending results do not grant badges");
            Require(expected.score1 == 7.5f && expected.score2 == 0.75f, "Onboarding official score and legacy Score2 retained");
            Require(expected.conceptScores.SequenceEqual(new[] { 8f, 7f, 6f, 5f }), "Concept official scores retained");
            Require(expected.allScore == 69.25f, "Combined score formula unchanged");

            Seed(manager);
            manager.scoreText.text = "UNTOUCHED SAVE UI";
            manager.progressText.text = "UNTOUCHED PROGRESS";
            manager.overallGoalText.text = "UNTOUCHED GOAL";
            manager.fillBar.sizeDelta = new Vector2(123f, 17f);
            manager.hallCalendarRoot.SetActive(true);
            manager.badgeImage1.SetActive(false);
            // A resolver pass would add this component to our fixture, giving a
            // second sentinel independent of visible text.
            UnityEngine.Object.DestroyImmediate(manager.scorePanelRoot.GetComponent<DashboardFloatingPanel>());
            Require(GameSaveService.SaveCurrentGame(), "Actual SaveCurrentGame completes");
            Require(manager.scoreText.text == "UNTOUCHED SAVE UI" && manager.progressText.text == "UNTOUCHED PROGRESS"
                && manager.overallGoalText.text == "UNTOUCHED GOAL", "Save does not mutate bound text");
            Require(manager.fillBar.sizeDelta == new Vector2(123f, 17f), "Save does not resize progress bar");
            Require(manager.hallCalendarRoot.activeSelf && !manager.badgeImage1.activeSelf, "Save does not change object visibility");
            Require(manager.scorePanelRoot.GetComponent<DashboardFloatingPanel>() == null, "Save does not resolve/augment UI objects");
            Require(!manager.suppressBadgeNotifications, "Prior badge-notification flag restored");

            GameSaveData saved = JsonUtility.FromJson<GameSaveData>(File.ReadAllText(Path.Combine(directory, SaveSlotManager.GameSaveFileName)));
            expected.savedAtUtc = saved.savedAtUtc;
            Require(JsonUtility.ToJson(saved) == JsonUtility.ToJson(expected), "Serialized game_save data equals the ordinary refresh path");
            SaveSlotMeta meta = JsonUtility.FromJson<SaveSlotMeta>(File.ReadAllText(Path.Combine(directory, SaveSlotManager.MetaFileName)));
            Require(meta.totalScore == saved.allScore && meta.signedOffBadgeCount == 6 && meta.internshipDay == 7,
                "Metadata score, sign-offs and day remain consistent");
            Require(meta.nextInstruction == "Keep the pending review guidance." && saved.hasPlayedIntroDialogue,
                "Dialogue intro flag and current guidance retained");
            Require(sourceResults.All(pair => FileHash(pair.Key) == pair.Value), "Saving does not rewrite result snapshots");

            manager.RefreshUI();
            Require(manager.scoreText.text == $"Score: {saved.allScore:0.#}" && manager.progressText.text.Contains("6 / 10"),
                "Next normal refresh displays synchronized data");
            Require(manager.scorePanelRoot.GetComponent<DashboardFloatingPanel>() != null, "Normal UI resolution resumes");
            manager.suppressBadgeNotifications = true;
            GameSaveService.ApplyPersistentResultSnapshots();
            Require(manager.suppressBadgeNotifications, "An already-suppressed badge flag is preserved");
            CheckNestedScopes(manager);

            Require(PlayerPrefs.GetString("GameSave.ActiveSlotId", string.Empty) == selectedSlot, "Selected slot preference unchanged");
            Require(SameFingerprints(realSavesBefore, Fingerprint(SaveSlotManager.SavesRootPath)), "Real save files are byte-for-byte unchanged");
            string report = "PASS: " + checks + " save/UI isolation checks. No live scene or player-save changes. Artifacts: " + directory;
            File.WriteAllText(Path.Combine(directory, "verification.txt"), report);
            return report;
        }
        finally
        {
            GameManager.Instance = originalManager;
            slotField.SetValue(null, originalSlot);
            EditorSceneManager.ClosePreviewScene(preview);
        }
    }

    private static void CheckNestedScopes(GameManager manager)
    {
        MethodInfo suppress = typeof(GameManager).GetMethod("SuppressUIRefresh", PrivateInstance);
        manager.scoreText.text = "NESTED";
        using ((IDisposable)suppress.Invoke(manager, null))
        {
            try
            {
                using (var inner = (IDisposable)suppress.Invoke(manager, null))
                {
                    manager.RefreshUI();
                    Require(manager.scoreText.text == "NESTED", "Nested scope suppresses UI");
                    // Dispose twice must be harmless; using performs the second call.
                    inner.Dispose();
                    throw new InvalidOperationException("Expected scope unwind");
                }
            }
            catch (InvalidOperationException ex) when (ex.Message == "Expected scope unwind") { }
            manager.RefreshUI();
            Require(manager.scoreText.text == "NESTED", "Inner disposal/exception does not release outer suppression");
        }
        Require(manager.scoreText.text == "NESTED", "Scope disposal itself never flushes UI during teardown");
        manager.RefreshUI();
        Require(manager.scoreText.text.StartsWith("Score: "), "Suppression is released after exception and nested disposal");
    }

    private static void Seed(GameManager manager)
    {
        manager.suppressBadgeNotifications = true;
        manager.SetBadgeSignedOffOverrides(Array.Empty<bool>());
        manager.Score1 = 0;
        manager.Score2 = 0.75f;
        manager.ProjectIntroductionScore = manager.RequirementGenerationScore = manager.FunctionModelingScore = 0;
        manager.ConceptDevelopmentScore = manager.ConceptTestScore = 0;
        manager.conceptScores = new List<float>();
        manager.onboardingCompleted = manager.mechatronicsCompleted = manager.iotCompleted = manager.cpsCompleted = manager.bigDataCompleted = false;
        manager.projectIntroductionCompleted = manager.requirementGenerationCompleted = manager.functionModelingCompleted = false;
        manager.conceptDevelopmentCompleted = manager.conceptTestCompleted = false;
        manager.currentStep = 0;
        manager.totalSteps = 10;
        manager.overallGoal = manager.currentModuleName = manager.currentModuleGoal = manager.currentModuleWhy = string.Empty;
        manager.nextInstruction = "Keep the pending review guidance.";
        manager.hasPlayedIntroDialogue = true;
        manager.RecalculateAllScore();
        manager.PrimeBadgeNotificationsFromCurrentState();
        manager.suppressBadgeNotifications = false;
    }

    private static void BindFixtureUi(GameManager manager, Transform root)
    {
        manager.scoreText = Text(root, "score");
        manager.progressText = Text(root, "progress");
        manager.overallGoalText = Text(root, "goal");
        manager.scorePanelRoot = Child(root, "fixture score panel");
        manager.learningDetailsPanel = Child(root, "fixture details");
        manager.scorePanelToggleButton = Child(root, "fixture score toggle").AddComponent<Button>();
        manager.learningDetailsToggleButton = Child(root, "fixture details toggle").AddComponent<Button>();
        manager.scorePanelToggleButtonText = Text(root, "score toggle label");
        manager.learningDetailsToggleButtonText = Text(root, "details toggle label");
        manager.hallScheduleBoardText = Text(root, "fixture legacy schedule");
        manager.hallCalendarRoot = Child(root, "fixture calendar");
        manager.hallCalendarHeaderText = Text(root, "calendar header");
        manager.hallCalendarDayText = Text(root, "calendar day");
        manager.fillBar = Child(root, "fill", typeof(RectTransform)).GetComponent<RectTransform>();
        manager.badgeImage1 = Child(root, "badge", typeof(RectTransform), typeof(Image));
    }

    private static GameObject Child(Transform root, string name, params Type[] components)
    {
        var child = new GameObject(name, components);
        child.transform.SetParent(root, false);
        return child;
    }

    private static TMP_Text Text(Transform root, string name)
    {
        return Child(root, name, typeof(RectTransform), typeof(TextMeshProUGUI)).GetComponent<TMP_Text>();
    }

    private static void WriteResults(string directory)
    {
        File.WriteAllText(Path.Combine(directory, "concept_stats.json"), JsonUtility.ToJson(new ConceptStatsSnapshot
        {
            score = 7.5f, signedOffEver = true, hasLatestAttempt = true, latestAttemptScore = 2.5f
        }));
        var concept = new ConceptRoomResultsSnapshot();
        string[] roomIds = { "mechatronics", "iot", "cps", "big_data" };
        for (int i = 0; i < roomIds.Length; i++)
            concept.rooms.Add(new ConceptRoomResultEntry
            {
                roomId = roomIds[i], score = 8f - i, maxScore = 10f, signedOffEver = i % 2 == 0,
                hasLatestAttempt = true, latestAttemptScore = 2f, latestAttemptMaxScore = 10f
            });
        File.WriteAllText(Path.Combine(directory, ConceptRoomResultsPersistence.DefaultFileName), JsonUtility.ToJson(concept));
        var product = new ProductDesignResultsSnapshot();
        for (int badge = 6; badge <= 10; badge++)
            product.levels.Add(new ProductDesignLevelResultEntry
            {
                levelId = ProductDesignResultsPersistence.GetLevelIdForBadgeNumber(badge), levelNumber = badge,
                score = badge - 1f, maxScore = 10f, signedOffEver = badge % 2 == 0,
                hasLatestAttempt = true, latestAttemptScore = 1f, latestAttemptMaxScore = 10f
            });
        File.WriteAllText(Path.Combine(directory, ProductDesignResultsPersistence.DefaultFileName), JsonUtility.ToJson(product));
    }

    private static GameSaveData Capture(string directory)
    {
        return (GameSaveData)typeof(GameSaveService).GetMethod("CaptureCurrentGame", PrivateStatic)
            .Invoke(null, new object[] { directory, SceneManager.GetActiveScene().name, null });
    }

    private static Dictionary<string, string> Fingerprint(string path)
    {
        return Directory.Exists(path)
            ? Directory.GetFiles(path, "*", SearchOption.AllDirectories).ToDictionary(file => file, FileHash)
            : new Dictionary<string, string>();
    }

    private static string FileHash(string path)
    {
        using (var hash = SHA256.Create())
        using (var stream = File.OpenRead(path))
            return Convert.ToBase64String(hash.ComputeHash(stream));
    }

    private static bool SameFingerprints(Dictionary<string, string> left, Dictionary<string, string> right)
    {
        return left.Count == right.Count && left.All(pair => right.TryGetValue(pair.Key, out string value) && value == pair.Value);
    }

    private static void Require(bool condition, string description)
    {
        checks++;
        if (!condition) throw new InvalidOperationException("Save/UI regression: " + description);
    }
}
