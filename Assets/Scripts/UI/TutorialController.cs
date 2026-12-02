using System;
using System.Collections.Generic;
using DG.Tweening;
using Sirenix.OdinInspector;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class TutorialController : MonoBehaviour
{
    [Serializable]
    public class TutorialStepData
    {
        public string badgeLabel;
        public string stepTitle;
        [TextArea(3, 5)]
        public string instructionBody;
        [TextArea(2, 3)]
        public string tipCallout;
        public Sprite stepIllustration;
        public bool hasInteractiveDemo;
    }

    [Title("Navigation & Panel")]
    [SerializeField, Required] private NavigationManager navigationManager;
    [SerializeField, Required] private UIScreenPanel screenPanel;

    [Title("Step Content UI")]
    [SerializeField, Required] private RectTransform stepCardContainer;
    [SerializeField, Required] private CanvasGroup stepCardCanvasGroup;
    [SerializeField] private TMP_Text stepBadgeText;
    [SerializeField] private TMP_Text stepCounterText;
    [SerializeField] private TMP_Text stepTitleText;
    [SerializeField] private TMP_Text instructionBodyText;
    [SerializeField] private TMP_Text tipCalloutText;
    [SerializeField] private Image stepIllustrationImage;

    [Title("Progress Indicators")]
    [SerializeField] private Image progressBarFill;
    [SerializeField] private List<Image> stepIndicatorDots = new();
    [SerializeField] private Color activeDotColor = new Color(0.91f, 0.659f, 0.22f, 1f);
    [SerializeField] private Color completedDotColor = new Color(0.31f, 0.467f, 0.282f, 1f);
    [SerializeField] private Color inactiveDotColor = new Color(0.82f, 0.76f, 0.66f, 1f);

    [Title("Navigation Buttons")]
    [SerializeField] private Button previousButton;
    [SerializeField] private TMP_Text nextButtonLabel;

    [Title("Interactive Farming Demo (Step 3)")]
    [SerializeField] private GameObject interactiveDemoRoot;
    [SerializeField] private RectTransform demoPlotTransform;
    [SerializeField] private Image demoSoilImage;
    [SerializeField] private Image demoCropIcon;
    [SerializeField] private TMP_Text demoStatusText;
    [SerializeField] private TMP_Text demoActionLabel;
    [SerializeField] private GameObject demoCompleteBadge;
    [SerializeField] private Sprite turnipSprite;

    [Title("Tutorial Steps")]
    [SerializeField, ListDrawerSettings(ShowFoldout = true, DefaultExpandedState = true)]
    private List<TutorialStepData> steps = new();

    [Title("Animation Settings")]
    [SerializeField, MinValue(0.05f)] private float stepTransitionDuration = 0.24f;
    [SerializeField] private float slideDistance = 42f;

    private int currentStepIndex;
    private int demoStage; // 0 = Untilled, 1 = Tilled, 2 = Planted, 3 = Watered, 4 = Harvested!
    private Sequence stepTransitionSequence;
    private Tween progressTween;
    private Tween demoBounceTween;

    private static readonly Color UntilledColor = new Color(0.56f, 0.72f, 0.41f, 1f);
    private static readonly Color TilledColor = new Color(0.55f, 0.39f, 0.26f, 1f);
    private static readonly Color WateredColor = new Color(0.38f, 0.26f, 0.17f, 1f);

    private void Awake()
    {
        if (screenPanel == null)
            screenPanel = GetComponent<UIScreenPanel>();

        if (steps.Count == 0)
            PopulateDefaultSteps();
    }

    private void OnEnable()
    {
        if (navigationManager != null)
            navigationManager.OnTutorialStartRequested += ResetToFirstStep;

        if (screenPanel != null)
            screenPanel.OnPanelShown += HandlePanelShown;
    }

    private void OnDisable()
    {
        if (navigationManager != null)
            navigationManager.OnTutorialStartRequested -= ResetToFirstStep;

        if (screenPanel != null)
            screenPanel.OnPanelShown -= HandlePanelShown;

        stepTransitionSequence?.Kill();
        progressTween?.Kill();
        demoBounceTween?.Kill();
    }

    private void PopulateDefaultSteps()
    {
        steps.Add(new TutorialStepData
        {
            badgeLabel = "STEP 1 • OBJECTIVE",
            stepTitle = "Welcome to Sunmeadow Valley",
            instructionBody = "Restore your peaceful hillside homestead! Each day, till fresh soil, plant seasonal Turnips and Carrots, water your sprouts, and ship your harvest to earn Gold and complete village chores.",
            tipCallout = "Goal: Complete daily homestead chores at your own cozy pace.",
            hasInteractiveDemo = false
        });

        steps.Add(new TutorialStepData
        {
            badgeLabel = "STEP 2 • CONTROLS",
            stepTitle = "Tools, Hotbar & Farm Controls",
            instructionBody = "Select tools or seed pouches from the bottom Hotbar by clicking a slot or pressing keys 1–4. Click any 3D farm plot in the valley (or use the Work Plot button) to perform the active action. Press Esc anytime to Pause.",
            tipCallout = "1: Hoe   •   2: Watering Can   •   3: Turnip Seeds   •   4: Carrot Seeds",
            hasInteractiveDemo = false
        });

        steps.Add(new TutorialStepData
        {
            badgeLabel = "STEP 3 • TRY IT NOW",
            stepTitle = "Interactive Farming Practice",
            instructionBody = "Practice the core farming cycle right here! Click the action button below to Till the grass, Plant a Turnip seed, Water it so it sprouts, and Harvest it for Gold.",
            tipCallout = "Try all 4 stages in the practice plot before heading to the valley!",
            hasInteractiveDemo = true
        });

        steps.Add(new TutorialStepData
        {
            badgeLabel = "STEP 4 • VITALITY & SHIPPING",
            stepTitle = "Stamina, Rest & Shipping Bin",
            instructionBody = "Every tool swing uses a little Vitality. When your stamina runs low or you want crops to mature overnight, click Rest for the Night to start a fresh morning. Ship harvested crops anytime for Coins!",
            tipCallout = "You can replay this Almanac Tutorial anytime from the Main Menu or Pause Menu.",
            hasInteractiveDemo = false
        });
    }

    private void HandlePanelShown()
    {
        if (currentStepIndex < 0 || currentStepIndex >= steps.Count)
            currentStepIndex = 0;

        RefreshStepUI(animate: false);
    }

    public void ResetToFirstStep()
    {
        currentStepIndex = 0;
        ResetDemoPlot();
        RefreshStepUI(animate: false);
    }

    public void NextStep()
    {
        if (currentStepIndex < steps.Count - 1)
        {
            currentStepIndex++;
            if (steps[currentStepIndex].hasInteractiveDemo)
                ResetDemoPlot();
            RefreshStepUI(animate: true, direction: 1);
        }
        else
        {
            CompleteTutorial();
        }
    }

    public void PreviousStep()
    {
        if (currentStepIndex > 0)
        {
            currentStepIndex--;
            RefreshStepUI(animate: true, direction: -1);
        }
    }

    public void SkipTutorial()
    {
        CompleteTutorial();
    }

    public void CompleteTutorial()
    {
        if (navigationManager != null)
            navigationManager.StartGameplayFromTutorial();
    }

    public void AdvanceInteractiveDemo()
    {
        demoStage = (demoStage + 1) % 5;
        UpdateDemoPlotVisuals(animateBounce: true);
    }

    private void ResetDemoPlot()
    {
        demoStage = 0;
        UpdateDemoPlotVisuals(animateBounce: false);
    }

    private void UpdateDemoPlotVisuals(bool animateBounce)
    {
        if (interactiveDemoRoot == null)
            return;

        if (demoCompleteBadge != null)
            demoCompleteBadge.SetActive(demoStage == 4);

        switch (demoStage)
        {
            case 0:
                if (demoSoilImage != null) demoSoilImage.color = UntilledColor;
                if (demoCropIcon != null) demoCropIcon.gameObject.SetActive(false);
                if (demoStatusText != null) demoStatusText.text = "Plot State: Grassy Patch — Ready to Till";
                if (demoActionLabel != null) demoActionLabel.text = "1. Till Soil (-5 Stamina)";
                break;

            case 1:
                if (demoSoilImage != null) demoSoilImage.color = TilledColor;
                if (demoCropIcon != null) demoCropIcon.gameObject.SetActive(false);
                if (demoStatusText != null) demoStatusText.text = "Plot State: Tilled Soil — Ready for Seeds";
                if (demoActionLabel != null) demoActionLabel.text = "2. Plant Turnip Seed";
                break;

            case 2:
                if (demoSoilImage != null) demoSoilImage.color = TilledColor;
                if (demoCropIcon != null)
                {
                    demoCropIcon.gameObject.SetActive(true);
                    demoCropIcon.sprite = turnipSprite != null ? turnipSprite : demoCropIcon.sprite;
                    demoCropIcon.rectTransform.localScale = Vector3.one * 0.45f;
                    demoCropIcon.color = new Color(0.85f, 0.92f, 0.72f, 1f);
                }
                if (demoStatusText != null) demoStatusText.text = "Plot State: Seed Planted — Needs Water!";
                if (demoActionLabel != null) demoActionLabel.text = "3. Water Crop (-4 Stamina)";
                break;

            case 3:
                if (demoSoilImage != null) demoSoilImage.color = WateredColor;
                if (demoCropIcon != null)
                {
                    demoCropIcon.gameObject.SetActive(true);
                    demoCropIcon.rectTransform.localScale = Vector3.one;
                    demoCropIcon.color = Color.white;
                }
                if (demoStatusText != null) demoStatusText.text = "Plot State: Ripe Turnip Ready to Pick!";
                if (demoActionLabel != null) demoActionLabel.text = "4. Harvest Turnip (+25g)";
                UIAudioManager.Instance?.PlayWater();
                break;

            case 4:
                if (demoSoilImage != null) demoSoilImage.color = TilledColor;
                if (demoCropIcon != null) demoCropIcon.gameObject.SetActive(false);
                if (demoStatusText != null) demoStatusText.text = "Harvested! +25g earned — Click to practice again!";
                if (demoActionLabel != null) demoActionLabel.text = "Practice Again";
                UIAudioManager.Instance?.PlayHarvest();
                break;
        }

        if (animateBounce && demoPlotTransform != null)
        {
            demoBounceTween?.Kill();
            demoPlotTransform.localScale = Vector3.one;
            demoBounceTween = demoPlotTransform
                .DOPunchScale(Vector3.one * 0.12f, 0.25f, 6, 0.6f)
                .SetUpdate(true);
        }
    }

    private void RefreshStepUI(bool animate, int direction = 1)
    {
        if (steps.Count == 0)
            return;

        TutorialStepData step = steps[currentStepIndex];

        if (animate && stepCardContainer != null && stepCardCanvasGroup != null)
        {
            stepTransitionSequence?.Kill();
            float outX = -direction * slideDistance;
            float inX = direction * slideDistance;

            stepTransitionSequence = DOTween.Sequence().SetUpdate(true);
            stepTransitionSequence.Append(stepCardCanvasGroup.DOFade(0f, stepTransitionDuration * 0.45f));
            stepTransitionSequence.Join(
                stepCardContainer.DOAnchorPosX(outX, stepTransitionDuration * 0.45f)
                    .SetEase(Ease.InQuad)
            );
            stepTransitionSequence.AppendCallback(() =>
            {
                ApplyStepContent(step);
                stepCardContainer.anchoredPosition = new Vector2(inX, stepCardContainer.anchoredPosition.y);
            });
            stepTransitionSequence.Append(stepCardCanvasGroup.DOFade(1f, stepTransitionDuration * 0.55f));
            stepTransitionSequence.Join(
                stepCardContainer.DOAnchorPosX(0f, stepTransitionDuration * 0.55f)
                    .SetEase(Ease.OutCubic)
            );
        }
        else
        {
            ApplyStepContent(step);
            if (stepCardContainer != null)
                stepCardContainer.anchoredPosition = new Vector2(0f, stepCardContainer.anchoredPosition.y);
            if (stepCardCanvasGroup != null)
                stepCardCanvasGroup.alpha = 1f;
        }

        UpdateStepIndicators();
        UpdateNavigationButtons();
    }

    private void ApplyStepContent(TutorialStepData step)
    {
        if (stepBadgeText != null)
            stepBadgeText.text = step.badgeLabel;

        if (stepCounterText != null)
            stepCounterText.text = $"Step {currentStepIndex + 1} of {steps.Count}";

        if (stepTitleText != null)
            stepTitleText.text = step.stepTitle;

        if (instructionBodyText != null)
            instructionBodyText.text = step.instructionBody;

        if (tipCalloutText != null)
            tipCalloutText.text = step.tipCallout;

        if (stepIllustrationImage != null)
        {
            bool showIllustration = step.stepIllustration != null && !step.hasInteractiveDemo;
            stepIllustrationImage.gameObject.SetActive(showIllustration);
            if (showIllustration)
                stepIllustrationImage.sprite = step.stepIllustration;
        }

        if (interactiveDemoRoot != null)
            interactiveDemoRoot.SetActive(step.hasInteractiveDemo);
    }

    private void UpdateStepIndicators()
    {
        float targetFill = steps.Count > 0 ? (currentStepIndex + 1f) / steps.Count : 1f;

        if (progressBarFill != null)
        {
            progressTween?.Kill();
            progressTween = progressBarFill
                .DOFillAmount(targetFill, 0.28f)
                .SetEase(Ease.OutCubic)
                .SetUpdate(true);
        }

        for (int i = 0; i < stepIndicatorDots.Count; i++)
        {
            Image dot = stepIndicatorDots[i];
            if (dot == null)
                continue;

            bool isActive = i == currentStepIndex;
            bool isDone = i < currentStepIndex;

            Color targetColor = isActive ? activeDotColor : (isDone ? completedDotColor : inactiveDotColor);
            float targetScale = isActive ? 1.25f : 1f;

            dot.DOKill();
            dot.DOColor(targetColor, 0.2f).SetUpdate(true);
            dot.rectTransform.DOKill();
            dot.rectTransform.DOScale(targetScale, 0.22f).SetEase(Ease.OutBack).SetUpdate(true);
        }
    }

    private void UpdateNavigationButtons()
    {
        if (previousButton != null)
            previousButton.interactable = currentStepIndex > 0;

        bool isFinalStep = currentStepIndex >= steps.Count - 1;

        if (nextButtonLabel != null)
            nextButtonLabel.text = isFinalStep ? "Start Farming!" : "Next Step";
    }
}
