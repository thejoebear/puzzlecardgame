using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Docks the floating HUD coin readout into a stable top-right plate so it
/// no longer drifts over foundations / locked slots mid-hand.
/// </summary>
public class HudCoinDock : MonoBehaviour
{
    private RectTransform rect;
    private Image plate;
    private Vector2Int lastSize;
    private bool wired;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Bootstrap()
    {
        var go = GameObject.Find("HUDCoinDisplay");
        if (go == null) return;
        if (go.GetComponent<HudCoinDock>() == null)
            go.AddComponent<HudCoinDock>();
    }

    void OnEnable()
    {
        rect = transform as RectTransform;
        EnsurePlate();
        Apply(force: true);
    }

    void LateUpdate()
    {
        if (lastSize.x != Screen.width || lastSize.y != Screen.height || !wired)
            Apply(force: false);
    }

    private void EnsurePlate()
    {
        if (plate != null) return;
        Transform existing = transform.Find("CoinPlate");
        if (existing != null)
        {
            plate = existing.GetComponent<Image>();
            return;
        }

        var go = new GameObject("CoinPlate", typeof(RectTransform), typeof(Image));
        go.transform.SetParent(transform, false);
        go.transform.SetAsFirstSibling();
        RectTransform rt = go.GetComponent<RectTransform>();
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = new Vector2(-8f, -4f);
        rt.offsetMax = new Vector2(8f, 4f);
        plate = go.GetComponent<Image>();
        plate.color = new Color(0.04f, 0.05f, 0.12f, 0.72f);
        plate.raycastTarget = false;
    }

    private void Apply(bool force)
    {
        if (rect == null) rect = transform as RectTransform;
        if (rect == null) return;

        lastSize = new Vector2Int(Screen.width, Screen.height);
        bool landscape = Screen.width > Screen.height * 1.05f;

        // Top-right of the board canvas — clear of MENU and foundations.
        rect.anchorMin = new Vector2(1f, 1f);
        rect.anchorMax = new Vector2(1f, 1f);
        rect.pivot = new Vector2(1f, 1f);
        rect.sizeDelta = landscape ? new Vector2(132f, 40f) : new Vector2(150f, 50f);
        rect.anchoredPosition = landscape
            ? new Vector2(-18f, -10f)
            : new Vector2(-24f, -16f);

        EnsurePlate();
        wired = true;
    }
}
