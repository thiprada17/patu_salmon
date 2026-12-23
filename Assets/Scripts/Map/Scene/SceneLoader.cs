using UnityEngine;
using UnityEngine.SceneManagement;

public class SceneLoader : MonoBehaviour
{
    public void LoadScene(string sceneName)
    {
        GameLogger.DebugLog("Loadsence", "twsttwts");
        string currentScene = SceneManager.GetActiveScene().name;
        bool mapToGameplay =
            currentScene == CountrySelection.MapSceneName &&
            CountrySelection.IsCurrentGameplayScene(sceneName);
        bool mapToCounterSetup =
            currentScene == CountrySelection.MapSceneName &&
            CountrySelection.IsCounterSetupScene(sceneName);
        bool gameplayToMap =
            CountrySelection.IsGameplayScene(currentScene) &&
            sceneName == CountrySelection.MapSceneName;

        if (mapToGameplay || mapToCounterSetup || gameplayToMap)
            MapGameLoading.Load(sceneName);
        else
            SceneManager.LoadScene(sceneName);
    }

    public void LoadSelectedGameplay()
    {
        CountryGameplayDefinition country = CountrySelection.CurrentDefinition;
        if (country == null)
        {
            Debug.LogError($"No gameplay definition is configured for {CountrySelection.SelectedCountry}.");
            return;
        }

        bool needsFirstSetup =
            !CounterEquipmentStateStore.IsInitialSetupComplete(country) &&
            !string.IsNullOrWhiteSpace(country.CounterSetupSceneName);
        string sceneName = needsFirstSetup
            ? country.CounterSetupSceneName
            : country.GameplaySceneName;
        if (string.IsNullOrWhiteSpace(sceneName))
        {
            Debug.LogError(
                $"No destination scene is configured for {CountrySelection.SelectedCountry}."
            );
            return;
        }

        LoadScene(sceneName);
    }
}
