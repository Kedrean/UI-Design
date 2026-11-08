
using DG.Tweening;
using Sirenix.OdinInspector;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public class UIButtonFeedback : MonoBehaviour,
    IPointerEnterHandler,
    IPointerExitHandler,
    IPointerDownHandler,
    IPointerUpHandler
{
    [Title("References")]
    [SerializeField, Required]
    private RectTransform target;

    [SerializeField]
    private Image background;

    [Title("Scale Settings")]
    [SerializeField]
    private float normalScale = 1f;

    [SerializeField]
    private float hoverScale = 1.04f;

    [SerializeField]
    private float pressedScale = 0.96f;

    [Title("Color Settings")]
    [SerializeField]
    private Color normalColor = Color.white;

    [SerializeField]
    private Color hoverColor = new Color(0.88f, 0.92f, 0.82f);

    [SerializeField]
    private Color pressedColor = new Color(0.78f, 0.85f, 0.72f);

    [Title("Animation")]
    [SerializeField, MinValue(0.01f)]
    private float animationDuration = 0.12f;

    private bool pointerInside;

    private void Reset()
    {
        target = transform as RectTransform;
        background = GetComponent<Image>();
    }

    private void Awake()
    {
        if (target == null)
            target = transform as RectTransform;
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        pointerInside = true;
        AnimateButton(hoverScale, hoverColor);
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        pointerInside = false;
        AnimateButton(normalScale, normalColor);
    }

    public void OnPointerDown(PointerEventData eventData)
    {
        AnimateButton(pressedScale, pressedColor);
    }

    public void OnPointerUp(PointerEventData eventData)
    {
        if (pointerInside)
            AnimateButton(hoverScale, hoverColor);
        else
            AnimateButton(normalScale, normalColor);
    }

    private void AnimateButton(float scale, Color color)
    {
        target.DOKill();

        target.DOScale(scale, animationDuration)
            .SetEase(Ease.OutQuad);

        if (background != null)
        {
            background.DOKill();

            background.DOColor(color, animationDuration)
                .SetEase(Ease.OutQuad);
        }
    }

    private void OnDisable()
    {
        if (target != null)
            target.DOKill();

        if (background != null)
            background.DOKill();
    }
}
