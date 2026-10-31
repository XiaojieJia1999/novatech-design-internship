using System.Collections.Generic;
using UnityEngine;

namespace GameBasedLearning.Avatar
{
    [DisallowMultipleComponent]
    public sealed class PlayerAvatarApplier : MonoBehaviour
    {
        private static Dictionary<string, Sprite> cachedSprites;

        [SerializeField] private SpriteRenderer targetRenderer;
        [SerializeField] private Animator targetAnimator;

        private void Awake()
        {
            EnsureTargets();
            ApplySelectedAvatar();
        }

        public void ApplySelectedAvatar()
        {
            ApplyAvatar(PlayerAvatarProfile.GetSelectedOption());
        }

        public void ApplyAvatar(AvatarOption option)
        {
            EnsureTargets();

            if (option == null)
            {
                return;
            }

            var sprite = LoadSprite(option.PreviewSpriteName);
            if (sprite != null && targetRenderer != null)
            {
                targetRenderer.sprite = sprite;
            }

            var controller = Resources.Load<RuntimeAnimatorController>(option.AnimatorResourcePath);
            if (controller != null && targetAnimator != null)
            {
                targetAnimator.runtimeAnimatorController = controller;
            }
            else
            {
                Debug.LogWarning($"PlayerAvatarApplier: Could not load animator controller at Resources/{option.AnimatorResourcePath}.controller", this);
            }
        }

        public static PlayerAvatarApplier EnsureOnPlayer()
        {
            foreach (var existingApplier in FindObjectsByType<PlayerAvatarApplier>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (existingApplier.GetComponent<PlayerController2D>() != null || existingApplier.CompareTag("Player"))
                {
                    return existingApplier;
                }
            }

            var player = GameObject.FindGameObjectWithTag("Player");
            if (player == null)
            {
                return null;
            }

            if (player.TryGetComponent(out PlayerAvatarApplier applier))
            {
                return applier;
            }

            Debug.LogWarning($"PlayerAvatarApplier: '{player.name}' is missing PlayerAvatarApplier. Add it in the prefab or scene so avatar setup stays asset-driven.", player);
            return null;
        }

        public static Sprite LoadSprite(string spriteName)
        {
            if (cachedSprites == null)
            {
                cachedSprites = new Dictionary<string, Sprite>();

                foreach (var option in PlayerAvatarProfile.Options)
                {
                    foreach (var sprite in Resources.LoadAll<Sprite>($"Avatars/Directional/RuntimeSheets/{option.Id}_Directional_sheet"))
                    {
                        cachedSprites[sprite.name] = sprite;
                    }
                }

            }

            if (cachedSprites.TryGetValue(spriteName, out var result))
            {
                return result;
            }

            Debug.LogWarning($"PlayerAvatarApplier: Could not load sprite '{spriteName}' from directional avatar sheets.");
            return null;
        }

        private void EnsureTargets()
        {
            if (targetRenderer == null)
            {
                targetRenderer = GetComponent<SpriteRenderer>();
            }

            if (targetAnimator == null)
            {
                targetAnimator = GetComponent<Animator>();
            }
        }
    }
}
