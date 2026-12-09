// CookieBoxCutterHint
// Shows a short hint inside the cookie box close-up when the player CLICKS the taped box
// and cannot cut the tape, for example "Cannot open it. Maybe I need something to cut the tape."
// Nothing is shown just because the close-up opened: the player must click the box first.
//   - No cutter in the bag: shows No Cutter Message.
//   - Cutter in the bag but not in hand (only when Cutter Must Be Held is ticked): shows Cutter Not Held Message.
//   - Has the cutter, or the box is already open: shows nothing.
// This is a separate script on purpose: CookieBoxCloseUp is not edited, so the two never conflict.
// The game's own mini popup would be drawn BEHIND this close-up, so the hint is drawn by a label inside it.
//
// Put this on: the "CloseUp" panel (the same object that has CookieBoxCloseUp).
// Assign in Inspector: Close Up, Box Button, Cutter Item, No Cutter Message, Message Label.
//   Message Panel is the background of the hint (an Image with the Message Label inside it).
//   Optional: Cutter Not Held Message. Keep Cutter Item and Cutter Must Be Held the same as on CookieBoxCloseUp.

using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

[RequireComponent(typeof(CookieBoxCloseUp))]
public class CookieBoxCutterHint : MonoBehaviour
{
    [Header("Close-up")]
    [Tooltip("The CookieBoxCloseUp on this same object. It tells us whether the box is already open.")]
    [SerializeField] private CookieBoxCloseUp closeUp;

    [Tooltip("The taped box picture in the close-up ('Box' child) with a Button on it. Clicking it shows the hint. Raycast Target must be ticked on its Image.")]
    [SerializeField] private Button boxButton;

    [Header("Cutter (same values as on CookieBoxCloseUp)")]
    [Tooltip("The item that cuts the tape (Cutter_Item).")]
    [SerializeField] private ItemData cutterItem;

    [Tooltip("Tick if the player must be HOLDING the cutter, not only carry it. Same as Cutter Must Be Held on CookieBoxCloseUp.")]
    [SerializeField] private bool cutterMustBeHeld;

    [Header("Messages (Mini dialogue assets)")]
    [Tooltip("Shown when the player has no cutter. Drag Cookie_BoX_Need_Cutter here.")]
    [SerializeField] private MiniDialogueData noCutterMessage;

    [Tooltip("Shown when the cutter is in the bag but not in hand. Only used when Cutter Must Be Held is ticked. Leave empty to use No Cutter Message.")]
    [SerializeField] private MiniDialogueData cutterNotHeldMessage;

    [Header("Display")]
    [Tooltip("The background of the hint: an Image (dark, rounded box) inside the CloseUp panel, switched off at the start, with the Message Label as its child. Leave empty for text with no background.")]
    [SerializeField] private GameObject messagePanel;

    [Tooltip("A TextMeshPro text inside the CloseUp panel (child of Message Panel). Switched off at the start. Keep it inside the left and right edges at 21:9.")]
    [SerializeField] private TMP_Text messageLabel;

    [Tooltip("How many real seconds the hint stays on screen (the game is paused while the close-up is open).")]
    [SerializeField] private float messageSeconds = 3f;

    private Coroutine hideRoutine;

    // The close-up opened: start with no hint, and wait for a click on the box.
    private void OnEnable()
    {
        HideMessage();
        if (boxButton != null)
        {
            boxButton.onClick.AddListener(ShowHint);
        }
        else
        {
            Debug.LogError($"CookieBoxCutterHint on '{name}': Box Button is not assigned. Add a Button to the 'Box' child and drag it here, or the hint never shows.", this);
        }
    }

    private void OnDisable()
    {
        if (boxButton != null)
        {
            boxButton.onClick.RemoveListener(ShowHint);
        }
        HideMessage();
    }

    // Picks the hint to show. Null means no hint. Public and static so a test can check it without a scene.
    public static MiniDialogueData ChooseHint(RequiredItemResult itemCheck, bool boxAlreadyOpened, bool mustBeHeld, MiniDialogueData noCutter, MiniDialogueData notHeld)
    {
        if (boxAlreadyOpened || itemCheck == RequiredItemResult.Ready)
        {
            return null;
        }
        if (itemCheck == RequiredItemResult.NotHeld && mustBeHeld && notHeld != null)
        {
            return notHeld;
        }
        return noCutter;
    }

    // Called when the player clicks the box: looks at the bag and shows the matching hint for a few seconds.
    private void ShowHint()
    {
        if (closeUp == null)
        {
            Debug.LogError($"CookieBoxCutterHint on '{name}': Close Up is not assigned. Drag the CookieBoxCloseUp on this object here.", this);
            return;
        }

        if (cutterItem == null)
        {
            Debug.LogWarning($"CookieBoxCutterHint on '{name}': Cutter Item is not assigned, so no hint is shown. Drag Cutter_Item here.", this);
            return;
        }

        Inventory inventory = GameManager.Instance != null ? GameManager.Instance.Inventory : null;
        RequiredItemResult itemCheck = InteractableBase.CheckRequiredItem(inventory, cutterItem, cutterMustBeHeld);
        MiniDialogueData hint = ChooseHint(itemCheck, closeUp.BoxOpened, cutterMustBeHeld, noCutterMessage, cutterNotHeldMessage);
        if (hint == null)
        {
            if (!closeUp.BoxOpened && itemCheck != RequiredItemResult.Ready && noCutterMessage == null)
            {
                Debug.LogWarning($"CookieBoxCutterHint on '{name}': No Cutter Message is not assigned, so no hint is shown. Drag Cookie_BoX_Need_Cutter here.", this);
            }
            return;
        }
        if (messageLabel == null)
        {
            Debug.LogError($"CookieBoxCutterHint on '{name}': Message Label is not assigned. Drag a TextMeshPro text inside the CloseUp panel here, or the hint cannot be seen.", this);
            return;
        }

        string text = hint.Text.english;
        if (GameManager.Instance != null && GameManager.Instance.Localization != null)
        {
            text = GameManager.Instance.Localization.Get(hint.Text);
        }
        HideMessage();
        if (messagePanel == null)
        {
            Debug.LogWarning($"CookieBoxCutterHint on '{name}': Message Panel is not assigned, so the hint has no background. Drag the background Image here.", this);
        }
        messageLabel.text = text;
        if (messagePanel != null)
        {
            messagePanel.SetActive(true);
        }
        messageLabel.gameObject.SetActive(true);
        hideRoutine = StartCoroutine(HideAfterSeconds(messageSeconds));
    }

    // Hides the hint after the given real time (not scaled time, because the game is paused).
    private IEnumerator HideAfterSeconds(float seconds)
    {
        yield return new WaitForSecondsRealtime(seconds);
        hideRoutine = null;
        HideMessage();
    }

    // Hides the hint now and stops its timer.
    private void HideMessage()
    {
        if (hideRoutine != null)
        {
            StopCoroutine(hideRoutine);
            hideRoutine = null;
        }
        if (messageLabel != null)
        {
            messageLabel.gameObject.SetActive(false);
        }
        if (messagePanel != null)
        {
            messagePanel.SetActive(false);
        }
    }
}
