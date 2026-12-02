using Sirenix.OdinInspector;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class CreditsController : MonoBehaviour
{
    [Title("Preset Reference")]
    [SerializeField] private UIThemePreset themePreset;

    [Title("Concept Showcase UI")]
    [SerializeField] private TMP_Text conceptTitleText;
    [SerializeField] private TMP_Text conceptGenreText;
    [SerializeField] private TMP_Text conceptDescriptionText;
    [SerializeField] private TMP_Text conceptAudienceText;

    [Title("Color Theory Swatches")]
    [SerializeField] private Image swatchPrimarySurface;
    [SerializeField] private Image swatchSecondarySage;
    [SerializeField] private Image swatchSecondaryOak;
    [SerializeField] private Image swatchAccentAmber;
    [SerializeField] private Image swatchAccentCoral;

    [Title("Scroll View")]
    [SerializeField] private ScrollRect scrollRect;

    private void Awake()
    {
        PopulateConceptDetails();
    }

    private void OnEnable()
    {
        PopulateConceptDetails();

        if (scrollRect != null)
            scrollRect.verticalNormalizedPosition = 1f;
    }

    private void PopulateConceptDetails()
    {
        if (themePreset == null)
            return;

        if (conceptTitleText != null)
            conceptTitleText.text = themePreset.gameTitle;

        if (conceptGenreText != null)
            conceptGenreText.text = themePreset.gameGenre;

        if (conceptDescriptionText != null)
            conceptDescriptionText.text = themePreset.shortDescription;

        if (conceptAudienceText != null)
            conceptAudienceText.text = themePreset.targetAudience;

        if (swatchPrimarySurface != null)
            swatchPrimarySurface.color = themePreset.parchmentSurface;

        if (swatchSecondarySage != null)
            swatchSecondarySage.color = themePreset.meadowSage;

        if (swatchSecondaryOak != null)
            swatchSecondaryOak.color = themePreset.warmOak;

        if (swatchAccentAmber != null)
            swatchAccentAmber.color = themePreset.honeyAmber;

        if (swatchAccentCoral != null)
            swatchAccentCoral.color = themePreset.terracottaCoral;
    }
}
