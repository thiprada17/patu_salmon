using UnityEngine;

public class CustomerOrder : MonoBehaviour
{
    [Header("Order")]
    [SerializeField] private string order;

    [Header("Bubble")]
    [SerializeField] private CustomerOrderBubble orderBubble;

    public string Order => order;

    private bool orderAlreadyServed;
    private CustomerMovement movement;

    private void Awake()
    {
        if (orderBubble == null)
        {
            orderBubble =
                GetComponentInChildren<CustomerOrderBubble>(true);
        }

        if (orderBubble != null)
        {
            orderBubble.HideDialogue();
        }
        else
        {
            Debug.LogError(
                name + " cannot find CustomerOrderBubble!"
            );
        }

        movement = GetComponent<CustomerMovement>();

        if (movement == null)
        {
            Debug.LogError(
                name + " cannot find CustomerMovement!"
            );
        }
    }

    public void GenerateOrder()
    {
        ShiftSnapshot snapshot = GameFlowStateStore.ActiveShift;
        CountryGameplayDefinition country = snapshot != null
            ? snapshot.Country
            : CountrySelection.CurrentDefinition;
        if (country == null)
        {
            order = string.Empty;
            GameLogger.Error(
                "CustomerOrder",
                $"No gameplay definition is registered for {CountrySelection.SelectedCountry}."
            );
            return;
        }

        int completedDays = CoinManager.Instance != null ? CoinManager.Instance.WorkDays : 0;
        string[] availableOrders = snapshot != null && snapshot.Country == country
            ? snapshot.GetAvailableRecipeIds()
            : MenuAvailabilityService.GetAvailableRecipeIds(
                country,
                completedDays + 1,
                CounterEquipmentStateStore.GetInstalledEquipmentIds(country)
            );
        if (availableOrders.Length == 0)
        {
            order = string.Empty;
            int requestedDay = snapshot != null ? snapshot.DayNumber : completedDays + 1;
            GameLogger.Error(
                "CustomerOrder",
                $"Country {country.Id} has no available orders for day {requestedDay}."
            );
            return;
        }

        order = availableOrders[Random.Range(0, availableOrders.Length)];
        orderAlreadyServed = false;

        ShowOrder(country);

        Debug.Log(name + " ordered " + order);
    }

    private void ShowOrder(CountryGameplayDefinition country)
    {
        CountryRecipeData recipe = country.FindRecipe(order);
        Sprite orderSprite = recipe != null ? recipe.finishedCupSprite : null;

        if (orderBubble != null)
        {
            orderBubble.ShowOrder(orderSprite);
        }

        if (orderSprite == null)
        {
            Debug.LogWarning(
                name + " cannot find the finished cup sprite for " + order
            );
        }
    }

    public void ReceiveCup(ServingCup cup)
    {
        if (cup == null || orderAlreadyServed)
            return;

        Cup cupComponent = cup.GetComponent<Cup>();

        if (cupComponent == null)
        {
            GameLogger.Warn(
                "ReceiveCup",
                name + " received object without Cup component!"
            );
            return;
        }

        if (!cupComponent.IsFinished())
        {
            GameLogger.Info(
                "ReceiveCup",
                name + " cannot receive an unfinished cup!"
            );
            return;
        }

        GameLogger.Info(
            "ReceiveCup",
            name + " received " + cup.RecipeId +
            " | Expected = " + order
        );

        if (string.Equals(cup.RecipeId, order, System.StringComparison.Ordinal))
        {
            CorrectOrder(cup);
        }
        else
        {
            WrongOrder(cup);

            DraggableItem draggable =
                cup.GetComponent<DraggableItem>();

            if (draggable != null)
            {
                draggable.RejectDrop();
            }
        }
    }

    private void ServeCorrectOrder(ServingCup cup)
    {
        CorrectOrder(cup);
    }

    private void ServeWrongOrder(ServingCup cup)
    {
        WrongOrder(cup);
    }

    public void HideDialogue()
    {
        if (orderBubble != null)
        {
            orderBubble.HideDialogue();
        }
    }

    private void CorrectOrder(ServingCup cup)
    {
        if (orderAlreadyServed)
            return;

        if (movement == null)
        {
            Debug.LogError(
                name + " cannot complete order: CustomerMovement is missing!"
            );
            return;
        }

        orderAlreadyServed = true;
        HideDialogue();

        if (CoinManager.Instance != null)
        {
            CoinManager.Instance.EarnCoins(
                order,
                movement.GetWaitTimer(),
                movement.GetMaxWaitTime(),
                movement.IsAngryState()
            );
        }

        TutorialSession.RegisterTutorialCustomerServed();

        bool isFinalTutorialCustomer =
            TutorialSession.IsFinalTutorialCustomer;

        if (cup != null)
        {
            Destroy(cup.gameObject);
        }

        if (isFinalTutorialCustomer)
        {
            movement.LeaveHappy(true);
            return;
        }

        movement.LeaveHappy();
    }

    private void WrongOrder(ServingCup cup)
    {
        if (cup == null)
            return;

        Debug.Log(
            name +
            " received WRONG order! Expected = " +
            order +
            " | Received = " +
            cup.RecipeId
        );
    }

    public void ShowTimeBar()
    {
        if (orderBubble != null)
        {
            orderBubble.ShowTimeBar();
        }
    }

    public void UpdateTimeBar(
        float currentTime,
        float maxTime)
    {
        if (orderBubble != null)
        {
            orderBubble.UpdateTimeBar(
                currentTime,
                maxTime
            );
        }
    }

    public void SetTimeBarAngry()
    {
        if (orderBubble != null)
        {
            orderBubble.SetTimeBarAngry();
        }
    }

    public void HideTimeBar()
    {
        if (orderBubble != null)
        {
            orderBubble.HideTimeBar();
        }
    }
}
