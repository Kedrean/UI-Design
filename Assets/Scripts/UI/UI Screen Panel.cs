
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

    [ShowInInspector, ReadOnly, FoldoutGroup("Runtime")]
    private bool IsVisible => gameObject.activeSelf;

    private Tween activeTween;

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
    }

    public void SetVisibleImmediately(bool visible)
    {
        activeTween?.Kill();

        gameObject.SetActive(visible);

        canvasGroup.alpha = visible ? 1f : 0f;
        canvasGroup.interactable = visible;
        canvasGroup.blocksRaycasts = visible;

        animatedRoot.localScale = Vector3.one;
    }

    public Tween ShowAnimated(float? durationOverride = null)
    {
        activeTween?.Kill();

        float duration = durationOverride ?? animationDuration;

        gameObject.SetActive(true);

        canvasGroup.interactable = false;
        canvasGroup.blocksRaycasts = false;

        canvasGroup.alpha = 0f;
        animatedRoot.localScale = Vector3.one * 0.92f;

        activeTween = DOTween.Sequence()
            .Join(canvasGroup.DOFade(1f, animationDuration))
            .Join(
                animatedRoot.DOScale(Vector3.one, animationDuration)
                    .SetEase(showEase)
            )
            .OnComplete(() =>
            {
                canvasGroup.interactable = true;
                canvasGroup.blocksRaycasts = true;
            });

        return activeTween;
    }

    public Tween HideAnimated(float? durationOverride = null)
    {
        activeTween?.Kill();

        float duration = durationOverride ?? animationDuration;

        canvasGroup.interactable = false;
        canvasGroup.blocksRaycasts = false;

        activeTween = DOTween.Sequence()
            .Join(canvasGroup.DOFade(0f, animationDuration))
            .Join(
                animatedRoot.DOScale(
                    Vector3.one * 0.92f,
                    animationDuration
                ).SetEase(hideEase)
            )
            .OnComplete(() =>
            {
                SetVisibleImmediately(false);
            });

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
