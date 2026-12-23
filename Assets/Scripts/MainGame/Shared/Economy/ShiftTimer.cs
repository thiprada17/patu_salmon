using System;

/// <summary>
/// Holds the remaining time for one work shift without depending on a scene.
/// </summary>
public sealed class ShiftTimer
{
    private readonly float durationSeconds;

    public float RemainingSeconds { get; private set; }

    public ShiftTimer(float durationSeconds, float remainingSeconds)
    {
        this.durationSeconds = Math.Max(0f, durationSeconds);
        SetRemaining(remainingSeconds);
    }

    public void Advance(float elapsedSeconds)
    {
        SetRemaining(RemainingSeconds - Math.Max(0f, elapsedSeconds));
    }

    public void Reset()
    {
        RemainingSeconds = durationSeconds;
    }

    private void SetRemaining(float seconds)
    {
        RemainingSeconds = Math.Max(0f, Math.Min(durationSeconds, seconds));
    }
}
