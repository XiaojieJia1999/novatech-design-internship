public static class LearningPrerequisiteGuard
{
    public static bool HasBadgeOrLocalResult(int badgeNumber)
    {
        if (badgeNumber <= 0)
            return true;

        if (GameManager.Instance != null && GameManager.Instance.HasBadge(badgeNumber))
            return true;

        return HasLocalResultForBadge(badgeNumber) || HasSavedGameBadge(badgeNumber);
    }

    public static bool HasLocalResultForBadge(int badgeNumber)
    {
        switch (badgeNumber)
        {
            case 1:
                return HasOnboardingResult();
            case 2:
            case 3:
            case 4:
            case 5:
                return HasConceptRoomResult(badgeNumber);
            case 6:
            case 7:
            case 8:
            case 9:
            case 10:
                return ProductDesignResultsPersistence.IsBadgeUnlockedForBadgeNumber(badgeNumber);
            default:
                return false;
        }
    }

    /// <summary>
    /// Returns the best official score still available in the restored runtime
    /// or game_save.json. This is a recovery path for an already signed-off
    /// badge whose detailed result JSON was deleted or came from an older save.
    /// </summary>
    public static bool TryGetSavedOfficialScore(int badgeNumber, out float score)
    {
        score = 0f;
        bool found = TryGetRuntimeScore(badgeNumber, out float runtimeScore);
        if (found)
            score = runtimeScore;

        if (SaveSlotManager.HasActiveSlot
            && GameSaveService.TryLoadGameSave(SaveSlotManager.ActiveSlotId, out GameSaveData data)
            && TryGetGameSaveScore(data, badgeNumber, out float savedScore))
        {
            if (!found || savedScore > score)
                score = savedScore;

            found = true;
        }

        return found;
    }

    private static bool HasSavedGameBadge(int badgeNumber)
    {
        if (badgeNumber <= 0 || !SaveSlotManager.HasActiveSlot)
            return false;

        if (!GameSaveService.TryLoadGameSave(SaveSlotManager.ActiveSlotId, out GameSaveData data)
            || data?.signedOffBadges == null)
        {
            return false;
        }

        int index = badgeNumber - 1;
        return index >= 0
            && index < data.signedOffBadges.Length
            && data.signedOffBadges[index];
    }

    private static bool TryGetRuntimeScore(int badgeNumber, out float score)
    {
        score = 0f;
        GameManager manager = GameManager.Instance;
        if (manager == null)
            return false;

        if (badgeNumber == 1)
        {
            score = manager.Score1;
            return true;
        }

        int conceptIndex = badgeNumber - 2;
        if (conceptIndex < 0
            || manager.conceptScores == null
            || conceptIndex >= manager.conceptScores.Count)
        {
            return false;
        }

        score = manager.conceptScores[conceptIndex];
        return true;
    }

    private static bool TryGetGameSaveScore(GameSaveData data, int badgeNumber, out float score)
    {
        score = 0f;
        if (data == null)
            return false;

        if (badgeNumber == 1)
        {
            score = data.score1;
            return true;
        }

        int conceptIndex = badgeNumber - 2;
        if (conceptIndex < 0
            || data.conceptScores == null
            || conceptIndex >= data.conceptScores.Count)
        {
            return false;
        }

        score = data.conceptScores[conceptIndex];
        return true;
    }

    private static bool HasOnboardingResult()
    {
        if (!ConceptStatsPersistentLoader.TryLoadSnapshot("concept_stats.json", out var snapshot))
            return false;

        return ConceptStatsPersistentLoader.IsSignedOff(snapshot);
    }

    private static bool HasConceptRoomResult(int badgeNumber)
    {
        string roomId = GetConceptRoomIdForBadgeNumber(badgeNumber);
        if (string.IsNullOrEmpty(roomId))
            return false;

        if (!ConceptRoomResultsPersistence.TryLoad(ConceptRoomResultsPersistence.DefaultFileName, out var snapshot))
            return false;

        if (snapshot?.rooms == null)
            return false;

        foreach (ConceptRoomResultEntry entry in snapshot.rooms)
        {
            if (entry != null
                && NormalizeId(entry.roomId) == NormalizeId(roomId)
                && ConceptRoomResultsPersistence.IsBadgeUnlocked(entry))
            {
                return true;
            }
        }

        return false;
    }

    private static string GetConceptRoomIdForBadgeNumber(int badgeNumber)
    {
        switch (badgeNumber)
        {
            case 2: return "mechatronics";
            case 3: return "iot";
            case 4: return "cps";
            case 5: return "big_data";
            default: return string.Empty;
        }
    }

    private static string NormalizeId(string id)
    {
        string normalized = string.IsNullOrWhiteSpace(id)
            ? string.Empty
            : id.Trim().ToLowerInvariant().Replace("-", "_").Replace(" ", "_");

        return normalized == "bigdata" ? "big_data" : normalized;
    }
}
