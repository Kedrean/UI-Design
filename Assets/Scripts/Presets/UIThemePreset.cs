using Sirenix.OdinInspector;
using TMPro;
using UnityEngine;

[CreateAssetMenu(fileName = "UIThemePreset", menuName = "Sunmeadow/UI Theme Preset")]
public class UIThemePreset : ScriptableObject
{
    [Title("Game Identity")]
    public string gameTitle = "Sunmeadow Valley";
    public string gameGenre = "Cozy 3D Isometric Farming & Homestead Sim";
    [TextArea(2, 4)]
    public string shortDescription = "Cultivate sunlit plots, tend seasonal turnips and golden carrots, fulfill daily village chores, and restore a peaceful hillside homestead.";
    public string targetAudience = "Casual & Cozy Game Fans (Ages 10+, fans of Harvest Moon & Stardew Valley)";

    [Title("60-30-10 Color Theory Palette")]
    [LabelText("60% Surface - Parchment")]
    public Color parchmentSurface = new Color(0.98f, 0.953f, 0.89f, 1f);

    [LabelText("60% Surface - Warm Sand")]
    public Color sandSurface = new Color(0.937f, 0.886f, 0.776f, 1f);

    [LabelText("30% Structural - Meadow Sage")]
    public Color meadowSage = new Color(0.31f, 0.467f, 0.282f, 1f);

    [LabelText("30% Structural - Warm Oak")]
    public Color warmOak = new Color(0.42f, 0.298f, 0.208f, 1f);

    [LabelText("10% Accent - Honey Amber")]
    public Color honeyAmber = new Color(0.91f, 0.659f, 0.22f, 1f);

    [LabelText("10% Accent - Terracotta Coral")]
    public Color terracottaCoral = new Color(0.851f, 0.42f, 0.263f, 1f);

    [LabelText("Accent - Brook Blue")]
    public Color brookBlue = new Color(0.306f, 0.659f, 0.871f, 1f);

    [Title("Typography & Contrast Colors")]
    public Color inkPrimary = new Color(0.184f, 0.141f, 0.114f, 1f);
    public Color inkMuted = new Color(0.42f, 0.34f, 0.28f, 1f);
    public Color inkOnDark = new Color(1f, 0.992f, 0.969f, 1f);

    [Title("Swap-Ready Fonts")]
    public TMP_FontAsset headingFont;
    public TMP_FontAsset bodyFont;

    [Title("Swap-Ready UI Sprites")]
    public Sprite panelParchmentSprite;
    public Sprite woodHeaderSprite;
    public Sprite buttonRoundedSprite;
    public Sprite slotFrameSprite;
    public Sprite barTrackSprite;
    public Sprite barFillSprite;
    public Sprite circleSprite;
    public Sprite transitionMaskSprite;
    public Sprite sliderHandleSprite;
    public Sprite checkmarkSprite;
}
