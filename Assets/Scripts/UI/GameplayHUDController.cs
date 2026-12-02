using System.Collections.Generic;
using DG.Tweening;
using Sirenix.OdinInspector;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class GameplayHUDController : MonoBehaviour
{
    [Title("Simulation Reference")]
    [SerializeField, Required] private FarmSimulationManager farmManager;

    [Title("1. Day, Clock & Weather")]
    [SerializeField] private TMP_Text seasonDayText;
    [SerializeField] private TMP_Text clockText;
    [SerializeField] private Image dayProgressFill;
    [SerializeField] private RectTransform sunIconTransform;

    [Title("2. Stamina / Vitality Bar")]
    [SerializeField] private Image staminaFillImage;
    [SerializeField] private TMP_Text staminaValueText;
    [SerializeField] private Color staminaHighColor = new Color(0.36f, 0.67f, 0.34f, 1f);
    [SerializeField] private Color staminaMidColor = new Color(0.91f, 0.66f, 0.22f, 1f);
    [SerializeField] private Color staminaLowColor = new Color(0.85f, 0.42f, 0.26f, 1f);

    [Title("3. Gold Counter & Harvest Basket")]
    [SerializeField] private TMP_Text coinsValueText;
    [SerializeField] private RectTransform coinsBadgeTransform;
    [SerializeField] private TMP_Text basketSummaryText;
    [SerializeField] private Button sellHarvestButton;

    [Title("4. Daily Chore / Objective Tracker")]
    [SerializeField] private TMP_Text choreTitleText;
    [SerializeField] private TMP_Text choreProgressText;
    [SerializeField] private Image choreProgressFill;
    [SerializeField] private RectTransform choreCardTransform;

    [Title("5. Hotbar & Plot Controls")]
    [SerializeField] private List<RectTransform> hotbarSlotTransforms = new();
    [SerializeField] private List<Image> hotbarSlotFrames = new();
    [SerializeField] private TMP_Text turnipSeedCountText;
    [SerializeField] private TMP_Text carrotSeedCountText;
    [SerializeField] private TMP_Text activePlotStatusText;
    [SerializeField] private Color slotNormalColor = new Color(0.98f, 0.953f, 0.89f, 1f);
    [SerializeField] private Color slotSelectedColor = new Color(0.91f, 0.659f, 0.22f, 1f);

    [Title("6. Animated Toast Notification")]
    [SerializeField] private RectTransform toastContainer;
    [SerializeField] private CanvasGroup toastCanvasGroup;
    [SerializeField] private Image toastBackground;
    [SerializeField] private TMP_Text toastMessageText;

    private int displayedCoins;
    private int lastChoreLevel = -1;
    private Tween coinCountTween;
    private Tween staminaFillTween;
    private Tween choreFillTween;
    private Tween sunRotateTween;
    private Sequence toastSequence;
    private Vector2 toastRestPos;
    private bool cachedToastPos;

    private void Awake()
    {
        CacheToastPosition();
    }

    private void CacheToastPosition()
    {
        if (!cachedToastPos && toastContainer != null)
        {
            toastRestPos = toastContainer.anchoredPosition;
            cachedToastPos = true;
        }
    }

    private void OnEnable()
    {
        CacheToastPosition();
        if (farmManager != null)
        {
            farmManager.OnStateChanged += RefreshHUD;
            farmManager.OnToastTriggered += ShowToast;
            farmManager.OnCoinsEarned += AnimateCoinsEarned;
        }

        if (toastCanvasGroup != null)
            toastCanvasGroup.alpha = 0f;

        if (sunIconTransform != null)
        {
            sunRotateTween?.Kill();
            sunRotateTween = sunIconTransform
                .DORotate(new Vector3(0f, 0f, -360f), 24f, RotateMode.FastBeyond360)
                .SetEase(Ease.Linear)
                .SetLoops(-1, LoopType.Restart);
        }

        RefreshHUD();
    }

    private void OnDisable()
    {
        if (farmManager != null)
        {
            farmManager.OnStateChanged -= RefreshHUD;
            farmManager.OnToastTriggered -= ShowToast;
            farmManager.OnCoinsEarned -= AnimateCoinsEarned;
        }

        coinCountTween?.Kill();
        staminaFillTween?.Kill();
        choreFillTween?.Kill();
        sunRotateTween?.Kill();
        toastSequence?.Kill();
    }

    public void RefreshHUD()
    {
        if (farmManager == null)
            return;

        // 1. Day & Clock
        if (seasonDayText != null)
            seasonDayText.text = $"Spring  •  Day {farmManager.DayNumber}";

        if (clockText != null)
            clockText.text = farmManager.GetFormattedTime();

        if (dayProgressFill != null)
        {
            float dayNorm = Mathf.InverseLerp(390f, 1320f, farmManager.TimeOfDayMinutes);
            dayProgressFill.fillAmount = Mathf.Clamp01(dayNorm);
        }

        // 2. Stamina Bar
        float staminaRatio = farmManager.MaxStamina > 0
            ? (float)farmManager.CurrentStamina / farmManager.MaxStamina
            : 0f;

        if (staminaValueText != null)
            staminaValueText.text = $"{farmManager.CurrentStamina} / {farmManager.MaxStamina}";

        if (staminaFillImage != null)
        {
            staminaFillTween?.Kill();
            staminaFillTween = staminaFillImage
                .DOFillAmount(staminaRatio, 0.24f)
                .SetEase(Ease.OutCubic);

            Color targetColor = staminaRatio > 0.55f
                ? staminaHighColor
                : (staminaRatio > 0.25f ? staminaMidColor : staminaLowColor);

            staminaFillImage.DOColor(targetColor, 0.24f);
        }

        // 3. Coins & Basket
        if (coinsValueText != null && coinCountTween == null)
        {
            displayedCoins = farmManager.Coins;
            coinsValueText.text = $"{displayedCoins}g";
        }

        int totalBasket = farmManager.HarvestedTurnips + farmManager.HarvestedCarrots;
        if (basketSummaryText != null)
            basketSummaryText.text = $"Basket: {farmManager.HarvestedTurnips} Turnips, {farmManager.HarvestedCarrots} Carrots";

        if (sellHarvestButton != null)
            sellHarvestButton.interactable = totalBasket > 0;

        // 4. Chore Objective
        if (choreTitleText != null)
            choreTitleText.text = $"Chore #{farmManager.ChoreLevel}: Harvest {farmManager.ChoreTargetCount} Crops";

        if (choreProgressText != null)
            choreProgressText.text = $"{farmManager.ChoreCurrentCount} / {farmManager.ChoreTargetCount}";

        if (choreProgressFill != null)
        {
            float choreNorm = farmManager.ChoreTargetCount > 0
                ? (float)farmManager.ChoreCurrentCount / farmManager.ChoreTargetCount
                : 0f;

            choreFillTween?.Kill();
            choreFillTween = choreProgressFill
                .DOFillAmount(choreNorm, 0.25f)
                .SetEase(Ease.OutCubic);
        }

        if (lastChoreLevel != -1 && lastChoreLevel != farmManager.ChoreLevel && choreCardTransform != null)
        {
            choreCardTransform.DOKill();
            choreCardTransform.localScale = Vector3.one;
            choreCardTransform.DOPunchScale(Vector3.one * 0.08f, 0.35f, 5, 0.6f);
        }
        lastChoreLevel = farmManager.ChoreLevel;

        // 5. Hotbar & Plot Summary
        UpdateHotbarVisuals();

        if (turnipSeedCountText != null)
            turnipSeedCountText.text = $"x{farmManager.TurnipSeeds}";

        if (carrotSeedCountText != null)
            carrotSeedCountText.text = $"x{farmManager.CarrotSeeds}";

        if (activePlotStatusText != null)
            activePlotStatusText.text = farmManager.GetSelectedPlotSummary();
    }

    private void UpdateHotbarVisuals()
    {
        int activeIndex = (int)farmManager.SelectedTool;

        for (int i = 0; i < hotbarSlotTransforms.Count; i++)
        {
            bool selected = i == activeIndex;
            RectTransform slotRect = hotbarSlotTransforms[i];
            if (slotRect != null)
            {
                slotRect.DOKill();
                slotRect.DOScale(selected ? 1.09f : 1f, 0.16f).SetEase(Ease.OutBack);
            }

            if (i < hotbarSlotFrames.Count && hotbarSlotFrames[i] != null)
            {
                hotbarSlotFrames[i].DOKill();
                hotbarSlotFrames[i].DOColor(selected ? slotSelectedColor : slotNormalColor, 0.16f);
            }
        }
    }

    private void AnimateCoinsEarned(int amount)
    {
        if (farmManager == null || coinsValueText == null)
            return;

        int startValue = displayedCoins;
        int targetValue = farmManager.Coins;

        coinCountTween?.Kill();
        coinCountTween = DOTween.To(
                () => startValue,
                val =>
                {
                    startValue = val;
                    displayedCoins = val;
                    coinsValueText.text = $"{val}g";
                },
                targetValue,
                0.48f
            )
            .SetEase(Ease.OutCubic)
            .OnComplete(() => coinCountTween = null);

        if (coinsBadgeTransform != null)
        {
            coinsBadgeTransform.DOKill();
            coinsBadgeTransform.localScale = Vector3.one;
            coinsBadgeTransform.DOPunchScale(Vector3.one * 0.14f, 0.32f, 6, 0.6f);
        }
    }

    public void ShowToast(string message, Color badgeColor)
    {
        if (toastContainer == null || toastCanvasGroup == null || toastMessageText == null)
            return;

        CacheToastPosition();
        toastSequence?.Kill();

        toastMessageText.text = message;
        if (toastBackground != null)
            toastBackground.color = badgeColor;

        toastCanvasGroup.alpha = 0f;
        toastContainer.anchoredPosition = toastRestPos + new Vector2(0f, -20f);

        toastSequence = DOTween.Sequence().SetUpdate(true);
        toastSequence.Join(toastCanvasGroup.DOFade(1f, 0.2f));
        toastSequence.Join(toastContainer.DOAnchorPosY(toastRestPos.y, 0.25f).SetEase(Ease.OutBack));
        toastSequence.AppendInterval(2.1f);
        toastSequence.Append(toastCanvasGroup.DOFade(0f, 0.35f));
        toastSequence.Join(toastContainer.DOAnchorPosY(toastRestPos.y + 12f, 0.35f).SetEase(Ease.InQuad));
    }
}
