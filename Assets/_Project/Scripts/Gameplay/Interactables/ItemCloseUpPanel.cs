// ItemCloseUpPanel
// The zoomed picture of an object (for example the box on top of the cabinet). The game is paused
// while it is open. The picture shows a Take button while the item is still inside. Clicking the
// button tells ItemCloseUpInteractable, which gives the item, and the button goes away.
//
// Put this on: the "CloseUp" panel under its own Canvas inside the prefab. The panel starts switched
//   off. ItemCloseUpInteractable switches it on.
// Assign in Inspector: Take Button (the item picture the player clicks), Close Button, and
//   optionally Empty Picture (shown after the item was taken).

using UnityEngine;
using UnityEngine.UI;

public class ItemCloseUpPanel : MonoBehaviour
{
    [Header("Buttons")]
    [Tooltip("The picture of the item inside the box (for example the cutter). Clicking it takes the item. Hidden once the item is taken.")]
    [SerializeField] private Button takeButton;

    [Tooltip("The button that closes the close-up and goes back to the game.")]
    [SerializeField] private Button closeButton;

    [Header("Pictures (optional)")]
    [Tooltip("Shown after the item was taken, for example the box with nothing inside. Leave empty to keep the same picture.")]
    [SerializeField] private GameObject emptyPicture;

    // Raised when the player clicks the Take button. ItemCloseUpInteractable listens to it.
    public event System.Action TakeClicked;

    private bool itemTaken;

    private void OnEnable()
    {
        if (takeButton != null)
        {
            takeButton.onClick.AddListener(HandleTakeClicked);
        }
        if (closeButton != null)
        {
            closeButton.onClick.AddListener(Hide);
        }
    }

    private void OnDisable()
    {
        if (takeButton != null)
        {
            takeButton.onClick.RemoveListener(HandleTakeClicked);
        }
        if (closeButton != null)
        {
            closeButton.onClick.RemoveListener(Hide);
        }

        ResumeGame();
    }

    // Opens the close-up and pauses the game.
    public void Show()
    {
        CheckReferences();
        gameObject.SetActive(true);
        PauseGame();
        RefreshPictures();
    }

    // Closes the close-up. The game unpauses in OnDisable.
    public void Hide()
    {
        gameObject.SetActive(false);
    }

    // Shows the "item already taken" look, with no animation. Safe to call twice.
    public void ShowTakenState()
    {
        itemTaken = true;
        RefreshPictures();
    }

    private void HandleTakeClicked()
    {
        if (itemTaken)
        {
            return;
        }
        if (TakeClicked != null)
        {
            TakeClicked.Invoke();
        }
    }

    private void RefreshPictures()
    {
        if (takeButton != null)
        {
            takeButton.gameObject.SetActive(!itemTaken);
        }
        if (emptyPicture != null)
        {
            emptyPicture.SetActive(itemTaken);
        }
    }

    private void PauseGame()
    {
        if (GameManager.Instance != null && GameManager.Instance.PauseManager != null)
        {
            GameManager.Instance.PauseManager.Pause(this);
        }
    }

    private void ResumeGame()
    {
        if (GameManager.Instance != null && GameManager.Instance.PauseManager != null)
        {
            GameManager.Instance.PauseManager.Resume(this);
        }
    }

    // Logs a clear message for every missing reference, so a broken prefab is easy to fix.
    private void CheckReferences()
    {
        if (takeButton == null)
        {
            Debug.LogError($"ItemCloseUpPanel on '{name}': Take Button is not assigned. Drag the item picture (a Button) here.", this);
        }
        if (closeButton == null)
        {
            Debug.LogError($"ItemCloseUpPanel on '{name}': Close Button is not assigned. Drag the close button here, or the player cannot leave the close-up.", this);
        }
    }
}
