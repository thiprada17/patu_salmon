using System;
using UnityEngine;

public enum EquipmentCapability
{
    CupService = 0,
    PrepareWater = 1,
    GrindCoffee = 2,
    BrewEspresso = 3,
    AddMilk = 4,
    AddCocoa = 5
}

[CreateAssetMenu(fileName = "CounterEquipment", menuName = "Game/Counter Equipment")]
public sealed class CounterEquipmentDefinition : ScriptableObject
{
    [SerializeField] private string equipmentId;
    [SerializeField] private string displayName;
    [SerializeField, TextArea(2, 5)] private string detailText;
    [SerializeField, Min(0)] private int price;
    [SerializeField] private Sprite icon;
    [SerializeField] private string sceneObjectName;
    [SerializeField] private string positionMarkerObjectName;
    [SerializeField] private string[] requiredEquipmentIds = Array.Empty<string>();
    [SerializeField] private EquipmentCapability[] capabilities = Array.Empty<EquipmentCapability>();

    public string EquipmentId => equipmentId;
    public string DisplayName => string.IsNullOrWhiteSpace(displayName) ? equipmentId : displayName;
    public string DetailText => detailText ?? string.Empty;
    public int Price => price;
    public Sprite Icon => icon;
    public string SceneObjectName => sceneObjectName;
    public string PositionMarkerObjectName => positionMarkerObjectName;
    public string[] RequiredEquipmentIds => requiredEquipmentIds ?? Array.Empty<string>();
    public EquipmentCapability[] Capabilities => capabilities ?? Array.Empty<EquipmentCapability>();
}
