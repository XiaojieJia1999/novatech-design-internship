using GameBasedLearning.Avatar;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

[DisallowMultipleComponent]
public sealed class DashboardPlayerProfilePanel : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private Image avatarImage;
    [SerializeField] private TMP_Text playerNameText;
    [SerializeField] private TMP_Text levelText;
    [SerializeField] private Image levelBadgeImage;
    [SerializeField] private GameManager gameManager;

    [Header("Display")]
    [SerializeField] private string fallbackName = "Intern";
    [SerializeField] private string levelFormat = "Lv{0}";
    [SerializeField] private int baseLevel = 1;
    [SerializeField] private int fallbackMaxLevel = 10;
    [SerializeField] private Color avatarImageColor = Color.white;
    [SerializeField] private Color levelBadgeColor = new Color(0.02f, 0.45f, 0.66f, 1f);

    private string lastAvatarId;
    private string lastDisplayName;
    private int lastLevel = -1;

    private void Awake()
    {
        ResolveReferences();
        Refresh();
    }

    private void OnEnable()
    {
        Refresh();
    }

    private void Update()
    {
        Refresh();
    }

    public void Configure(Image avatar, TMP_Text playerName, TMP_Text level, Image levelBadge, GameManager manager)
    {
        avatarImage = avatar;
        playerNameText = playerName;
        levelText = level;
        levelBadgeImage = levelBadge;
        gameManager = manager;
        Refresh();
    }

    public void Refresh()
    {
        ResolveReferences();

        AvatarOption option = PlayerAvatarProfile.GetSelectedOption();
        string avatarId = option == null ? string.Empty : option.Id;
        string displayName = ResolveDisplayName(option);
        int level = ResolveLevel();

        if (!string.Equals(lastAvatarId, avatarId, System.StringComparison.Ordinal))
        {
            ApplyAvatar(option);
            lastAvatarId = avatarId;
        }

        if (!string.Equals(lastDisplayName, displayName, System.StringComparison.Ordinal))
        {
            if (playerNameText != null)
            {
                playerNameText.text = displayName;
            }

            lastDisplayName = displayName;
        }

        if (lastLevel != level)
        {
            if (levelText != null)
            {
                levelText.text = FormatLevel(level);
            }

            lastLevel = level;
        }

        if (levelBadgeImage != null)
        {
            levelBadgeImage.color = levelBadgeColor;
        }
    }

    private void ResolveReferences()
    {
        if (gameManager == null)
        {
            gameManager = GameManager.Instance;
        }

        if (gameManager == null)
        {
            gameManager = FindFirstObjectByType<GameManager>(FindObjectsInactive.Include);
        }
    }

    private void ApplyAvatar(AvatarOption option)
    {
        if (avatarImage == null || option == null)
        {
            return;
        }

        Sprite sprite = PlayerAvatarApplier.LoadSprite(option.PreviewSpriteName);
        if (sprite != null)
        {
            avatarImage.sprite = sprite;
            avatarImage.preserveAspect = true;
            avatarImage.color = avatarImageColor;
            avatarImage.enabled = true;
        }
    }

    private string ResolveDisplayName(AvatarOption option)
    {
        string displayName = PlayerAvatarProfile.PlayerDisplayName;
        if (string.IsNullOrWhiteSpace(displayName) && option != null)
        {
            displayName = option.DisplayName;
        }

        if (string.IsNullOrWhiteSpace(displayName))
        {
            displayName = fallbackName;
        }

        return string.IsNullOrWhiteSpace(displayName) ? "Intern" : displayName.Trim();
    }

    private int ResolveLevel()
    {
        GameManager manager = gameManager != null ? gameManager : GameManager.Instance;
        int completedLevels = manager == null ? 0 : CountUnlockedBadges(manager);
        int maxLevel = manager != null && manager.totalSteps > 0 ? manager.totalSteps : fallbackMaxLevel;
        int floor = Mathf.Max(0, baseLevel);
        int ceiling = Mathf.Max(floor, maxLevel);

        return Mathf.Clamp(completedLevels + floor, floor, ceiling);
    }

    private static int CountUnlockedBadges(GameManager manager)
    {
        int count = 0;
        for (int badgeNumber = 1; badgeNumber <= 10; badgeNumber++)
        {
            if (manager.HasBadge(badgeNumber))
            {
                count++;
            }
        }

        return count;
    }

    private string FormatLevel(int level)
    {
        if (string.IsNullOrWhiteSpace(levelFormat))
        {
            return $"Lv{level}";
        }

        return levelFormat.Replace("{0}", level.ToString(System.Globalization.CultureInfo.InvariantCulture));
    }
}
