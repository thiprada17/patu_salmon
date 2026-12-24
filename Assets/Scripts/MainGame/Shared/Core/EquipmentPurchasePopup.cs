using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Enables the Buy button when the configured item's purchase rules pass.</summary>
public sealed class EquipmentPurchasePopup : MonoBehaviour
{
    [SerializeField] private CounterEquipmentDefinition equipment;
    [SerializeField] private Button buyButton;

    private CounterEquipmentSetupController controller;
    private TMP_Text requirementText;
    private Graphic buttonImage;

    public CounterEquipmentDefinition Equipment => equipment;

    public void Bind(CounterEquipmentSetupController owner)
    {
        controller = owner;
        if (requirementText == null)
        {
            foreach (TMP_Text label in GetComponentsInChildren<TMP_Text>(true))
            {
                if (label.name == "detailText (1)")
                {
                    requirementText = label;
                    break;
                }
            }
        }
        if (buyButton != null)
        {
            buttonImage = buyButton.GetComponent<Image>();
            if (buttonImage == null)
                buttonImage = buyButton.targetGraphic;
            buyButton.transition = Selectable.Transition.None;
            buyButton.onClick.RemoveListener(Buy);
            buyButton.onClick.AddListener(Buy);
        }
        RefreshButtonState();
    }

    public void RefreshButtonState()
    {
        if (buyButton == null) return;
        string[] missingRequirements = controller != null && equipment != null
            ? controller.GetMissingPurchaseRequirements(equipment)
            : System.Array.Empty<string>();
        if (requirementText != null)
            requirementText.text = missingRequirements.Length > 0
                ? "need " + FormatRequirementName(missingRequirements[0])
                : string.Empty;

        bool canBuy = controller != null && equipment != null &&
                      controller.CanPurchase(equipment);
        if (buyButton.interactable != canBuy)
            buyButton.interactable = canBuy;
        if (buttonImage != null)
            buttonImage.color = canBuy ? Color.white : new Color32(0, 0, 0, 100);
    }

    private static string FormatRequirementName(string equipmentId)
    {
        if (equipmentId == "cup_dispenser") return "cup";
        return equipmentId != null ? equipmentId.Replace('_', ' ') : string.Empty;
    }

    private void Buy()
    {
        if (controller != null && equipment != null && controller.TryPurchase(equipment))
            RefreshButtonState();
    }
}
