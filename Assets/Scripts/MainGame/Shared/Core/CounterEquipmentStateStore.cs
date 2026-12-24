using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>Owns purchase, installation, and setup progress for one account and country.</summary>
public static class CounterEquipmentStateStore
{
    private const int CurrentSchema = 1;

    [Serializable]
    private sealed class StateData
    {
        public int schema;
        public string[] purchasedEquipmentIds = Array.Empty<string>();
        public string[] installedEquipmentIds = Array.Empty<string>();
        public bool setupComplete;
    }

    private static string AccountId
    {
        get
        {
            string userId = LoginManager.UserId;
            return string.IsNullOrWhiteSpace(userId) ? "local" : userId;
        }
    }

    // Keep the existing key so the new format replaces the old installation data in place.
    private static string GetKey(CountryGameplayDefinition country) =>
        $"CounterEquipment.{AccountId}.{country.Id}";

    public static void EnsureInitialized(CountryGameplayDefinition country)
    {
        if (country == null) return;

        StateData state = ReadState(country);
        if (state == null || state.schema != CurrentSchema)
        {
            Save(country, CreateInitialState(country));
            return;
        }

        Normalize(country, state);
        Save(country, state);
    }

    private static StateData CreateInitialState(CountryGameplayDefinition country)
    {
        return new StateData
        {
            schema = CurrentSchema,
            purchasedEquipmentIds = Array.Empty<string>(),
            installedEquipmentIds = Array.Empty<string>(),
            setupComplete = false
        };
    }

    public static bool IsInitialSetupComplete(CountryGameplayDefinition country)
    {
        StateData state = ReadInitializedState(country);
        return state != null && state.setupComplete;
    }

    public static HashSet<string> GetPurchasedEquipmentIds(CountryGameplayDefinition country)
    {
        StateData state = ReadInitializedState(country);
        return state == null
            ? new HashSet<string>(StringComparer.Ordinal)
            : new HashSet<string>(state.purchasedEquipmentIds, StringComparer.Ordinal);
    }

    public static HashSet<string> GetInstalledEquipmentIds(CountryGameplayDefinition country)
    {
        StateData state = ReadInitializedState(country);
        return state == null
            ? new HashSet<string>(StringComparer.Ordinal)
            : new HashSet<string>(state.installedEquipmentIds, StringComparer.Ordinal);
    }

    public static bool IsPurchased(CountryGameplayDefinition country, string equipmentId) =>
        !string.IsNullOrWhiteSpace(equipmentId) &&
        GetPurchasedEquipmentIds(country).Contains(equipmentId);

    public static bool IsInstalled(CountryGameplayDefinition country, string equipmentId) =>
        !string.IsNullOrWhiteSpace(equipmentId) &&
        GetInstalledEquipmentIds(country).Contains(equipmentId);

    public static string[] GetMissingPurchaseRequirements(
        CountryGameplayDefinition country,
        CounterEquipmentDefinition equipment) =>
        GetMissingRequirements(country, equipment, GetPurchasedEquipmentIds(country));

    public static string[] GetMissingInstallRequirements(
        CountryGameplayDefinition country,
        CounterEquipmentDefinition equipment) =>
        GetMissingRequirements(country, equipment, GetInstalledEquipmentIds(country));

    private static string[] GetMissingRequirements(
        CountryGameplayDefinition country,
        CounterEquipmentDefinition equipment,
        HashSet<string> available)
    {
        List<string> missing = new List<string>();
        if (country == null || equipment == null) return missing.ToArray();
        foreach (string id in equipment.RequiredEquipmentIds)
            if (!string.IsNullOrWhiteSpace(id) && !available.Contains(id)) missing.Add(id);
        return missing.ToArray();
    }

    public static bool CanPurchase(CountryGameplayDefinition country, CounterEquipmentDefinition equipment)
    {
        if (GameFlowStateStore.Current != GameFlowState.Preparing ||
            country == null || equipment == null || !country.HasEquipment(equipment.EquipmentId))
            return false;
        EnsureInitialized(country);
        if (IsPurchased(country, equipment.EquipmentId) ||
            GetMissingPurchaseRequirements(country, equipment).Length > 0)
            return false;
        return equipment.Price == 0 ||
               (CoinManager.Instance != null && CoinManager.Instance.IsStatsReady &&
                CoinManager.Instance.SavedCoins >= equipment.Price);
    }

    public static bool CanInstall(CountryGameplayDefinition country, CounterEquipmentDefinition equipment)
    {
        if (GameFlowStateStore.Current != GameFlowState.Preparing ||
            country == null || equipment == null || !country.HasEquipment(equipment.EquipmentId))
            return false;
        EnsureInitialized(country);
        return IsPurchased(country, equipment.EquipmentId) &&
               GetMissingInstallRequirements(country, equipment).Length == 0;
    }

    /// <summary>Purchasing changes ownership only. Installation is a separate action.</summary>
    public static bool TryPurchase(CountryGameplayDefinition country, CounterEquipmentDefinition equipment)
    {
        if (!CanPurchase(country, equipment)) return false;
        if (equipment.Price > 0 &&
            (CoinManager.Instance == null || !CoinManager.Instance.TrySpendCoins(equipment.Price)))
            return false;

        StateData state = ReadState(country);
        HashSet<string> purchased = new HashSet<string>(state.purchasedEquipmentIds, StringComparer.Ordinal)
        {
            equipment.EquipmentId
        };
        state.purchasedEquipmentIds = ToArray(purchased);
        Save(country, state);
        return true;
    }

    public static bool TryInstall(CountryGameplayDefinition country, CounterEquipmentDefinition equipment)
    {
        if (!CanInstall(country, equipment)) return false;
        StateData state = ReadState(country);
        HashSet<string> installed = new HashSet<string>(state.installedEquipmentIds, StringComparer.Ordinal)
        {
            equipment.EquipmentId
        };
        state.installedEquipmentIds = ToArray(installed);
        Save(country, state);
        return true;
    }

    public static bool TryUninstall(CountryGameplayDefinition country, CounterEquipmentDefinition equipment)
    {
        if (GameFlowStateStore.Current != GameFlowState.Preparing ||
            country == null || equipment == null ||
            !IsInstalled(country, equipment.EquipmentId))
            return false;

        StateData state = ReadState(country);
        HashSet<string> installed = new HashSet<string>(
            state.installedEquipmentIds,
            StringComparer.Ordinal);
        installed.Remove(equipment.EquipmentId);

        // Remove installed dependents too, so the saved setup never contains an
        // installed item whose required equipment has been uninstalled.
        bool removedDependent;
        do
        {
            removedDependent = false;
            foreach (CounterEquipmentDefinition candidate in country.CounterEquipment)
            {
                if (candidate == null || !installed.Contains(candidate.EquipmentId)) continue;
                foreach (string requiredId in candidate.RequiredEquipmentIds)
                {
                    if (!installed.Contains(requiredId))
                    {
                        installed.Remove(candidate.EquipmentId);
                        removedDependent = true;
                        break;
                    }
                }
            }
        } while (removedDependent);

        state.installedEquipmentIds = ToArray(installed);
        Save(country, state);
        return true;
    }

    public static void MarkInitialSetupComplete(CountryGameplayDefinition country)
    {
        if (country == null) return;
        EnsureInitialized(country);
        StateData state = ReadState(country);
        state.setupComplete = true;
        Save(country, state);
    }

    public static void ApplyInstalledEquipmentToCurrentScene(CountryGameplayDefinition country)
    {
        if (country == null) return;
        HashSet<string> installed = GetInstalledEquipmentIds(country);
        Scene scene = SceneManager.GetActiveScene();
        foreach (CounterEquipmentDefinition equipment in country.CounterEquipment)
        {
            if (equipment == null) continue;
            bool isInstalled = installed.Contains(equipment.EquipmentId);
            GameObject marker = FindSceneObject(scene, equipment.PositionMarkerObjectName);
            GameObject item = marker != null
                ? FindChildObject(marker.transform.parent, equipment.SceneObjectName)
                : null;
            if (item == null)
                item = FindSceneObject(scene, equipment.SceneObjectName);

            if (marker != null) marker.SetActive(!isInstalled);
            if (item != null) item.SetActive(isInstalled);
            foreach (string includedObjectName in equipment.IncludedSceneObjectNames)
            {
                GameObject includedObject = FindSceneObject(scene, includedObjectName);
                if (includedObject != null)
                    includedObject.SetActive(isInstalled);
            }
            if (marker == null || item == null)
                Debug.LogError(
                    $"[CounterEquipment] {equipment.EquipmentId} object lookup failed. " +
                    $"item={(item != null ? item.name : "missing")}, " +
                    $"position={(marker != null ? marker.name : "missing")}");
            GameLogger.Info(
                "CounterEquipment",
                $"{equipment.EquipmentId}: installed={isInstalled}, " +
                $"item={(item != null ? item.name : "missing")}, " +
                $"position={(marker != null ? marker.name : "missing")}");
        }
    }

    private static GameObject FindChildObject(Transform parent, string objectName)
    {
        if (parent == null || string.IsNullOrWhiteSpace(objectName)) return null;
        foreach (Transform child in parent.GetComponentsInChildren<Transform>(true))
            if (child != parent && child.name == objectName)
                return child.gameObject;
        return null;
    }

    private static GameObject FindSceneObject(Scene scene, string objectName)
    {
        if (string.IsNullOrWhiteSpace(objectName) || !scene.IsValid()) return null;
        foreach (GameObject root in scene.GetRootGameObjects())
            foreach (Transform item in root.GetComponentsInChildren<Transform>(true))
                if (item.name == objectName) return item.gameObject;
        return null;
    }

    private static StateData ReadInitializedState(CountryGameplayDefinition country)
    {
        if (country == null) return null;
        EnsureInitialized(country);
        return ReadState(country);
    }

    private static StateData ReadState(CountryGameplayDefinition country)
    {
        string json = PlayerPrefs.GetString(GetKey(country), string.Empty);
        if (string.IsNullOrWhiteSpace(json)) return null;
        try
        {
            return JsonUtility.FromJson<StateData>(json);
        }
        catch (ArgumentException)
        {
            return null;
        }
    }

    private static void Normalize(CountryGameplayDefinition country, StateData state)
    {
        HashSet<string> purchased = new HashSet<string>(StringComparer.Ordinal);
        foreach (string id in state.purchasedEquipmentIds ?? Array.Empty<string>())
            if (country.HasEquipment(id)) purchased.Add(id);

        HashSet<string> installed = new HashSet<string>(StringComparer.Ordinal);
        foreach (string id in state.installedEquipmentIds ?? Array.Empty<string>())
        {
            if (!country.HasEquipment(id)) continue;
            installed.Add(id);
            // Installed equipment is necessarily owned. Repair older local saves that
            // recorded installation without also listing the item as purchased.
            purchased.Add(id);
        }

        state.purchasedEquipmentIds = ToArray(purchased);
        state.installedEquipmentIds = ToArray(installed);
    }

    private static void Save(CountryGameplayDefinition country, StateData state)
    {
        if (country == null || state == null) return;
        Normalize(country, state);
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
