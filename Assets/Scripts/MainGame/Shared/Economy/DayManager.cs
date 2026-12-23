using System.Collections;
using UnityEngine;
using TMPro;

public class DayManager : MonoBehaviour
{
    [Header("Day Settings")]
    [SerializeField, Min(1)] private int dayDurationSeconds = 300;
    [SerializeField] private TMP_Text timerText;
    [SerializeField] private GameObject TutorialPanel;
    [SerializeField] private GameObject TutorialPanelancle;

    //Shift Manager
    [Header("Shift References")]
    [SerializeField] private CustomerSpawner customerSpawner;
    [SerializeField] private ShiftEnd shiftEnd;

    [Header("Summary Settings")]
    [SerializeField, Min(1)] private int summaryEveryShifts = 1;

    private bool isDayEnding;
    private ShiftTimer shiftTimer;
    private float saveRetryDelay = 2f;
    private float timerCheckpointRemaining;
    private string timerStateKey;
    private const float MaxSaveRetryDelay = 30f;

    private void Start()
    {
        timerStateKey = ShiftTimerStateStore.GetKey(LoginManager.UserId);
        shiftTimer = new ShiftTimer(
            dayDurationSeconds,
            ShiftTimerStateStore.LoadRemaining(timerStateKey, dayDurationSeconds)
        );
        timerCheckpointRemaining = shiftTimer.RemainingSeconds;

        if (customerSpawner == null)
            customerSpawner = FindFirstObjectByType<CustomerSpawner>();

        if (customerSpawner == null)
            Debug.LogError("[DayManager] CustomerSpawner not found.");

        if (shiftEnd == null)
            Debug.LogError("[DayManager] ShiftEnd is not assigned.");

        if (TutorialPanel != null)
            TutorialPanel.SetActive(TutorialSession.IsTutorialActive);

        if (TutorialPanelancle != null)
            TutorialPanelancle.SetActive(TutorialSession.IsTutorialActive);

        CountryGameplayDefinition country = CountrySelection.CurrentDefinition;
        if (country == null)
        {
            Debug.LogError("[DayManager] Country gameplay definition is missing.");
            return;
        }

        if (!CounterEquipmentStateStore.IsInitialSetupComplete(country) &&
            !string.IsNullOrWhiteSpace(country.CounterSetupSceneName))
        {
            MapGameLoading.Load(country.CounterSetupSceneName);
            return;
        }

        CounterEquipmentStateStore.ApplyInstalledEquipmentToCurrentScene(country);

        // Wait for the account's saved work-day count before choosing menus
        // and wait-time tiers for the first customers of the shift.
        if (customerSpawner != null)
        {
            if (CoinManager.Instance == null || CoinManager.Instance.IsStatsReady)
                BeginShiftSession(country);
            else
                StartCoroutine(BeginShiftWhenStatsAreReady());
        }

        GameLogger.Info(
            "DayManager",
            $"Starting shift: {dayDurationSeconds} seconds."
        );

        UpdateTimerText();
    }

    private IEnumerator BeginShiftWhenStatsAreReady()
    {
        while (CoinManager.Instance != null &&
               !CoinManager.Instance.IsStatsReady)
        {
            yield return null;
        }

        if (!isDayEnding)
            BeginShiftSession(CountrySelection.CurrentDefinition);
    }

    private void BeginShiftSession(CountryGameplayDefinition country)
    {
        if (country == null || customerSpawner == null)
            return;

        int currentDay = (CoinManager.Instance != null ? CoinManager.Instance.WorkDays : 0) + 1;
        ShiftSnapshot snapshot = GameFlowStateStore.Current == GameFlowState.InShift
            ? GameFlowStateStore.ActiveShift
            : null;
        if (snapshot == null)
        {
            snapshot = new ShiftSnapshot(
                country,
                currentDay,
                CounterEquipmentStateStore.GetInstalledEquipmentIds(country)
            );
        }
        if (!GameFlowStateStore.BeginShift(snapshot))
        {
            Debug.LogError("[DayManager] Cannot start shift: no menu can be made with installed equipment.");
            string setupScene = country.CounterSetupSceneName;
            if (!string.IsNullOrWhiteSpace(setupScene))
                MapGameLoading.Load(setupScene);
            return;
        }

        customerSpawner.BeginShift();
    }

    private void OnDisable()
    {
        SaveTimerState();
    }

    private void OnApplicationPause(bool paused)
    {
        if (paused)
            SaveTimerState();
    }

    private void OnApplicationQuit()
    {
        SaveTimerState();
    }

    private void SaveTimerState()
    {
        if (shiftTimer == null || string.IsNullOrEmpty(timerStateKey) ||
            TutorialSession.IsTutorialActive || isDayEnding)
            return;

        ShiftTimerStateStore.SaveRemaining(
            timerStateKey,
            shiftTimer.RemainingSeconds,
            dayDurationSeconds
        );
        timerCheckpointRemaining = shiftTimer.RemainingSeconds;
    }

    private void Update()
    {
        //Tutorial Session is active
        if (TutorialSession.IsTutorialActive)
        {
            if (timerText != null)
                timerText.text = "TUTORIAL";

            if (TutorialPanel != null)
                TutorialPanel.SetActive(true);

            if (TutorialPanelancle != null)
                TutorialPanelancle.SetActive(true);

            return;
        }

        if (CoinManager.Instance != null &&
            !CoinManager.Instance.IsStatsReady)
        {
            UpdateTimerText();
            return;
        }

        if (TutorialPanel != null && TutorialPanel.activeSelf)
            TutorialPanel.SetActive(false);


        if (TutorialPanelancle != null && TutorialPanelancle.activeSelf)
            TutorialPanelancle.SetActive(false);

        if (isDayEnding)
            return;

        shiftTimer.Advance(Time.deltaTime);

        // Persist at one-second intervals, plus on pause/scene exit, so
        // leaving for the map does not restart the current day's timer.
        if (Mathf.Abs(shiftTimer.RemainingSeconds - timerCheckpointRemaining) >= 1f)
            SaveTimerState();

        if (shiftTimer.RemainingSeconds <= 0f)
        {
            UpdateTimerText();

            StartCoroutine(EndDay());
            return;
        }

        UpdateTimerText();
    }

    private void UpdateTimerText()
    {
        if (timerText == null)
            return;

        if (TutorialSession.IsTutorialActive)
        {
            timerText.text = "TUTORIAL";
            return;
        }

        int totalSeconds = Mathf.CeilToInt(shiftTimer.RemainingSeconds);
        timerText.text =
            $"{totalSeconds / 60:00}:{totalSeconds % 60:00}";
    }


    private IEnumerator EndDay()
    {
        if (isDayEnding)
            yield break;

        // Do not end the shift during the tutorial.
        if (TutorialSession.IsTutorialActive)
            yield break;

        isDayEnding = true;

        // Stop customer spawning when the timer reaches zero.
        if (customerSpawner != null)
            customerSpawner.StopSpawning();

        if (CoinManager.Instance == null)
        {
            GameLogger.Error("DayManager", "CoinManager.Instance missing.");
            yield return WaitBeforeRetry();
            yield break;
        }

        bool saveFinished = false;
        bool saveSucceeded = false;

        CoinManager.Instance.FinishWorkDay(success =>
        {
            saveSucceeded = success;
            saveFinished = true;

            GameLogger.Info(
                "DayManager",
                $"Shift save result: {success}"
            );
        });

        while (!saveFinished)
            yield return null;

        if (!saveSucceeded)
        {
            GameLogger.Error("DayManager", "Failed to save shift.");
            yield return WaitBeforeRetry();
            yield break;
        }

        saveRetryDelay = 2f;
        GameFlowStateStore.EnterShiftResult();

        CoinManager.Instance.RefreshNavbar();

        int completedShifts = CoinManager.Instance.WorkDays;

        GameLogger.Info(
            "DayManager",
            $"Completed shifts: {completedShifts}"
        );

        bool showSummary =
            completedShifts > 0 &&
            completedShifts % summaryEveryShifts == 0;

        GameLogger.Info(
            "DayManager",
            $"Show summary: {showSummary}, " +
            $"Interval: {summaryEveryShifts}"
        );

        if (showSummary)
        {
            if (shiftEnd == null)
            {
                Debug.LogError(
                    "[DayManager] ShiftEnd reference is missing!"
                );
            }
            else if (!shiftEnd.IsShowingSummary)
            {
                Debug.LogWarning(
                    "[DayManager] The shift summary was not opened by CoinManager."
                );
            }
            else
            {
                // CoinManager opens the summary before clearing shift totals.
                // Wait here without opening it a second time.
                while (shiftEnd != null &&
                       shiftEnd.IsShowingSummary)
                {
                    yield return null;
                }
            }
        }

        // Return to counter setup after the summary closes.
        Time.timeScale = 1f;
        shiftTimer.Reset();
        ShiftTimerStateStore.SaveRemaining(
            timerStateKey,
            shiftTimer.RemainingSeconds,
            dayDurationSeconds
        );
        string setupScene = CountrySelection.CurrentCounterSetupSceneName;
        MapGameLoading.Load(string.IsNullOrWhiteSpace(setupScene)
            ? CountrySelection.CurrentGameplaySceneName
            : setupScene);
    }

    private IEnumerator WaitBeforeRetry()
    {
        yield return new WaitForSecondsRealtime(saveRetryDelay);
        saveRetryDelay = Mathf.Min(saveRetryDelay * 2f, MaxSaveRetryDelay);
        isDayEnding = false;
    }

}
