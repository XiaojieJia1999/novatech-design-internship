using System;
using System.Collections.Generic;
using UnityEngine;

public sealed class DialogueLoadingIndicator : MonoBehaviour
{
    public const string ResourcePath = "UI/DialogueLoading/DialogueLoadingIndicator";

    [Header("UI References")]
    public CanvasGroup canvasGroup;
    public RectTransform spinner;

    [Header("Animation")]
    [Min(0f)] public float showDelaySeconds = 0.4f;
    [Min(0f)] public float fadeSeconds = 0.12f;
    public float rotationDegreesPerSecond = 270f;

    private sealed class Wait : IDisposable
    {
        public float StartedAt;
        public Func<bool> IsPending;
        public bool Disposed;

        public void Dispose() => Disposed = true;
    }

    private readonly List<Wait> waits = new List<Wait>();

    private void Awake()
    {
        if (canvasGroup != null)
        {
            canvasGroup.interactable = false;
            canvasGroup.blocksRaycasts = false;
        }
        Clear();
    }

    public IDisposable BeginWait(Func<bool> isPending)
    {
        var wait = new Wait { StartedAt = Time.realtimeSinceStartup, IsPending = isPending };
        waits.Add(wait);
        return wait;
    }

    public void Clear()
    {
        waits.Clear();
        if (canvasGroup != null)
            canvasGroup.alpha = 0f;
    }

    private void OnDisable() => Clear();

    private void LateUpdate() => UpdateVisual(Time.realtimeSinceStartup, Time.unscaledDeltaTime);

    private void UpdateVisual(float now, float deltaTime)
    {
        bool shouldShow = false;
        // Predicates also clean up waits whose owning coroutine was stopped by Unity.
        for (int i = waits.Count - 1; i >= 0; i--)
        {
            Wait wait = waits[i];
            if (wait.Disposed || wait.IsPending == null || !wait.IsPending())
            {
                waits.RemoveAt(i);
                continue;
            }
            shouldShow |= now - wait.StartedAt >= showDelaySeconds;
        }

        if (canvasGroup == null)
            return;

        float targetAlpha = shouldShow ? 1f : 0f;
        canvasGroup.alpha = fadeSeconds <= 0f
            ? targetAlpha
            : Mathf.MoveTowards(canvasGroup.alpha, targetAlpha, deltaTime / fadeSeconds);

        if (canvasGroup.alpha > 0f && spinner != null)
            spinner.Rotate(0f, 0f, -rotationDegreesPerSecond * deltaTime);
    }
}
