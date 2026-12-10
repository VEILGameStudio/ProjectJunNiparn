// FadeThenEvent
// Fades the screen to black, runs the On Black actions while the screen is black, then fades
// back in. Use it to change the scene behind a fade, for example: hide a character and
// switch on the next object after a conversation. It is not an interactable and needs no collider.
//
// Put this on: any GameObject in the scene (an empty one next to the thing that triggers it).
// Assign in Inspector:
//   - On Black: actions to run while the screen is black (SetActive false on the grandma,
//     SetActive true on the next object).
//   - On Finished: actions to run after the screen is bright again (for example open the
//     how-to-play screen).
// Then, on the thing that triggers it (for example On Dialogue End of a PlayDialogueOnEvent):
//   click +, drag this object in, choose FadeThenEvent > Play.
// It uses the game's own fade (SceneLoader), so nothing is moved and the player stays where they are.

using System.Collections;
using UnityEngine;
using UnityEngine.Events;

public class FadeThenEvent : MonoBehaviour
{
    [Header("Events")]
    [Tooltip("Runs while the screen is fully black. Put the actions that must not be seen here.")]
    [SerializeField] private UnityEvent onBlack;

    [Tooltip("Runs after the screen has faded back in and is bright again. Put the actions that must come after the fade here, for example HowToPlayScreen.Show. This object must stay switched on, so do not put it on the grandma.")]
    [SerializeField] private UnityEvent onFinished;

    // Starts the fade. Call this from a UnityEvent in the Inspector.
    public void Play()
    {
        if (GameManager.Instance == null || GameManager.Instance.SceneLoader == null)
        {
            Debug.LogError($"FadeThenEvent on '{name}': no SceneLoader found. Make sure the GameSystems prefab is in the scene.", this);
            return;
        }

        SceneLoader sceneLoader = GameManager.Instance.SceneLoader;
        if (sceneLoader.IsBusy)
        {
            Debug.LogWarning($"FadeThenEvent on '{name}': another fade or scene load is running, so this one was skipped.", this);
            return;
        }

        sceneLoader.RunBehindFade(RaiseBlack);
        StartCoroutine(WaitForFadeEnd(sceneLoader));
    }

    // Runs the On Black actions.
    private void RaiseBlack()
    {
        onBlack?.Invoke();
    }

    // Waits until the fade back in is done, then runs the On Finished actions.
    private IEnumerator WaitForFadeEnd(SceneLoader sceneLoader)
    {
        yield return null;
        while (sceneLoader.IsBusy)
        {
            yield return null;
        }

        onFinished?.Invoke();
    }
}
