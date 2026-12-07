// HoverShowObject
// Shows an object (for example a glowing outline picture) while the mouse is over this UI element,
// and hides it when the mouse leaves. Works while the game is paused (UI events ignore timeScale).
//
// Put this on: the UI Image or Button that should get a highlight, for example the cutter picture
//   in the close-up. It needs a Graphic (Image) with Raycast Target ticked, like any clickable UI.
// Assign in Inspector: Highlight Object (a child Image of the outline, switched off at the start).

using UnityEngine;
using UnityEngine.EventSystems;

public class HoverShowObject : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
{
    [Header("Highlight")]
    [Tooltip("The object shown while the mouse is over this element, for example a white outline Image. Put it as a child so it sits on top. Hidden when the mouse leaves.")]
    [SerializeField] private GameObject highlightObject;

    private void OnEnable()
    {
        if (highlightObject == null)
        {
            Debug.LogError($"HoverShowObject on '{name}': Highlight Object is not assigned. Drag the outline Image here.", this);
            return;
        }

        if (highlightObject == gameObject)
        {
            Debug.LogError($"HoverShowObject on '{name}': Highlight Object must be a child, not this same object. Create a child outline Image and drag it here.", this);
            return;
        }

        highlightObject.SetActive(false);
    }

    private void OnDisable()
    {
        if (highlightObject != null)
        {
            highlightObject.SetActive(false);
        }
    }

    // Mouse moves onto this element: show the highlight.
    public void OnPointerEnter(PointerEventData eventData)
    {
        if (highlightObject != null)
        {
            highlightObject.SetActive(true);
        }
    }

    // Mouse leaves this element: hide the highlight.
    public void OnPointerExit(PointerEventData eventData)
    {
        if (highlightObject != null)
        {
            highlightObject.SetActive(false);
        }
    }
}
