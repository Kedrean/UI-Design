using System;
using System.Collections.Generic;
using Sirenix.OdinInspector;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

public class FarmSimulationManager : MonoBehaviour
{
    [Title("Core References")]
    [SerializeField, Required] private NavigationManager navigationManager;
    [SerializeField, Required] private FarmCatalogPreset catalogPreset;
    [SerializeField] private Camera worldCamera;

    [Title("Farm Plots")]
    [SerializeField, ListDrawerSettings(ShowFoldout = true, DefaultExpandedState = true)]
    private List<IsometricFarmPlot> farmPlots = new();

    [Title("Simulation Settings")]
    [SerializeField] private int maxStamina = 100;
    [SerializeField] private int startingCoins = 50;
    [SerializeField] private int startingTurnipSeeds = 6;
    [SerializeField] private int startingCarrotSeeds = 4;
    [SerializeField] private float minutesPerRealSecond = 8f;

    [Title("Runtime State")]
    [ShowInInspector, ReadOnly] public int DayNumber { get; private set; } = 1;
    [ShowInInspector, ReadOnly] public float TimeOfDayMinutes { get; private set; } = 390f; // 6:30 AM
    [ShowInInspector, ReadOnly] public int CurrentStamina { get; private set; }
    [ShowInInspector, ReadOnly] public int Coins { get; private set; }
    [ShowInInspector, ReadOnly] public int TurnipSeeds { get; private set; }
    [ShowInInspector, ReadOnly] public int CarrotSeeds { get; private set; }
    [ShowInInspector, ReadOnly] public int HarvestedTurnips { get; private set; }
    [ShowInInspector, ReadOnly] public int HarvestedCarrots { get; private set; }
    [ShowInInspector, ReadOnly] public FarmToolType SelectedTool { get; private set; } = FarmToolType.Hoe;
    [ShowInInspector, ReadOnly] public int SelectedPlotIndex { get; private set; }

    public int MaxStamina => maxStamina;
    public int ChoreTargetCount { get; private set; } = 3;
    public int ChoreCurrentCount { get; private set; }
    public int ChoreLevel { get; private set; } = 1;

    public event Action OnStateChanged;
    public event Action<string, Color> OnToastTriggered;
    public event Action<int> OnCoinsEarned;

    private static readonly Color ToastSuccessColor = new Color(0.31f, 0.467f, 0.282f, 1f);
    private static readonly Color ToastAmberColor = new Color(0.84f, 0.54f, 0.16f, 1f);
    private static readonly Color ToastAlertColor = new Color(0.851f, 0.42f, 0.263f, 1f);

    private void Awake()
    {
        if (worldCamera == null)
            worldCamera = Camera.main;

        ResetSimulation(notify: false);
    }

    private void OnEnable()
    {
        if (navigationManager != null)
            navigationManager.OnGameplayRestartRequested += HandleRestartRequested;
    }

    private void OnDisable()
    {
        if (navigationManager != null)
            navigationManager.OnGameplayRestartRequested -= HandleRestartRequested;
    }

    private void Start()
    {
        UpdateSelectedPlotHighlight();
        OnStateChanged?.Invoke();
    }

    private void Update()
    {
        if (navigationManager == null || navigationManager.CurrentScreen != UIScreen.Gameplay)
            return;

        if (Time.timeScale <= 0f)
            return;

        AdvanceClockAndCrops(Time.deltaTime);
        HandleKeyboardShortcuts();
        HandlePointerPlotSelection();
    }

    private void AdvanceClockAndCrops(float deltaTime)
    {
        TimeOfDayMinutes += deltaTime * minutesPerRealSecond;
        if (TimeOfDayMinutes >= 1320f) // 10:00 PM wrap gentle loop
            TimeOfDayMinutes = 1320f;

        bool anyMatured = false;
        for (int i = 0; i < farmPlots.Count; i++)
        {
            IsometricFarmPlot plot = farmPlots[i];
            if (plot == null)
                continue;

            PlotStage before = plot.Stage;
            plot.AdvanceGrowth(deltaTime);
            if (before == PlotStage.Watered && plot.Stage == PlotStage.ReadyToHarvest)
                anyMatured = true;
        }

        if (anyMatured)
        {
            UIAudioManager.Instance?.PlayHarvest();
            OnToastTriggered?.Invoke("A crop is ripe and ready to harvest!", ToastSuccessColor);
        }

        OnStateChanged?.Invoke();
    }

    private void HandleKeyboardShortcuts()
    {
        Keyboard kb = Keyboard.current;
        if (kb == null)
            return;

        if (kb.digit1Key.wasPressedThisFrame) SelectTool(FarmToolType.Hoe);
        else if (kb.digit2Key.wasPressedThisFrame) SelectTool(FarmToolType.WateringCan);
        else if (kb.digit3Key.wasPressedThisFrame) SelectTool(FarmToolType.TurnipSeeds);
        else if (kb.digit4Key.wasPressedThisFrame) SelectTool(FarmToolType.CarrotSeeds);
        else if (kb.spaceKey.wasPressedThisFrame || kb.eKey.wasPressedThisFrame)
            WorkSelectedPlot();
    }

    private void HandlePointerPlotSelection()
    {
        Mouse mouse = Mouse.current;
        if (mouse == null || worldCamera == null)
            return;

        if (!mouse.leftButton.wasPressedThisFrame)
            return;

        if (EventSystem.current != null && EventSystem.current.IsPointerOverGameObject())
            return;

        Ray ray = worldCamera.ScreenPointToRay(mouse.position.ReadValue());
        if (Physics.Raycast(ray, out RaycastHit hit, 100f))
        {
            IsometricFarmPlot plot = hit.collider.GetComponentInParent<IsometricFarmPlot>();
            if (plot != null)
            {
                int index = farmPlots.IndexOf(plot);
                if (index >= 0)
                {
                    SelectedPlotIndex = index;
                    UpdateSelectedPlotHighlight();
                    InteractWithPlot(plot);
                }
            }
        }
    }

    private void HandleRestartRequested()
    {
        ResetSimulation(notify: true);
        OnToastTriggered?.Invoke("Homestead reset! Fresh morning on Day 1.", ToastAmberColor);
    }

    public void ResetSimulation(bool notify = true)
    {
        DayNumber = 1;
        TimeOfDayMinutes = 390f;
        CurrentStamina = maxStamina;
        Coins = startingCoins;
        TurnipSeeds = startingTurnipSeeds;
        CarrotSeeds = startingCarrotSeeds;
        HarvestedTurnips = 0;
        HarvestedCarrots = 0;
        SelectedTool = FarmToolType.Hoe;
        SelectedPlotIndex = 0;
        ChoreLevel = 1;
        ChoreTargetCount = 3;
        ChoreCurrentCount = 0;

        for (int i = 0; i < farmPlots.Count; i++)
        {
            if (farmPlots[i] != null)
                farmPlots[i].ResetPlot(animate: false);
        }

        // Pre-till two plots so the valley immediately looks alive and inviting
        if (farmPlots.Count > 1 && farmPlots[0] != null)
            farmPlots[0].Till();

        UpdateSelectedPlotHighlight();

        if (notify)
            OnStateChanged?.Invoke();
    }

    public void SelectTool(FarmToolType toolType)
    {
        SelectedTool = toolType;
        UIAudioManager.Instance?.PlayClick();
        OnStateChanged?.Invoke();
    }

    public void SelectToolByIndex(int index)
    {
        if (index >= 0 && index <= 3)
            SelectTool((FarmToolType)index);
    }

    public void CycleSelectedPlot()
    {
        if (farmPlots.Count == 0)
            return;

        SelectedPlotIndex = (SelectedPlotIndex + 1) % farmPlots.Count;
        UpdateSelectedPlotHighlight();
        UIAudioManager.Instance?.PlayHover();
        OnStateChanged?.Invoke();
    }

    public void WorkSelectedPlot()
    {
        if (farmPlots.Count == 0)
            return;

        SelectedPlotIndex = Mathf.Clamp(SelectedPlotIndex, 0, farmPlots.Count - 1);
        IsometricFarmPlot plot = farmPlots[SelectedPlotIndex];
        if (plot != null)
            InteractWithPlot(plot);
    }

    public void InteractWithPlot(IsometricFarmPlot plot)
    {
        if (plot == null)
            return;

        // Harvesting works regardless of active tool!
        if (plot.Stage == PlotStage.ReadyToHarvest)
        {
            CropType harvested = plot.Harvest();
            if (harvested == CropType.Turnip)
            {
                HarvestedTurnips++;
                AdvanceChoreProgress(1);
                UIAudioManager.Instance?.PlayHarvest();
                OnToastTriggered?.Invoke("Harvested a fresh Turnip! (+1 Basket)", ToastSuccessColor);
            }
            else if (harvested == CropType.Carrot)
            {
                HarvestedCarrots++;
                AdvanceChoreProgress(1);
                UIAudioManager.Instance?.PlayHarvest();
                OnToastTriggered?.Invoke("Harvested a Golden Carrot! (+1 Basket)", ToastSuccessColor);
            }

            OnStateChanged?.Invoke();
            return;
        }

        int staminaCost = GetToolStaminaCost(SelectedTool);
        if (CurrentStamina < staminaCost)
        {
            OnToastTriggered?.Invoke("Low Vitality! Rest for the Night to recover.", ToastAlertColor);
            return;
        }

        switch (SelectedTool)
        {
            case FarmToolType.Hoe:
                if (plot.Till())
                {
                    SpendStamina(staminaCost);
                    UIAudioManager.Instance?.PlayClick();
                    OnToastTriggered?.Invoke("Soil tilled! Switch to Seeds (3 or 4) to plant.", ToastSuccessColor);
                }
                else
                {
                    OnToastTriggered?.Invoke("This plot is already tilled or growing.", ToastAmberColor);
                }
                break;

            case FarmToolType.WateringCan:
                if (plot.Water())
                {
                    SpendStamina(staminaCost);
                    UIAudioManager.Instance?.PlayWater();
                    OnToastTriggered?.Invoke("Watered sprout! Watch it grow or Rest overnight.", ToastSuccessColor);
                }
                else
                {
                    OnToastTriggered?.Invoke("Plant seeds first before watering this plot.", ToastAmberColor);
                }
                break;

            case FarmToolType.TurnipSeeds:
                if (TryPlantSeed(plot, CropType.Turnip, TurnipSeeds, staminaCost))
                    TurnipSeeds--;
                break;

            case FarmToolType.CarrotSeeds:
                if (TryPlantSeed(plot, CropType.Carrot, CarrotSeeds, staminaCost))
                    CarrotSeeds--;
                break;
        }

        OnStateChanged?.Invoke();
    }

    private bool TryPlantSeed(IsometricFarmPlot plot, CropType cropType, int availableSeeds, int staminaCost)
    {
        if (availableSeeds <= 0)
        {
            OnToastTriggered?.Invoke("Out of seeds! Sell harvest to restock pouches.", ToastAlertColor);
            return false;
        }

        float growTime = catalogPreset != null && catalogPreset.GetCrop(cropType) != null
            ? catalogPreset.GetCrop(cropType).growthSeconds
            : 5f;

        if (plot.Plant(cropType, growTime))
        {
            SpendStamina(staminaCost);
            UIAudioManager.Instance?.PlayClick();
            OnToastTriggered?.Invoke($"Planted {cropType} seed! Water it with (2).", ToastSuccessColor);
            return true;
        }
        else
        {
            OnToastTriggered?.Invoke("Till grassy soil with the Hoe (1) first!", ToastAmberColor);
            return false;
        }
    }

    public void SellAllHarvest()
    {
        int turnipPrice = catalogPreset != null && catalogPreset.GetCrop(CropType.Turnip) != null
            ? catalogPreset.GetCrop(CropType.Turnip).sellValue
            : 25;

        int carrotPrice = catalogPreset != null && catalogPreset.GetCrop(CropType.Carrot) != null
            ? catalogPreset.GetCrop(CropType.Carrot).sellValue
            : 40;

        int totalItems = HarvestedTurnips + HarvestedCarrots;
        if (totalItems <= 0)
        {
            OnToastTriggered?.Invoke("Basket is empty — harvest ripe crops first!", ToastAmberColor);
            return;
        }

        int earned = (HarvestedTurnips * turnipPrice) + (HarvestedCarrots * carrotPrice);
        Coins += earned;
        HarvestedTurnips = 0;
        HarvestedCarrots = 0;

        // Cozy seed restock bonus when shipping crops
        TurnipSeeds += 2;
        CarrotSeeds += 1;

        UIAudioManager.Instance?.PlayHarvest();
        OnCoinsEarned?.Invoke(earned);
        OnToastTriggered?.Invoke($"Shipped {totalItems} crops for +{earned}g! (+Seeds)", ToastSuccessColor);
        OnStateChanged?.Invoke();
    }

    public void RestForNight()
    {
        DayNumber++;
        TimeOfDayMinutes = 390f; // 6:30 AM
        CurrentStamina = maxStamina;

        int grownCount = 0;
        for (int i = 0; i < farmPlots.Count; i++)
        {
            IsometricFarmPlot plot = farmPlots[i];
            if (plot == null)
                continue;

            if (plot.Stage == PlotStage.Watered)
            {
                plot.MatureOvernight();
                grownCount++;
            }
        }

        UIAudioManager.Instance?.PlayTransition();

        string msg = grownCount > 0
            ? $"Day {DayNumber} Morning! Vitality full & {grownCount} crops ripened!"
            : $"Day {DayNumber} Morning! Vitality restored to 100%.";

        OnToastTriggered?.Invoke(msg, ToastAmberColor);
        OnStateChanged?.Invoke();
    }

    private void SpendStamina(int amount)
    {
        CurrentStamina = Mathf.Max(0, CurrentStamina - amount);
    }

    private int GetToolStaminaCost(FarmToolType tool)
    {
        if (catalogPreset != null)
        {
            var def = catalogPreset.GetTool(tool);
            if (def != null)
                return def.staminaCost;
        }

        return 5;
    }

    private void AdvanceChoreProgress(int amount)
    {
        ChoreCurrentCount += amount;
        if (ChoreCurrentCount >= ChoreTargetCount)
        {
            int reward = 50 + (ChoreLevel * 25);
            Coins += reward;
            ChoreLevel++;
            ChoreCurrentCount = 0;
            ChoreTargetCount = 3 + ChoreLevel;
            OnCoinsEarned?.Invoke(reward);
            OnToastTriggered?.Invoke($"Chore Complete! +{reward}g Village Bonus!", ToastAmberColor);
        }
    }

    private void UpdateSelectedPlotHighlight()
    {
        for (int i = 0; i < farmPlots.Count; i++)
        {
            if (farmPlots[i] != null)
                farmPlots[i].SetSelected(i == SelectedPlotIndex);
        }
    }

    public string GetFormattedTime()
    {
        int totalMinutes = Mathf.FloorToInt(TimeOfDayMinutes);
        int hour24 = (totalMinutes / 60) % 24;
        int minute = totalMinutes % 60;
        string suffix = hour24 >= 12 ? "PM" : "AM";
        int hour12 = hour24 % 12;
        if (hour12 == 0) hour12 = 12;
        return $"{hour12:00}:{minute:00} {suffix}";
    }

    public string GetSelectedPlotSummary()
    {
        if (farmPlots.Count == 0 || SelectedPlotIndex < 0 || SelectedPlotIndex >= farmPlots.Count)
            return "No Plot";

        IsometricFarmPlot plot = farmPlots[SelectedPlotIndex];
        if (plot == null)
            return "No Plot";

        string stageLabel = plot.Stage switch
        {
            PlotStage.Untilled => "Grassy (Use Hoe)",
            PlotStage.Tilled => "Tilled (Plant Seed)",
            PlotStage.Planted => $"{plot.PlantedCrop} Seed (Water)",
            PlotStage.Watered => $"Growing {plot.PlantedCrop} ({Mathf.RoundToInt(plot.GrowthProgress * 100)}%)",
            PlotStage.ReadyToHarvest => $"Ripe {plot.PlantedCrop}! (Click to Pick)",
            _ => "Ready"
        };

        return $"Plot #{SelectedPlotIndex + 1}: {stageLabel}";
    }
}
