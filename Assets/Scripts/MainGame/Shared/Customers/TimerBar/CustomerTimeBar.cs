using UnityEngine;

public class CustomerTimeBar : MonoBehaviour
{
    [Header("Sprite Mask")]
    [SerializeField] private Transform maskTransform;

    [Header("Fill")]
    [SerializeField] private SpriteRenderer fillRenderer;

    [Header("Colors")]
    [SerializeField]
    private Color normalColor =
        new Color32(152, 219, 146, 255);

    [SerializeField]
    private Color angryColor =
        new Color32(219, 146, 146, 255);

    private float originalScaleY;
    private float currentFillAmount = 1f;

    private void Awake()
    {
        if (maskTransform != null)
        {
            originalScaleY =
                maskTransform.localScale.y;
        }

        if (fillRenderer != null)
        {
            fillRenderer.color = normalColor;
        }
    }

    public void Show()
    {
        gameObject.SetActive(true);
        currentFillAmount = 1f;

        if (maskTransform != null)
        {
            Vector3 scale =
                maskTransform.localScale;

            scale.y = originalScaleY;

            maskTransform.localScale = scale;
        }

        if (fillRenderer != null)
        {
            fillRenderer.color = normalColor;
        }
    }

    public void SetFillAmount(float amount)
    {
        currentFillAmount = Mathf.Clamp01(amount);

        if (maskTransform == null)
        {
            ApplyFillColor();
            return;
        }

        Vector3 scale = maskTransform.localScale;
        scale.y = originalScaleY * currentFillAmount;
        maskTransform.localScale = scale;
        ApplyFillColor();
    }

    public void SetAngry()
    {
        // Keep the current blended color instead of snapping to angryColor.
        ApplyFillColor();
    }

    private void ApplyFillColor()
    {
        if (fillRenderer == null)
            return;

        float colorBlend = 1f - currentFillAmount;
        fillRenderer.color = Color.Lerp(normalColor, angryColor, colorBlend);
    }

    public void Hide()
    {
        gameObject.SetActive(false);
    }
}
