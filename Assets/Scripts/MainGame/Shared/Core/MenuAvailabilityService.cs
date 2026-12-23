using System;
using System.Collections.Generic;

/// <summary>Calculates which country recipes can be served from installed equipment.</summary>
public static class MenuAvailabilityService
{
    public static string[] GetAvailableRecipeIds(
        CountryGameplayDefinition country,
        int currentDay,
        ISet<string> installedEquipmentIds)
    {
        if (country == null)
            return Array.Empty<string>();

        HashSet<EquipmentCapability> capabilities = GetCapabilities(
            country,
            installedEquipmentIds
        );
        List<string> available = new List<string>();
        string[] configuredIds = country.GetConfiguredOrdersForDay(currentDay);

        AddAvailableRecipes(country, configuredIds, installedEquipmentIds, capabilities, available);

        // Preserve the existing progression fallback: if today's configured
        // pool has no valid recipes, offer every recipe the counter can make.
        if (available.Count == 0)
        {
            foreach (CountryRecipeData recipe in country.Recipes)
                AddIfAvailable(recipe, installedEquipmentIds, capabilities, available);
        }

        return available.ToArray();
    }

    public static bool CanPrepare(
        CountryGameplayDefinition country,
        CountryRecipeData recipe,
        ISet<string> installedEquipmentIds)
    {
        if (country == null || recipe == null)
            return false;

        HashSet<EquipmentCapability> capabilities = GetCapabilities(country, installedEquipmentIds);
        EquipmentCapability[] requirements = recipe.RequiredCapabilities;
        if (requirements.Length > 0)
        {
            foreach (EquipmentCapability requirement in requirements)
                if (!capabilities.Contains(requirement))
                    return false;
            return true;
        }

        // Compatibility for existing recipes that have not yet been migrated
        // from equipment IDs to capabilities.
        string[] requiredIds = recipe.requiredEquipmentIds;
        if (requiredIds == null || requiredIds.Length == 0)
            return true;
        if (installedEquipmentIds == null)
            return false;
        foreach (string id in requiredIds)
            if (!string.IsNullOrWhiteSpace(id) && !installedEquipmentIds.Contains(id))
                return false;
        return true;
    }

    private static HashSet<EquipmentCapability> GetCapabilities(
        CountryGameplayDefinition country,
        ISet<string> installedEquipmentIds)
    {
        HashSet<EquipmentCapability> result = new HashSet<EquipmentCapability>();
        if (country == null || installedEquipmentIds == null)
            return result;

        foreach (CounterEquipmentDefinition equipment in country.CounterEquipment)
        {
            if (equipment == null || !installedEquipmentIds.Contains(equipment.EquipmentId))
                continue;
            foreach (EquipmentCapability capability in equipment.Capabilities)
                result.Add(capability);
        }
        return result;
    }

    private static void AddAvailableRecipes(
        CountryGameplayDefinition country,
        string[] ids,
        ISet<string> installedEquipmentIds,
        HashSet<EquipmentCapability> capabilities,
        List<string> output)
    {
        if (ids == null)
            return;
        foreach (string id in ids)
        {
            if (string.IsNullOrWhiteSpace(id))
                continue;
            AddIfAvailable(country.FindRecipe(id), installedEquipmentIds, capabilities, output);
        }
    }

    private static void AddIfAvailable(
        CountryRecipeData recipe,
        ISet<string> installedEquipmentIds,
        HashSet<EquipmentCapability> capabilities,
        List<string> output)
    {
        if (recipe == null || string.IsNullOrWhiteSpace(recipe.recipeId) ||
            output.Contains(recipe.recipeId))
            return;

        EquipmentCapability[] requirements = recipe.RequiredCapabilities;
        bool canPrepare = true;
        if (requirements.Length > 0)
        {
            foreach (EquipmentCapability requirement in requirements)
                if (!capabilities.Contains(requirement))
                {
                    canPrepare = false;
                    break;
                }
        }
        else
        {
            string[] requiredIds = recipe.requiredEquipmentIds;
            if (requiredIds != null && requiredIds.Length > 0)
            {
                canPrepare = installedEquipmentIds != null;
                if (canPrepare)
                    foreach (string id in requiredIds)
                        if (!string.IsNullOrWhiteSpace(id) && !installedEquipmentIds.Contains(id))
                        {
                            canPrepare = false;
                            break;
                        }
            }
        }

        if (canPrepare)
            output.Add(recipe.recipeId);
    }
}
