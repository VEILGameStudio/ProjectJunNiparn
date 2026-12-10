// ShowHowToPlayBridge
// Opens the How To Play screen that is alive right now. A scene may hold its own copy of
// GameSystems/UIRoot for testing in the Editor, but in a build that copy is destroyed (the
// GameSystems from the main menu stays). A UnityEvent that points at the scene copy then does
// nothing. This bridge lives in the scene and looks the real screen up when it is called.
//
// Put this on: any GameObject in the scene that stays active (for example next to FadeThenEvent).
// Assign in Inspector: nothing.
//   Then on FadeThenEvent > On Finished: click +, drag this object in, choose
//   ShowHowToPlayBridge > Show (instead of HowToPlayScreen > Show).

using UnityEngine;

public class ShowHowToPlayBridge : MonoBehaviour
{
    // Finds the live HowToPlayScreen and opens it. Call this from a UnityEvent.
    public void Show()
    {
        HowToPlayScreen screen = FindFirstObjectByType<HowToPlayScreen>();
        if (screen == null)
        {
            Debug.LogError($"ShowHowToPlayBridge on '{name}': no HowToPlayScreen found. Make sure the GameSystems prefab (with UIRoot inside it) is in the scene.", this);
            return;
        }

        screen.Show();
    }
}
