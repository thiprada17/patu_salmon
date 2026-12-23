using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>A manually placed equipment card. Assign its data and UI fields in the Inspector.</summary>
public sealed class ObjCardComponent : MonoBehaviour, IPointerClickHandler
{
    [SerializeField] private CounterEquipmentDefinition equipment;
    [SerializeField] private Image equipmentImage;

    private CounterEquipmentSetupController controller;

    public void Bind(CounterEquipmentSetupController owner)
    {
        controller = owner;
        Refresh();
    }

    public void Refresh()
    {
        if (equipment == null) return;
        if (equipmentImage != null) equipmentImage.sprite = equipment.Icon;
    }

    public void OnPointerClick(PointerEventData eventData)
    {
        if (eventData.button == PointerEventData.InputButton.Left && controller != null && equipment != null)
            controller.OpenDetails(equipment);
    }
}
