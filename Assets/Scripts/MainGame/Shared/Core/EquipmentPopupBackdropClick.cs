using UnityEngine;
using UnityEngine.EventSystems;

/// <summary>Closes the equipment popup when its dimmed backdrop is clicked.</summary>
public sealed class EquipmentPopupBackdropClick : MonoBehaviour, IPointerClickHandler
{
    private CounterEquipmentSetupController controller;

    private void Awake()
    {
        controller = GetComponentInParent<CounterEquipmentSetupController>(true);
    }

    public void OnPointerClick(PointerEventData eventData)
    {
        if (eventData.button == PointerEventData.InputButton.Left)
            controller?.ClosePopupIfOutside(eventData.position);
    }
}
