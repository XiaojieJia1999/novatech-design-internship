using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using Yarn.Unity;

public class ConceptStatsPersistentLoader : MonoBehaviour
{
    [Header("Yarn Runner")]
    public DialogueRunner dialogueRunner;

    [Header("Persistent Stats")]
    public string conceptStatsFileName = "concept_stats.json";
    public string targetVariableName = "$conceptStats";
    [TextArea]
    public string emptyStatsText = "No onboarding report is available yet. Please complete the knowledge check with Nick first.";

    private void Start()
    {
        if (dialogueRunner != null)
        {
            dialogueRunner.AddCommandHandler("LoadConceptStats", LoadConceptStats);
        }
    }

    public void LoadConceptStats()
    {
        if (dialogueRunner == null || dialogueRunner.VariableStorage == null)
        {
            Debug.LogWarning("ConceptStatsPersistentLoader: DialogueRunner or VariableStorage is not assigned.");
            return;
        }

        if (TryLoadSnapshot(conceptStatsFileName, out var snapshot))
        {
            string text = GetReviewFormattedText(snapshot, emptyStatsText);
            dialogueRunner.VariableStorage.SetValue(targetVariableName, text);
            dialogueRunner.VariableStorage.SetValue("$score", GetReviewScore(snapshot));
            SetReviewFocus(dialogueRunner, snapshot);
            bool previouslySignedOff = IsSignedOff(snapshot);
            SetSignOffVariables(snapshot, previouslySignedOff);
            MarkReviewedByMarry(conceptStatsFileName, snapshot);
            return;
        }

        dialogueRunner.VariableStorage.SetValue(targetVariableName, string.Empty);
        dialogueRunner.VariableStorage.SetValue("$score", 0);
        SetReviewFocus(dialogueRunner, null);
        dialogueRunner.VariableStorage.SetValue("$onboardingPreviouslySignedOff", false);
        dialogueRunner.VariableStorage.SetValue("$onboardingNewSignOff", false);
    }

    public static bool TryLoadSnapshot(string fileName, out ConceptStatsSnapshot snapshot)
    {
        snapshot = null;

        if (string.IsNullOrEmpty(fileName))
            return false;

        string path = SaveSlotManager.GetActiveSlotFilePath(fileName);
        if (!File.Exists(path))
            return false;

        try
        {
            string json = File.ReadAllText(path);
            snapshot = JsonUtility.FromJson<ConceptStatsSnapshot>(json);
            return snapshot != null;
        }
        catch (Exception ex)
        {
            Debug.LogWarning($"ConceptStatsPersistentLoader: Failed to load concept stats from {path}: {ex.Message}");
            return false;
        }
    }

    public static string LoadFormattedText(string fileName, string fallbackText = "")
    {
        if (!TryLoadSnapshot(fileName, out var snapshot))
            return fallbackText;

        return string.IsNullOrEmpty(snapshot.formattedText) ? fallbackText : snapshot.formattedText;
    }

    public static float GetReviewScore(ConceptStatsSnapshot snapshot)
    {
        return snapshot != null && snapshot.hasLatestAttempt ? snapshot.latestAttemptScore : snapshot?.score ?? 0f;
    }

    public static List<ConceptStatEntry> CloneConcepts(List<ConceptStatEntry> concepts)
    {
        if (concepts == null)
            return null;

        var copy = new List<ConceptStatEntry>();
        foreach (ConceptStatEntry entry in concepts)
            if (entry != null)
                copy.Add(JsonUtility.FromJson<ConceptStatEntry>(JsonUtility.ToJson(entry)));
        return copy;
    }

    public static void SetReviewFocus(DialogueRunner runner, ConceptStatsSnapshot snapshot)
    {
        if (runner == null || runner.VariableStorage == null)
            return;

        runner.VariableStorage.SetValue("$onboardingReviewFocus", snapshot == null ? string.Empty : MarryReviewFocus.ForOnboarding(snapshot));
        if (snapshot != null)
            DialogueTtsController.PreloadYarnVariables(runner, "line:tts_onboarding_review_focus", "$onboardingReviewFocus");
    }

    public static string GetReviewFormattedText(ConceptStatsSnapshot snapshot, string fallbackText = "")
    {
        if (snapshot == null)
            return fallbackText;

        if (snapshot.hasLatestAttempt && !string.IsNullOrEmpty(snapshot.latestAttemptFormattedText))
            return snapshot.latestAttemptFormattedText;

        return string.IsNullOrEmpty(snapshot.formattedText) ? fallbackText : snapshot.formattedText;
    }

    public static void ApplySnapshotScoreToGameManager(ConceptStatsSnapshot snapshot)
    {
        if (snapshot == null || GameManager.Instance == null)
            return;

        GameManager.Instance.Score1 = snapshot.score;
        GameManager.Instance.SetLearningTaskCompleted("onboarding");
        if (IsSignedOff(snapshot))
            GameManager.Instance.SetBadgeSignedOff(1);

        GameManager.Instance.RecalculateAllScore();
        GameManager.Instance.RefreshUI();
    }

    public static bool IsCurrentAttemptSignedOff(ConceptStatsSnapshot snapshot)
    {
        if (snapshot == null)
            return false;

        if (snapshot.hasLatestAttempt)
            return snapshot.latestAttemptScore > YarnJsonLoader.OnboardingMasteryThreshold;

        return snapshot.score > YarnJsonLoader.OnboardingMasteryThreshold;
    }

    public static bool IsSignedOff(ConceptStatsSnapshot snapshot)
    {
        return snapshot != null && (snapshot.signedOffEver || snapshot.marryReviewed && IsCurrentAttemptSignedOff(snapshot));
    }

    public static bool MarkReviewedByMarry(string fileName, ConceptStatsSnapshot snapshot = null)
    {
        if (snapshot == null && !TryLoadSnapshot(fileName, out snapshot))
            return false;

        if (snapshot == null)
            return false;

        snapshot.marryReviewed = true;
        if (IsCurrentAttemptSignedOff(snapshot))
            snapshot.signedOffEver = true;

        string path = SaveSlotManager.GetActiveSlotFilePath(fileName);
        File.WriteAllText(path, JsonUtility.ToJson(snapshot, true));
        ApplySnapshotScoreToGameManager(snapshot);
        GameSaveService.SaveCurrentGame();
        return true;
    }

    private void SetSignOffVariables(ConceptStatsSnapshot snapshot, bool previouslySignedOff)
    {
        if (dialogueRunner == null || dialogueRunner.VariableStorage == null)
            return;

        bool currentAttemptSignedOff = IsCurrentAttemptSignedOff(snapshot);
        dialogueRunner.VariableStorage.SetValue("$onboardingPreviouslySignedOff", previouslySignedOff);
        dialogueRunner.VariableStorage.SetValue("$onboardingNewSignOff", currentAttemptSignedOff && snapshot != null && !previouslySignedOff);
    }
}
