using UnityEngine;

public class ServingCup : MonoBehaviour
{
    [Header("Recipe")]
    [SerializeField]
    private string recipeId;

    public string RecipeId => recipeId;

    public void SetRecipe(string recipe)
    {
        recipeId = recipe;

        Debug.Log(
            gameObject.name +
            " ServingCup recipe updated to: " +
            recipeId
        );
    }
}
