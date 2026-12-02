using DG.Tweening;
using Sirenix.OdinInspector;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public class UIButtonFeedback : MonoBehaviour,
    IPointerEnterHandler,
    IPointerExitHandler,
    IPointerDownHandler,
    IPointerUpHandler,
    ISelectHandler,
    IDeselectHandler
{
    [Title("References")]
    [SerializeField, Required]
    private RectTransform target;

    [SerializeField]
    private Image background;

    [SerializeField]
    private Selectable selectable;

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

    [SerializeField]
    private Ease animationEase = Ease.OutQuad;

    [SerializeField]
    private bool useUnscaledTime = true;

    [SerializeField]
    private bool playAudio = true;

    private bool pointerInside;
    private bool isSelected;

    private void Reset()
    {
        target = transform as RectTransform;
        background = GetComponent<Image>();
        selectable = GetComponent<Selectable>();
    }

    private void Awake()
    {
        if (target == null)
            target = transform as RectTransform;

        if (background == null)
            background = GetComponent<Image>();

        if (selectable == null)
            selectable = GetComponent<Selectable>();
    }

    public void ApplyPalette(Color normal, Color hover, Color pressed)
    {
        normalColor = normal;
        hoverColor = hover;
        pressedColor = pressed;

        if (background != null && !pointerInside && !isSelected)
            background.color = normalColor;
    }

    private bool IsInteractable()
    {
        return selectable == null || selectable.IsInteractable();
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        if (!IsInteractable())
            return;

        pointerInside = true;
        AnimateButton(hoverScale, hoverColor);

        if (playAudio)
            UIAudioManager.Instance?.PlayHover();
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        pointerInside = false;

        if (!isSelected)
            AnimateButton(normalScale, normalColor);
    }

    public void OnPointerDown(PointerEventData eventData)
    {
        if (!IsInteractable())
            return;

        AnimateButton(pressedScale, pressedColor);

        if (playAudio)
            UIAudioManager.Instance?.PlayClick();
    }

    public void OnPointerUp(PointerEventData eventData)
    {
        if (!IsInteractable())
            return;

        if (pointerInside || isSelected)
            AnimateButton(hoverScale, hoverColor);
        else
            AnimateButton(normalScale, normalColor);
    }

    public void OnSelect(BaseEventData eventData)
    {
        if (!IsInteractable())
            return;

        isSelected = true;
        AnimateButton(hoverScale, hoverColor);
    }

    public void OnDeselect(BaseEventData eventData)
    {
        isSelected = false;

        if (!pointerInside)
            AnimateButton(normalScale, normalColor);
    }

    private void AnimateButton(float scale, Color color)
    {
        if (target != null)
        {
            target.DOKill();
            target.DOScale(scale, animationDuration)
                .SetEase(animationEase)
                .SetUpdate(useUnscaledTime);
        }

        if (background != null)
        {
            background.DOKill();
            background.DOColor(color, animationDuration)
                .SetEase(animationEase)
                .SetUpdate(useUnscaledTime);
        }
    }

    private void OnDisable()
    {
        pointerInside = false;
        isSelected = false;

        if (target != null)
        {
            target.DOKill();
            target.localScale = Vector3.one * normalScale;
        }

        if (background != null)
        {
            background.DOKill();
            background.color = normalColor;
        }
    }
}
