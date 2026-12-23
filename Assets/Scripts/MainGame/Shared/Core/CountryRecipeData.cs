using UnityEngine;
using System;

public abstract class CountryRecipeData : ScriptableObject
{
    [Header("Country Recipe")]
    public string recipeId;

    [Header("Price")]
    [Min(0)] public int price = 50;

    [Header("Finished Cup")]
    public Sprite finishedCupSprite;

    [Header("Required Counter Equipment")]
    public string[] requiredEquipmentIds;

    [Header("Required Equipment Capabilities")]
    [SerializeField] private EquipmentCapability[] requiredCapabilities = Array.Empty<EquipmentCapability>();

    public EquipmentCapability[] RequiredCapabilities =>
        requiredCapabilities ?? Array.Empty<EquipmentCapability>();
}
