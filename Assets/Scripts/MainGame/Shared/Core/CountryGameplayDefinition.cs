using System;
using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(
    fileName = "CountryGameplay",
    menuName = "Game/Country Gameplay Definition"
)]
public sealed class CountryGameplayDefinition : ScriptableObject
{
    [SerializeField] private CountryId countryId;
    [SerializeField] private string gameplaySceneName;
    [SerializeField] private string counterSetupSceneName;
    [SerializeField] private CountryRecipeData[] recipes = Array.Empty<CountryRecipeData>();
    [SerializeField] private CounterEquipmentDefinition[] counterEquipment = Array.Empty<CounterEquipmentDefinition>();
    [SerializeField] private string[] initialFreeEquipmentIds = Array.Empty<string>();
    [SerializeField] private string[] earlyDayOrders = Array.Empty<string>();
    [SerializeField] private string[] intermediateDayOrders = Array.Empty<string>();
    [SerializeField] private string[] allDayOrders = Array.Empty<string>();

    [Header("Customer Wait Times")]
    [SerializeField, Min(0f)] private float waitTimeDays1To2 = 30f;
    [SerializeField, Min(0f)] private float waitTimeDays3To5 = 40f;
    [SerializeField, Min(0f)] private float waitTimeAfterDay5 = 50f;

    public CountryId Id => countryId;
    public string GameplaySceneName => gameplaySceneName;
    public string CounterSetupSceneName => counterSetupSceneName;
    public CountryRecipeData[] Recipes => recipes ?? Array.Empty<CountryRecipeData>();
    public CounterEquipmentDefinition[] CounterEquipment =>
        counterEquipment ?? Array.Empty<CounterEquipmentDefinition>();
    public string[] InitialFreeEquipmentIds =>
        initialFreeEquipmentIds ?? Array.Empty<string>();

    public CountryRecipeData FindRecipe(string recipeId)
    {
        if (string.IsNullOrWhiteSpace(recipeId))
            return null;

        foreach (CountryRecipeData recipe in Recipes)
        {
            if (recipe != null && recipe.recipeId == recipeId)
                return recipe;
        }

        return null;
    }

    public bool HasEquipment(string equipmentId)
    {
        foreach (CounterEquipmentDefinition equipment in CounterEquipment)
            if (equipment != null && equipment.EquipmentId == equipmentId)
                return true;
        return false;
    }

    public string[] GetConfiguredOrdersForDay(int currentDay)
    {
        string[] configuredOrders = currentDay <= 2
            ? earlyDayOrders
            : currentDay <= 5
                ? intermediateDayOrders
                : allDayOrders;
        return configuredOrders ?? Array.Empty<string>();
    }

    public string[] GetOrdersForDay(
        int currentDay,
        ISet<string> installedEquipmentIds) =>
        MenuAvailabilityService.GetAvailableRecipeIds(
            this,
            currentDay,
            installedEquipmentIds
        );

    public float GetMaxWaitTime(int currentDay, float fallback)
    {
        float configuredWaitTime = currentDay > 5
            ? waitTimeAfterDay5
            : currentDay >= 3
                ? waitTimeDays3To5
                : waitTimeDays1To2;

        return configuredWaitTime > 0f ? configuredWaitTime : fallback;
    }
}
