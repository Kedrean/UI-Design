using System;
using DG.Tweening;
using Sirenix.OdinInspector;
using UnityEngine;

[RequireComponent(typeof(CanvasGroup))]
public class UIScreenPanel : MonoBehaviour
{
    [Title("Panel References")]
    [Required]
    [SerializeField] private CanvasGroup canvasGroup;

    [Required]
    [SerializeField] private RectTransform animatedRoot;

    [Title("Animation Settings")]
    [SerializeField, MinValue(0.01f)]
    private float animationDuration = 0.3f;

    [SerializeField]
    private Ease showEase = Ease.OutBack;

    [SerializeField]
    private Ease hideEase = Ease.InBack;

    [SerializeField]
    private float hiddenScale = 0.94f;

    [SerializeField]
    private bool useSlideOffset = true;

    [SerializeField, ShowIf(nameof(useSlideOffset))]
    private Vector2 hiddenOffset = new Vector2(0f, -24f);

    [SerializeField]
    private bool useUnscaledTime = true;

    [ShowInInspector, ReadOnly, FoldoutGroup("Runtime")]
    public bool IsVisible => gameObject.activeSelf;

    public event Action OnPanelShown;
    public event Action OnPanelHidden;

    private Tween activeTween;
    private Vector2 restAnchoredPosition;
    private bool cachedRestPosition;

    private void Reset()
    {
        canvasGroup = GetComponent<CanvasGroup>();
        animatedRoot = transform as RectTransform;
    }

    private void Awake()
    {
        if (canvasGroup == null)
            canvasGroup = GetComponent<CanvasGroup>();

        if (animatedRoot == null)
            animatedRoot = transform as RectTransform;

        CacheRestPosition();
    }

    private void CacheRestPosition()
    {
        if (!cachedRestPosition && animatedRoot != null)
        {
            restAnchoredPosition = animatedRoot.anchoredPosition;
            cachedRestPosition = true;
        }
    }

    public void SetInteractable(bool interactable)
    {
        if (canvasGroup == null)
            return;

        canvasGroup.interactable = interactable;
        canvasGroup.blocksRaycasts = interactable;
    }

    public void SetVisibleImmediately(bool visible)
    {
        activeTween?.Kill();
        CacheRestPosition();

        gameObject.SetActive(visible);

        canvasGroup.alpha = visible ? 1f : 0f;
        canvasGroup.interactable = visible;
        canvasGroup.blocksRaycasts = visible;

        if (animatedRoot != null)
        {
            animatedRoot.localScale = Vector3.one;
            animatedRoot.anchoredPosition = restAnchoredPosition;
        }

        if (visible)
            OnPanelShown?.Invoke();
        else
            OnPanelHidden?.Invoke();
    }

    public Tween ShowAnimated(float? durationOverride = null)
    {
        activeTween?.Kill();
        CacheRestPosition();

        float duration = durationOverride ?? animationDuration;

        gameObject.SetActive(true);

        canvasGroup.interactable = false;
        canvasGroup.blocksRaycasts = false;
        canvasGroup.alpha = 0f;

        if (animatedRoot != null)
        {
            animatedRoot.localScale = Vector3.one * hiddenScale;
            if (useSlideOffset)
                animatedRoot.anchoredPosition = restAnchoredPosition + hiddenOffset;
        }

        Sequence sequence = DOTween.Sequence().SetUpdate(useUnscaledTime);
        sequence.Join(canvasGroup.DOFade(1f, duration).SetEase(Ease.OutQuad));

        if (animatedRoot != null)
        {
            sequence.Join(
                animatedRoot.DOScale(Vector3.one, duration)
                    .SetEase(showEase)
            );

            if (useSlideOffset)
            {
                sequence.Join(
                    animatedRoot.DOAnchorPos(restAnchoredPosition, duration)
                        .SetEase(Ease.OutCubic)
                );
            }
        }

        sequence.OnComplete(() =>
        {
            canvasGroup.interactable = true;
            canvasGroup.blocksRaycasts = true;
            OnPanelShown?.Invoke();
        });

        activeTween = sequence;
        return activeTween;
    }

    public Tween HideAnimated(float? durationOverride = null)
    {
        activeTween?.Kill();
        CacheRestPosition();

        float duration = durationOverride ?? animationDuration;

        canvasGroup.interactable = false;
        canvasGroup.blocksRaycasts = false;

        Sequence sequence = DOTween.Sequence().SetUpdate(useUnscaledTime);
        sequence.Join(canvasGroup.DOFade(0f, duration).SetEase(Ease.InQuad));

        if (animatedRoot != null)
        {
            sequence.Join(
                animatedRoot.DOScale(Vector3.one * hiddenScale, duration)
                    .SetEase(hideEase)
            );

            if (useSlideOffset)
            {
                sequence.Join(
                    animatedRoot.DOAnchorPos(restAnchoredPosition + hiddenOffset, duration)
                        .SetEase(Ease.InCubic)
                );
            }
        }

        sequence.OnComplete(() =>
        {
            SetVisibleImmediately(false);
        });

        activeTween = sequence;
        return activeTween;
    }

    [Button("Preview Show Animation")]
    private void PreviewShow()
    {
        ShowAnimated();
    }

    [Button("Preview Hide Animation")]
    private void PreviewHide()
    {
        HideAnimated();
    }

    private void OnDestroy()
    {
        activeTween?.Kill();
    }
}
