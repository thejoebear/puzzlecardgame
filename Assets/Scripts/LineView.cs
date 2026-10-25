using UnityEngine;
using UnityEngine.UI;

public class LineView : MonoBehaviour
{
    public RectTransform rectTransform;
    public Image image;

    private void Awake()
    {
        EnsureRefs();
    }

    public void EnsureRefs()
    {
        rectTransform = transform as RectTransform;
        if (rectTransform == null)
            rectTransform = GetComponent<RectTransform>();
        if (image == null)
            image = GetComponent<Image>();
    }
}
