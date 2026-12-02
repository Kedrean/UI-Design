using System.Collections.Generic;
using Sirenix.OdinInspector;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class UIThemeApplier : MonoBehaviour
{
    [Title("Swap-Ready Preset")]
    [SerializeField, Required] private UIThemePreset themePreset;
    [SerializeField] private bool applyOnAwake = true;

    [Title("Categorized Targets")]
    [SerializeField] private List<Image> parchmentPanels = new();
    [SerializeField] private List<Image> woodHeaders = new();
    [SerializeField] private List<Image> primaryButtons = new();
    [SerializeField] private List<Image> secondaryButtons = new();
    [SerializeField] private List<TMP_Text> headingTexts = new();
    [SerializeField] private List<TMP_Text> bodyTexts = new();
    [SerializeField] private List<TMP_Text> darkButtonTexts = new();

    private void Awake()
    {
        if (applyOnAwake)
            ApplyTheme();
    }

    [Button("Apply Theme Preset")]
    public void ApplyTheme()
    {
        if (themePreset == null)
            return;

        ApplyImageStyle(parchmentPanels, themePreset.panelParchmentSprite, themePreset.parchmentSurface);
        ApplyImageStyle(woodHeaders, themePreset.woodHeaderSprite, themePreset.warmOak);
        ApplyButtonStyle(primaryButtons, themePreset.buttonRoundedSprite, themePreset.meadowSage);
        ApplyButtonStyle(secondaryButtons, themePreset.buttonRoundedSprite, themePreset.sandSurface);

        ApplyTextStyle(headingTexts, themePreset.headingFont, themePreset.inkPrimary);
        ApplyTextStyle(bodyTexts, themePreset.bodyFont, themePreset.inkPrimary);
        ApplyTextStyle(darkButtonTexts, themePreset.headingFont, themePreset.inkOnDark);
    }

    private static void ApplyImageStyle(List<Image> images, Sprite sprite, Color tint)
    {
        if (images == null)
            return;

        for (int i = 0; i < images.Count; i++)
        {
            Image img = images[i];
            if (img == null)
                continue;

            if (sprite != null)
                img.sprite = sprite;

            img.color = tint;
        }
    }

    private static void ApplyButtonStyle(List<Image> images, Sprite sprite, Color baseColor)
    {
        if (images == null)
            return;

        Color hover = Color.Lerp(baseColor, Color.white, 0.16f);
        Color pressed = Color.Lerp(baseColor, Color.black, 0.16f);

        for (int i = 0; i < images.Count; i++)
        {
            Image img = images[i];
            if (img == null)
                continue;

            if (sprite != null)
                img.sprite = sprite;

            img.color = baseColor;

            UIButtonFeedback feedback = img.GetComponent<UIButtonFeedback>();
            if (feedback != null)
                feedback.ApplyPalette(baseColor, hover, pressed);
        }
    }

    private static void ApplyTextStyle(List<TMP_Text> texts, TMP_FontAsset font, Color color)
    {
        if (texts == null)
            return;

        for (int i = 0; i < texts.Count; i++)
        {
            TMP_Text txt = texts[i];
            if (txt == null)
                continue;

            if (font != null)
                txt.font = font;

            txt.color = color;
        }
    }
}
