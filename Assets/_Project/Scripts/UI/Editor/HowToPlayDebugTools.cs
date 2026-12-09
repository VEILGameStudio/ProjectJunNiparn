// HowToPlayDebugTools
// Editor menu item for the team to test the How To Play screen again.
//   Tools > JunNiparn > Debug > Reset How To Play Seen
//       Sets "has seen How To Play" back to false, so the screen shows again after the intro cutscene.
//       Nothing here runs in a built game.
//
// Put this on: nothing. It lives in an Editor folder and only adds a menu item.
// Assign in Inspector: nothing.

using System.IO;
using UnityEditor;
using UnityEngine;

public static class HowToPlayDebugTools
{
    private const string SettingsFileName = "settings.json";

    // Clears the flag. While playing it goes through SaveManager; otherwise it edits settings.json.
    [MenuItem("Tools/JunNiparn/Debug/Reset How To Play Seen")]
    private static void ResetHowToPlaySeen()
    {
        if (Application.isPlaying)
        {
            if (SaveManager.Instance == null)
            {
                Debug.LogError("HowToPlayDebugTools: SaveManager is not in the scene. Start the game from a scene that has GameSystems.");
                return;
            }

            SaveManager.Instance.ResetHowToPlaySeen();
            Debug.Log("HowToPlayDebugTools: How To Play will show again after the intro cutscene.");
            return;
        }

        string path = Path.Combine(Application.persistentDataPath, SettingsFileName);
        if (!File.Exists(path))
        {
            Debug.Log("HowToPlayDebugTools: there is no settings file yet, so the screen will show. Nothing to reset.");
            return;
        }

        SettingsSaveData settings = JsonUtility.FromJson<SettingsSaveData>(File.ReadAllText(path));
        if (settings == null)
        {
            Debug.LogError($"HowToPlayDebugTools: could not read {path}.");
            return;
        }

        settings.hasSeenHowToPlay = false;
        File.WriteAllText(path, JsonUtility.ToJson(settings, true));
        Debug.Log("HowToPlayDebugTools: reset done. How To Play will show again after the intro cutscene.");
    }
}
