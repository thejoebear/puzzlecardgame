using UnityEngine;
using UnityEngine.UI;

[RequireComponent(typeof(RectTransform))]
[RequireComponent(typeof(Image))]
public class LineView : MonoBehaviour
{
    public RectTransform rectTransform;
    public Image image;

    private void Awake()
    {
        if (rectTransform == null)
            rectTransform = GetComponent<RectTransform>();
        if (image == null)
            image = GetComponent<Image>();
    }
}
