using System;
using DG.Tweening;
using Sirenix.OdinInspector;
using UnityEngine;
using UnityEngine.UI;

public class UITransitionOverlay : MonoBehaviour
{
    [Title("Masked Transition References")]
    [SerializeField, Required]
    private CanvasGroup overlayCanvasGroup;

    [SerializeField, Required]
    private RectTransform maskViewport;

    [SerializeField]
    private RectTransform centerEmblem;

    [Title("Iris Mask Animation")]
    [SerializeField, MinValue(0.05f)]
    private float coverDuration = 0.34f;

    [SerializeField, MinValue(0.05f)]
    private float revealDuration = 0.34f;

    [SerializeField, MinValue(0f)]
    private float holdDuration = 0.08f;

    [SerializeField]
    private Vector2 fullCoverSize = new Vector2(2800f, 2800f);

    [SerializeField]
    private Ease coverEase = Ease.OutCubic;

    [SerializeField]
    private Ease revealEase = Ease.InCubic;

    private Sequence activeSequence;

    private void Reset()
    {
        overlayCanvasGroup = GetComponent<CanvasGroup>();
    }

    public void SetClearImmediately()
    {
        activeSequence?.Kill();

        if (maskViewport != null)
            maskViewport.sizeDelta = Vector2.zero;

        if (centerEmblem != null)
        {
            centerEmblem.localScale = Vector3.zero;
            centerEmblem.localRotation = Quaternion.identity;
        }

        if (overlayCanvasGroup != null)
        {
            overlayCanvasGroup.alpha = 0f;
            overlayCanvasGroup.blocksRaycasts = false;
            overlayCanvasGroup.interactable = false;
        }

        gameObject.SetActive(false);
    }

    public void PlayTransition(Action onMidpoint, Action onCompleted = null)
    {
        activeSequence?.Kill();

        gameObject.SetActive(true);

        if (overlayCanvasGroup != null)
        {
            overlayCanvasGroup.alpha = 1f;
            overlayCanvasGroup.blocksRaycasts = true;
            overlayCanvasGroup.interactable = false;
        }

        if (maskViewport != null)
            maskViewport.sizeDelta = Vector2.zero;

        if (centerEmblem != null)
        {
            centerEmblem.localScale = Vector3.zero;
            centerEmblem.localRotation = Quaternion.Euler(0f, 0f, -20f);
        }

        activeSequence = DOTween.Sequence().SetUpdate(true);

        if (maskViewport != null)
        {
            activeSequence.Join(
                maskViewport.DOSizeDelta(fullCoverSize, coverDuration)
                    .SetEase(coverEase)
            );
        }

        if (centerEmblem != null)
        {
            activeSequence.Join(
                centerEmblem.DOScale(Vector3.one, coverDuration * 0.85f)
                    .SetEase(Ease.OutBack)
            );
            activeSequence.Join(
                centerEmblem.DORotate(Vector3.zero, coverDuration * 0.85f)
                    .SetEase(Ease.OutQuad)
            );
        }

        activeSequence.AppendCallback(() =>
        {
            onMidpoint?.Invoke();
        });

        if (holdDuration > 0f)
            activeSequence.AppendInterval(holdDuration);

        if (centerEmblem != null)
        {
            activeSequence.Append(
                centerEmblem.DOScale(Vector3.zero, revealDuration * 0.65f)
                    .SetEase(Ease.InBack)
            );
        }

        if (maskViewport != null)
        {
            activeSequence.Join(
                maskViewport.DOSizeDelta(Vector2.zero, revealDuration)
                    .SetEase(revealEase)
            );
        }

        if (overlayCanvasGroup != null)
        {
            activeSequence.Join(
                overlayCanvasGroup.DOFade(0f, revealDuration * 0.5f)
                    .SetDelay(revealDuration * 0.5f)
                    .SetEase(Ease.InQuad)
            );
        }

        activeSequence.OnComplete(() =>
        {
            SetClearImmediately();
            onCompleted?.Invoke();
        });
    }

    [Button("Preview Masked Transition")]
    private void PreviewTransition()
    {
        PlayTransition(() => Debug.Log("Transition midpoint reached."));
    }

    private void OnDestroy()
    {
        activeSequence?.Kill();
    }
}
