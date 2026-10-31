using System.Collections.Generic;
using UnityEngine;

namespace GameBasedLearning.Avatar
{
    [DisallowMultipleComponent]
    public sealed class PlayerBigAvatarApplier : MonoBehaviour
    {
        private const string BigPortraitResourcePath = "Avatars/BigPortraits/InternEngineerBig";

        private static Dictionary<string, Sprite> cachedSprites;

        [SerializeField] private SpriteRenderer targetRenderer;

        private void Awake()
        {
            ApplySelectedAvatar();
        }

        private void OnEnable()
        {
            ApplySelectedAvatar();
        }

        public void ApplySelectedAvatar()
        {
            ApplyAvatar(PlayerAvatarProfile.GetSelectedOption());
        }

        public void ApplyAvatar(AvatarOption option)
        {
            if (option == null)
            {
                return;
            }

            EnsureTarget();
            var sprite = LoadSprite($"Big_{option.Id}");
            if (sprite != null && targetRenderer != null)
            {
                targetRenderer.sprite = sprite;
            }
        }

        public static Sprite LoadSprite(string spriteName)
        {
            if (cachedSprites == null)
            {
                cachedSprites = new Dictionary<string, Sprite>();
                foreach (var sprite in Resources.LoadAll<Sprite>(BigPortraitResourcePath))
                {
                    cachedSprites[sprite.name] = sprite;
                }
            }

            if (cachedSprites.TryGetValue(spriteName, out var result))
            {
                return result;
            }

            Debug.LogWarning($"PlayerBigAvatarApplier: Could not load sprite '{spriteName}' from Resources/{BigPortraitResourcePath}.");
            return null;
        }

        private void EnsureTarget()
        {
            if (targetRenderer == null)
            {
                targetRenderer = GetComponent<SpriteRenderer>();
            }
        }
    }
}
