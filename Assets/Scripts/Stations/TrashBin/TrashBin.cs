using UnityEngine;

public class TrashBin : MonoBehaviour, IInteractable
{
    [Header("References")]
    [SerializeField] private PlayerHoldSystem playerHoldSystem;

    public void Interact()
    {
        if (playerHoldSystem != null)
        {
            if (playerHoldSystem.IsHoldingItem)
            {
                HoldableItem item = playerHoldSystem.GetHeldItem().GetComponentInChildren<HoldableItem>();

                if (item != null)
                {
                    GameAnalytics.DishTrashed(item.itemType);
                }

                playerHoldSystem.ClearHeldItem();
                SoundManager.Instance?.PlaySound(SoundType.TrashThrow);
            }
            else
            {
                Debug.Log("No item in hand");
            }
        }
    }

    public bool CanInteract()
    {
        return playerHoldSystem != null && playerHoldSystem.IsHoldingItem;
    }
}