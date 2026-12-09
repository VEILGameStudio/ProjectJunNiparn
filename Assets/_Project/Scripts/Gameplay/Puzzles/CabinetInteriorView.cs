// CabinetInteriorView
// The cabinet in the room, once its code lock is solved. Clicking the cabinet shows a picture of
// its inside. The cookie box in that picture lights up when the mouse is over it (the Button's
// Highlighted colour), and clicking it opens the cookie box close-up (CookieBoxInteractable).
// The game is paused while the picture is open.
//
// How to wire it (so loading a save never pops the picture open by itself):
//   1. Keep this object switched OFF in the scene.
//   2. On the code lock's "On Puzzle Completed" event, call GameObject.SetActive(true) on this object.
//      (When a save is loaded the event runs again, which only switches it on again: nothing opens.)
//   3. The player then clicks the cabinet to look inside.
//
// Put this on: the root of the CabinetInteriorPuzzle prefab (layer Interactable, with the click box
//   placed over the cabinet). The prefab is made by Tools > JunNiparn > Create Cabinet Interior Prefab.
// Assign in Inspector: Interior Panel, Cookie Box Button, Cookie Box, Close Button.

using UnityEngine;
using UnityEngine.UI;

public class CabinetInteriorView : InteractableBase
{
    [Header("Cabinet Interior")]
    [Tooltip("The full-screen panel with the picture of the cabinet's inside. It starts switched off.")]
    [SerializeField] private GameObject interiorPanel;

    [Tooltip("The button on the cookie box in the picture. Set its Highlighted Color in the Button so it lights up under the mouse.")]
    [SerializeField] private Button cookieBoxButton;

    [Tooltip("The cookie box puzzle (CookieBoxInteractable) that the button opens.")]
    [SerializeField] private CookieBoxInteractable cookieBox;

    [Tooltip("The button that closes the picture and goes back to the game.")]
    [SerializeField] private Button closeButton;

    [Header("Opening")]
    [Tooltip("Tick: the picture opens by itself the moment this object is switched on (right after the code lock is solved). Keep the object switched OFF in the scene, or the picture opens when the game starts. Untick: the player must click the cabinet.")]
    [SerializeField] private bool openWhenSwitchedOn = true;

    [Tooltip("Tick: when the picture opens by itself, the screen fades to black and then fades back in on the picture (like a scene change). Untick: it appears at once. Clicking the cabinet later never fades.")]
    [SerializeField] private bool fadeWhenSwitchedOn = true;

    private bool pausedByThis;
    private bool didStart;
    private bool autoOpened; // the picture opens by itself only once, not every time the zone is re-entered

    protected override void OnStarted()
    {
        didStart = true;
        if (openWhenSwitchedOn && isActiveAndEnabled)
        {
            ShowInteriorAfterSwitchOn();
        }
        if (interiorPanel == null)
        {
            Debug.LogError($"CabinetInteriorView on '{name}': Interior Panel is not assigned. Drag the 'InteriorPanel' child here.", this);
        }
        if (cookieBoxButton == null)
        {
            Debug.LogError($"CabinetInteriorView on '{name}': Cookie Box Button is not assigned. Drag the 'CookieBoxButton' child here.", this);
        }
        if (cookieBox == null)
        {
            Debug.LogError($"CabinetInteriorView on '{name}': Cookie Box is not assigned. Drag the 'CookieBox' child (with CookieBoxInteractable) here.", this);
        }
        if (closeButton == null)
        {
            Debug.LogError($"CabinetInteriorView on '{name}': Close Button is not assigned. Drag the 'CloseButton' child here, or the player cannot leave the picture.", this);
        }
    }

    protected override void OnEnabled()
    {
        if (cookieBoxButton != null)
        {
            cookieBoxButton.onClick.AddListener(OpenCookieBox);
        }
        if (closeButton != null)
        {
            closeButton.onClick.AddListener(HideInterior);
        }
        if (openWhenSwitchedOn && Application.isPlaying && didStart)
        {
            ShowInteriorAfterSwitchOn();
        }
    }

    protected override void OnDisabled()
    {
        if (cookieBoxButton != null)
        {
            cookieBoxButton.onClick.RemoveListener(OpenCookieBox);
        }
        if (closeButton != null)
        {
            closeButton.onClick.RemoveListener(HideInterior);
        }
        HideInterior();
    }

    // Clicked: show the inside of the cabinet and pause the game.
    protected override void OnInteract(PlayerContext player)
    {
        ShowInterior();
    }

    // Opens the picture right after this object was switched on: behind a fade when allowed.
    private void ShowInteriorAfterSwitchOn()
    {
        if (autoOpened)
        {
            return;
        }
        SceneLoader loader = GameManager.Instance != null ? GameManager.Instance.SceneLoader : null;
        if (fadeWhenSwitchedOn && loader != null && !loader.IsBusy)
        {
            loader.RunBehindFade(ShowInteriorIfStillOn);
            return;
        }
        autoOpened = true;
        ShowInterior();
    }

    // Called while the screen is black. Does nothing if this object was switched off meanwhile.
    private void ShowInteriorIfStillOn()
    {
        if (isActiveAndEnabled)
        {
            autoOpened = true;
            ShowInterior();
        }
    }

    // Shows the picture and pauses. Safe to call twice.
    private void ShowInterior()
    {
        if (interiorPanel == null)
        {
            return;
        }
        interiorPanel.SetActive(true);
        if (!pausedByThis && GameManager.Instance != null && GameManager.Instance.PauseManager != null)
        {
            GameManager.Instance.PauseManager.Pause(this, true);
            pausedByThis = true;
        }
    }

    // Hides the picture and unpauses. Safe to call twice.
    private void HideInterior()
    {
        if (interiorPanel != null)
        {
            interiorPanel.SetActive(false);
        }
        if (pausedByThis && GameManager.Instance != null && GameManager.Instance.PauseManager != null)
        {
            GameManager.Instance.PauseManager.Resume(this);
        }
        pausedByThis = false;
    }

    // The player clicked the cookie box in the picture: open its close-up on top.
    private void OpenCookieBox()
    {
        if (cookieBox != null)
        {
            cookieBox.OpenCloseUp();
        }
    }
}
