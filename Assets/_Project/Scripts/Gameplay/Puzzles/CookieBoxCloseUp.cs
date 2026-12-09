// CookieBoxCloseUp
// The close-up view of the taped cookie box. It opens when the player clicks the cookie box
// in the world, and the game is paused while it is open.
//   - Player has no Cutter: only the taped box is shown.
//   - Player has the Cutter (held in hand, or in the bag): clicking the taped box (Box Button) cuts
//     the tape, the lid slides off, and the box stays open from then on.
//   - Old way still works: a Cutter Button inside the close-up, shown only when the player has the cutter.
// Inside the open box there can be a key (Key Item). The player clicks it to take it into the bag.
// Anything else the open box unlocks is wired on CookieBoxInteractable's On Opened.
//
// Put this on: the "CloseUp" panel inside the CookieBoxPuzzle prefab (under its own Canvas).
//   The panel starts switched off. CookieBoxInteractable switches it on.
// Assign in Inspector: Cutter Item, Box Button, (optional) Cutter Button, Cut Layer, Tape Scraps, Opened Layer, Lid,
//   Close Button, and (optional) Key Item + Key Button. The prefab made by Tools > JunNiparn > Create Cookie Box Prefab has them all.

using System.Collections;
using UnityEngine;
using UnityEngine.UI;

public class CookieBoxCloseUp : MonoBehaviour
{
    [Header("Cutter")]
    [Tooltip("The item that cuts the tape (Cutter_Item). The cutter only appears in the close-up when the player has this item.")]
    [SerializeField] private ItemData cutterItem;

    [Tooltip("Tick if carrying the cutter in the bag is not enough: the player must be HOLDING it (hand slot of the inventory screen).")]
    [SerializeField] private bool cutterMustBeHeld;

    [Tooltip("OPTIONAL. A cutter picture inside this close-up. Leave EMPTY to use the cutter from the bag instead: the player holds it and clicks the box.")]
    [SerializeField] private Button cutterButton;

    [Tooltip("The taped box picture (it needs a Button on it). With the cutter in hand (or in the bag, if Cutter Must Be Held is off), clicking it cuts the tape.")]
    [SerializeField] private Button boxButton;

    [Header("Box Layers (all switched off at the start)")]
    [Tooltip("Shown as soon as the tape is cut: the box with the tape gone (cookie.png).")]
    [SerializeField] private GameObject cutLayer;

    [Tooltip("The bits of cut tape (tape1.png). Shown when the tape is cut.")]
    [SerializeField] private GameObject[] tapeScraps;

    [Tooltip("The inside of the open box (Incookie.png). Shown when the lid comes off.")]
    [SerializeField] private GameObject openedLayer;

    [Tooltip("The lid (Cookie jar lid.png). It slides away when the box opens.")]
    [SerializeField] private RectTransform lid;

    [Header("Key inside the box (optional)")]
    [Tooltip("The item found inside the open box (for example the key to Phawin's room). Leave empty if the box holds nothing.")]
    [SerializeField] private ItemData keyItem;

    [Tooltip("The key picture the player clicks to take the key. It only shows while the box is open and the player does not have the key yet.")]
    [SerializeField] private Button keyButton;

    [Header("Buttons")]
    [Tooltip("The button that closes the close-up and goes back to the game.")]
    [SerializeField] private Button closeButton;

    [Header("Timing (real seconds: the game is paused while this is open)")]
    [Tooltip("How long the cut box is shown before the lid comes off.")]
    [SerializeField] private float cutToOpenDelay = 0.6f;

    [Tooltip("How long the lid takes to slide away.")]
    [SerializeField] private float lidSlideTime = 0.8f;

    [Tooltip("How far the lid slides, in canvas units (the canvas is 1920 x 1080).")]
    [SerializeField] private Vector2 lidSlideOffset = new Vector2(300f, 80f);

    // Raised once, when the lid is off. CookieBoxInteractable listens to it.
    public event System.Action Opened;

    private Inventory inventory;
    private bool boxOpened;
    private bool keyTaken;
    private bool lidStartSaved;
    private Vector2 lidStartPosition;
    private Coroutine cutRoutine;

    // True once the tape was cut and the box opened (now or in a loaded save).
    public bool BoxOpened => boxOpened;

    private void OnEnable()
    {
        if (cutterButton != null)
        {
            cutterButton.onClick.AddListener(CutTape);
        }
        if (boxButton != null)
        {
            boxButton.onClick.AddListener(CutTape);
        }
        if (closeButton != null)
        {
            closeButton.onClick.AddListener(Hide);
        }
        if (keyButton != null)
        {
            keyButton.onClick.AddListener(TakeKey);
        }
    }

    private void OnDisable()
    {
        if (cutterButton != null)
        {
            cutterButton.onClick.RemoveListener(CutTape);
        }
        if (boxButton != null)
        {
            boxButton.onClick.RemoveListener(CutTape);
        }
        if (closeButton != null)
        {
            closeButton.onClick.RemoveListener(Hide);
        }
        if (keyButton != null)
        {
            keyButton.onClick.RemoveListener(TakeKey);
        }

        // Closed in the middle of cutting: finish at once, so the cut is never lost.
        if (cutRoutine != null)
        {
            cutRoutine = null;
            FinishOpening();
        }

        ResumeGame();
    }

    // Opens the close-up for a player with this inventory and pauses the game.
    public void Show(Inventory playerInventory)
    {
        inventory = playerInventory;
        CheckReferences();
        gameObject.SetActive(true);
        PauseGame();
        RefreshCutter();
        RefreshKey();
    }

    // Closes the close-up. The game unpauses in OnDisable.
    public void Hide()
    {
        gameObject.SetActive(false);
    }

    // Puts the box straight into its open state, with no animation and no event.
    // Used after loading a save where the box was already opened. Safe to call twice.
    public void ShowOpenedState()
    {
        SaveLidStart();
        boxOpened = true;

        SetActive(cutLayer, true);
        SetScraps(true);
        SetActive(openedLayer, true);
        if (lid != null)
        {
            lid.gameObject.SetActive(true);
            lid.anchoredPosition = lidStartPosition + lidSlideOffset;
        }
        RefreshCutter();
        RefreshKey();
    }

    // True when the cutter should appear: the box is still taped and the player has the cutter.
    // Public and static so a test can check it without a scene.
    public static bool CanShowCutter(Inventory inventory, ItemData cutter, bool mustBeHeld, bool boxAlreadyOpened)
    {
        if (boxAlreadyOpened || cutter == null)
        {
            return false;
        }
        return InteractableBase.CheckRequiredItem(inventory, cutter, mustBeHeld) == RequiredItemResult.Ready;
    }

    // Shows or hides the cutter for the current inventory.
    private void RefreshCutter()
    {
        if (cutterButton == null)
        {
            return;
        }
        bool show = cutRoutine == null && CanShowCutter(inventory, cutterItem, cutterMustBeHeld, boxOpened);
        cutterButton.gameObject.SetActive(show);
    }

    // True when the key should appear: the box is open, it holds a key and the player has not taken it.
    // Public and static so a test can check it without a scene.
    public static bool CanShowKey(Inventory inventory, ItemData key, bool boxIsOpen, bool alreadyTaken)
    {
        if (!boxIsOpen || key == null || alreadyTaken)
        {
            return false;
        }
        bool playerHasKey = inventory != null && inventory.Has(key);
        return !playerHasKey;
    }

    // Shows or hides the key for the current inventory.
    private void RefreshKey()
    {
        if (keyButton == null)
        {
            return;
        }
        Inventory playerInventory = inventory != null ? inventory : GetGameInventory();
        keyButton.gameObject.SetActive(CanShowKey(playerInventory, keyItem, boxOpened, keyTaken));
    }

    // Called by the key button: puts the key into the bag and hides it.
    private void TakeKey()
    {
        Inventory playerInventory = inventory != null ? inventory : GetGameInventory();
        if (playerInventory == null || keyItem == null || keyTaken)
        {
            return;
        }
        playerInventory.Add(keyItem);
        keyTaken = true;
        RefreshKey();
    }

    private static Inventory GetGameInventory()
    {
        return GameManager.Instance != null ? GameManager.Instance.Inventory : null;
    }

    // Called by the cutter button: starts the cut-and-open sequence.
    private void CutTape()
    {
        if (boxOpened || cutRoutine != null)
        {
            return;
        }
        // Checked at click time, so a cutter taken into the hand a moment ago counts.
        Inventory playerInventory = inventory != null ? inventory : GetGameInventory();
        if (!CanShowCutter(playerInventory, cutterItem, cutterMustBeHeld, boxOpened))
        {
            return;
        }
        cutRoutine = StartCoroutine(CutAndOpen());
        RefreshCutter();
    }

    // Tape cut -> short pause -> lid slides off. Uses real time because the game is paused.
    private IEnumerator CutAndOpen()
    {
        SaveLidStart();
        SetActive(cutLayer, true);
        SetScraps(true);

        yield return new WaitForSecondsRealtime(cutToOpenDelay);

        SetActive(openedLayer, true);
        if (lid != null)
        {
            lid.gameObject.SetActive(true);
            Vector2 from = lidStartPosition;
            Vector2 to = lidStartPosition + lidSlideOffset;
            float progress = 0f;
            while (progress < 1f)
            {
                progress += Time.unscaledDeltaTime / Mathf.Max(0.01f, lidSlideTime);
                lid.anchoredPosition = Vector2.Lerp(from, to, Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(progress)));
                yield return null;
            }
        }

        cutRoutine = null;
        FinishOpening();
    }

    // Leaves the box open and tells CookieBoxInteractable, once.
    private void FinishOpening()
    {
        bool firstTime = !boxOpened;
        ShowOpenedState();
        if (firstTime && Opened != null)
        {
            Opened.Invoke();
        }
    }

    private void SaveLidStart()
    {
        if (lidStartSaved || lid == null)
        {
            return;
        }
        lidStartPosition = lid.anchoredPosition;
        lidStartSaved = true;
    }

    private void SetScraps(bool visible)
    {
        if (tapeScraps == null)
        {
            return;
        }
        foreach (GameObject scrap in tapeScraps)
        {
            SetActive(scrap, visible);
        }
    }

    private static void SetActive(GameObject target, bool visible)
    {
        if (target != null)
        {
            target.SetActive(visible);
        }
    }

    private void PauseGame()
    {
        if (GameManager.Instance != null && GameManager.Instance.PauseManager != null)
        {
            GameManager.Instance.PauseManager.Pause(this, true);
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
        if (cutterItem == null)
        {
            Debug.LogError($"CookieBoxCloseUp on '{name}': Cutter Item is not assigned. Drag Cutter_Item (Assets/Puzzle/box) here.", this);
        }
        if (boxButton == null && cutterButton == null)
        {
            Debug.LogError($"CookieBoxCloseUp on '{name}': Box Button is not assigned. Add a Button to the taped box picture and drag it here, or the player cannot cut the tape.", this);
        }
        if (keyItem != null && keyButton == null)
        {
            Debug.LogError($"CookieBoxCloseUp on '{name}': Key Item is set but Key Button is not assigned. Drag the 'Key' child here so the player can take the key.", this);
        }
        if (closeButton == null)
        {
            Debug.LogError($"CookieBoxCloseUp on '{name}': Close Button is not assigned. Drag the 'CloseButton' child here, or the player cannot leave the close-up.", this);
        }
    }
}
