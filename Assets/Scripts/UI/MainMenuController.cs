using System.Collections.Generic;
using DG.Tweening;
using Sirenix.OdinInspector;
using TMPro;
using UnityEngine;

public class MainMenuController : MonoBehaviour
{
    [Title("References")]
    [SerializeField, Required]
    private UIScreenPanel screenPanel;

    [SerializeField]
    private UIThemePreset themePreset;

    [Title("Title & Concept Text")]
    [SerializeField] private TMP_Text titleText;
    [SerializeField] private TMP_Text genreText;
    [SerializeField] private TMP_Text descriptionText;

    [Title("Animated Entrance")]
    [SerializeField] private RectTransform logoContainer;
    [SerializeField] private List<RectTransform> staggeredButtons = new();
    [SerializeField, MinValue(0.01f)] private float buttonStaggerDelay = 0.06f;
    [SerializeField, MinValue(0.1f)] private float buttonEntranceDuration = 0.28f;

    [Title("Idle Logo Float")]
    [SerializeField] private float logoFloatDistance = 6f;
    [SerializeField, MinValue(0.5f)] private float logoFloatDuration = 2.2f;

    private Tween idleBobTween;
    private Sequence entranceSequence;
    private Vector2 logoRestPos;
    private bool cachedLogoPos;

    private void Awake()
    {
        if (screenPanel == null)
            screenPanel = GetComponent<UIScreenPanel>();

        if (logoContainer != null && !cachedLogoPos)
        {
            logoRestPos = logoContainer.anchoredPosition;
            cachedLogoPos = true;
        }

        ApplyThemeConcept();
    }

    private void OnEnable()
    {
        if (screenPanel != null)
            screenPanel.OnPanelShown += HandlePanelShown;

        StartIdleLogoBob();
    }

    private void OnDisable()
    {
        if (screenPanel != null)
            screenPanel.OnPanelShown -= HandlePanelShown;

        idleBobTween?.Kill();
        entranceSequence?.Kill();

        if (logoContainer != null && cachedLogoPos)
            logoContainer.anchoredPosition = logoRestPos;
    }

    private void ApplyThemeConcept()
    {
        if (themePreset == null)
            return;

        if (titleText != null)
            titleText.text = themePreset.gameTitle;

        if (genreText != null)
            genreText.text = themePreset.gameGenre;

        if (descriptionText != null)
            descriptionText.text = themePreset.shortDescription;
    }

    private void HandlePanelShown()
    {
        PlayButtonStaggerEntrance();
        StartIdleLogoBob();
    }

    private void StartIdleLogoBob()
    {
        if (logoContainer == null)
            return;

        if (!cachedLogoPos)
        {
            logoRestPos = logoContainer.anchoredPosition;
            cachedLogoPos = true;
        }

        idleBobTween?.Kill();
        logoContainer.anchoredPosition = logoRestPos;
        idleBobTween = logoContainer
            .DOAnchorPosY(logoRestPos.y + logoFloatDistance, logoFloatDuration)
            .SetEase(Ease.InOutSine)
            .SetLoops(-1, LoopType.Yoyo)
            .SetUpdate(true);
    }

    [Button("Preview Button Stagger")]
    private void PlayButtonStaggerEntrance()
    {
        if (staggeredButtons == null || staggeredButtons.Count == 0)
            return;

        entranceSequence?.Kill();
        entranceSequence = DOTween.Sequence().SetUpdate(true);

        for (int i = 0; i < staggeredButtons.Count; i++)
        {
            RectTransform buttonRect = staggeredButtons[i];
            if (buttonRect == null)
                continue;

            buttonRect.localScale = Vector3.one * 0.85f;
            entranceSequence.Insert(
                i * buttonStaggerDelay,
                buttonRect.DOScale(Vector3.one, buttonEntranceDuration)
                    .SetEase(Ease.OutBack)
            );
        }
    }
}
