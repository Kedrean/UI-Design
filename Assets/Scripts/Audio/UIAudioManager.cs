using Sirenix.OdinInspector;
using UnityEngine;

[RequireComponent(typeof(AudioSource))]
public class UIAudioManager : MonoBehaviour
{
    public const string MasterVolumeKey = "Sunmeadow_MasterVolume";
    public const string MusicVolumeKey = "Sunmeadow_MusicVolume";
    public const string SfxVolumeKey = "Sunmeadow_SfxVolume";

    public static UIAudioManager Instance { get; private set; }

    [Title("Audio Sources")]
    [SerializeField, Required]
    private AudioSource sfxSource;

    [Title("Swap-Ready UI & Gameplay Clips")]
    [SerializeField] private AudioClip hoverClip;
    [SerializeField] private AudioClip clickClip;
    [SerializeField] private AudioClip harvestClip;
    [SerializeField] private AudioClip waterClip;
    [SerializeField] private AudioClip transitionClip;

    [Title("Volume Settings")]
    [SerializeField, Range(0f, 1f)] private float masterVolume = 0.85f;
    [SerializeField, Range(0f, 1f)] private float musicVolume = 0.7f;
    [SerializeField, Range(0f, 1f)] private float sfxVolume = 0.85f;

    public float MasterVolume => masterVolume;
    public float MusicVolume => musicVolume;
    public float SfxVolume => sfxVolume;

    private void Reset()
    {
        sfxSource = GetComponent<AudioSource>();
    }

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;

        if (sfxSource == null)
            sfxSource = GetComponent<AudioSource>();

        if (sfxSource != null)
        {
            sfxSource.playOnAwake = false;
            sfxSource.spatialBlend = 0f;
        }

        LoadVolumePreferences();
    }

    public void LoadVolumePreferences()
    {
        masterVolume = PlayerPrefs.GetFloat(MasterVolumeKey, 0.85f);
        musicVolume = PlayerPrefs.GetFloat(MusicVolumeKey, 0.7f);
        sfxVolume = PlayerPrefs.GetFloat(SfxVolumeKey, 0.85f);
        ApplyVolumes();
    }

    public void SetMasterVolume(float value)
    {
        masterVolume = Mathf.Clamp01(value);
        PlayerPrefs.SetFloat(MasterVolumeKey, masterVolume);
        ApplyVolumes();
    }

    public void SetMusicVolume(float value)
    {
        musicVolume = Mathf.Clamp01(value);
        PlayerPrefs.SetFloat(MusicVolumeKey, musicVolume);
        ApplyVolumes();
    }

    public void SetSfxVolume(float value)
    {
        sfxVolume = Mathf.Clamp01(value);
        PlayerPrefs.SetFloat(SfxVolumeKey, sfxVolume);
        ApplyVolumes();
    }

    private void ApplyVolumes()
    {
        AudioListener.volume = masterVolume;
    }

    public void PlayHover()
    {
        PlayOneShot(hoverClip, 0.45f);
    }

    public void PlayClick()
    {
        PlayOneShot(clickClip, 0.75f);
    }

    public void PlayHarvest()
    {
        PlayOneShot(harvestClip, 0.85f);
    }

    public void PlayWater()
    {
        PlayOneShot(waterClip, 0.75f);
    }

    public void PlayTransition()
    {
        PlayOneShot(transitionClip, 0.65f);
    }

    private void PlayOneShot(AudioClip clip, float scale)
    {
        if (clip == null || sfxSource == null)
            return;

        float effective = Mathf.Clamp01(sfxVolume * scale);
        if (effective <= 0.001f)
            return;

        sfxSource.PlayOneShot(clip, effective);
    }

    private void OnDestroy()
    {
        if (Instance == this)
            Instance = null;
    }
}
