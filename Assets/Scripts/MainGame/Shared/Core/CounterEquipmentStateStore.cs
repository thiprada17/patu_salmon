using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Saves equipment ownership and installation per player and country.
/// Installed equipment is applied at its authored scene position; this store
/// never moves or rotates scene objects.
/// </summary>
public static class CounterEquipmentStateStore
{
    [Serializable]
    private sealed class StateData
    {
        public string[] ownedEquipmentIds = Array.Empty<string>();
        public string[] installedEquipmentIds = Array.Empty<string>();
        public bool initialSetupComplete;
    }

    private static string AccountId
    {
        get
        {
            string userId = LoginManager.UserId;
            return string.IsNullOrWhiteSpace(userId) ? "local" : userId;
        }
    }

    private static string GetKey(CountryGameplayDefinition country) =>
        $"CounterEquipment.{AccountId}.{country.Id}";

    public static void EnsureInitialized(CountryGameplayDefinition country)
    {
        if (country == null)
            return;

        string key = GetKey(country);
        if (PlayerPrefs.HasKey(key))
        {
            StateData saved = ReadState(country);
            if (saved == null)
                saved = CreateInitialState(country);
            Normalize(saved);
            Save(country, saved);
            return;
        }

        // Start this redesigned setup flow from its own clean state.
        // The old layout data marked equipment as installed automatically,
        // which is different from the new owned-but-not-installed flow.
        StateData initial = CreateInitialState(country);
        Normalize(initial);
        Save(country, initial);
    }

    private static StateData CreateInitialState(CountryGameplayDefinition country) =>
        new StateData
        {
            ownedEquipmentIds = country.InitialFreeEquipmentIds,
            installedEquipmentIds = Array.Empty<string>(),
            initialSetupComplete = false
        };

    public static bool IsInitialSetupComplete(CountryGameplayDefinition country)
    {
        StateData state = ReadInitializedState(country);
        return state != null && state.initialSetupComplete;
    }

    public static HashSet<string> GetOwnedEquipmentIds(CountryGameplayDefinition country)
    {
        StateData state = ReadInitializedState(country);
        return state == null
            ? new HashSet<string>(StringComparer.Ordinal)
            : new HashSet<string>(state.ownedEquipmentIds, StringComparer.Ordinal);
    }

    public static HashSet<string> GetInstalledEquipmentIds(CountryGameplayDefinition country)
    {
        StateData state = ReadInitializedState(country);
        return state == null
            ? new HashSet<string>(StringComparer.Ordinal)
            : new HashSet<string>(state.installedEquipmentIds, StringComparer.Ordinal);
    }

    public static bool IsOwned(CountryGameplayDefinition country, string equipmentId) =>
        !string.IsNullOrWhiteSpace(equipmentId) &&
        GetOwnedEquipmentIds(country).Contains(equipmentId);

    public static bool IsInstalled(CountryGameplayDefinition country, string equipmentId) =>
        !string.IsNullOrWhiteSpace(equipmentId) &&
        GetInstalledEquipmentIds(country).Contains(equipmentId);

    public static string[] GetMissingOwnedRequirements(
        CountryGameplayDefinition country,
        CounterEquipmentDefinition equipment)
    {
        HashSet<string> owned = GetOwnedEquipmentIds(country);
        List<string> missing = new List<string>();
        if (equipment == null)
            return missing.ToArray();

        foreach (string requiredId in equipment.RequiredEquipmentIds)
            if (!string.IsNullOrWhiteSpace(requiredId) && !owned.Contains(requiredId))
                missing.Add(requiredId);

        return missing.ToArray();
    }

    public static string[] GetMissingInstalledRequirements(
        CountryGameplayDefinition country,
        CounterEquipmentDefinition equipment)
    {
        HashSet<string> installed = GetInstalledEquipmentIds(country);
        List<string> missing = new List<string>();
        if (equipment == null)
            return missing.ToArray();

        foreach (string requiredId in equipment.RequiredEquipmentIds)
            if (!string.IsNullOrWhiteSpace(requiredId) && !installed.Contains(requiredId))
                missing.Add(requiredId);

        return missing.ToArray();
    }

    public static bool CanPurchase(
        CountryGameplayDefinition country,
        CounterEquipmentDefinition equipment)
    {
        if (GameFlowStateStore.Current != GameFlowState.Preparing ||
            country == null || equipment == null ||
            string.IsNullOrWhiteSpace(equipment.EquipmentId))
            return false;

        EnsureInitialized(country);
        if (IsOwned(country, equipment.EquipmentId) ||
            GetMissingOwnedRequirements(country, equipment).Length > 0)
            return false;

        return equipment.Price == 0 ||
               (CoinManager.Instance != null &&
                CoinManager.Instance.IsStatsReady &&
                CoinManager.Instance.TotalCoins >= equipment.Price);
    }

    public static bool CanInstall(
        CountryGameplayDefinition country,
        CounterEquipmentDefinition equipment)
    {
        if (GameFlowStateStore.Current != GameFlowState.Preparing ||
            country == null || equipment == null ||
            string.IsNullOrWhiteSpace(equipment.EquipmentId))
            return false;

        EnsureInitialized(country);
        return IsOwned(country, equipment.EquipmentId) &&
               (IsInstalled(country, equipment.EquipmentId) ||
                GetMissingInstalledRequirements(country, equipment).Length == 0);
    }

    /// <summary>
    /// Buys an item after its prerequisites and balance have been checked.
    /// It installs immediately when its prerequisites are already installed.
    /// </summary>
    public static bool TryPurchase(
        CountryGameplayDefinition country,
        CounterEquipmentDefinition equipment)
    {
        if (!CanPurchase(country, equipment))
            return false;

        StateData state = ReadState(country);
        HashSet<string> owned = new HashSet<string>(state.ownedEquipmentIds, StringComparer.Ordinal);

        if (equipment.Price > 0 &&
            (CoinManager.Instance == null ||
             !CoinManager.Instance.TrySpendCoins(equipment.Price)))
            return false;

        owned.Add(equipment.EquipmentId);
        state.ownedEquipmentIds = ToArray(owned);

        HashSet<string> installed =
            new HashSet<string>(state.installedEquipmentIds, StringComparer.Ordinal);
        if (GetMissingInstalledRequirements(country, equipment).Length == 0)
            installed.Add(equipment.EquipmentId);
        state.installedEquipmentIds = ToArray(installed);

        Save(country, state);
        return true;
    }

    public static bool TryInstall(
        CountryGameplayDefinition country,
        CounterEquipmentDefinition equipment)
    {
        if (!CanInstall(country, equipment))
            return false;

        StateData state = ReadState(country);
        HashSet<string> installed =
            new HashSet<string>(state.installedEquipmentIds, StringComparer.Ordinal);
        if (!installed.Add(equipment.EquipmentId))
            return true;

        state.installedEquipmentIds = ToArray(installed);
        Save(country, state);
        return true;
    }

    public static void MarkInitialSetupComplete(CountryGameplayDefinition country)
    {
        if (country == null)
            return;

        EnsureInitialized(country);
        StateData state = ReadState(country);
        state.initialSetupComplete = true;
        Save(country, state);
    }

    public static void ApplyInstalledEquipmentToCurrentScene(
        CountryGameplayDefinition country)
    {
        if (country == null)
            return;

        HashSet<string> installed = GetInstalledEquipmentIds(country);
        Scene scene = SceneManager.GetActiveScene();
        foreach (CounterEquipmentDefinition equipment in country.CounterEquipment)
        {
            if (equipment == null)
                continue;

            bool isInstalled = installed.Contains(equipment.EquipmentId);
            GameObject equipmentObject = FindSceneObject(scene, equipment.SceneObjectName);
            if (equipmentObject != null)
                equipmentObject.SetActive(isInstalled);

            GameObject marker = FindSceneObject(scene, equipment.PositionMarkerObjectName);
            if (marker != null)
                marker.SetActive(!isInstalled);
        }
    }

    public static GameObject FindSceneObject(string objectName)
    {
        return FindSceneObject(SceneManager.GetActiveScene(), objectName);
    }

    private static GameObject FindSceneObject(Scene scene, string objectName)
    {
        if (string.IsNullOrWhiteSpace(objectName) || !scene.IsValid())
            return null;

        foreach (GameObject root in scene.GetRootGameObjects())
        {
            Transform[] transforms = root.GetComponentsInChildren<Transform>(true);
            foreach (Transform item in transforms)
                if (item.name == objectName)
                    return item.gameObject;
        }

        return null;
    }

    private static StateData ReadInitializedState(CountryGameplayDefinition country)
    {
        if (country == null)
            return null;

        EnsureInitialized(country);
        return ReadState(country);
    }

    private static StateData ReadState(CountryGameplayDefinition country)
    {
        string json = PlayerPrefs.GetString(GetKey(country), string.Empty);
        if (string.IsNullOrWhiteSpace(json))
            return null;

        try
        {
            StateData state = JsonUtility.FromJson<StateData>(json);
            Normalize(state);
            return state;
        }
        catch (ArgumentException)
        {
            return null;
        }
    }

    private static void Normalize(StateData state)
    {
        if (state == null)
            return;

        state.ownedEquipmentIds = ToArray(
            new HashSet<string>(state.ownedEquipmentIds ?? Array.Empty<string>(), StringComparer.Ordinal));
        state.installedEquipmentIds = ToArray(
            new HashSet<string>(state.installedEquipmentIds ?? Array.Empty<string>(), StringComparer.Ordinal));
    }

    private static void Save(CountryGameplayDefinition country, StateData state)
    {
        if (country == null || state == null)
            return;

        Normalize(state);
        PlayerPrefs.SetString(GetKey(country), JsonUtility.ToJson(state));
        PlayerPrefs.Save();
    }

    private static string[] ToArray(HashSet<string> values)
    {
        string[] result = new string[values.Count];
        values.CopyTo(result);
        Array.Sort(result, StringComparer.Ordinal);
        return result;
    }
}
