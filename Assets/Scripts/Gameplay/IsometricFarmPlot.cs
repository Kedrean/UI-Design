using DG.Tweening;
using Sirenix.OdinInspector;
using UnityEngine;

public enum PlotStage
{
    Untilled,
    Tilled,
    Planted,
    Watered,
    ReadyToHarvest
}

public class IsometricFarmPlot : MonoBehaviour
{
    [Title("Visual References")]
    [SerializeField] private Renderer soilRenderer;
    [SerializeField] private Transform cropAnchor;
    [SerializeField] private GameObject sproutGroup;
    [SerializeField] private GameObject turnipModel;
    [SerializeField] private GameObject carrotModel;
    [SerializeField] private GameObject selectionRing;

    [Title("Soil Stage Colors")]
    [SerializeField] private Color untilledColor = new Color(0.45f, 0.67f, 0.34f, 1f);
    [SerializeField] private Color tilledColor = new Color(0.52f, 0.36f, 0.23f, 1f);
    [SerializeField] private Color wateredColor = new Color(0.32f, 0.21f, 0.13f, 1f);

    [Title("Runtime State")]
    [ShowInInspector, ReadOnly] public PlotStage Stage { get; private set; } = PlotStage.Untilled;
    [ShowInInspector, ReadOnly] public CropType PlantedCrop { get; private set; } = CropType.None;
    [ShowInInspector, ReadOnly] public float GrowthProgress { get; private set; }

    private MaterialPropertyBlock propBlock;
    private float targetGrowthDuration = 5f;
    private Tween visualTween;
    private Tween idleReadyTween;

    private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
    private static readonly int ColorId = Shader.PropertyToID("_Color");

    private void Awake()
    {
        propBlock = new MaterialPropertyBlock();
        ResetPlot(animate: false);
    }

    public void SetSelected(bool selected)
    {
        if (selectionRing != null)
            selectionRing.SetActive(selected);
    }

    public void ResetPlot(bool animate = false)
    {
        visualTween?.Kill();
        idleReadyTween?.Kill();

        Stage = PlotStage.Untilled;
        PlantedCrop = CropType.None;
        GrowthProgress = 0f;

        UpdateVisuals(animate);
    }

    public bool Till()
    {
        if (Stage != PlotStage.Untilled)
            return false;

        Stage = PlotStage.Tilled;
        PlantedCrop = CropType.None;
        GrowthProgress = 0f;
        UpdateVisuals(animate: true);
        return true;
    }

    public bool Plant(CropType cropType, float growthSeconds)
    {
        if (Stage != PlotStage.Tilled || cropType == CropType.None)
            return false;

        Stage = PlotStage.Planted;
        PlantedCrop = cropType;
        GrowthProgress = 0f;
        targetGrowthDuration = Mathf.Max(1f, growthSeconds);
        UpdateVisuals(animate: true);
        return true;
    }

    public bool Water()
    {
        if (Stage != PlotStage.Planted)
            return false;

        Stage = PlotStage.Watered;
        UpdateVisuals(animate: true);
        return true;
    }

    public void AdvanceGrowth(float deltaTime)
    {
        if (Stage != PlotStage.Watered)
            return;

        GrowthProgress += deltaTime / targetGrowthDuration;
        if (GrowthProgress >= 1f)
        {
            GrowthProgress = 1f;
            Stage = PlotStage.ReadyToHarvest;
            UpdateVisuals(animate: true);
        }
    }

    public void MatureOvernight()
    {
        if (Stage == PlotStage.Watered)
        {
            GrowthProgress = 1f;
            Stage = PlotStage.ReadyToHarvest;
            UpdateVisuals(animate: true);
        }
    }

    public CropType Harvest()
    {
        if (Stage != PlotStage.ReadyToHarvest)
            return CropType.None;

        CropType harvested = PlantedCrop;
        idleReadyTween?.Kill();

        Stage = PlotStage.Tilled;
        PlantedCrop = CropType.None;
        GrowthProgress = 0f;

        UpdateVisuals(animate: true);
        return harvested;
    }

    private void UpdateVisuals(bool animate)
    {
        if (soilRenderer != null)
        {
            if (propBlock == null)
                propBlock = new MaterialPropertyBlock();

            Color targetColor = Stage switch
            {
                PlotStage.Untilled => untilledColor,
                PlotStage.Tilled => tilledColor,
                PlotStage.Planted => tilledColor,
                PlotStage.Watered => wateredColor,
                PlotStage.ReadyToHarvest => wateredColor,
                _ => untilledColor
            };

            soilRenderer.GetPropertyBlock(propBlock);
            propBlock.SetColor(BaseColorId, targetColor);
            propBlock.SetColor(ColorId, targetColor);
            soilRenderer.SetPropertyBlock(propBlock);
        }

        bool showSprout = Stage == PlotStage.Planted || Stage == PlotStage.Watered;
        bool showReady = Stage == PlotStage.ReadyToHarvest;

        if (sproutGroup != null)
            sproutGroup.SetActive(showSprout);

        if (turnipModel != null)
            turnipModel.SetActive(showReady && PlantedCrop == CropType.Turnip);

        if (carrotModel != null)
            carrotModel.SetActive(showReady && PlantedCrop == CropType.Carrot);

        if (cropAnchor != null)
        {
            idleReadyTween?.Kill();
            cropAnchor.localPosition = Vector3.zero;

            if (animate)
            {
                visualTween?.Kill();
                cropAnchor.localScale = Stage == PlotStage.Planted
                    ? Vector3.one * 0.45f
                    : (Stage == PlotStage.Watered ? Vector3.one * 0.72f : Vector3.one * 0.8f);

                float targetScale = Stage == PlotStage.Planted ? 0.65f : 1f;
                visualTween = cropAnchor
                    .DOScale(Vector3.one * targetScale, 0.28f)
                    .SetEase(Ease.OutBack);
            }
            else
            {
                cropAnchor.localScale = Stage == PlotStage.Planted ? Vector3.one * 0.65f : Vector3.one;
            }

            if (showReady)
            {
                idleReadyTween = cropAnchor
                    .DOLocalMoveY(0.08f, 0.9f)
                    .SetEase(Ease.InOutSine)
                    .SetLoops(-1, LoopType.Yoyo);
            }
        }

        if (animate)
        {
            transform.DOKill();
            transform.localScale = Vector3.one;
            transform.DOPunchScale(new Vector3(0.06f, -0.05f, 0.06f), 0.22f, 5, 0.5f);
        }
    }

    private void OnDestroy()
    {
        visualTween?.Kill();
        idleReadyTween?.Kill();
        transform.DOKill();
    }
}
