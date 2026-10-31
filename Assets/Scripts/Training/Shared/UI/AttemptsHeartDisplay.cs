using TMPro;
using UnityEngine;
using UnityEngine.Serialization;
using UnityEngine.UI;

/// <summary>
/// Renders lost mini-game attempts as hearts inside the existing AttemptsText rect.
/// Attach this to an AttemptsText object to tune heart size and visuals in the Inspector.
/// </summary>
[ExecuteAlways]
public class AttemptsHeartDisplay : MonoBehaviour
{
    private const string ContainerName = "AttemptsHeartDisplay";
    private const string LostAttemptSoundPath = "Training/Audio/heart_break_glass";

    [Header("Anchor")]
    [SerializeField] private TMP_Text anchorText;

    [Header("Hearts")]
    [SerializeField] private Sprite heartSprite;
    [SerializeField] private float heartSize = 16f;
    [SerializeField] private float heartSpacing = 4f;
    [SerializeField, Min(1)] private int previewMaxHearts = 3;
    [SerializeField, Min(0), FormerlySerializedAs("previewAttemptsUsed")] private int previewLostAttempts = 0;
    [SerializeField] private Color remainingColor = new Color(0.9f, 0.08f, 0.12f, 1f);
    [SerializeField] private Color spentColor = new Color(0.48f, 0.48f, 0.48f, 1f);

    [Header("Lost Attempt Audio")]
    [SerializeField] private AudioClip lostAttemptSound;
    [SerializeField, Range(0f, 1f)] private float lostAttemptVolume = 0.55f;

    private static Sprite generatedHeartSprite;
    private static AudioClip fallbackLostAttemptClip;
    private static Sprite defaultHeartSprite;
    private RectTransform heartContainer;

    public static void SetAttempts(TMP_Text anchorText, int lostAttempts, int maxAttempts)
    {
        AttemptsHeartDisplay display = GetOrCreate(anchorText);
        if (display != null)
            display.Render(lostAttempts, maxAttempts);
    }

    public static void PlayLostAttemptSound(TMP_Text anchorText)
    {
        if (!Application.isPlaying) return;

        AttemptsHeartDisplay display = GetOrCreate(anchorText);
        if (display != null)
            display.PlayLostAttemptSoundForDisplay();
        else
            PlayFallbackLostAttemptSound();
    }

    public static void PlayLostAttemptSound()
    {
        if (!Application.isPlaying) return;

        PlayFallbackLostAttemptSound();
    }

    public void Render(int lostAttempts, int maxAttempts)
    {
        if (maxAttempts <= 0) return;

        ResolveAnchor();
        if (anchorText == null) return;

        anchorText.text = string.Empty;
        anchorText.enabled = false;

        RectTransform container = GetOrCreateContainer();
        if (container == null) return;

        EnsureHeartCount(container, maxAttempts);

        int remaining = Mathf.Clamp(maxAttempts - lostAttempts, 0, maxAttempts);
        for (int i = 0; i < container.childCount; i++)
        {
            Image image = container.GetChild(i).GetComponent<Image>();
            if (image == null) continue;

            image.sprite = GetHeartSprite();
            image.color = i < remaining ? remainingColor : spentColor;
            image.preserveAspect = true;
        }

        UpdateHeartSizes(container);
    }

    private void OnEnable()
    {
        if (!Application.isPlaying)
            Render(previewLostAttempts, previewMaxHearts);
    }

    private static AttemptsHeartDisplay GetOrCreate(TMP_Text anchorText)
    {
        if (anchorText == null) return null;

        AttemptsHeartDisplay display = anchorText.GetComponent<AttemptsHeartDisplay>();
        if (display == null)
            display = anchorText.gameObject.AddComponent<AttemptsHeartDisplay>();

        if (display.anchorText == null)
            display.anchorText = anchorText;

        return display;
    }

    private void ResolveAnchor()
    {
        if (anchorText == null)
            anchorText = GetComponent<TMP_Text>();
    }

    private void OnValidate()
    {
        heartSize = Mathf.Max(1f, heartSize);
        heartSpacing = Mathf.Max(0f, heartSpacing);
        previewMaxHearts = Mathf.Max(1, previewMaxHearts);
        previewLostAttempts = Mathf.Clamp(previewLostAttempts, 0, previewMaxHearts);
        ResolveAnchor();

        if (!Application.isPlaying)
            Render(previewLostAttempts, previewMaxHearts);
    }

    private RectTransform GetOrCreateContainer()
    {
        RectTransform anchor = anchorText != null ? anchorText.rectTransform : null;
        if (anchor == null) return null;

        if (heartContainer != null) return heartContainer;

        Transform existing = anchor.Find(ContainerName);
        if (existing != null)
        {
            heartContainer = existing as RectTransform;
            return heartContainer;
        }

        var containerObject = new GameObject(ContainerName, typeof(RectTransform), typeof(HorizontalLayoutGroup));
        containerObject.transform.SetParent(anchor, false);

        heartContainer = containerObject.GetComponent<RectTransform>();
        heartContainer.anchorMin = Vector2.zero;
        heartContainer.anchorMax = Vector2.one;
        heartContainer.offsetMin = Vector2.zero;
        heartContainer.offsetMax = Vector2.zero;

        var layout = containerObject.GetComponent<HorizontalLayoutGroup>();
        layout.childAlignment = TextAnchor.MiddleLeft;
        layout.childControlWidth = false;
        layout.childControlHeight = false;
        layout.childForceExpandWidth = false;
        layout.childForceExpandHeight = false;
        layout.spacing = heartSpacing;

        return heartContainer;
    }

    private static void EnsureHeartCount(RectTransform container, int count)
    {
        while (container.childCount < count)
        {
            var heartObject = new GameObject("Heart", typeof(RectTransform), typeof(Image), typeof(LayoutElement));
            heartObject.transform.SetParent(container, false);
            heartObject.GetComponent<Image>().raycastTarget = false;
        }

        for (int i = container.childCount - 1; i >= count; i--)
            DestroyChild(container.GetChild(i).gameObject);
    }

    private void UpdateHeartSizes(RectTransform container)
    {
        var layout = container.GetComponent<HorizontalLayoutGroup>();
        if (layout != null)
            layout.spacing = heartSpacing;

        for (int i = 0; i < container.childCount; i++)
        {
            var layoutElement = container.GetChild(i).GetComponent<LayoutElement>();
            if (layoutElement == null) continue;

            layoutElement.preferredWidth = heartSize;
            layoutElement.preferredHeight = heartSize;
        }
    }

    private Sprite GetHeartSprite()
    {
        if (heartSprite != null) return heartSprite;

        if (defaultHeartSprite == null)
            defaultHeartSprite = Resources.Load<Sprite>("Training/UI/attempt_heart");

        return defaultHeartSprite != null ? defaultHeartSprite : GetGeneratedHeartSprite();
    }

    private static void DestroyChild(GameObject child)
    {
        if (child == null) return;

        if (Application.isPlaying)
            Object.Destroy(child);
        else
            Object.DestroyImmediate(child);
    }

    private static Sprite GetGeneratedHeartSprite()
    {
        if (generatedHeartSprite != null) return generatedHeartSprite;

        const int size = 256;
        var texture = new Texture2D(size, size, TextureFormat.RGBA32, false)
        {
            filterMode = FilterMode.Bilinear,
            wrapMode = TextureWrapMode.Clamp
        };

        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float nx = ((x + 0.5f) / size) * 3f - 1.5f;
                float ny = ((y + 0.5f) / size) * 3f - 1.28f;
                float equation = Mathf.Pow(nx * nx + ny * ny - 1f, 3f) - nx * nx * ny * ny * ny;
                byte alpha = equation <= 0f ? (byte)255 : (byte)0;
                texture.SetPixel(x, y, new Color32(255, 255, 255, alpha));
            }
        }

        texture.Apply(false, true);
        generatedHeartSprite = Sprite.Create(texture, new Rect(0f, 0f, size, size), new Vector2(0.5f, 0.5f), size);
        generatedHeartSprite.name = "GeneratedAttemptHeart";
        return generatedHeartSprite;
    }

    private void PlayLostAttemptSoundForDisplay()
    {
        AudioClip clip = lostAttemptSound != null ? lostAttemptSound : GetFallbackLostAttemptClip();
        if (clip == null) return;

        PlayClip(clip, lostAttemptVolume);
    }

    private static void PlayFallbackLostAttemptSound()
    {
        AudioClip clip = GetFallbackLostAttemptClip();
        if (clip == null) return;

        PlayClip(clip, 0.55f);
    }

    private static void PlayClip(AudioClip clip, float volume)
    {
        // Editor previews can exercise answer checking, but delayed Destroy
        // cannot clean their temporary sounds from the active editor scene.
        if (!Application.isPlaying || clip == null) return;

        var audioObject = new GameObject("LostAttemptSound");
        var source = audioObject.AddComponent<AudioSource>();
        source.clip = clip;
        source.volume = volume;
        source.spatialBlend = 0f;
        source.Play();

        Object.Destroy(audioObject, clip.length + 0.1f);
    }

    private static AudioClip GetFallbackLostAttemptClip()
    {
        if (fallbackLostAttemptClip == null)
            fallbackLostAttemptClip = Resources.Load<AudioClip>(LostAttemptSoundPath);

        return fallbackLostAttemptClip;
    }
}
