using UnityEngine;

[DefaultExecutionOrder(-10000)]
public sealed class CountryCatalogBootstrap : MonoBehaviour
{
    [SerializeField] private CountryGameplayCatalog catalog;

    private void Awake()
    {
        CountrySelection.RegisterCatalog(catalog);
    }
}
