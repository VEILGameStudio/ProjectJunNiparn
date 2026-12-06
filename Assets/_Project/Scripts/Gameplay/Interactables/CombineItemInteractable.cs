// CombineItemInteractable
// An object the player clicks while HOLDING a part, to build something new from it.
// Example: the player holds the cutter handle and clicks the blade on the shelf. The handle
// is taken away and the player gets the complete cutter.
//   - Not holding the part  -> the Blocked Message / Not Held Message of InteractableBase
//                              is shown, and nothing changes.
//   - Holding the part      -> the part is taken away, the Result Item is given, the Done
//                              Message is shown, On Combined runs, and this object is used up
//                              (also after loading a save).
// The part the player must hold is checked by InteractableBase (Required Item + Must Be Held),
// and this script takes the part away. So put the SAME item in Required Item and in Part To Use.
// Something extra should happen too (the blade object disappears, a sound plays)? Wire it
// into On Combined. Do not write a new script for that.
// Two rules for On Combined:
//   - No sounds. It also runs when a save is loaded where this was already combined, so a
//     sound in it would play on every load. Put the sound in Interact Sound instead.
//   - Only things that SET something (Hide the blade). Never something that switches back and forth.
//
// Put this on: the object the player clicks (the blade). Add a BoxCollider click box first
//   (Is Trigger ticked, layer Interactable) - see InteractableBase for the full setup.
// Assign in Inspector:
//   - Part To Use: the part that is taken away, for example the cutter handle.
//   - Required Item (InteractableBase): the SAME item as Part To Use.
//   - Must Be Held (InteractableBase): TICK it, so holding is needed and not only carrying.
//   - Blocked Message (InteractableBase): shown without the part, for example 'I need the cutter handle.'
//   - Not Held Message (InteractableBase): shown with the part in the bag but not in hand.
//   - Result Item: the item the player gets, for example the complete cutter.
//   - Also Take Item (optional): a second part that is taken away too, for example a blade item.
//   - Missing Part Message (only with Also Take Item): shown when the player lacks that second part.
//   - Done Message: the Mini Dialogue asset shown after combining.
//   - Unique Id (InteractableBase): a short name no other object in this scene has.
//   - On Combined (optional): what else happens.

using UnityEngine;
using UnityEngine.Events;

public class CombineItemInteractable : InteractableBase
{
    [Header("Parts")]
    [Tooltip("The part that is taken away, for example the cutter handle. Put the SAME item in Required Item (above) and tick Must Be Held there, so the game checks the player holds it.")]
    [SerializeField] private ItemData partToUse;

    [Header("Result")]
    [Tooltip("The item the player gets after combining, for example the complete cutter.")]
    [SerializeField] private ItemData resultItem;

    [Tooltip("Optional. A second item that is taken away too, for example a blade the player carried. Leave empty when the blade is only an object in the scene.")]
    [SerializeField] private ItemData alsoTakeItem;

    [Header("Messages (Mini Dialogue assets from Data/Dialogue)")]
    [Tooltip("Shown after combining, for example 'The cutter is complete.'")]
    [SerializeField] private MiniDialogueData doneMessage;

    [Tooltip("Only used with Also Take Item. Shown when the player does not have that second part.")]
    [SerializeField] private MiniDialogueData missingPartMessage;

    [Header("Events")]
    [Tooltip("Runs after combining. It also runs, silently, when a save is loaded where this was already combined. Do NOT put sounds here (use Interact Sound), and only wire things that set something, like Hide.")]
    [SerializeField] private UnityEvent onCombined;

    // Runs after combining. Scripts can listen to it too.
    public UnityEvent OnCombined => onCombined;

    // Combining happens once, so the save file must remember it.
    protected override bool UsedOnlyOnce => true;

    // Says so in the Console when the setup is incomplete.
    protected override void OnStarted()
    {
        if (resultItem == null)
        {
            Debug.LogError($"CombineItemInteractable on '{name}': Result Item is not assigned. Drag the item the player gets (for example the complete cutter) into Result Item.", this);
        }
        if (doneMessage == null)
        {
            Debug.LogError($"CombineItemInteractable on '{name}': Done Message is not assigned, so the player is not told it worked. Drag a Mini Dialogue asset from Data/Dialogue into Done Message.", this);
        }
        if (partToUse == null)
        {
            Debug.LogError($"CombineItemInteractable on '{name}': Part To Use is not assigned. Drag the part that is taken away (for example the cutter handle) into Part To Use, and the same item into Required Item with Must Be Held ticked.", this);
        }
    }

    // Takes the part(s) away, gives the result, says so, and is used up.
    protected override void OnInteract(PlayerContext player)
    {
        if (resultItem == null || partToUse == null || player.Inventory == null)
        {
            Debug.LogError($"CombineItemInteractable on '{name}': nothing can be combined. Result Item, Part To Use or the Inventory is missing. Check those two fields, and make sure the Managers object (with an Inventory) is in the scene.", this);
            return;
        }

        // Both parts are checked before anything is taken, so the player never loses one part for nothing.
        if (!player.Inventory.IsHolding(partToUse))
        {
            Debug.LogError($"CombineItemInteractable on '{name}': the player is not holding Part To Use. Put the same item in Required Item and tick Must Be Held, so this is checked before it gets here.", this);
            return;
        }
        if (alsoTakeItem != null && !player.Inventory.Has(alsoTakeItem))
        {
            ShowMiniMessage(missingPartMessage);
            return;
        }

        player.Inventory.Remove(partToUse, 1);
        if (alsoTakeItem != null)
        {
            player.Inventory.Remove(alsoTakeItem, 1);
        }
        player.Inventory.Add(resultItem, 1);

        MarkUsed();
        ShowMiniMessage(doneMessage);
        onCombined?.Invoke();
    }

    // In a loaded save where this was already combined: it gives nothing and shows no message,
    // and whatever On Combined sets is set again.
    protected override void OnRestoredAsUsed()
    {
        base.OnRestoredAsUsed();
        onCombined?.Invoke();
    }
}
