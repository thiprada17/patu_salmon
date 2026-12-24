using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;

/// <summary>A manually placed equipment card. Assign its data and UI fields in the Inspector.</summary>
public sealed class ObjCardComponent : MonoBehaviour, IPointerClickHandler
{
    [SerializeField] private GameObject detailPopup;
    [SerializeField] private TMP_Text priceText;

    private CounterEquipmentSetupController controller;

    public void Bind(CounterEquipmentSetupController owner)
    {
        controller = owner;
        if (priceText == null)
        {
            foreach (TMP_Text label in GetComponentsInChildren<TMP_Text>(true))
            {
                if (!string.Equals(label.name, "priceText", System.StringComparison.OrdinalIgnoreCase))
                    continue;
                priceText = label;
                break;
            }
        }
    }

    public GameObject DetailPopup => detailPopup;

    public void RefreshOwnedState()
    {
        if (priceText == null || detailPopup == null || controller == null) return;
        EquipmentPurchasePopup purchasePopup = detailPopup.GetComponent<EquipmentPurchasePopup>();
        if (purchasePopup == null || purchasePopup.Equipment == null) return;

        if (controller.IsInstalled(purchasePopup.Equipment))
            priceText.text = "Installed";
        else if (controller.IsPurchased(purchasePopup.Equipment))
            priceText.text = "Install";
    }

    public void OnPointerClick(PointerEventData eventData)
    {
        if (eventData.button != PointerEventData.InputButton.Left || controller == null) return;

        EquipmentPurchasePopup purchasePopup = detailPopup != null
            ? detailPopup.GetComponent<EquipmentPurchasePopup>()
            : null;
        CounterEquipmentDefinition equipment = purchasePopup != null
            ? purchasePopup.Equipment
            : null;
        if (equipment != null && controller.IsPurchased(equipment))
        {
            if (controller.IsInstalled(equipment))
                controller.TryUninstall(equipment);
            else
                controller.TryInstall(equipment);
            return;
        }

        controller.OpenPopup(detailPopup);
    }
}
