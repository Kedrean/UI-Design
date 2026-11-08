
using System;
using System.Collections.Generic;
using DG.Tweening;
using Sirenix.OdinInspector;
using UnityEngine;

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

    [Title("Runtime")]
    [ShowInInspector, ReadOnly]
    private UIScreen currentScreen;

    [ShowInInspector, ReadOnly]
    private UIScreen returnScreen;

    private readonly Dictionary<UIScreen, UIScreenPanel> screenLookup = new();

    private bool isTransitioning;

    private void Awake()
    {
        BuildScreenRegistry();
    }

    private void Start()
    {
        foreach (UIScreenPanel screenPanel in screenLookup.Values)
        {
            screenPanel.SetVisibleImmediately(false);
        }

        if (screenLookup.TryGetValue(
            startingScreen, out UIScreenPanel startingPanel))
        {
            startingPanel.SetVisibleImmediately(true);
            currentScreen = startingScreen;
        }
        else
        {
            Debug.LogError(
                $"Starting screen {startingScreen} is not registered."
            );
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
        if (isTransitioning)
            return;

        if (targetScreen == currentScreen)
            return;

        if (!screenLookup.TryGetValue(
            targetScreen, out UIScreenPanel targetPanel))
        {
            Debug.LogError($"Screen {targetScreen} was not found.");
            return;
        }

        if (!screenLookup.TryGetValue(
            currentScreen, out UIScreenPanel currentPanel))
        {
            Debug.LogError($"Current screen {currentScreen} was not found.");
            return;
        }

        isTransitioning = true;

        currentPanel.HideAnimated(transitionDuration);
        targetPanel.ShowAnimated(transitionDuration);

        DOVirtual.DelayedCall(transitionDuration, () =>
        {
            currentScreen = targetScreen;
            isTransitioning = false;

        }).SetUpdate(true);
    }


    public void Play()
    {
        NavigateTo(UIScreen.Tutorial);
    }

    public void OpenMainMenu()
    {
        NavigateTo(UIScreen.MainMenu);
    }

    public void OpenTutorial()
    {
        NavigateTo(UIScreen.Tutorial);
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
        NavigateTo(returnScreen);
    }

    public void ReturnToMainMenu()
    {
        NavigateTo(UIScreen.MainMenu);
    }

    public void QuitApplication()
    {
        Application.Quit();

#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#endif
    }

    [Button("Print Current Screen")]
    private void DebugCurrentScreen()
    {
        Debug.Log($"Current screen: {currentScreen}");
    }
}
