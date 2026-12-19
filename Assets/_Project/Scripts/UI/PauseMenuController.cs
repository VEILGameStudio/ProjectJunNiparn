// PauseMenuController
// Opens and closes the Pause panel with the Pause key (Esc, or Start on a gamepad), and holds
// the methods the Pause panel buttons call: Resume, ask to quit, and confirm quit.
//   - Esc while playing, or while the bag or a puzzle screen is open: opens Pause on top.
//   - Esc while Pause is open: closes it (if the quit question is open, it closes that first).
//   - Not during a cutscene, a dialogue, game over, a scene change, or in a menu scene.
//   - Quit to menu: saves the game first, then loads the menu scene. Time is unfrozen before
//     the scene loads, so the next scene does not start frozen.
//
// Put this on: an "PauseMenu" GameObject under the UIRoot prefab that is ALWAYS active.
//   Do NOT put it on the Pause panel itself, or Esc stops working once the panel is hidden.
// Assign in Inspector:
//   - Input Reader: the shared MainInputReader asset.
//   - Pause Panel Id: the Panel Id of the Pause UIPanel (default "Pause").
//   - Confirm Panel Id: the Panel Id of the "Quit to menu?" UIPanel (default "QuitConfirm").
//   - Menu Scene Name: the exact name of the main menu scene.
//   Buttons: Resume -> PauseMenuController.Resume, Quit -> AskQuitToMenu,
//   Yes -> ConfirmQuitToMenu, No -> CancelQuit.

using UnityEngine;

public class PauseMenuController : MonoBehaviour
{
    [Header("Input")]
    [Tooltip("Drag the shared Input Reader asset here.")]
    [SerializeField] private InputReader inputReader;

    [Header("Panels")]
    [Tooltip("The Panel Id of the Pause UIPanel. Tick Pauses Game on that panel.")]
    [SerializeField] private string pausePanelId = "Pause";

    [Tooltip("The Panel Id of the \"Quit to menu?\" UIPanel with the Yes and No buttons. Tick Pauses Game on it too.")]
    [SerializeField] private string confirmPanelId = "QuitConfirm";

    [Header("Scenes")]
    [Tooltip("The exact name of the main menu scene, as in Build Settings.")]
    [SerializeField] private string menuSceneName = "Test_MainMenu";

    // Polls the Pause key once per frame.
    private void Update()
    {
        if (inputReader == null)
        {
            Debug.LogError($"PauseMenuController on '{name}': Input Reader is not assigned. Drag the shared MainInputReader asset here.", this);
            enabled = false;
            return;
        }
        if (inputReader.PausePressed)
        {
            HandlePauseKey();
        }
    }

    // True when the UIManager exists; otherwise logs what to fix.
    private bool HasUIManager()
    {
        if (UIManager.Instance == null)
        {
            Debug.LogError($"PauseMenuController on '{name}': no UIManager found. Make sure the GameSystems prefab (with UIRoot inside it) is in the scene.", this);
            return false;
        }
        return true;
    }

    // Esc: close the quit question, else close Pause, else open Pause when allowed.
    private void HandlePauseKey()
    {
        UIManager ui = UIManager.Instance;
        if (ui == null)
        {
            return;
        }

        UIPanel confirmPanel = ui.GetPanel(confirmPanelId);
        UIPanel pausePanel = ui.GetPanel(pausePanelId);
        if (pausePanel == null || confirmPanel == null)
        {
            return;
        }

        if (ui.IsOpen(confirmPanel))
        {
            ui.Close(confirmPanel);
        }
        else if (ui.IsOpen(pausePanel))
        {
            ui.Close(pausePanel);
        }
        else if (CanOpenPause())
        {
            ui.Open(pausePanel);
        }
    }

    // Pause may open on top of the bag and puzzle screens, but not in a cutscene,
    // a dialogue (both set the Cutscene state), game over, a scene change, or a scene with no LevelSettings (a menu).
    private bool CanOpenPause()
    {
        GameManager game = GameManager.Instance;
        if (game == null)
        {
            return false;
        }
        if (game.CurrentState == GameState.Cutscene || game.CurrentState == GameState.GameOver)
        {
            return false;
        }
        if (game.SceneLoader != null && game.SceneLoader.IsBusy)
        {
            return false;
        }
        return FindAnyObjectByType<LevelSettings>() != null;
    }

    // Closes the Pause panel. Wire the Resume button here.
    public void Resume()
    {
        if (!HasUIManager()) return;
        UIManager.Instance.Close(pausePanelId);
    }

    // Opens the "Quit to menu?" question. Wire the Quit button here.
    public void AskQuitToMenu()
    {
        if (!HasUIManager()) return;
        UIManager.Instance.Open(confirmPanelId);
    }

    // Closes the question and stays in the game. Wire the No button here.
    public void CancelQuit()
    {
        if (!HasUIManager()) return;
        UIManager.Instance.Close(confirmPanelId);
    }

    // Saves the game, closes every panel, then loads the menu scene. Wire the Yes button here.
    public void ConfirmQuitToMenu()
    {
        GameManager game = GameManager.Instance;
        if (!HasUIManager())
        {
            return;
        }
        if (game == null || game.SceneLoader == null)
        {
            Debug.LogError($"PauseMenuController on '{name}': no GameManager with a SceneLoader found. Make sure the GameSystems prefab is in the scene.", this);
            return;
        }
        if (string.IsNullOrEmpty(menuSceneName))
        {
            Debug.LogError($"PauseMenuController on '{name}': Menu Scene Name is empty. Type the main menu scene's name.", this);
            return;
        }

        // Same rule as opening Pause: only in a level, and not during a scene change.
        if (game.SceneLoader.IsBusy || FindAnyObjectByType<LevelSettings>() == null)
        {
            return;
        }

        // Save first, while the player still stands in the level.
        if (SaveManager.Instance != null)
        {
            SaveManager.Instance.SaveGame();
        }

        // Closing every panel resumes the game, so the next scene does not start frozen.
        // The bag pauses the game by itself, so it is closed by itself too.
        UIManager.Instance.CloseAll();
        InventoryUI inventoryUI = FindAnyObjectByType<InventoryUI>();
        if (inventoryUI != null)
        {
            inventoryUI.Close();
        }
        if (Time.timeScale == 0f)
        {
            Debug.LogWarning($"PauseMenuController on '{name}': the game is still frozen after closing the panels. Another screen (for example a puzzle screen) is still pausing it. Close it before leaving.", this);
        }
        game.SceneLoader.LoadScene(menuSceneName, null);
    }
}
