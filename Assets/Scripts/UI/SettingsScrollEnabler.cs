using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Ensures Settings Content can scroll when a11y rows push past the panel height
/// (landscape phones with large text).
/// </summary>
public class SettingsScrollEnabler : MonoBehaviour
{
    public static void Ensure(GameObject settingsPanel)
    {
        if (settingsPanel == null) return;
        if (settingsPanel.GetComponent<SettingsScrollEnabler>() == null)
            settingsPanel.AddComponent<SettingsScrollEnabler>();
    }

    void OnEnable()
    {
        Apply();
    }

    public void Apply()
    {
        Transform content = transform.Find("Content");
        if (content == null) return;

        RectTransform contentRt = content as RectTransform;
        if (contentRt == null) return;

        // Wrap Content in a viewport+scroll if not already present.
        if (transform.Find("A11yViewport") != null) return;

        var viewport = new GameObject("A11yViewport", typeof(RectTransform), typeof(Image), typeof(Mask), typeof(ScrollRect));
        viewport.transform.SetParent(transform, false);
        viewport.transform.SetSiblingIndex(content.GetSiblingIndex());

        RectTransform vRt = viewport.GetComponent<RectTransform>();
        vRt.anchorMin = new Vector2(0.5f, 0.5f);
        vRt.anchorMax = new Vector2(0.5f, 0.5f);
        vRt.sizeDelta = new Vector2(420f, 520f);
        vRt.anchoredPosition = Vector2.zero;

        var maskImg = viewport.GetComponent<Image>();
        maskImg.color = new Color(1f, 1f, 1f, 0.01f);
        maskImg.raycastTarget = true;
        viewport.GetComponent<Mask>().showMaskGraphic = false;

        content.SetParent(viewport.transform, false);
        contentRt.anchorMin = new Vector2(0.5f, 1f);
        contentRt.anchorMax = new Vector2(0.5f, 1f);
        contentRt.pivot = new Vector2(0.5f, 1f);
        contentRt.anchoredPosition = Vector2.zero;
        if (contentRt.sizeDelta.y < 720f)
            contentRt.sizeDelta = new Vector2(Mathf.Max(contentRt.sizeDelta.x, 400f), 720f);

        var scroll = viewport.GetComponent<ScrollRect>();
        scroll.content = contentRt;
        scroll.viewport = vRt;
        scroll.horizontal = false;
        scroll.vertical = true;
        scroll.movementType = ScrollRect.MovementType.Clamped;
        scroll.scrollSensitivity = 24f;
    }
}
