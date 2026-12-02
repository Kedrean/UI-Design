using System;
using System.Collections.Generic;
using DG.Tweening;
using Sirenix.OdinInspector;
using UnityEngine;
using UnityEngine.InputSystem;

public enum UIScreen
{
    MainMenu,
    Tutorial,
    Gameplay,
    Pause,
    Settings,
    Credits
}

public class NavigationManager : MonoBehaviour
{
    public const string TutorialCompletedPrefsKey = "Sunmeadow_TutorialCompleted";

    [Serializable]
    public class ScreenEntry
    {
        [HorizontalGroup("Screen")]
        public UIScreen Screen;

        [HorizontalGroup("Screen")]
        [Required]
        public UIScreenPanel Panel;
    }

    [Title("Screen Registry")]
    [SerializeField, ListDrawerSettings(ShowFoldout = true, DefaultExpandedState = true)]
    private List<ScreenEntry> screens = new();

    [Title("Navigation Settings")]
    [SerializeField]
    private UIScreen startingScreen = UIScreen.MainMenu;

    [SerializeField, MinValue(0.01f)]
    private float transitionDuration = 0.3f;

    [SerializeField]
    private bool showTutorialOnFirstPlay = true;

    [SerializeField]
    private bool keepGameplayVisibleUnderPause = true;

    [SerializeField]
    private bool pauseTimeScaleInPauseMenu = true;

    [Title("Masked Transition")]
    [SerializeField]
    private UITransitionOverlay transitionOverlay;

    [Title("Runtime")]
    [ShowInInspector, ReadOnly]
    private UIScreen currentScreen;

    [ShowInInspector, ReadOnly]
    private UIScreen returnScreen;

    public UIScreen CurrentScreen => currentScreen;
    public bool IsTransitioning => isTransitioning;

    public event Action<UIScreen, UIScreen> OnScreenChanged;
    public event Action OnGameplayRestartRequested;
    public event Action OnTutorialStartRequested;

    private readonly Dictionary<UIScreen, UIScreenPanel> screenLookup = new();

    private bool isTransitioning;
    private Tween activeTransitionTween;
    private bool gameplayBackgroundActive;

    private void Awake()
    {
        BuildScreenRegistry();
    }

    private void Start()
    {
        Time.timeScale = 1f;

        foreach (UIScreenPanel screenPanel in screenLookup.Values)
        {
            screenPanel.SetVisibleImmediately(false);
        }

        if (transitionOverlay != null)
            transitionOverlay.SetClearImmediately();

        if (screenLookup.TryGetValue(startingScreen, out UIScreenPanel startingPanel))
        {
            startingPanel.SetVisibleImmediately(true);
            currentScreen = startingScreen;
            returnScreen = startingScreen;
            OnScreenChanged?.Invoke(currentScreen, currentScreen);
        }
        else
        {
            Debug.LogError($"Starting screen {startingScreen} is not registered.");
        }
    }

    private void Update()
    {
        if (isTransitioning || Keyboard.current == null)
            return;

        if (Keyboard.current.escapeKey.wasPressedThisFrame)
        {
            HandleCancelInput();
        }
    }

    private void HandleCancelInput()
    {
        switch (currentScreen)
        {
            case UIScreen.Gameplay:
                OpenPause();
                break;

            case UIScreen.Pause:
                ResumeGame();
                break;

            case UIScreen.Settings:
            case UIScreen.Credits:
                ReturnFromOverlay();
                break;
        }
    }

    private void BuildScreenRegistry()
    {
        screenLookup.Clear();

        foreach (ScreenEntry entry in screens)
        {
            if (entry.Panel == null)
            {
                Debug.LogError($"Missing panel for {entry.Screen}.");
                continue;
            }

            if (!screenLookup.TryAdd(entry.Screen, entry.Panel))
            {
                Debug.LogError($"Duplicate screen: {entry.Screen}");
            }
        }
    }

    public void NavigateTo(UIScreen targetScreen)
    {
        NavigateTo(targetScreen, useMaskedTransition: false, onMidTransition: null);
    }

    public void NavigateTo(
        UIScreen targetScreen,
        bool useMaskedTransition,
        Action onMidTransition = null)
    {
        if (isTransitioning)
            return;

        if (targetScreen == currentScreen && onMidTransition == null)
            return;

        if (!screenLookup.TryGetValue(targetScreen, out UIScreenPanel targetPanel))
        {
            Debug.LogError($"Screen {targetScreen} was not found.");
            return;
        }

        if (!screenLookup.TryGetValue(currentScreen, out UIScreenPanel currentPanel))
        {
            Debug.LogError($"Current screen {currentScreen} was not found.");
            return;
        }

        isTransitioning = true;
        UIScreen previousScreen = currentScreen;

        if (useMaskedTransition && transitionOverlay != null)
        {
            UIAudioManager.Instance?.PlayTransition();
            transitionOverlay.PlayTransition(
                () =>
                {
                    ApplyScreenSwitchInstant(previousScreen, targetScreen, currentPanel, targetPanel);
                    onMidTransition?.Invoke();
                },
                () =>
                {
                    CompleteNavigation(previousScreen, targetScreen);
                }
            );
            return;
        }

        ApplyScreenSwitchAnimated(previousScreen, targetScreen, currentPanel, targetPanel, onMidTransition);
    }

    private void ApplyScreenSwitchInstant(
        UIScreen previousScreen,
        UIScreen targetScreen,
        UIScreenPanel currentPanel,
        UIScreenPanel targetPanel)
    {
        if (gameplayBackgroundActive &&
            targetScreen != UIScreen.Pause &&
            targetScreen != UIScreen.Settings &&
            targetScreen != UIScreen.Credits &&
            screenLookup.TryGetValue(UIScreen.Gameplay, out UIScreenPanel gameplayPanel) &&
            gameplayPanel != targetPanel)
        {
            gameplayPanel.SetVisibleImmediately(false);
            gameplayBackgroundActive = false;
        }

        if (currentPanel != targetPanel)
            currentPanel.SetVisibleImmediately(false);

        UpdatePauseTimeScale(targetScreen);
        targetPanel.SetVisibleImmediately(true);
    }

    private void ApplyScreenSwitchAnimated(
        UIScreen previousScreen,
        UIScreen targetScreen,
        UIScreenPanel currentPanel,
        UIScreenPanel targetPanel,
        Action onMidTransition)
    {
        bool overlayOnGameplay =
            keepGameplayVisibleUnderPause &&
            previousScreen == UIScreen.Gameplay &&
            targetScreen == UIScreen.Pause;

        bool returningToGameplayFromOverlay =
            gameplayBackgroundActive &&
            targetScreen == UIScreen.Gameplay;

        bool leavingPauseStack =
            gameplayBackgroundActive &&
            targetScreen != UIScreen.Pause &&
            targetScreen != UIScreen.Settings &&
            targetScreen != UIScreen.Credits &&
            targetScreen != UIScreen.Gameplay;

        UpdatePauseTimeScale(targetScreen);
        onMidTransition?.Invoke();

        if (overlayOnGameplay)
        {
            gameplayBackgroundActive = true;
            currentPanel.SetInteractable(false);
            targetPanel.ShowAnimated(transitionDuration);
        }
        else if (returningToGameplayFromOverlay)
        {
            gameplayBackgroundActive = false;
            currentPanel.HideAnimated(transitionDuration);
            targetPanel.SetVisibleImmediately(true);
        }
        else
        {
            if (leavingPauseStack &&
                screenLookup.TryGetValue(UIScreen.Gameplay, out UIScreenPanel gameplayPanel))
            {
                gameplayPanel.HideAnimated(transitionDuration);
                gameplayBackgroundActive = false;
            }

            currentPanel.HideAnimated(transitionDuration);
            targetPanel.ShowAnimated(transitionDuration);
        }

        activeTransitionTween?.Kill();
        activeTransitionTween = DOVirtual.DelayedCall(transitionDuration, () =>
        {
            CompleteNavigation(previousScreen, targetScreen);
        }).SetUpdate(true);
    }

    private void CompleteNavigation(UIScreen previousScreen, UIScreen targetScreen)
    {
        currentScreen = targetScreen;
        isTransitioning = false;
        OnScreenChanged?.Invoke(previousScreen, currentScreen);
    }

    private void UpdatePauseTimeScale(UIScreen targetScreen)
    {
        if (!pauseTimeScaleInPauseMenu)
        {
            Time.timeScale = 1f;
            return;
        }

        bool isPaused =
            targetScreen == UIScreen.Pause ||
            (gameplayBackgroundActive &&
             (targetScreen == UIScreen.Settings || targetScreen == UIScreen.Credits));

        Time.timeScale = isPaused ? 0f : 1f;
    }

    public bool HasCompletedTutorial()
    {
        return PlayerPrefs.GetInt(TutorialCompletedPrefsKey, 0) == 1;
    }

    public void MarkTutorialCompleted()
    {
        PlayerPrefs.SetInt(TutorialCompletedPrefsKey, 1);
        PlayerPrefs.Save();
    }

    public void Play()
    {
        if (showTutorialOnFirstPlay && !HasCompletedTutorial())
        {
            OpenTutorial();
        }
        else
        {
            NavigateTo(UIScreen.Gameplay, useMaskedTransition: true);
        }
    }

    public void OpenMainMenu()
    {
        NavigateTo(UIScreen.MainMenu);
    }

    public void OpenTutorial()
    {
        returnScreen = currentScreen == UIScreen.Tutorial ? returnScreen : currentScreen;
        NavigateTo(UIScreen.Tutorial, useMaskedTransition: true, () =>
        {
            OnTutorialStartRequested?.Invoke();
        });
    }

    public void ReplayTutorial()
    {
        returnScreen = currentScreen;
        NavigateTo(UIScreen.Tutorial, useMaskedTransition: true, () =>
        {
            OnTutorialStartRequested?.Invoke();
        });
    }

    public void StartGameplayFromTutorial()
    {
        MarkTutorialCompleted();
        NavigateTo(UIScreen.Gameplay, useMaskedTransition: true);
    }

    public void OpenGameplay()
    {
        NavigateTo(UIScreen.Gameplay);
    }

    public void OpenPause()
    {
        NavigateTo(UIScreen.Pause);
    }

    public void ResumeGame()
    {
        NavigateTo(UIScreen.Gameplay);
    }

    public void RestartGameplay()
    {
        NavigateTo(UIScreen.Gameplay, useMaskedTransition: true, () =>
        {
            OnGameplayRestartRequested?.Invoke();
        });
    }

    public void OpenSettings()
    {
        returnScreen = currentScreen;
        NavigateTo(UIScreen.Settings);
    }

    public void OpenCredits()
    {
        returnScreen = currentScreen;
        NavigateTo(UIScreen.Credits);
    }

    public void ReturnFromOverlay()
    {
        UIScreen destination = returnScreen == currentScreen ? UIScreen.MainMenu : returnScreen;
        bool needsMaskedTransition = currentScreen == UIScreen.Tutorial;
        NavigateTo(destination, useMaskedTransition: needsMaskedTransition);
    }

    public void ReturnToMainMenu()
    {
        NavigateTo(UIScreen.MainMenu, useMaskedTransition: true);
    }

    public void QuitApplication()
    {
        Application.Quit();

#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#endif
    }

    [Button("Reset FTUE Completed Flag")]
    public void ResetTutorialCompletedFlag()
    {
        PlayerPrefs.DeleteKey(TutorialCompletedPrefsKey);
        PlayerPrefs.Save();
        Debug.Log("FTUE tutorial flag cleared.");
    }

    [Button("Print Current Screen")]
    private void DebugCurrentScreen()
    {
        Debug.Log($"Current screen: {currentScreen}");
    }

    private void OnDestroy()
    {
        activeTransitionTween?.Kill();
        Time.timeScale = 1f;
    }
}
