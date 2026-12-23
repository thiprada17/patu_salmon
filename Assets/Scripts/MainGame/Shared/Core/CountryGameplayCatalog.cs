using System;
using UnityEngine;

[CreateAssetMenu(
    fileName = "CountryGameplayCatalog",
    menuName = "Game/Country Gameplay Catalog"
)]
public sealed class CountryGameplayCatalog : ScriptableObject
{
    [SerializeField] private CountryGameplayDefinition[] definitions =
        Array.Empty<CountryGameplayDefinition>();

    public CountryGameplayDefinition[] Definitions =>
        definitions ?? Array.Empty<CountryGameplayDefinition>();
}
