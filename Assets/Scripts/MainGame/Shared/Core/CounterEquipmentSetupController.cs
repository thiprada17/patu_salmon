using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

/// <summary>Builds the counter equipment shop from the selected country data.</summary>
public sealed class CounterEquipmentSetupController : MonoBehaviour
{
    [SerializeField] private Transform equipmentPanel;
    [SerializeField, Min(0f)] private float equipmentStartPadding = 120f;
    [SerializeField, Min(0f)] private float equipmentEndPadding = 120f;
    [SerializeField] private GameObject detailPopup;
    [SerializeField] private Button startShiftButton;
    [SerializeField] private Color disabledButtonColor = new Color(0.65f, 0.65f, 0.65f, 1f);

    private CountryGameplayDefinition country;
    private CounterEquipmentDefinition selectedEquipment;
    private Button popupActionButton;
    private TMP_Text popupActionText;
    private TMP_Text popupDetailText;
    private ObjCardComponent[] cards = System.Array.Empty<ObjCardComponent>();

    private void Awake()
    {
        FindSceneReferences();
        BindCards();
        if (GameFlowStateStore.Current != GameFlowState.InShift)
            GameFlowStateStore.EnterPreparing();
        country = CountrySelection.CurrentDefinition;
        if (country == null)
        {
            Debug.LogError("[CounterEquipmentSetup] Country definition is missing.");
            return;
        }

        CounterEquipmentStateStore.EnsureInitialized(country);
        PreparePopup();

        if (startShiftButton != null)
            startShiftButton.onClick.AddListener(StartShift);
        RefreshStartShiftButton();
    }

    private void Update()
    {
        if (detailPopup != null && detailPopup.activeSelf &&
            Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
            detailPopup.SetActive(false);

        if (selectedEquipment != null)
            RefreshPopup();
    }

    private void Start()
    {
        FitScrollContent();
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

        // Preserve the positions of the manually placed objects while resizing content.
        Vector3[] positions = new Vector3[content.childCount];
        for (int i = 0; i < positions.Length; i++) positions[i] = content.GetChild(i).position;
        content.anchorMin = new Vector2(0f, 0f);
        content.anchorMax = new Vector2(0f, 1f);
        content.pivot = new Vector2(0f, 0.5f);
        content.sizeDelta = new Vector2(Mathf.Max(viewport.rect.width, right - left + equipmentStartPadding + equipmentEndPadding), 0f);
        content.anchoredPosition = Vector2.zero;
        Vector3 offset = viewport.TransformVector(new Vector3(viewport.rect.xMin + equipmentStartPadding - left, 0f, 0f));
        for (int i = 0; i < positions.Length; i++)
            content.GetChild(i).position = positions[i] + offset;
        scroll.movementType = ScrollRect.MovementType.Clamped;
        scroll.horizontalNormalizedPosition = 0f;
    }

    private void FindSceneReferences()
    {
        if (detailPopup == null)
            detailPopup = FindInPanelHierarchy("Card Detail Popup") ??
                          CounterEquipmentStateStore.FindSceneObject("Card Detail Popup");
        if (equipmentPanel == null)
            equipmentPanel = FindInPanelHierarchy("EquipmentPanel")?.transform;
        if (startShiftButton == null)
        {
            GameObject start = FindInPanelHierarchy("Start shift button") ??
                               CounterEquipmentStateStore.FindSceneObject("Start shift button");
            if (start != null) startShiftButton = start.GetComponent<Button>();
        }
    }

    private GameObject FindInPanelHierarchy(string targetName)
    {
        Transform[] children = transform.root.GetComponentsInChildren<Transform>(true);
        foreach (Transform child in children)
            if (child.name == targetName)
                return child.gameObject;
        return null;
    }


    private void PreparePopup()
    {
        if (detailPopup == null) return;
        detailPopup.SetActive(false);

        foreach (TMP_Text text in detailPopup.GetComponentsInChildren<TMP_Text>(true))
        {
            if (text.name == "detailText") popupDetailText = text;
        }

        Button[] buttons = detailPopup.GetComponentsInChildren<Button>(true);
        if (buttons.Length > 0)
        {
            popupActionButton = buttons[0];
            popupActionText = popupActionButton.GetComponentInChildren<TMP_Text>(true);
            popupActionButton.onClick.RemoveAllListeners();
            popupActionButton.onClick.AddListener(HandlePopupAction);
        }

    }

    private void BindCards()
    {
        cards = equipmentPanel != null
            ? equipmentPanel.GetComponentsInChildren<ObjCardComponent>(true)
            : System.Array.Empty<ObjCardComponent>();
        foreach (ObjCardComponent card in cards)
            card.Bind(this);
    }

    private void RefreshCards()
    {
        foreach (ObjCardComponent card in cards)
            if (card != null) card.Refresh();
    }
    public void OpenDetails(CounterEquipmentDefinition equipment)
    {
        if (equipment == null || detailPopup == null) return;
        selectedEquipment = equipment;
        detailPopup.SetActive(true);

        foreach (TMP_Text text in detailPopup.GetComponentsInChildren<TMP_Text>(true))
        {
            if (text.name == "nameText") text.text = equipment.DisplayName;
            else if (text.name == "priceText") text.text = equipment.Price + "$";
        }
        foreach (Image image in detailPopup.GetComponentsInChildren<Image>(true))
            if (image.name == "Image (1)" && equipment.Icon != null) image.sprite = equipment.Icon;
        RefreshPopup();
    }

    private void RefreshPopup()
    {
        if (selectedEquipment == null || popupActionButton == null) return;
        bool owned = CounterEquipmentStateStore.IsOwned(country, selectedEquipment.EquipmentId);
        bool installed = CounterEquipmentStateStore.IsInstalled(country, selectedEquipment.EquipmentId);
        string[] missingOwned = CounterEquipmentStateStore.GetMissingOwnedRequirements(country, selectedEquipment);
        string[] missingInstalled = CounterEquipmentStateStore.GetMissingInstalledRequirements(country, selectedEquipment);
        bool canAction = owned
            ? CounterEquipmentStateStore.CanInstall(country, selectedEquipment)
            : CounterEquipmentStateStore.CanPurchase(country, selectedEquipment);

        if (popupDetailText != null)
        {
            StringBuilder details = new StringBuilder(selectedEquipment.DetailText);
            string[] missing = owned ? missingInstalled : missingOwned;
            foreach (string id in missing)
                details.Append("\n<color=#D94A4A>Need ").Append(GetEquipmentName(id)).Append("</color>");
            if (owned && missingInstalled.Length > 0)
                details.Append("\n<color=#D94A4A>Install required equipment first</color>");
            popupDetailText.text = details.ToString();
        }

        if (popupActionText != null)
            popupActionText.text = installed ? "Installed" : owned ? "Install" : "Buy";
        popupActionButton.interactable = !installed && canAction;
        ColorBlock colors = popupActionButton.colors;
        colors.disabledColor = disabledButtonColor;
        popupActionButton.colors = colors;
    }

    private string GetEquipmentName(string id)
    {
        foreach (CounterEquipmentDefinition item in country.CounterEquipment)
            if (item != null && item.EquipmentId == id) return item.DisplayName;
        return id;
    }

    private void HandlePopupAction()
    {
        if (selectedEquipment == null) return;
        bool success = CounterEquipmentStateStore.IsOwned(country, selectedEquipment.EquipmentId)
            ? CounterEquipmentStateStore.TryInstall(country, selectedEquipment)
            : CounterEquipmentStateStore.TryPurchase(country, selectedEquipment);
        if (success)
        {
            CounterEquipmentStateStore.ApplyInstalledEquipmentToCurrentScene(country);
            RefreshCards();
            RefreshStartShiftButton();
        }
        RefreshPopup();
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
