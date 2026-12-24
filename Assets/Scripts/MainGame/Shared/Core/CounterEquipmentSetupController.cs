using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

/// <summary>Connects manually placed equipment cards to their assigned popups.</summary>
public sealed class CounterEquipmentSetupController : MonoBehaviour
{
    [SerializeField] private Transform equipmentPanel;
    [SerializeField, Min(0f)] private float equipmentStartPadding = 120f;
    [SerializeField, Min(0f)] private float equipmentEndPadding = 120f;
    [SerializeField] private Button startShiftButton;

    private CountryGameplayDefinition country;
    private ObjCardComponent[] cards = System.Array.Empty<ObjCardComponent>();
    private GameObject popupContainer;
    private GameObject activePopup;

    private void Awake()
    {
        FindSceneReferences();
        BindCards();
        // This scene is always the equipment preparation screen, including after returning
        // from gameplay. Reset the flow here so shop actions are not left locked as InShift.
        GameFlowStateStore.EnterPreparing();

        country = CountrySelection.CurrentDefinition;
        if (country == null)
        {
            Debug.LogError("[CounterEquipmentSetup] Country definition is missing.");
            return;
        }

        CounterEquipmentStateStore.EnsureInitialized(country);
        CounterEquipmentStateStore.ApplyInstalledEquipmentToCurrentScene(country);
        RefreshCardOwnership();
        if (startShiftButton != null)
            startShiftButton.onClick.AddListener(StartShift);
        RefreshStartShiftButton();
    }

    private void Update()
    {
        if (activePopup != null && Keyboard.current != null &&
            Keyboard.current.escapeKey.wasPressedThisFrame)
            ClosePopup();
    }

    private void Start() => FitScrollContent();

    private void FindSceneReferences()
    {
        if (equipmentPanel == null)
            equipmentPanel = FindInScene("EquipmentPanel")?.transform;
        if (startShiftButton == null)
            startShiftButton = FindInScene("Start shift button")?.GetComponent<Button>();
        popupContainer = FindInScene("Card Detail Popup");
    }

    private GameObject FindInScene(string targetName)
    {
        foreach (Transform child in transform.root.GetComponentsInChildren<Transform>(true))
            if (child.name == targetName) return child.gameObject;
        return null;
    }

    private void BindCards()
    {
        cards = equipmentPanel != null
            ? equipmentPanel.GetComponentsInChildren<ObjCardComponent>(true)
            : System.Array.Empty<ObjCardComponent>();
        foreach (ObjCardComponent card in cards)
            card.Bind(this);
    }

    public void OpenPopup(GameObject popup)
    {
        if (popup == null)
        {
            Debug.LogWarning("[CounterEquipmentSetup] Assign a popup to this equipment card.");
            return;
        }

        EquipmentPurchasePopup purchasePopup = popup.GetComponent<EquipmentPurchasePopup>();
        if (purchasePopup != null && IsPurchased(purchasePopup.Equipment))
            return;

        if (activePopup != null) activePopup.SetActive(false);
        foreach (ObjCardComponent card in cards)
            if (card != null && card.DetailPopup != null)
                card.DetailPopup.SetActive(false);

        if (popupContainer != null) popupContainer.SetActive(true);
        activePopup = popup;
        activePopup.SetActive(true);
        purchasePopup = activePopup.GetComponent<EquipmentPurchasePopup>();
        if (purchasePopup != null) purchasePopup.Bind(this);
    }

    public void ClosePopupIfOutside(Vector2 screenPosition)
    {
        if (activePopup == null || !(activePopup.transform is RectTransform popupRect)) return;
        if (RectTransformUtility.RectangleContainsScreenPoint(popupRect, screenPosition)) return;
        ClosePopup();
    }

    private void ClosePopup()
    {
        if (activePopup != null) activePopup.SetActive(false);
        if (popupContainer != null) popupContainer.SetActive(false);
        activePopup = null;
    }

    public bool CanPurchase(CounterEquipmentDefinition equipment) =>
        country != null && CounterEquipmentStateStore.CanPurchase(country, equipment);

    public string[] GetMissingPurchaseRequirements(CounterEquipmentDefinition equipment) =>
        country != null
            ? CounterEquipmentStateStore.GetMissingPurchaseRequirements(country, equipment)
            : System.Array.Empty<string>();

    public bool IsPurchased(CounterEquipmentDefinition equipment) =>
        country != null && equipment != null &&
        CounterEquipmentStateStore.IsPurchased(country, equipment.EquipmentId);

    public bool IsInstalled(CounterEquipmentDefinition equipment) =>
        country != null && equipment != null &&
        CounterEquipmentStateStore.IsInstalled(country, equipment.EquipmentId);

    private void RefreshCardOwnership()
    {
        foreach (ObjCardComponent card in cards)
        {
            if (card == null) continue;

            card.RefreshOwnedState();
            EquipmentPurchasePopup purchasePopup = card.DetailPopup != null
                ? card.DetailPopup.GetComponent<EquipmentPurchasePopup>()
                : null;
            // Bind every popup here, including inactive ones. Bind resolves each
            // button's own Image and applies the same affordability color on load.
            if (purchasePopup != null) purchasePopup.Bind(this);
        }
    }

    public bool TryPurchase(CounterEquipmentDefinition equipment)
    {
        if (country == null || !CounterEquipmentStateStore.TryPurchase(country, equipment))
            return false;

        RefreshCardOwnership();
        ClosePopup();
        return true;
    }

    public bool TryInstall(CounterEquipmentDefinition equipment)
    {
        if (country == null || !CounterEquipmentStateStore.TryInstall(country, equipment))
            return false;

        CounterEquipmentStateStore.ApplyInstalledEquipmentToCurrentScene(country);
        RefreshCardOwnership();
        RefreshStartShiftButton();
        return true;
    }

    public bool TryUninstall(CounterEquipmentDefinition equipment)
    {
        if (country == null || !CounterEquipmentStateStore.TryUninstall(country, equipment))
            return false;

        CounterEquipmentStateStore.ApplyInstalledEquipmentToCurrentScene(country);
        RefreshCardOwnership();
        RefreshStartShiftButton();
        return true;
    }

    private void FitScrollContent()
    {
        if (equipmentPanel == null) return;
        ScrollRect scroll = equipmentPanel.GetComponent<ScrollRect>();
        if (scroll == null || scroll.viewport == null || scroll.content == null) return;

        Canvas.ForceUpdateCanvases();
        RectTransform viewport = scroll.viewport;
        RectTransform content = scroll.content;
        float left = float.PositiveInfinity;
        float right = float.NegativeInfinity;
        Vector3[] corners = new Vector3[4];
        foreach (ObjCardComponent card in cards)
        {
            if (card == null || !(card.transform is RectTransform rect)) continue;
            rect.GetWorldCorners(corners);
            foreach (Vector3 corner in corners)
            {
                float x = viewport.InverseTransformPoint(corner).x;
                left = Mathf.Min(left, x);
                right = Mathf.Max(right, x);
            }
        }

        if (float.IsInfinity(left) || float.IsInfinity(right)) return;

        Vector3[] positions = new Vector3[content.childCount];
        for (int i = 0; i < positions.Length; i++) positions[i] = content.GetChild(i).position;
        content.anchorMin = new Vector2(0f, 0f);
        content.anchorMax = new Vector2(0f, 1f);
        content.pivot = new Vector2(0f, 0.5f);
        content.sizeDelta = new Vector2(
            Mathf.Max(viewport.rect.width, right - left + equipmentStartPadding + equipmentEndPadding), 0f);
        content.anchoredPosition = Vector2.zero;
        Vector3 offset = viewport.TransformVector(
            new Vector3(viewport.rect.xMin + equipmentStartPadding - left, 0f, 0f));
        for (int i = 0; i < positions.Length; i++)
            content.GetChild(i).position = positions[i] + offset;
        scroll.movementType = ScrollRect.MovementType.Clamped;
        scroll.horizontalNormalizedPosition = 0f;
    }

    private void RefreshStartShiftButton()
    {
        if (startShiftButton == null || country == null) return;
        int currentDay = (CoinManager.Instance != null ? CoinManager.Instance.WorkDays : 0) + 1;
        bool hasAvailableMenu = MenuAvailabilityService.GetAvailableRecipeIds(
            country,
            currentDay,
            CounterEquipmentStateStore.GetInstalledEquipmentIds(country)
        ).Length > 0;
        startShiftButton.interactable =
            hasAvailableMenu && GameFlowStateStore.Current == GameFlowState.Preparing;
    }

    private void StartShift()
    {
        if (country == null || startShiftButton == null || !startShiftButton.interactable) return;
        CounterEquipmentStateStore.MarkInitialSetupComplete(country);
        CounterEquipmentStateStore.ApplyInstalledEquipmentToCurrentScene(country);
        MapGameLoading.Load(country.GameplaySceneName);
    }
}
