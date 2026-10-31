using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

[DefaultExecutionOrder(10000)]
public sealed class FixedAspectLetterbox : MonoBehaviour
{
    private const float TargetAspect = 16f / 9f;
    private const string RuntimeObjectName = "Fixed 16-9 Letterbox";

    private int lastScreenWidth = -1;
    private int lastScreenHeight = -1;
    private float nextCanvasRefreshTime;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Bootstrap()
    {
        if (FindFirstObjectByType<FixedAspectLetterbox>() != null)
        {
            return;
        }

        GameObject runtimeObject = new GameObject(RuntimeObjectName);
        DontDestroyOnLoad(runtimeObject);
        runtimeObject.hideFlags = HideFlags.HideInHierarchy;
        runtimeObject.AddComponent<FixedAspectLetterbox>();
    }

    private void OnEnable()
    {
        SceneManager.sceneLoaded += OnSceneLoaded;
        RenderPipelineManager.beginCameraRendering += OnBeginCameraRendering;
        Camera.onPreCull += OnCameraPreCull;
        Apply();
    }

    private void OnDisable()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
        RenderPipelineManager.beginCameraRendering -= OnBeginCameraRendering;
        Camera.onPreCull -= OnCameraPreCull;
    }

    private void LateUpdate()
    {
        if (Screen.width == lastScreenWidth && Screen.height == lastScreenHeight)
        {
            if (Time.unscaledTime >= nextCanvasRefreshTime)
            {
                Camera mainCamera = Camera.main;
                if (mainCamera != null)
                {
                    ApplyToOverlayCanvases(mainCamera);
                }

                nextCanvasRefreshTime = Time.unscaledTime + 0.5f;
            }

            return;
        }

        Apply();
    }

    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        Apply();
    }

    private void Apply()
    {
        if (Screen.width <= 0 || Screen.height <= 0)
        {
            return;
        }

        lastScreenWidth = Screen.width;
        lastScreenHeight = Screen.height;

        Rect viewport = CalculateViewport();

        Camera[] cameras = FindObjectsByType<Camera>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
        foreach (Camera camera in cameras)
        {
            ApplyToCamera(camera, viewport);
        }

        Camera mainCamera = Camera.main;
        if (mainCamera == null)
        {
            mainCamera = FindPrimaryCamera(cameras);
        }

        if (mainCamera != null)
        {
            ApplyToOverlayCanvases(mainCamera);
        }

        nextCanvasRefreshTime = Time.unscaledTime + 0.5f;
    }

    private void OnBeginCameraRendering(ScriptableRenderContext context, Camera camera)
    {
        if (Screen.width <= 0 || Screen.height <= 0)
        {
            return;
        }

        ApplyToCamera(camera, CalculateViewport());
    }

    private void OnCameraPreCull(Camera camera)
    {
        if (Screen.width <= 0 || Screen.height <= 0)
        {
            return;
        }

        ApplyToCamera(camera, CalculateViewport());
    }

    private static Rect CalculateViewport()
    {
        float windowAspect = (float)Screen.width / Screen.height;

        if (windowAspect > TargetAspect)
        {
            float width = TargetAspect / windowAspect;
            float x = (1f - width) * 0.5f;
            return new Rect(x, 0f, width, 1f);
        }

        float height = windowAspect / TargetAspect;
        float y = (1f - height) * 0.5f;
        return new Rect(0f, y, 1f, height);
    }

    private static void ApplyToCamera(Camera camera, Rect viewport)
    {
        if (camera == null || camera.targetTexture != null)
        {
            return;
        }

        camera.rect = viewport;
        camera.aspect = TargetAspect;
    }

    private static Camera FindPrimaryCamera(Camera[] cameras)
    {
        foreach (Camera camera in cameras)
        {
            if (camera != null && camera.targetTexture == null && camera.enabled)
            {
                return camera;
            }
        }

        return null;
    }

    private static void ApplyToOverlayCanvases(Camera mainCamera)
    {
        Canvas[] canvases = FindObjectsByType<Canvas>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        foreach (Canvas canvas in canvases)
        {
            if (canvas == null || !canvas.isRootCanvas || canvas.renderMode == RenderMode.WorldSpace)
            {
                continue;
            }

            if (canvas.renderMode == RenderMode.ScreenSpaceOverlay)
            {
                canvas.renderMode = RenderMode.ScreenSpaceCamera;
                canvas.worldCamera = mainCamera;
            }
            else if (canvas.worldCamera == null)
            {
                canvas.worldCamera = mainCamera;
            }

            canvas.planeDistance = Mathf.Max(0.1f, mainCamera.nearClipPlane + 1f);
        }
    }
}
