
using System;
using System.Collections;
using System.Collections.Generic;
using System.Text;
using UnityEngine;
using UnityEngine.Networking;
using TMPro;

public class CoinManager : MonoBehaviour
{
    public static CoinManager Instance { get; private set; }
    private static CoinManager transferSource;

    [Header("Recipes")]
    [SerializeField] private List<CountryRecipeData> recipes;

    [Header("ตั้งค่าทิป")]
    [SerializeField, Min(0)] private int maxTip = 20;

    [Header("ค่าปรับ")]
    [SerializeField, Min(0)] private int angryPenalty = 5;

    [Header("Navbar")]
    [SerializeField] private TMP_Text totalCoinsText;
    [SerializeField] private TMP_Text daysText;
    [SerializeField] private TMP_Text orderCoinsText;
    [SerializeField] private TMP_Text tipCoinsText;
    [SerializeField] private TMP_Text totalcustomerservedText;

    //[Header("หน้าต่างสรุปรายได้")]
    //[SerializeField] private OrderEarningPopup earningPopup;

    [Header("หน้าต่างสรุปกะ")]
    [SerializeField] private ShiftEnd shiftEnd;
    [SerializeField, Min(1)] private int daysPerShift = 5;

    [Header("ค่าใช้จ่ายตอนจบกะ")]
    [SerializeField, Min(0)] private int minTicketExpense = 10;
    [SerializeField, Min(0)] private int maxTicketExpense = 50;
    [SerializeField, Min(0)] private int minRentExpense = 20;
    [SerializeField, Min(0)] private int maxRentExpense = 100;

    // ค่าใช้จ่ายของกะล่าสุด
    public int TicketExpense { get; private set; }
    public int RentExpense { get; private set; }

    // ยอดเงินที่บันทึกไว้ใน Backend
    public int SavedCoins { get; private set; }

    // รายได้และค่าปรับของวันปัจจุบัน
    public int OrderCoins { get; private set; }
    public int TipCoins { get; private set; }
    public int PenaltyCoins { get; private set; }

    // จำนวนลูกค้าสะสมที่บันทึกใน Backend
    public int CustomersServed { get; private set; }

    // จำนวนลูกค้าที่เสิร์ฟในวันปัจจุบัน
    public int TodayCustomersServed { get; private set; }

    // รายได้และค่าปรับของวันปัจจุบัน สำหรับแสดงในหน้าสรุปรายวัน
    public int TodayOrderCoins { get; private set; }
    public int TodayTipCoins { get; private set; }
    public int TodayPenaltyCoins { get; private set; }
    public int TodayNetEarning =>
        TodayOrderCoins + TodayTipCoins - TodayPenaltyCoins;

    // จำนวนวันที่ทำงานสะสม
    public int WorkDays { get; private set; }
    public bool IsStatsReady => statsInitializationComplete;

    // ยอดรายได้สุทธิของวันปัจจุบัน
    public int ShiftCoins => OrderCoins + TipCoins - PenaltyCoins;

    // ยอดรายได้สุทธิของวันนี้หลังหักค่าใช้จ่าย (มีเฉพาะวันครบ 10 วัน)
    public int TotalShiftEarning =>
        OrderCoins + TipCoins - PenaltyCoins
        - TicketExpense - RentExpense;

    private bool isLoading;
    private bool isSaving;
    private bool statsInitializationComplete;
    private int pendingExpenseWorkDay = -1;
    private int pendingSyncDays;
    private string localStateKey;
    private bool hasUnsentProgress;
    private string activeUserId = string.Empty;
    private Coroutine statsLoadRoutine;
    private Coroutine statsSyncRoutine;

    public bool TrySpendCoins(int amount)
    {
        if (amount < 0 || !statsInitializationComplete || SavedCoins < amount)
            return false;

        SavedCoins -= amount;
        hasUnsentProgress = true;
        SaveLocalState();
        UpdateNavbar();
        return true;
    }

    public Sprite GetFinishedCupSprite(string recipeId)
    {
        CountryRecipeData recipe = GetActiveRecipes().Find(
            item => item != null && item.recipeId == recipeId
        );

        return recipe != null ? recipe.finishedCupSprite : null;
    }

    private void Awake()
    {
        if (transferSource != null && transferSource != this)
        {
            CoinManager source = transferSource;
            CopyRuntimeState(source);
            AdoptSceneBindings(source);
            Instance = this;
            transferSource = null;
            DontDestroyOnLoad(gameObject);
            Destroy(source);
            return;
        }

        if (Instance != null && Instance != this)
        {
            Instance.AdoptSceneBindings(this);
            Destroy(this);
            return;
        }

        Instance = this;
        LoadAccountState(LoginManager.UserId);

        if (transform.childCount > 0)
        {
            transferSource = this;
            new GameObject("CoinManager").AddComponent<CoinManager>();
            transferSource = null;
            return;
        }

        DontDestroyOnLoad(gameObject);

        GameLogger.Info(
            "CoinManager",
            "Awake ทำงานแล้ว ตั้งค่า Instance สำเร็จ"
        );
    }

    private void Start()
    {
        if (Instance != this) return;

        GameLogger.Info("Economy", "CoinManager Start เริ่มทำงาน");

        UpdateNavbar();
        statsLoadRoutine = StartCoroutine(LoadStats(hasRefreshedSession: false));
    }

    private void Update()
    {
        if (Instance != this) return;

        string currentUserId = LoginManager.UserId ?? string.Empty;
        if (!string.Equals(currentUserId, activeUserId, StringComparison.Ordinal))
            SwitchAccount(currentUserId);
    }

    private void LoadAccountState(string userId)
    {
        activeUserId = userId ?? string.Empty;
        localStateKey = string.IsNullOrEmpty(activeUserId)
            ? string.Empty
            : "CoinManager.LocalState." + activeUserId;
        LoadLocalState();
        UpdateNavbar();
    }

    private void SwitchAccount(string userId)
    {
        if (statsLoadRoutine != null) StopCoroutine(statsLoadRoutine);
        if (statsSyncRoutine != null) StopCoroutine(statsSyncRoutine);

        SavedCoins = 0;
        WorkDays = 0;
        CustomersServed = 0;
        OrderCoins = 0;
        TipCoins = 0;
        PenaltyCoins = 0;
        TodayCustomersServed = 0;
        TodayOrderCoins = 0;
        TodayTipCoins = 0;
        TodayPenaltyCoins = 0;
        TicketExpense = 0;
        RentExpense = 0;
        pendingExpenseWorkDay = -1;
        pendingSyncDays = 0;
        hasUnsentProgress = false;
        statsInitializationComplete = false;
        isLoading = false;
        isSaving = false;

        LoadAccountState(userId);
        statsLoadRoutine = StartCoroutine(LoadStats(hasRefreshedSession: false));
    }

    private void AdoptSceneBindings(CoinManager sceneManager)
    {
        recipes = sceneManager.recipes;
        totalCoinsText = sceneManager.totalCoinsText;
        daysText = sceneManager.daysText;
        orderCoinsText = sceneManager.orderCoinsText;
        tipCoinsText = sceneManager.tipCoinsText;
        totalcustomerservedText = sceneManager.totalcustomerservedText;
        shiftEnd = sceneManager.shiftEnd;
        maxTip = sceneManager.maxTip;
        angryPenalty = sceneManager.angryPenalty;
        daysPerShift = sceneManager.daysPerShift;
        minTicketExpense = sceneManager.minTicketExpense;
        maxTicketExpense = sceneManager.maxTicketExpense;
        minRentExpense = sceneManager.minRentExpense;
        maxRentExpense = sceneManager.maxRentExpense;
        UpdateNavbar();
    }

    private void CopyRuntimeState(CoinManager source)
    {
        activeUserId = source.activeUserId;
        localStateKey = source.localStateKey;
        SavedCoins = source.SavedCoins;
        WorkDays = source.WorkDays;
        CustomersServed = source.CustomersServed;
        OrderCoins = source.OrderCoins;
        TipCoins = source.TipCoins;
        PenaltyCoins = source.PenaltyCoins;
        TodayCustomersServed = source.TodayCustomersServed;
        TodayOrderCoins = source.TodayOrderCoins;
        TodayTipCoins = source.TodayTipCoins;
        TodayPenaltyCoins = source.TodayPenaltyCoins;
        TicketExpense = source.TicketExpense;
        RentExpense = source.RentExpense;
        pendingExpenseWorkDay = source.pendingExpenseWorkDay;
        pendingSyncDays = source.pendingSyncDays;
        hasUnsentProgress = source.hasUnsentProgress;
        statsInitializationComplete = source.statsInitializationComplete;
    }

    private void LoadLocalState()
    {
        if (string.IsNullOrEmpty(localStateKey) ||
            !PlayerPrefs.HasKey(localStateKey))
            return;

        string json = PlayerPrefs.GetString(localStateKey, "");
        LocalCoinState state = JsonUtility.FromJson<LocalCoinState>(json);
        if (state == null)
            return;

        SavedCoins = state.savedCoins;
        WorkDays = state.workDays;
        CustomersServed = state.customersServed;
        OrderCoins = state.orderCoins;
        TipCoins = state.tipCoins;
        PenaltyCoins = state.penaltyCoins;
        TodayOrderCoins = state.todayOrderCoins;
        TodayTipCoins = state.todayTipCoins;
        TodayPenaltyCoins = state.todayPenaltyCoins;
        TodayCustomersServed = state.todayCustomersServed;
        TicketExpense = state.ticketExpense;
        RentExpense = state.rentExpense;
        pendingExpenseWorkDay = state.pendingExpenseWorkDay;
        pendingSyncDays = state.pendingSyncDays;
        hasUnsentProgress = state.hasUnsentProgress;
    }

    private void SaveLocalState()
    {
        if (string.IsNullOrEmpty(localStateKey))
            return;

        LocalCoinState state = new LocalCoinState
        {
            orderCoins = OrderCoins,
            tipCoins = TipCoins,
            penaltyCoins = PenaltyCoins,
            todayOrderCoins = TodayOrderCoins,
            todayTipCoins = TodayTipCoins,
            todayPenaltyCoins = TodayPenaltyCoins,
            todayCustomersServed = TodayCustomersServed,
            ticketExpense = TicketExpense,
            rentExpense = RentExpense,
            pendingExpenseWorkDay = pendingExpenseWorkDay,
            savedCoins = SavedCoins,
            workDays = WorkDays,
            customersServed = CustomersServed,
            pendingSyncDays = pendingSyncDays,
            hasUnsentProgress = hasUnsentProgress
        };
        PlayerPrefs.SetString(localStateKey, JsonUtility.ToJson(state));
        PlayerPrefs.Save();
    }

    // โหลดข้อมูลผู้เล่นจาก Backend
    private IEnumerator LoadStats(bool hasRefreshedSession)
    {
        string userId = activeUserId;
        string accessToken = PlayerPrefs.GetString("AccessToken", "");

        GameLogger.Info(
            "Economy",
            $"เริ่ม LoadStats | UserID={userId} | " +
            $"URL={BackendConfig.BaseUrl}/player/stats/{userId}"
        );

        if (string.IsNullOrEmpty(userId))
        {
            GameLogger.Error("Economy", "ไม่พบ UserID");
            statsInitializationComplete = true;
            yield break;
        }

        if (string.IsNullOrEmpty(accessToken))
        {
            GameLogger.Error("Economy", "ไม่พบ Access Token");
            statsInitializationComplete = true;
            yield break;
        }

        isLoading = true;

        using (UnityWebRequest request = UnityWebRequest.Get(
            $"{BackendConfig.BaseUrl}/player/stats/{userId}"))
        {
            request.timeout = 15;
            request.downloadHandler = new DownloadHandlerBuffer();
            request.SetRequestHeader("Authorization", "Bearer " + accessToken);

            yield return request.SendWebRequest();

            if (!string.Equals(userId, activeUserId, StringComparison.Ordinal))
                yield break;

            if (request.result != UnityWebRequest.Result.Success)
            {
                if (request.responseCode == 401 && !hasRefreshedSession)
                {
                    bool refreshFinished = false;
                    bool refreshSucceeded = false;
                    LoginManager.Instance.RefreshSession(success =>
                    {
                        refreshSucceeded = success;
                        refreshFinished = true;
                    });

                    while (!refreshFinished)
                        yield return null;

                    isLoading = false;
                    if (refreshSucceeded)
                    {
                        statsLoadRoutine = StartCoroutine(LoadStats(hasRefreshedSession: true));
                        yield break;
                    }
                }

                GameLogger.Error(
                    "Economy",
                    $"โหลดข้อมูลไม่สำเร็จ: HTTP {request.responseCode} " +
                    $"{request.downloadHandler.text}"
                );

                isLoading = false;
                statsInitializationComplete = true;
                yield break;
            }

            PlayerStatsResponse data =
                JsonUtility.FromJson<PlayerStatsResponse>(
                    request.downloadHandler.text
                );

            if (data == null)
            {
                GameLogger.Error(
                    "Economy",
                    "ไม่สามารถอ่านข้อมูล Stats ได้"
                );

                isLoading = false;
                statsInitializationComplete = true;
                yield break;
            }

            // If this device has unsubmitted completed days, its checkpoint
            // includes newer progress than the backend. Keep it until batch
            // sync succeeds. Otherwise refresh the persisted base from server.
            if (!hasUnsentProgress)
            {
                if (SavedCoins != data.coin || WorkDays != data.work_days)
                    GameLogger.Info(
                        "Economy",
                        $"อัปเดต PlayerPrefs จาก backend | local={SavedCoins}/{WorkDays} | " +
                        $"backend={data.coin}/{data.work_days}");

                SavedCoins = data.coin;
                WorkDays = data.work_days;
                CustomersServed = data.total_customers_served;
                SaveLocalState();
            }
            else
            {
                GameLogger.Info(
                    "Economy",
                    $"ใช้ข้อมูล PlayerPrefs ที่ยังไม่ sync | local={SavedCoins}/{WorkDays} | " +
                    $"backend={data.coin}/{data.work_days}");
            }

            UpdateNavbar();

            GameLogger.Info(
                "Economy",
                $"โหลดข้อมูลเข้าแล้ว | Coins={SavedCoins}, Days={WorkDays}"
            );

            GameLogger.Info(
                "Economy",
                $"GET Response: {request.downloadHandler.text}"
            );
        }

        isLoading = false;
        statsInitializationComplete = true;
    }

    // คำนวณรายได้เมื่อเสิร์ฟลูกค้าสำเร็จ
    public void EarnCoins(
        string recipeId,
        float waitTime,
        float maxWaitTime,
        bool isAngry)
    {
        CountryRecipeData recipe = GetActiveRecipes().Find(
            r => r != null && r.recipeId == recipeId
        );

        if (recipe == null)
        {
            GameLogger.Warn(
                "Order",
                $"ไม่พบ RecipeData: {recipeId}"
            );

            return;
        }

        int price = recipe.price;

        int tip = OrderRewardRules.CalculateTip(
            maxTip,
            waitTime,
            maxWaitTime,
            isAngry,
            (minInclusive, maxExclusive) =>
                UnityEngine.Random.Range(minInclusive, maxExclusive)
        );

        // รายได้สะสมตลอดกะ ไม่รีเซ็ตทุกวัน
        OrderCoins += price;
        TipCoins += tip;
        TodayOrderCoins += price;
        TodayTipCoins += tip;
        TodayCustomersServed++;
        SavedCoins += price + tip;

        hasUnsentProgress = true;
        SaveLocalState();

        UpdateNavbar();

        //if (earningPopup != null)
        //{
        //    earningPopup.Show(price, tip, penaltyForPopup);
        //}

        GameLogger.DebugLog(
            "Economy",
            $"Order={price}, Tip={tip}, " +
            $"TodayCustomers={TodayCustomersServed}, " +
            $"ShiftOrder={OrderCoins}, ShiftTips={TipCoins}, " +
            $"SavedCoins={SavedCoins}"
        );
    }

    // เพิ่มค่าปรับเมื่อลูกค้าไม่พอใจ
    public void ApplyAngryPenalty()
    {
        PenaltyCoins += angryPenalty;
        TodayPenaltyCoins += angryPenalty;
        SavedCoins = Mathf.Max(0, SavedCoins - angryPenalty);

        hasUnsentProgress = true;
        SaveLocalState();

        UpdateNavbar();

        GameLogger.Info(
            "Economy",
            $"เพิ่มค่าปรับ={angryPenalty} | PenaltyCoins={PenaltyCoins}"
        );
    }

    private List<CountryRecipeData> GetActiveRecipes()
    {
        CountryGameplayDefinition country = CountrySelection.CurrentDefinition;
        if (country != null && country.Recipes.Length > 0)
            return new List<CountryRecipeData>(country.Recipes);

        return recipes ?? new List<CountryRecipeData>();
    }

    // เริ่มบันทึกผลของวัน
    public void FinishWorkDay(Action<bool> onComplete)
    {
        if (isLoading || isSaving)
        {
            GameLogger.Warn(
                "Economy",
                "กำลังโหลดหรือบันทึกข้อมูลอยู่"
            );

            onComplete?.Invoke(false);
            return;
        }

        StartCoroutine(SaveWorkDay(onComplete, hasRefreshedSession: false));
    }

    private IEnumerator SaveWorkDay(
        Action<bool> onComplete,
        bool hasRefreshedSession)
    {
        isSaving = true;

        int nextWorkDays = WorkDays + 1;
        bool isShiftEnd =
            daysPerShift > 0 && nextWorkDays % daysPerShift == 0;

        if (isShiftEnd)
        {
            // Keep charges fixed if this work day needs to be retried.
            if (pendingExpenseWorkDay != nextWorkDays)
            {
                TicketExpense = UnityEngine.Random.Range(
                    minTicketExpense,
                    maxTicketExpense + 1
                );
                RentExpense = UnityEngine.Random.Range(
                    minRentExpense,
                    maxRentExpense + 1
                );
                SavedCoins = Mathf.Max(
                    0,
                    SavedCoins - TicketExpense - RentExpense);
                pendingExpenseWorkDay = nextWorkDays;
            }
        }
        else
        {
            TicketExpense = 0;
            RentExpense = 0;
            pendingExpenseWorkDay = -1;
        }

        // Persist the chosen rent/ticket amounts before committing the day,
        // so a local interruption cannot roll back the pending deduction.
        SaveLocalState();

        int completedDayCustomers = TodayCustomersServed;

        // End the day locally first. This is the authoritative live state;
        // backend sync is deliberately batched and cannot make a day repeat.
        WorkDays = nextWorkDays;
        CustomersServed += completedDayCustomers;
        pendingSyncDays++;
        hasUnsentProgress = true;

        ShowShiftSummary();

        OrderCoins = 0;
        TipCoins = 0;
        PenaltyCoins = 0;
        TicketExpense = 0;
        RentExpense = 0;
        pendingExpenseWorkDay = -1;
        TodayCustomersServed = 0;
        TodayOrderCoins = 0;
        TodayTipCoins = 0;
        TodayPenaltyCoins = 0;
        SaveLocalState();
        UpdateNavbar();

        GameLogger.Info(
            "Economy",
            $"จบวันในเครื่อง | วัน={WorkDays} | เหรียญ={SavedCoins} | " +
            $"ลูกค้า={CustomersServed} | รอ Sync={pendingSyncDays} วัน"
        );

        // Send one aggregate request every completed shift. If it
        // fails, keep the checkpoint and include it in the next batch.
        if (daysPerShift > 0 && WorkDays % daysPerShift == 0)
            statsSyncRoutine = StartCoroutine(SyncStats(hasRefreshedSession));

        isSaving = false;
        onComplete?.Invoke(true);
        yield break;
    }

    private IEnumerator SyncStats(bool hasRefreshedSession)
    {
        if (pendingSyncDays <= 0)
            yield break;

        string userId = activeUserId;
        if (string.IsNullOrEmpty(userId) ||
            string.IsNullOrEmpty(PlayerPrefs.GetString("AccessToken", "")))
        {
            GameLogger.Warn("Economy",
                "ยังไม่มี session สำหรับ Batch sync; คงยอดไว้ในเครื่อง");
            yield break;
        }

        FinishWorkDayRequest data = new FinishWorkDayRequest
        {
            user_id = userId,
            coin = SavedCoins,
            work_days = WorkDays,
            total_customers_served = CustomersServed
        };
        byte[] body = Encoding.UTF8.GetBytes(JsonUtility.ToJson(data));

        using (UnityWebRequest request = new UnityWebRequest(
            $"{BackendConfig.BaseUrl}/player/stats/day", "POST"))
        {
            request.uploadHandler = new UploadHandlerRaw(body);
            request.downloadHandler = new DownloadHandlerBuffer();
            request.SetRequestHeader("Authorization",
                "Bearer " + PlayerPrefs.GetString("AccessToken", ""));
            request.SetRequestHeader("Content-Type", "application/json");
            yield return request.SendWebRequest();

            if (!string.Equals(userId, activeUserId, StringComparison.Ordinal))
                yield break;

            if (request.result != UnityWebRequest.Result.Success)
            {
                if (request.responseCode == 401 && !hasRefreshedSession &&
                    LoginManager.Instance != null)
                {
                    bool finished = false;
                    bool succeeded = false;
                    LoginManager.Instance.RefreshSession(success =>
                    {
                        succeeded = success;
                        finished = true;
                    });
                    while (!finished) yield return null;
                    if (succeeded)
                    {
                        yield return SyncStats(true);
                        yield break;
                    }
                }

                GameLogger.Warn("Economy",
                    $"Batch sync ยังไม่สำเร็จ; เก็บยอดไว้ในเครื่อง: " +
                    $"HTTP {request.responseCode} {request.downloadHandler.text}");
                yield break;
            }

            FinishWorkDayResponse result =
                JsonUtility.FromJson<FinishWorkDayResponse>(request.downloadHandler.text);
            if (result == null)
            {
                GameLogger.Warn("Economy",
                    "อ่านผล Batch sync ไม่ได้; เก็บ checkpoint ไว้ในเครื่อง");
                yield break;
            }

            if (result.coin != data.coin || result.work_days != data.work_days ||
                result.total_customers_served != data.total_customers_served)
                GameLogger.Warn(
                    "Economy",
                    $"ค่าที่ backend ตอบกลับต่างจากที่ส่ง | sent={data.coin}/{data.work_days}/" +
                    $"{data.total_customers_served} | received={result.coin}/{result.work_days}/" +
                    $"{result.total_customers_served}");

            SavedCoins = result.coin;
            WorkDays = result.work_days;
            CustomersServed = result.total_customers_served;
            pendingSyncDays = 0;
            hasUnsentProgress = false;
            SaveLocalState();
            UpdateNavbar();
            GameLogger.Info("Economy", $"Batch sync สำเร็จ | วัน={WorkDays}");
        }
    }

    // แสดงสรุปกะเพียงครั้งเดียว
    private void ShowShiftSummary()
    {
        if (shiftEnd != null)
        {
            shiftEnd.ShowSummary();
        }
        else
        {
            GameLogger.Warn(
                "CoinManager",
                "ยังไม่ได้กำหนด ShiftEnd ใน Inspector"
            );
        }
    }

    // อัปเดต Navbar จากระบบอื่นได้
    public void RefreshNavbar()
    {
        UpdateNavbar();

        GameLogger.Info(
            "Economy",
            $"RefreshNavbar | Coins={SavedCoins} | " +
            $"Days={WorkDays} | " +
            $"Customers={CustomersServed + TodayCustomersServed}"
        );
    }

    private void UpdateNavbar()
    {
        if (totalCoinsText != null)
        {
            totalCoinsText.text = FormatNavbarCoins(SavedCoins);
        }

        // Order และ Tips แสดงยอดสะสมตลอดกะ
        if (orderCoinsText != null)
        {
            orderCoinsText.text = "Order " + FormatNavbarCoins(OrderCoins);
        }

        if (tipCoinsText != null)
        {
            tipCoinsText.text = "Tips " + FormatNavbarCoins(TipCoins);
        }

        if (totalcustomerservedText != null)
        {
            int totalServed =
                CustomersServed + TodayCustomersServed;

            totalcustomerservedText.text =
                "Served " + totalServed;
        }

        if (daysText != null)
        {
            daysText.text = WorkDays.ToString();
        }
    }

    private static string FormatNavbarCoins(int coins)
    {
        if (coins < 10000)
        {
            return coins.ToString();
        }

        return (coins / 1000f).ToString("0.#") + "k";
    }

    [Serializable]
    private class LocalCoinState
    {
        public int savedCoins;
        public int workDays;
        public int customersServed;
        public int pendingSyncDays;
        public int orderCoins;
        public int tipCoins;
        public int penaltyCoins;
        public int todayOrderCoins;
        public int todayTipCoins;
        public int todayPenaltyCoins;
        public int todayCustomersServed;
        public int ticketExpense;
        public int rentExpense;
        public int pendingExpenseWorkDay;
        public bool hasUnsentProgress;
    }

    [Serializable]
    private class PlayerStatsResponse
    {
        public string message;
        public string user_id;
        public int coin;
        public int work_days;
        public int work_streak;
        public int total_customers_served;
    }

    [Serializable]
    private class FinishWorkDayRequest
    {
        public string user_id;
        public int coin;
        public int work_days;
        public int total_customers_served;
    }

    [Serializable]
    private class FinishWorkDayResponse
    {
        public string message;
        public string user_id;
        public int coin;
        public int work_days;
        public int total_customers_served;
    }
}


