// PlaceItemInteractable
// A spot where the player puts an item down, for example a chair in front of a cabinet.
// The player must HOLD the item (hand slot of the inventory screen) and click the spot.
// Then the item is used up (optional), a short message is shown, and On Placed runs: wire
// it to switch ON the 3D object that appears (the chair). The spot is then used up and
// the game remembers it, so after loading a save the chair is already standing there.
//
// Put this on: an empty GameObject at the spot in front of the cabinet. Add a BoxCollider
//   click box first (Is Trigger ticked, layer Interactable) - see InteractableBase.
// Assign in Inspector:
//   - Item To Place: the item the player puts down, for example 'Chair'.
//   - Consume Item: tick to take the item out of the bag when it is placed.
//   - Placed Message: Mini Dialogue asset shown when the item is placed (optional).
//   - On Placed: drag the chair GameObject here and pick GameObject > SetActive, ticked ON.
//     Do not put sounds here (use Interact Sound), because On Placed also runs, silently,
//     when a save is loaded.
//   - Unique Id (from InteractableBase): required, for example 'chair_spot'.
//   - Required Item (from InteractableBase): drag the SAME item here and tick Must Be Held.
//   - Blocked Message / Not Held Message (from InteractableBase): what the player reads
//     when they do not have the item or carry it without holding it.

using UnityEngine;
using UnityEngine.Events;

public class PlaceItemInteractable : InteractableBase
{
    [Header("Place Item")]
    [Tooltip("The item the player puts down here, for example 'Chair'. Set the same item in Required Item below and tick Must Be Held.")]
    [SerializeField] private ItemData itemToPlace;

    [Tooltip("Tick to take the item out of the bag when it is placed. Leave off if the player may need it again.")]
    [SerializeField] private bool consumeItem = true;

    [Header("Messages (Mini Dialogue asset from Data/Dialogue)")]
    [Tooltip("Shown when the item is placed, for example 'I put the chair here.' Optional.")]
    [SerializeField] private MiniDialogueData placedMessage;

    [Header("Events")]
    [Tooltip("Runs when the item is placed. It also runs, silently, when a save is loaded where this was already done. Wire it to GameObject > SetActive (ticked ON) on the chair. No sounds here, and nothing that switches back and forth.")]
    [SerializeField] private UnityEvent onPlaced;

    // Runs when the item is placed. Scripts can listen to it too.
    public UnityEvent OnPlaced => onPlaced;

    // Placing happens once, so the save file must remember it.
    protected override bool UsedOnlyOnce => true;

    // Says so in the Console when a field is missing.
    protected override void OnStarted()
    {
        if (itemToPlace == null)
        {
            Debug.LogError($"PlaceItemInteractable on '{name}': Item To Place is not assigned. Drag the item (for example 'Chair') from Data/Items into Item To Place, and into Required Item with Must Be Held ticked.", this);
        }
    }

    // Takes the item (if asked), remembers this is done, shows the message, runs On Placed.
    protected override void OnInteract(PlayerContext player)
    {
        if (itemToPlace == null)
        {
            return;
        }
        if (player.Inventory == null)
        {
            Debug.LogError($"PlaceItemInteractable on '{name}': no Inventory was found. Make sure the Managers object (with an Inventory) is in the scene.", this);
            return;
        }
        if (!player.Inventory.Has(itemToPlace))
        {
            // Required Item was not set to the same item: nothing to place.
            Debug.LogWarning($"PlaceItemInteractable on '{name}': the player does not have '{itemToPlace.name}'. Set Required Item to the same item and tick Must Be Held.", this);
            return;
        }

        if (consumeItem)
        {
            player.Inventory.Remove(itemToPlace);
        }
        MarkUsed(); // Before the event, so an autosave it starts already knows this is done.

        ShowMiniMessage(placedMessage);
        onPlaced?.Invoke();
    }

    // In a loaded save where this was already done: the item stays placed, nothing is given
    // or shown.
    protected override void OnRestoredAsUsed()
    {
        base.OnRestoredAsUsed();
        onPlaced?.Invoke();
    }
}
