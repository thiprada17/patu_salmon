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
    [Header("Shop")]
    [SerializeField, Min(0)] private int price;
    [SerializeField] private string sceneObjectName;
    [SerializeField] private string positionMarkerObjectName;
    [Tooltip("Scene objects included with this equipment and shown only while it is installed.")]
    [SerializeField] private string[] includedSceneObjectNames = Array.Empty<string>();
    [Tooltip("The player must already own every listed equipment item before this one can be purchased.")]
    [SerializeField] private string[] requiredEquipmentIds = Array.Empty<string>();
    [SerializeField] private EquipmentCapability[] capabilities = Array.Empty<EquipmentCapability>();

    public string EquipmentId => equipmentId;
    public int Price => price;
    public string SceneObjectName => sceneObjectName;
    public string PositionMarkerObjectName => positionMarkerObjectName;
    public string[] IncludedSceneObjectNames => includedSceneObjectNames ?? Array.Empty<string>();
    public string[] RequiredEquipmentIds => requiredEquipmentIds ?? Array.Empty<string>();
    public EquipmentCapability[] Capabilities => capabilities ?? Array.Empty<EquipmentCapability>();
}
