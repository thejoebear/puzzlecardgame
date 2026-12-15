using UnityEngine;

/// <summary>
/// One-shot silhouette flash when empty-stock grit fires — mid-play only.
/// Distinct from StockEmptySilhouettePulse (waste-still-present recycle cue).
/// </summary>
public static class EmptyStockDeckFlash
{
    public static void Play(Vector3 worldPos)
    {
        var mgr = Object.FindFirstObjectByType<SolitaireManager>();
        if (mgr == null || mgr.stockPile == null) return;
        var pile = mgr.stockPile.GetComponent<Pile>();
        if (pile == null || pile.silhouetteImage == null) return;
        if (!pile.silhouetteImage.gameObject.activeSelf) return;

        Color c = pile.silhouetteImage.color;
        c.a = Mathf.Clamp01(c.a + 0.25f);
        pile.silhouetteImage.color = c;
        CelestialVFXManager.Ensure()?.PlaySoftSpark(worldPos);
    }
}
