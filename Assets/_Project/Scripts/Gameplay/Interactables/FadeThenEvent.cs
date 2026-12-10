// FadeThenEvent
// Fades the screen to black, runs the On Black actions while the screen is black, then fades
// back in. Use it to change the scene behind a fade, for example: hide a character and
// switch on the next object after a conversation. It is not an interactable and needs no collider.
//
// Put this on: any GameObject in the scene (an empty one next to the thing that triggers it).
// Assign in Inspector:
//   - On Black: actions to run while the screen is black (SetActive false on the grandma,
//     SetActive true on the next object).
// Then, on the thing that triggers it (for example On Dialogue End of a PlayDialogueOnEvent):
//   click +, drag this object in, choose FadeThenEvent > Play.
// It uses the game's own fade (SceneLoader), so nothing is moved and the player stays where they are.

using UnityEngine;
using UnityEngine.Events;

public class FadeThenEvent : MonoBehaviour
{
    [Header("Events")]
    [Tooltip("Runs while the screen is fully black. Put the actions that must not be seen here.")]
    [SerializeField] private UnityEvent onBlack;

    // Starts the fade. Call this from a UnityEvent in the Inspector.
    public void Play()
    {
        if (GameManager.Instance == null || GameManager.Instance.SceneLoader == null)
        {
            Debug.LogError($"FadeThenEvent on '{name}': no SceneLoader found. Make sure the GameSystems prefab is in the scene.", this);
            return;
        }

        GameManager.Instance.SceneLoader.RunBehindFade(RaiseBlack);
    }

    // Runs the On Black actions.
    private void RaiseBlack()
    {
        onBlack?.Invoke();
    }
}
