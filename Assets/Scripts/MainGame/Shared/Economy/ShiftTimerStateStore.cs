using UnityEngine;

/// <summary>
/// Reads and writes the local checkpoint for a shift timer.
/// </summary>
public static class ShiftTimerStateStore
{
    private const string AnonymousTimerKey = "DayManager.TimeRemaining";

    public static string GetKey(string userId)
    {
        return string.IsNullOrEmpty(userId)
            ? AnonymousTimerKey
            : AnonymousTimerKey + "." + userId;
    }

    public static float LoadRemaining(string key, float durationSeconds)
    {
        if (string.IsNullOrEmpty(key) || !PlayerPrefs.HasKey(key))
            return Mathf.Max(0f, durationSeconds);

        return Mathf.Clamp(
            PlayerPrefs.GetFloat(key),
            0f,
            Mathf.Max(0f, durationSeconds)
        );
    }

    public static void SaveRemaining(
        string key,
        float remainingSeconds,
        float durationSeconds)
    {
        if (string.IsNullOrEmpty(key))
            return;

        PlayerPrefs.SetFloat(
            key,
            Mathf.Clamp(remainingSeconds, 0f, Mathf.Max(0f, durationSeconds))
        );
        PlayerPrefs.Save();
    }
}
