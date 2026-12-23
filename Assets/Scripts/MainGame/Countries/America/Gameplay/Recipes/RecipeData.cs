
using UnityEngine;

[CreateAssetMenu(
    fileName = "Recipe",
    menuName = "Coffee Game/Recipe"
)]
public class RecipeData : CountryRecipeData
{
    public RecipeType recipeType;

    [Header("Ingredients Count")]
    public int coffee;
    public int milk;
    public int water;
    public int cocoa;

    [Header("Required Ingredient Order")]
    public IngredientType[] ingredientOrder = new IngredientType[4];
}
