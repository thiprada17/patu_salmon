using System;
using System.Linq;
using UnityEngine;

public static class CountrySelection
{
    public const string MapSceneName = "map";

    private const string PreferenceKey = "SelectedCountry";
    private static CountryGameplayDefinition[] definitions;

    public static CountryId SelectedCountry
    {
        get
        {
            string savedCountry = PlayerPrefs.GetString(
                PreferenceKey,
                CountryId.America.ToString()
            );

            return Enum.TryParse(savedCountry, true, out CountryId country)
                ? country
                : CountryId.America;
        }
    }

    public static CountryGameplayDefinition CurrentDefinition =>
        GetDefinition(SelectedCountry);

    public static string CurrentGameplaySceneName =>
        CurrentDefinition != null
            ? CurrentDefinition.GameplaySceneName
            : null;

    public static string CurrentCounterSetupSceneName =>
        CurrentDefinition != null
            ? CurrentDefinition.CounterSetupSceneName
            : null;

    public static bool IsGameplayScene(string sceneName)
    {
        if (string.IsNullOrWhiteSpace(sceneName))
            return false;

        return GetDefinitions().Any(definition =>
            definition != null &&
            string.Equals(
                definition.GameplaySceneName,
                sceneName,
                StringComparison.Ordinal
            )
        );
    }

    public static bool IsCurrentGameplayScene(string sceneName)
    {
        return !string.IsNullOrWhiteSpace(sceneName) &&
               string.Equals(
                   CurrentGameplaySceneName,
                   sceneName,
                   StringComparison.Ordinal
               );
    }

    public static bool IsCounterSetupScene(string sceneName)
    {
        if (string.IsNullOrWhiteSpace(sceneName))
            return false;

        return GetDefinitions().Any(definition =>
            definition != null &&
            string.Equals(
                definition.CounterSetupSceneName,
                sceneName,
                StringComparison.Ordinal
            )
        );
    }

    public static bool TrySelect(CountryId country)
    {
        if (GameFlowStateStore.Current != GameFlowState.Preparing)
        {
            Debug.LogWarning("Cannot change country while a shift is active or its result is open.");
            return false;
        }

        CountryGameplayDefinition definition = GetDefinition(country);
        if (definition == null ||
            string.IsNullOrWhiteSpace(definition.GameplaySceneName))
        {
            Debug.LogWarning(
                $"Country {country} has no gameplay definition or gameplay scene. " +
                "Add its CountryGameplayDefinition to Assets/Data/MainGame/CountryGameplayCatalog.asset."
            );
            return false;
        }

        PlayerPrefs.SetString(PreferenceKey, country.ToString());
        PlayerPrefs.Save();
        return true;
    }

    public static CountryGameplayDefinition GetDefinition(CountryId country)
    {
        return GetDefinitions().FirstOrDefault(definition =>
            definition != null && definition.Id == country
        );
    }

    public static void RegisterCatalog(CountryGameplayCatalog catalog)
    {
        if (catalog == null)
        {
            Debug.LogError("CountryGameplayCatalog is not assigned.");
            definitions = Array.Empty<CountryGameplayDefinition>();
            return;
        }

        definitions = catalog.Definitions;
    }

    private static CountryGameplayDefinition[] GetDefinitions()
    {
        if (definitions == null)
        {
            Debug.LogError(
                "Country definitions are not registered. " +
                "Add CountryCatalogBootstrap to the active scene."
            );
            definitions = Array.Empty<CountryGameplayDefinition>();
        }

        return definitions;
    }
}
