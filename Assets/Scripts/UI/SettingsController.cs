using DG.Tweening;
using Sirenix.OdinInspector;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class SettingsController : MonoBehaviour
{
    private const string FullscreenPrefsKey = "Sunmeadow_Fullscreen";
    private const string QualityPrefsKey = "Sunmeadow_QualityLevel";

    [Title("Navigation")]
    [SerializeField] private NavigationManager navigationManager;

    [Title("Audio Controls")]
    [SerializeField] private Slider masterVolumeSlider;
    [SerializeField] private TMP_Text masterVolumeValueText;
    [SerializeField] private Slider musicVolumeSlider;
    [SerializeField] private TMP_Text musicVolumeValueText;
    [SerializeField] private Slider sfxVolumeSlider;
    [SerializeField] private TMP_Text sfxVolumeValueText;

    [Title("Display Controls")]
    [SerializeField] private Toggle fullscreenToggle;
    [SerializeField] private TMP_Dropdown qualityDropdown;
    [SerializeField] private TMP_Text statusToastText;

    private Tween statusFadeTween;

    private void Awake()
    {
        PopulateQualityOptions();
        RegisterListeners();
    }

    private void OnEnable()
    {
        SyncUIFromPreferences();

        if (statusToastText != null)
            statusToastText.alpha = 0f;
    }

    private void OnDisable()
    {
        statusFadeTween?.Kill();
    }

    private void PopulateQualityOptions()
    {
        if (qualityDropdown == null)
            return;

        qualityDropdown.ClearOptions();
        var options = new System.Collections.Generic.List<string>(QualitySettings.names);
        if (options.Count == 0)
            options.Add("Standard");

        qualityDropdown.AddOptions(options);
    }

    private void RegisterListeners()
    {
        if (masterVolumeSlider != null)
            masterVolumeSlider.onValueChanged.AddListener(OnMasterVolumeChanged);

        if (musicVolumeSlider != null)
            musicVolumeSlider.onValueChanged.AddListener(OnMusicVolumeChanged);

        if (sfxVolumeSlider != null)
            sfxVolumeSlider.onValueChanged.AddListener(OnSfxVolumeChanged);

        if (fullscreenToggle != null)
            fullscreenToggle.onValueChanged.AddListener(OnFullscreenChanged);

        if (qualityDropdown != null)
            qualityDropdown.onValueChanged.AddListener(OnQualityChanged);
    }

    private void SyncUIFromPreferences()
    {
        float master = PlayerPrefs.GetFloat(UIAudioManager.MasterVolumeKey, 0.85f);
        float music = PlayerPrefs.GetFloat(UIAudioManager.MusicVolumeKey, 0.7f);
        float sfx = PlayerPrefs.GetFloat(UIAudioManager.SfxVolumeKey, 0.85f);
        bool isFullscreen = PlayerPrefs.GetInt(FullscreenPrefsKey, Screen.fullScreen ? 1 : 0) == 1;
        int quality = Mathf.Clamp(
            PlayerPrefs.GetInt(QualityPrefsKey, QualitySettings.GetQualityLevel()),
            0,
            Mathf.Max(0, QualitySettings.names.Length - 1)
        );

        if (masterVolumeSlider != null)
            masterVolumeSlider.SetValueWithoutNotify(master);
        if (musicVolumeSlider != null)
            musicVolumeSlider.SetValueWithoutNotify(music);
        if (sfxVolumeSlider != null)
            sfxVolumeSlider.SetValueWithoutNotify(sfx);
        if (fullscreenToggle != null)
            fullscreenToggle.SetIsOnWithoutNotify(isFullscreen);
        if (qualityDropdown != null)
            qualityDropdown.SetValueWithoutNotify(quality);

        UpdatePercentageLabels(master, music, sfx);
    }

    private void UpdatePercentageLabels(float master, float music, float sfx)
    {
        if (masterVolumeValueText != null)
            masterVolumeValueText.text = $"{Mathf.RoundToInt(master * 100f)}%";

        if (musicVolumeValueText != null)
            musicVolumeValueText.text = $"{Mathf.RoundToInt(music * 100f)}%";

        if (sfxVolumeValueText != null)
            sfxVolumeValueText.text = $"{Mathf.RoundToInt(sfx * 100f)}%";
    }

    public void OnMasterVolumeChanged(float value)
    {
        UIAudioManager.Instance?.SetMasterVolume(value);
        if (masterVolumeValueText != null)
            masterVolumeValueText.text = $"{Mathf.RoundToInt(value * 100f)}%";
    }

    public void OnMusicVolumeChanged(float value)
    {
        UIAudioManager.Instance?.SetMusicVolume(value);
        if (musicVolumeValueText != null)
            musicVolumeValueText.text = $"{Mathf.RoundToInt(value * 100f)}%";
    }

    public void OnSfxVolumeChanged(float value)
    {
        UIAudioManager.Instance?.SetSfxVolume(value);
        if (sfxVolumeValueText != null)
            sfxVolumeValueText.text = $"{Mathf.RoundToInt(value * 100f)}%";
    }

    public void OnFullscreenChanged(bool isFullscreen)
    {
        Screen.fullScreen = isFullscreen;
        PlayerPrefs.SetInt(FullscreenPrefsKey, isFullscreen ? 1 : 0);
        PlayerPrefs.Save();
        ShowStatusMessage(isFullscreen ? "Display set to Fullscreen" : "Display set to Windowed");
    }

    public void OnQualityChanged(int index)
    {
        if (index >= 0 && index < QualitySettings.names.Length)
        {
            QualitySettings.SetQualityLevel(index, true);
            PlayerPrefs.SetInt(QualityPrefsKey, index);
            PlayerPrefs.Save();
            ShowStatusMessage($"Quality: {QualitySettings.names[index]}");
        }
    }

    public void ResetToDefaults()
    {
        UIAudioManager.Instance?.SetMasterVolume(0.85f);
        UIAudioManager.Instance?.SetMusicVolume(0.7f);
        UIAudioManager.Instance?.SetSfxVolume(0.85f);

        int defaultQuality = Mathf.Max(0, QualitySettings.names.Length - 1);
        QualitySettings.SetQualityLevel(defaultQuality, true);

        PlayerPrefs.SetInt(QualityPrefsKey, defaultQuality);
        PlayerPrefs.SetInt(FullscreenPrefsKey, 1);
        PlayerPrefs.Save();

        SyncUIFromPreferences();
        ShowStatusMessage("Settings restored to cozy defaults!");
    }

    public void ReplayTutorialFromSettings()
    {
        if (navigationManager != null)
            navigationManager.ReplayTutorial();
    }

    private void ShowStatusMessage(string message)
    {
        if (statusToastText == null)
            return;

        statusFadeTween?.Kill();
        statusToastText.text = message;
        statusToastText.alpha = 1f;
        statusFadeTween = DOTween.To(
                () => statusToastText.alpha,
                a => statusToastText.alpha = a,
                0f,
                0.5f
            )
            .SetDelay(1.4f)
            .SetUpdate(true);
    }
}
