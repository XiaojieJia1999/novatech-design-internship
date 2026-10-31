using System;
using System.Globalization;

internal static class TtsCloudRetryPolicy
{
    internal const int MaxAttempts = 3;
    private const float MaxRetryAfterSeconds = 5f;

    internal static bool TryGetDelay(long status, bool connectionError, string retryAfter, int attemptsMade, out float delay)
    {
        delay = 0f;
        if (attemptsMade < 1 || attemptsMade >= MaxAttempts) return false;
        bool transient = connectionError || status == 408 || status == 425 || status == 429
            || status == 500 || status == 502 || status == 503 || status == 504;
        if (!transient) return false;
        delay = 0.75f * attemptsMade;
        if (!string.IsNullOrWhiteSpace(retryAfter))
        {
            float requested;
            if (!float.TryParse(retryAfter, NumberStyles.Float, CultureInfo.InvariantCulture, out requested))
            {
                if (!DateTimeOffset.TryParse(retryAfter, CultureInfo.InvariantCulture,
                    DateTimeStyles.AssumeUniversal, out var date)) return false;
                requested = (float)Math.Ceiling((date - DateTimeOffset.UtcNow).TotalSeconds);
            }
            if (float.IsNaN(requested) || float.IsInfinity(requested) || requested > MaxRetryAfterSeconds) return false;
            delay = Math.Max(delay, Math.Max(0f, requested));
        }
        // A 429 without a short Retry-After can be a daily budget/quota, not transient pressure.
        else if (status == 429) return false;
        return true;
    }
}
