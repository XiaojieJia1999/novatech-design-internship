using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace GameBasedLearning.Avatar
{
    public static class PlayerAvatarProfile
    {
        public const string SelectedAvatarIdKey = "PlayerAvatar.SelectedAvatarId";
        public const string SelectedAvatarNameKey = "PlayerAvatar.SelectedAvatarName";
        public const string PlayerDisplayNameKey = "PlayerAvatar.PlayerDisplayName";
        public const string SelectedAvatarGenderKey = "PlayerAvatar.SelectedAvatarGender";
        public const int MaxDisplayNameLength = 24;
        private const string TtsVoiceProfilesRelativePath = "Tools/TTSBackendPython/voice_profiles.json";
        private const string ReservedNameMessage = "That name is already used by a NovaTech character.";

        private static HashSet<string> cachedReservedNpcNames;

        public static readonly AvatarOption[] Options =
        {
            new("InternEngineer_01", "Alex", "Male", 22),
            new("InternEngineer_02", "Ben", "Male", 23),
            new("InternEngineer_03", "Mia", "Female", 21),
            new("InternEngineer_04", "Noah", "Male", 24),
            new("InternEngineer_05", "Emma", "Female", 22),
        };

        public static bool HasSelection => PlayerPrefs.HasKey(SelectedAvatarIdKey);

        public static string SelectedAvatarId => PlayerPrefs.GetString(SelectedAvatarIdKey, Options[0].Id);

        public static string SelectedAvatarName => PlayerPrefs.GetString(SelectedAvatarNameKey, GetSelectedOption().DisplayName);

        public static string SelectedAvatarVoiceName => SelectedAvatarName;

        public static bool HasPlayerDisplayName => PlayerPrefs.HasKey(PlayerDisplayNameKey);

        public static string PlayerDisplayName => PlayerPrefs.GetString(PlayerDisplayNameKey, SelectedAvatarVoiceName);

        public static bool HasCustomDisplayName => HasPlayerDisplayName
            && !string.Equals(PlayerDisplayName, SelectedAvatarVoiceName, StringComparison.Ordinal);

        public static AvatarOption GetSelectedOption()
        {
            return FindOption(SelectedAvatarId) ?? Options[0];
        }

        public static AvatarOption FindOption(string avatarId)
        {
            foreach (var option in Options)
            {
                if (string.Equals(option.Id, avatarId, StringComparison.Ordinal))
                {
                    return option;
                }
            }

            return null;
        }

        public static void SaveSelection(AvatarOption option)
        {
            SaveSelection(option, option?.DisplayName);
        }

        public static void SaveSelection(AvatarOption option, string playerDisplayName)
        {
            if (option == null)
            {
                return;
            }

            string displayName = TryValidateDisplayName(playerDisplayName, option.DisplayName, out var validName, out _)
                ? validName
                : option.DisplayName;

            PlayerPrefs.SetString(SelectedAvatarIdKey, option.Id);
            PlayerPrefs.SetString(SelectedAvatarNameKey, option.DisplayName);
            PlayerPrefs.SetString(PlayerDisplayNameKey, displayName);
            PlayerPrefs.SetString(SelectedAvatarGenderKey, option.Gender);
            PlayerPrefs.Save();
            global::DialoguePlayerNameVariableBinder.RefreshAll();
            if (!global::GameSaveService.IsLoadingSavedGame)
                global::GameSaveService.SaveCurrentGame();
        }

        public static void ClearSelection()
        {
            PlayerPrefs.DeleteKey(SelectedAvatarIdKey);
            PlayerPrefs.DeleteKey(SelectedAvatarNameKey);
            PlayerPrefs.DeleteKey(PlayerDisplayNameKey);
            PlayerPrefs.DeleteKey(SelectedAvatarGenderKey);
            PlayerPrefs.Save();
            global::DialoguePlayerNameVariableBinder.RefreshAll();
        }

        public static bool TryValidateDisplayName(string displayName, string fallbackName, out string sanitizedName, out string errorMessage)
        {
            sanitizedName = SanitizeDisplayName(displayName, fallbackName);

            if (IsReservedNpcName(sanitizedName))
            {
                errorMessage = ReservedNameMessage;
                return false;
            }

            errorMessage = string.Empty;
            return true;
        }

        public static string SanitizeDisplayName(string displayName, string fallbackName)
        {
            string fallback = string.IsNullOrWhiteSpace(fallbackName) ? Options[0].DisplayName : fallbackName.Trim();
            string value = string.IsNullOrWhiteSpace(displayName) ? fallback : displayName.Trim();
            value = value.Replace('\r', ' ').Replace('\n', ' ').Replace('\t', ' ');

            while (value.Contains("  ", StringComparison.Ordinal))
            {
                value = value.Replace("  ", " ", StringComparison.Ordinal);
            }

            if (value.Length > MaxDisplayNameLength)
            {
                value = value.Substring(0, MaxDisplayNameLength).Trim();
            }

            return string.IsNullOrWhiteSpace(value) ? fallback : value;
        }

        public static bool IsReservedNpcName(string displayName)
        {
            if (string.IsNullOrWhiteSpace(displayName))
            {
                return false;
            }

            return GetReservedNpcNames().Contains(NormalizeName(displayName));
        }

        private static HashSet<string> GetReservedNpcNames()
        {
            if (cachedReservedNpcNames != null)
            {
                return cachedReservedNpcNames;
            }

            cachedReservedNpcNames = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            string path = GetTtsVoiceProfilesPath();
            if (string.IsNullOrWhiteSpace(path) || !File.Exists(path))
            {
                return cachedReservedNpcNames;
            }

            try
            {
                foreach (string profileName in ReadTopLevelJsonKeys(File.ReadAllText(path)))
                {
                    string name = NormalizeName(profileName);
                    if (!string.IsNullOrWhiteSpace(name) && !IsPlayerAvatarVoiceName(name) && name != "you")
                    {
                        cachedReservedNpcNames.Add(name);
                    }
                }
            }
            catch (Exception error) when (error is IOException || error is UnauthorizedAccessException || error is ArgumentException)
            {
                Debug.LogWarning($"PlayerAvatarProfile: Could not read reserved NPC names from {path}: {error.Message}");
            }

            return cachedReservedNpcNames;
        }

        private static string GetTtsVoiceProfilesPath()
        {
            string projectRoot = Path.GetFullPath(Path.Combine(Application.dataPath, ".."));
            return Path.Combine(projectRoot, TtsVoiceProfilesRelativePath);
        }

        private static IEnumerable<string> ReadTopLevelJsonKeys(string json)
        {
            if (string.IsNullOrWhiteSpace(json))
            {
                yield break;
            }

            int depth = 0;
            for (int i = 0; i < json.Length; i++)
            {
                char current = json[i];
                if (current == '{')
                {
                    depth++;
                    continue;
                }

                if (current == '}')
                {
                    depth = Math.Max(0, depth - 1);
                    continue;
                }

                if (depth != 1 || current != '"')
                {
                    continue;
                }

                if (!TryReadJsonString(json, i, out string key, out int nextIndex))
                {
                    continue;
                }

                int colonIndex = SkipWhiteSpace(json, nextIndex);
                if (colonIndex < json.Length && json[colonIndex] == ':')
                {
                    yield return key;
                }

                i = nextIndex;
            }
        }

        private static bool TryReadJsonString(string json, int startIndex, out string value, out int nextIndex)
        {
            value = string.Empty;
            nextIndex = startIndex + 1;
            var characters = new List<char>();

            for (int i = startIndex + 1; i < json.Length; i++)
            {
                char current = json[i];
                if (current == '\\')
                {
                    if (i + 1 >= json.Length)
                    {
                        nextIndex = i;
                        return false;
                    }

                    characters.Add(json[i + 1]);
                    i++;
                    continue;
                }

                if (current == '"')
                {
                    value = new string(characters.ToArray());
                    nextIndex = i + 1;
                    return true;
                }

                characters.Add(current);
            }

            nextIndex = json.Length;
            return false;
        }

        private static int SkipWhiteSpace(string value, int startIndex)
        {
            int index = startIndex;
            while (index < value.Length && char.IsWhiteSpace(value[index]))
            {
                index++;
            }

            return index;
        }

        private static bool IsPlayerAvatarVoiceName(string normalizedName)
        {
            foreach (var option in Options)
            {
                if (string.Equals(NormalizeName(option.DisplayName), normalizedName, StringComparison.OrdinalIgnoreCase))
                {
                    return true;
                }
            }

            return false;
        }

        private static string NormalizeName(string value)
        {
            return string.IsNullOrWhiteSpace(value) ? string.Empty : value.Trim().ToLowerInvariant();
        }
    }

    [Serializable]
    public sealed class AvatarOption
    {
        public AvatarOption(string id, string displayName, string gender, int age)
        {
            Id = id;
            DisplayName = displayName;
            Gender = gender;
            Age = age;
        }

        public string Id { get; }

        public string DisplayName { get; }

        public string Gender { get; }

        public int Age { get; }

        public string PreviewSpriteName => $"Avatar_{Id}_Idle_Down_0";

        public string AnimatorResourcePath => $"Avatars/Animation/{Id}";
    }
}
