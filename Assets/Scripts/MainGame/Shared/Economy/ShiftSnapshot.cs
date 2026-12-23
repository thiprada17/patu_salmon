using System;
using System.Collections.Generic;

/// <summary>Immutable restaurant configuration used by every customer in one shift.</summary>
public sealed class ShiftSnapshot
{
    private readonly string[] installedEquipmentIds;
    private readonly string[] availableRecipeIds;
    private readonly IReadOnlyList<string> installedEquipmentView;
    private readonly IReadOnlyList<string> availableRecipeView;

    public CountryGameplayDefinition Country { get; }
    public int DayNumber { get; }
    public IReadOnlyList<string> InstalledEquipmentIds => installedEquipmentView;
    public IReadOnlyList<string> AvailableRecipeIds => availableRecipeView;

    public ShiftSnapshot(
        CountryGameplayDefinition country,
        int dayNumber,
        IEnumerable<string> installedIds)
    {
        Country = country;
        DayNumber = Math.Max(1, dayNumber);
        installedEquipmentIds = CopyDistinct(installedIds);
        availableRecipeIds = country == null
            ? Array.Empty<string>()
            : MenuAvailabilityService.GetAvailableRecipeIds(
                country,
                DayNumber,
                new HashSet<string>(installedEquipmentIds, StringComparer.Ordinal)
            );
        installedEquipmentView = Array.AsReadOnly(installedEquipmentIds);
        availableRecipeView = Array.AsReadOnly(availableRecipeIds);
    }

    public string[] GetAvailableRecipeIds() => (string[])availableRecipeIds.Clone();

    private static string[] CopyDistinct(IEnumerable<string> source)
    {
        if (source == null)
            return Array.Empty<string>();
        HashSet<string> values = new HashSet<string>(StringComparer.Ordinal);
        foreach (string value in source)
            if (!string.IsNullOrWhiteSpace(value))
                values.Add(value);
        string[] result = new string[values.Count];
        values.CopyTo(result);
        Array.Sort(result, StringComparer.Ordinal);
        return result;
    }
}

public enum GameFlowState
{
    Preparing,
    InShift,
    ShiftResult
}

/// <summary>Owns the current flow phase and active shift snapshot between scenes.</summary>
public static class GameFlowStateStore
{
    public static GameFlowState Current { get; private set; } = GameFlowState.Preparing;
    public static ShiftSnapshot ActiveShift { get; private set; }

    public static void EnterPreparing()
    {
        Current = GameFlowState.Preparing;
        ActiveShift = null;
    }

    public static bool BeginShift(ShiftSnapshot snapshot)
    {
        if (snapshot == null || snapshot.Country == null ||
            snapshot.AvailableRecipeIds.Count == 0)
            return false;
        ActiveShift = snapshot;
        Current = GameFlowState.InShift;
        return true;
    }

    public static void EnterShiftResult()
    {
        if (Current == GameFlowState.InShift)
            Current = GameFlowState.ShiftResult;
    }

    [UnityEngine.RuntimeInitializeOnLoadMethod(UnityEngine.RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetForNewPlaySession()
    {
        Current = GameFlowState.Preparing;
        ActiveShift = null;
    }
}
