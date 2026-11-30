// HowToPlayScreen
// Shows the "How To Play" panel once: after the intro cutscene ends (and again after a New Game).
// The panel has a fake loading bar. The Close button stays off until the bar is full, so the
// player cannot skip the instructions without seeing them. Closing it is remembered in the
// global save (SaveManager.HasSeenHowToPlay), so it does not show again on the next start.
// The tween uses unscaled time (SetUpdate(true)) because the panel pauses the game.
//
// Put this on: an object inside UIRoot that stays ACTIVE (for example "HowToPlay"), with the
//   UIPanel on a child of it. A script on the hidden panel itself would not hear the event.
// Assign in Inspector:
//   - Panel: the UIPanel child (tick Pauses Game on it; its On Opened -> HowToPlayScreen.BeginLoading).
//   - Loading Fill: an Image with Image Type = Filled.
//   - Close Button: the Button that closes it (OnClick -> HowToPlayScreen.Dismiss).
//   - Labels: each TMP text with its English and Thai text.
//   - Show After Cutscene Id: the Cutscene Id of the intro CutsceneTrigger.

using System;
using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public class HowToPlayScreen : MonoBehaviour
{
    // One label on the screen and the words it shows.
    [Serializable]
    private class LabelEntry
    {
        [Tooltip("The TextMeshPro text on the panel.")]
        public TMP_Text label;

        [Tooltip("What it says in English and Thai.")]
        public LocalizedString text;
    }

    [Header("Panel")]
    [Tooltip("The UIPanel that holds the screen. Tick Pauses Game on it.")]
    [SerializeField] private UIPanel panel;

    [Tooltip("An Image with Image Type = Filled. It fills from empty to full while loading.")]
    [SerializeField] private Image loadingFill;

    [Tooltip("The Close button. It stays off until the loading bar is full.")]
    [SerializeField] private Button closeButton;

    [Header("When To Show")]
    [Tooltip("The Cutscene Id (set on the CutsceneTrigger) whose end shows this screen. Leave empty to ignore cutscenes.")]
    [SerializeField] private string showAfterCutsceneId = "Intro";

    [Header("Loading Bar")]
    [Tooltip("Seconds the fake loading bar takes to fill.")]
    [SerializeField] private float loadingSeconds = 20f;

    [Tooltip("How the bar moves. Linear fills at a steady speed.")]
    [SerializeField] private Ease loadingEase = Ease.Linear;

    [Header("Text")]
    [Tooltip("Every label on the panel and its English / Thai words.")]
    [SerializeField] private LabelEntry[] labels;

    private Tween loadingTween;

    private void Awake()
    {
        FindPanelIfMissing();
    }

    // If Panel was left empty, use the UIPanel on a child so a missed drag does not break the screen.
    private void FindPanelIfMissing()
    {
        if (panel == null)
        {
            panel = GetComponentInChildren<UIPanel>(true);
        }
    }

    private void OnEnable()
    {
        GameEvents.OnCutsceneEnded += HandleCutsceneEnded;
        GameEvents.OnLanguageChanged += RefreshLabels;
    }

    private void OnDisable()
    {
        GameEvents.OnCutsceneEnded -= HandleCutsceneEnded;
        GameEvents.OnLanguageChanged -= RefreshLabels;
        KillTween();
    }

    // True when the screen should open: the right cutscene ended and the player has not seen it yet.
    // Public and static so it can be tested without a scene.
    public static bool ShouldShow(bool hasSeen, string endedCutsceneId, string wantedCutsceneId)
    {
        if (hasSeen || string.IsNullOrEmpty(wantedCutsceneId))
        {
            return false;
        }
        return endedCutsceneId == wantedCutsceneId;
    }

    // Opens the screen if this is the cutscene we wait for and it was not seen yet.
    private void HandleCutsceneEnded(string cutsceneId)
    {
        bool hasSeen = SaveManager.Instance != null && SaveManager.Instance.HasSeenHowToPlay;
        Debug.Log($"HowToPlayScreen on '{name}': cutscene ended with id '{cutsceneId}'. Waiting for id '{showAfterCutsceneId}'. Already seen: {hasSeen}.", this);
        if (ShouldShow(hasSeen, cutsceneId, showAfterCutsceneId))
        {
            Show();
        }
        else if (hasSeen && cutsceneId == showAfterCutsceneId)
        {
            Debug.Log($"HowToPlayScreen on '{name}': not shown because it was already seen. Press New Game to see it again.", this);
        }
    }

    // Opens the panel. Can also be called from a UnityEvent for another moment.
    public void Show()
    {
        FindPanelIfMissing();
        if (panel == null)
        {
            Debug.LogError($"HowToPlayScreen on '{name}': Panel is not assigned. Drag the UIPanel child here.", this);
            return;
        }
        panel.Open();
    }

    // Fills the loading bar, then turns the Close button on. Wired to the panel's On Opened event.
    public void BeginLoading()
    {
        RefreshLabels();
        if (loadingFill == null || closeButton == null)
        {
            Debug.LogError($"HowToPlayScreen on '{name}': Loading Fill or Close Button is not assigned. Drag them in the Inspector.", this);
            return;
        }

        KillTween();
        loadingFill.fillAmount = 0f;
        closeButton.interactable = false;

        // Unscaled time on purpose: the panel pauses the game while it is open.
        loadingTween = DOTween.To(() => loadingFill.fillAmount, value => loadingFill.fillAmount = value, 1f, loadingSeconds)
            .SetEase(loadingEase)
            .SetUpdate(true)
            .SetLink(gameObject)
            .OnComplete(HandleLoadingComplete);
    }

    // Closes the screen and remembers it was seen. Wired to the Close button.
    public void Dismiss()
    {
        if (closeButton != null && !closeButton.interactable)
        {
            return; // Still loading.
        }

        KillTween();
        FindPanelIfMissing();
        if (SaveManager.Instance != null)
        {
            SaveManager.Instance.MarkHowToPlaySeen();
        }
        if (panel != null)
        {
            panel.Close();
        }
    }

    // The bar is full: the player may close the screen. Select the button for gamepads.
    private void HandleLoadingComplete()
    {
        closeButton.interactable = true;
        if (EventSystem.current != null)
        {
            EventSystem.current.SetSelectedGameObject(closeButton.gameObject);
        }
    }

    // Writes every label in the current language.
    private void RefreshLabels()
    {
        if (labels == null || GameManager.Instance == null || GameManager.Instance.Localization == null)
        {
            return;
        }

        foreach (LabelEntry entry in labels)
        {
            if (entry.label != null && entry.text != null)
            {
                entry.label.text = GameManager.Instance.Localization.Get(entry.text);
            }
        }
    }

    private void KillTween()
    {
        if (loadingTween != null)
        {
            loadingTween.Kill();
            loadingTween = null;
        }
    }
}
