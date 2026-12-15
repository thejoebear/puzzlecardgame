using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Ensures the in-run pause / menu opener has a landscape-thumb-friendly hit area.
/// </summary>
public class PauseButtonHitTarget : MonoBehaviour
{
    private static readonly string[] CandidateNames =
    {
        "PauseButton",
        "MenuButton",
        "OpenMenuButton",
        "BurgerButton"
    };

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Bootstrap()
    {
        foreach (var canvas in Object.FindObjectsByType<Canvas>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (canvas == null) continue;
            foreach (Transform t in canvas.GetComponentsInChildren<Transform>(true))
            {
                if (t == null) continue;
                foreach (string name in CandidateNames)
                {
                    if (t.name != name) continue;
                    if (t.GetComponent<PauseButtonHitTarget>() == null)
                        t.gameObject.AddComponent<PauseButtonHitTarget>();
                }
            }
        }
    }

    void OnEnable()
    {
        var rt = transform as RectTransform;
        if (rt == null) return;
        if (rt.rect.height > 1f && rt.rect.height < 56f)
            rt.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, 56f);
        if (rt.rect.width > 1f && rt.rect.width < 56f)
            rt.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, 56f);

        if (transform.Find("HitSlop") != null) return;
        var go = new GameObject("HitSlop", typeof(RectTransform), typeof(Image));
        go.transform.SetParent(transform, false);
        go.transform.SetAsFirstSibling();
        var hit = go.GetComponent<RectTransform>();
        hit.anchorMin = Vector2.zero;
        hit.anchorMax = Vector2.one;
        hit.offsetMin = new Vector2(-10f, -10f);
        hit.offsetMax = new Vector2(10f, 10f);
        var img = go.GetComponent<Image>();
        img.color = new Color(1f, 1f, 1f, 0.001f);
        img.raycastTarget = true;
    }
}
