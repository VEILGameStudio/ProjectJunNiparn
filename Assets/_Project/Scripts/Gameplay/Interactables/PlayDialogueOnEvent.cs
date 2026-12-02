// PlayDialogueOnEvent
// Plays a full conversation when a UnityEvent calls Play(). Use it where no click or touch
// is involved, for example: the player answers Yes in a ChoiceInteractable and the character
// then talks to himself ("Let's go inside"). It is not an interactable and does not need a collider.
// The game locks and unlocks the player by itself while the conversation is shown.
//
// Put this on: any GameObject in the scene (an empty one next to the thing that triggers it).
// Assign in Inspector:
//   - Dialogue: the FullDialogueData to play.
//   - On Dialogue End (optional): actions to run after the last line, for example switch an object on.
// Then, on the thing that triggers it (for example On Yes of a ChoiceInteractable):
//   click +, drag this object in, choose PlayDialogueOnEvent > Play.

using UnityEngine;
using UnityEngine.Events;

public class PlayDialogueOnEvent : MonoBehaviour
{
    [Header("Dialogue")]
    [Tooltip("The full conversation to play when Play is called.")]
    [SerializeField] private FullDialogueData dialogue;

    [Header("Events")]
    [Tooltip("Runs after the conversation finishes. Leave empty if not needed.")]
    [SerializeField] private UnityEvent onDialogueEnd;

    // Starts the conversation. Call this from a UnityEvent in the Inspector.
    public void Play()
    {
        if (dialogue == null)
        {
            Debug.LogError($"PlayDialogueOnEvent on '{name}': Dialogue is not assigned. Drag a FullDialogueData asset here.", this);
            return;
        }
        if (UIManager.Instance == null || UIManager.Instance.Dialogue == null)
        {
            Debug.LogError($"PlayDialogueOnEvent on '{name}': no DialogueManager found. Make sure the GameSystems prefab (with UIRoot inside it) is in the scene.", this);
            return;
        }

        UIManager.Instance.Dialogue.PlayFull(dialogue, RaiseDialogueEnd);
    }

    // Runs the On Dialogue End actions after the conversation.
    private void RaiseDialogueEnd()
    {
        onDialogueEnd?.Invoke();
    }
}
