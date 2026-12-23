using System;

/// <summary>
/// Calculates the variable tip for a completed order.
/// Randomness is supplied by the caller so gameplay rules stay independent
/// from Unity's random number generator.
/// </summary>
public static class OrderRewardRules
{
    public static int CalculateTip(
        int maxTip,
        float waitTime,
        float maxWaitTime,
        bool isAngry,
        Func<int, int, int> chooseRandomInt)
    {
        if (isAngry || maxTip <= 0 || maxWaitTime <= 0f ||
            chooseRandomInt == null)
            return 0;

        double speedRatio = 1d - (double)waitTime / maxWaitTime;
        speedRatio = Math.Max(0d, Math.Min(1d, speedRatio));

        int tipLimit = (int)Math.Round(
            maxTip * speedRatio,
            MidpointRounding.ToEven
        );

        return Math.Max(
            0,
            Math.Min(tipLimit, chooseRandomInt(0, tipLimit + 1))
        );
    }
}
