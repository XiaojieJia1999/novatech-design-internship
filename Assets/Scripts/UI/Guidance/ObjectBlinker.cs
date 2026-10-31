using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using Yarn.Unity;

public class ObjectBlinker : MonoBehaviour
{
    [SerializeField] private SpriteRenderer visualTarget;
    [SerializeField] private float blinkSpeed = 4f;
    [SerializeField] private Color highlightColor = new Color(1f, 0.95f, 0.35f, 1f);
    [SerializeField, Range(0f, 1f)] private float highlightAmount = 0.75f;
    [SerializeField] private Color glowColor = new Color(1f, 0.9f, 0.1f, 1f);
    [SerializeField, Range(0f, 1f)] private float minGlowAlpha = 0f;
    [SerializeField, Range(0f, 1f)] private float maxGlowAlpha = 0.65f;
    [SerializeField] private float glowScale = 1.65f;
    [SerializeField, Range(0f, 0.35f)] private float pulseScaleAmount = 0f;
    [SerializeField] private float minLightIntensity = 0.25f;
    [SerializeField] private float maxLightIntensity = 1.4f;
    [SerializeField] private float lightInnerRadius = 0.2f;
    [SerializeField] private float lightOuterRadius = 1.8f;

    private SpriteRenderer spriteRenderer;
    private SpriteRenderer glowRenderer;
    private Light2D blinkLight;
    private Color originalColor;
    private Vector3 originalTargetScale = Vector3.one;
    private bool isBlinking;

    private void Awake()
    {
        spriteRenderer = ResolveSpriteRenderer();

        if (spriteRenderer != null)
        {
            originalColor = spriteRenderer.color;
            originalTargetScale = spriteRenderer.transform.localScale;
        }
    }

    private void Start()
    {
        if (BlinkRequestRegistry.ConsumeRequest(SceneManager.GetActiveScene().name, name))
        {
            StartBlink();
        }
    }

    private void Update()
    {
        if (!isBlinking || spriteRenderer == null)
        {
            return;
        }

        float pulse = Mathf.PingPong(Time.time * blinkSpeed, 1f);
        pulse = pulse * pulse * (3f - 2f * pulse);
        float t = pulse * highlightAmount;
        Color color = Color.Lerp(originalColor, highlightColor, t);
        color.a = originalColor.a;
        spriteRenderer.color = color;
        spriteRenderer.transform.localScale = originalTargetScale * Mathf.Lerp(1f, 1f + pulseScaleAmount, pulse);

        if (glowRenderer != null)
        {
            Color glow = glowColor;
            glow.a = Mathf.Lerp(minGlowAlpha, maxGlowAlpha, pulse);
            glowRenderer.color = glow;
            glowRenderer.transform.localScale = Vector3.one *
                                                Mathf.Lerp(glowScale, glowScale * (1f + pulseScaleAmount * 0.65f), pulse);
        }

        if (blinkLight != null)
        {
            blinkLight.intensity = Mathf.Lerp(minLightIntensity, maxLightIntensity, pulse);
        }
    }

    [YarnCommand("StartBlink")]
    public void StartBlink()
    {
        if (spriteRenderer == null)
        {
            spriteRenderer = ResolveSpriteRenderer();
        }

        if (spriteRenderer == null)
        {
            Debug.LogWarning($"ObjectBlinker: No SpriteRenderer found on {name}.");
            return;
        }

        if (!isBlinking)
        {
            originalColor = spriteRenderer.color;
            originalTargetScale = spriteRenderer.transform.localScale;
        }
        EnsureGlowRenderer();
        EnsureBlinkLight();

        if (glowRenderer != null)
        {
            glowRenderer.enabled = true;
        }

        if (blinkLight != null)
        {
            blinkLight.enabled = true;
        }

        isBlinking = true;
    }

    [YarnCommand("StopBlink")]
    public void StopBlink()
    {
        isBlinking = false;

        if (spriteRenderer != null)
        {
            spriteRenderer.color = originalColor;
            spriteRenderer.transform.localScale = originalTargetScale;
        }

        if (glowRenderer != null)
        {
            glowRenderer.transform.localScale = Vector3.one * glowScale;
            glowRenderer.enabled = false;
        }

        if (blinkLight != null)
        {
            blinkLight.enabled = false;
        }
    }

    private void OnDisable()
    {
        StopBlink();
    }

    private void EnsureGlowRenderer()
    {
        if (glowRenderer != null)
        {
            return;
        }

        GameObject glowObject = new GameObject("BlinkGlow");
        glowObject.transform.SetParent(spriteRenderer.transform, false);
        glowObject.transform.localScale = Vector3.one * glowScale;

        glowRenderer = glowObject.AddComponent<SpriteRenderer>();
        glowRenderer.sprite = spriteRenderer.sprite;
        glowRenderer.material = spriteRenderer.sharedMaterial;
        glowRenderer.flipX = spriteRenderer.flipX;
        glowRenderer.flipY = spriteRenderer.flipY;
        glowRenderer.sortingLayerID = spriteRenderer.sortingLayerID;
        glowRenderer.sortingOrder = spriteRenderer.sortingOrder - 1;
        glowRenderer.enabled = false;
    }

    private void EnsureBlinkLight()
    {
        if (blinkLight != null)
        {
            return;
        }

        GameObject lightObject = new GameObject("BlinkLight2D");
        lightObject.transform.SetParent(transform, false);
        lightObject.transform.position = spriteRenderer.transform.position;
        lightObject.transform.localScale = Vector3.one;

        blinkLight = lightObject.AddComponent<Light2D>();
        blinkLight.lightType = Light2D.LightType.Point;
        blinkLight.color = glowColor;
        blinkLight.intensity = minLightIntensity;
        blinkLight.pointLightInnerRadius = lightInnerRadius;
        blinkLight.pointLightOuterRadius = lightOuterRadius;
        blinkLight.enabled = false;
    }

    private SpriteRenderer ResolveSpriteRenderer()
    {
        return visualTarget != null ? visualTarget : GetComponent<SpriteRenderer>();
    }
}

public static class BlinkRequestRegistry
{
    private static readonly HashSet<string> requests = new HashSet<string>();

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStaticState()
    {
        ClearAll();
    }

    public static void Request(string sceneName, string objectName)
    {
        requests.Add(MakeKey(sceneName, objectName));
    }

    public static bool ConsumeRequest(string sceneName, string objectName)
    {
        string key = MakeKey(sceneName, objectName);
        if (!requests.Contains(key))
        {
            return false;
        }

        requests.Remove(key);
        return true;
    }

    public static void DiscardRequest(string sceneName, string objectName)
    {
        requests.Remove(MakeKey(sceneName, objectName));
    }

    public static void ClearAll()
    {
        requests.Clear();
    }

    public static string[] CaptureRequests()
    {
        var snapshot = new string[requests.Count];
        requests.CopyTo(snapshot);
        return snapshot;
    }

    public static void RestoreRequests(IEnumerable<string> snapshot)
    {
        requests.Clear();
        if (snapshot == null) return;
        foreach (string request in snapshot)
            if (!string.IsNullOrWhiteSpace(request)) requests.Add(request);
    }

    private static string MakeKey(string sceneName, string objectName)
    {
        return $"{sceneName}|{objectName}";
    }
}
