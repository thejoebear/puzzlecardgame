using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Makes Settings a11y toggle checkmarks high-visibility when High Contrast is on.
/// </summary>
public class HighContrastToggleVisual : MonoBehaviour
{
    private Toggle toggle;
    private Image checkImage;
    private Color baseCheck = Color.white;

    void Awake()
    {
        toggle = GetComponent<Toggle>();
        Transform check = transform.Find("Background/Checkmark");
        if (check != null) checkImage = check.GetComponent<Image>();
        if (checkImage != null) baseCheck = checkImage.color;
        AccessibilitySettings.Changed += Apply;
        Apply();
    }

    void OnDestroy()
    {
        AccessibilitySettings.Changed -= Apply;
    }

    void OnEnable() => Apply();

    private void Apply()
    {
        if (checkImage == null) return;
        if (AccessibilitySettings.HighContrast)
            checkImage.color = new Color(0.2f, 1f, 0.65f, 1f);
        else
            checkImage.color = baseCheck;
    }

    public static void AttachUnder(Transform root)
    {
        if (root == null) return;
        foreach (var t in root.GetComponentsInChildren<Toggle>(true))
        {
            if (t != null && t.GetComponent<HighContrastToggleVisual>() == null)
                t.gameObject.AddComponent<HighContrastToggleVisual>();
        }
    }
}
