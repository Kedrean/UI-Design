using System;
using System.Collections.Generic;
using Sirenix.OdinInspector;
using UnityEngine;

public enum FarmToolType
{
    Hoe,
    WateringCan,
    TurnipSeeds,
    CarrotSeeds
}

public enum CropType
{
    None,
    Turnip,
    Carrot
}

[CreateAssetMenu(fileName = "FarmCatalogPreset", menuName = "Sunmeadow/Farm Catalog Preset")]
public class FarmCatalogPreset : ScriptableObject
{
    [Serializable]
    public class ToolDefinition
    {
        public FarmToolType toolType;
        public string displayName;
        public string actionHint;
        public Sprite icon;
        public Color accentColor = Color.white;
        public int staminaCost = 5;
    }

    [Serializable]
    public class CropDefinition
    {
        public CropType cropType;
        public string cropName;
        public Sprite icon;
        public int sellValue = 25;
        public float growthSeconds = 6f;
        public Color cropTint = Color.white;
    }

    [Title("Swap-Ready Tool & Seed Presets")]
    [ListDrawerSettings(ShowFoldout = true, DefaultExpandedState = true)]
    public List<ToolDefinition> tools = new();

    [Title("Swap-Ready Crop Presets")]
    [ListDrawerSettings(ShowFoldout = true, DefaultExpandedState = true)]
    public List<CropDefinition> crops = new();

    [Title("Swap-Ready HUD Icons")]
    public Sprite coinIcon;
    public Sprite staminaIcon;
    public Sprite sunIcon;
    public Sprite choreIcon;
    public Sprite pauseIcon;
    public Sprite settingsIcon;
    public Sprite tutorialIcon;

    public ToolDefinition GetTool(FarmToolType type)
    {
        for (int i = 0; i < tools.Count; i++)
        {
            if (tools[i].toolType == type)
                return tools[i];
        }

        return null;
    }

    public CropDefinition GetCrop(CropType type)
    {
        for (int i = 0; i < crops.Count; i++)
        {
            if (crops[i].cropType == type)
                return crops[i];
        }

        return null;
    }
}
