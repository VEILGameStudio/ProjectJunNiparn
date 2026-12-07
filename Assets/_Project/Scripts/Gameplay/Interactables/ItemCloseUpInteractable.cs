// ItemCloseUpInteractable
// An object the player clicks to see a zoomed picture of it (the box on top of the cabinet).
// In the picture the player can click the item to take it (for example the Cutter). The item goes
// into the bag, the save file remembers it, and the item cannot be taken twice.
// After loading a save where it was taken, the picture shows the empty state and On Taken runs
// again (silently), so anything wired to it is back in its taken state.
//
// Put this on: the root of the box object (layer Interactable, with a trigger click box).
//   To make the box appear only after the chair is placed, switch this object off and wire the
//   chair spot's On Placed event to SetActive.
// Assign in Inspector: Close Up (the child with ItemCloseUpPanel), Item, Taken Message,
//   and a Unique Id that no other object in the scene has (for example 'cabinet_top_box').

using UnityEngine;
using UnityEngine.Events;

public class ItemCloseUpInteractable : InteractableBase
{
    [Header("Close-up")]
    [Tooltip("The CloseUp panel inside this prefab (it has the ItemCloseUpPanel script).")]
    [SerializeField] private ItemCloseUpPanel closeUp;

    [Header("Item")]
    [Tooltip("The item the player gets when they click it in the picture (for example Cutter).")]
    [SerializeField] private ItemData item;

    [Tooltip("How many of the item the player gets.")]
    [Min(1)]
    [SerializeField] private int amount = 1;

    [Header("Messages (Mini Dialogue assets from Data/Dialogue)")]
    [Tooltip("Shown when the player takes the item, for example 'Got the cutter.'")]
    [SerializeField] private MiniDialogueData takenMessage;

    [Header("Events")]
    [Tooltip("Runs when the item is taken. It also runs, silently, after loading a save where it was already taken. Do NOT put sounds here (use Interact Sound).")]
    [SerializeField] private UnityEvent onTaken = new UnityEvent();

    // The inventory of the player who opened the close-up.
    private Inventory playerInventory;

    // The item can be taken once, so the save file must remember it.
    protected override bool UsedOnlyOnce => true;

    protected override void OnStarted()
    {
        if (closeUp == null)
        {
            Debug.LogError($"ItemCloseUpInteractable on '{name}': Close Up is not assigned. Drag the 'CloseUp' child (with ItemCloseUpPanel) here.", this);
        }
        if (item == null)
        {
            Debug.LogError($"ItemCloseUpInteractable on '{name}': Item is not assigned. Drag the item (for example Cutter) here.", this);
        }
    }

    protected override void OnEnabled()
    {
        if (closeUp != null)
        {
            closeUp.TakeClicked += HandleTakeClicked;
        }
    }

    protected override void OnDisabled()
    {
        if (closeUp != null)
        {
            closeUp.TakeClicked -= HandleTakeClicked;
        }
    }

    // Clicked in the world: show the close-up.
    protected override void OnInteract(PlayerContext player)
    {
        if (closeUp == null)
        {
            return;
        }
        playerInventory = player != null ? player.Inventory : null;
        if (playerInventory == null)
        {
            Debug.LogError($"ItemCloseUpInteractable on '{name}': no Inventory was found. Make sure the Managers object (with an Inventory) is in the scene.", this);
            return;
        }
        closeUp.Show();
    }

    // The player clicked the item in the picture: give it, remember it, tell them.
    private void HandleTakeClicked()
    {
        if (item == null || playerInventory == null)
        {
            Debug.LogError($"ItemCloseUpInteractable on '{name}': cannot give the item (Item or Inventory is missing).", this);
            return;
        }

        playerInventory.Add(item, amount);
        MarkUsed(); // The save file remembers the item was taken.

        closeUp.ShowTakenState();
        ShowMiniMessage(takenMessage);
        onTaken.Invoke();
    }

    // After loading a save where the item was taken. Only sets state; gives nothing, plays nothing.
    protected override void OnRestoredAsUsed()
    {
        base.OnRestoredAsUsed();
        if (closeUp != null)
        {
            closeUp.ShowTakenState();
        }
        onTaken.Invoke();
    }
}
