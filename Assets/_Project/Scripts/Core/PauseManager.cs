// PauseManager
// Freezes the game when a menu or the inventory is open, and unfreezes it when
// everything is closed again. It sets Time.timeScale to 0 (so gameplay, movement,
// and timers stop) but UI still works because UI runs on unscaled time.
//
// It counts how many things asked for a pause, so if BOTH the menu and the
// inventory are open, closing just one keeps the game frozen until the last one
// closes. Each opener passes itself as the "source":
//   GameManager.Instance.PauseManager.Pause(this);   // when a menu/inventory opens
//   GameManager.Instance.PauseManager.Resume(this);  // when it closes
//
// Put this on: the "Managers" GameObject (next to the GameManager).
// Assign in Inspector: nothing required.

using System.Collections.Generic;
using UnityEngine;

public class PauseManager : MonoBehaviour
{
    // The things currently asking the game to stay paused (menu, inventory, ...).
    private readonly HashSet<object> pauseSources = new HashSet<object>();

    // The sources that allow the bag to open while the game is frozen (puzzle screens).
    private readonly HashSet<object> inventoryAllowedSources = new HashSet<object>();

    // True while the game is frozen.
    public bool IsPaused => pauseSources.Count > 0;

    // True when the game is frozen only by sources that allow the bag (puzzle screens).
    public bool InventoryAllowed
    {
        get
        {
            if (pauseSources.Count == 0)
            {
                return false;
            }

            foreach (object source in pauseSources)
            {
                if (!inventoryAllowedSources.Contains(source))
                {
                    return false;
                }
            }
            return true;
        }
    }

    // Freezes the game. allowInventory = true lets the bag open on top (puzzle screens).
    public void Pause(object source, bool allowInventory)
    {
        if (source != null && allowInventory)
        {
            inventoryAllowedSources.Add(source);
        }
        Pause(source);
    }

    // Freezes the game because this source (a menu or inventory) opened.
    public void Pause(object source)
    {
        if (source == null)
        {
            return;
        }

        bool wasEmpty = pauseSources.Count == 0;
        pauseSources.Add(source);

        // Only freeze on the first opener.
        if (wasEmpty && pauseSources.Count > 0)
        {
            Time.timeScale = 0f;
            if (GameManager.Instance != null)
            {
                GameManager.Instance.SetState(GameState.Paused);
            }
        }
    }

    // Removes this source; unfreezes only when nothing else is still open.
    public void Resume(object source)
    {
        if (source == null || !pauseSources.Remove(source))
        {
            return;
        }

        inventoryAllowedSources.Remove(source);

        if (pauseSources.Count == 0)
        {
            Time.timeScale = 1f;
            if (GameManager.Instance != null)
            {
                GameManager.Instance.SetState(GameState.Playing);
            }
        }
    }
}
