using UnityEngine;

[CreateAssetMenu(fileName = "NebulaObscureAnomaly", menuName = "Solitaire/Anomalies/Nebula Obscure")]
public class NebulaObscureAnomaly : AnomalyEffect
{
    public override void OnCardPlayed(SolitaireManager manager, CardDisplay card, Pile targetPile)
    {
        if (targetPile.type != PileType.Foundation && targetPile.type != PileType.Tableau) return;

        Debug.Log("<color=magenta>[Anomaly]</color> Nebula obscure triggered!");

        // Obscure a random face-up non-mystery tableau top as a new mystery
        System.Collections.Generic.List<CardDisplay> candidates = new System.Collections.Generic.List<CardDisplay>();
        for (int i = 0; i < manager.tableauPiles.Length; i++)
        {
            if (manager.tableauPiles[i].childCount == 0) continue;
            Transform lastChild = manager.tableauPiles[i].GetChild(manager.tableauPiles[i].childCount - 1);
            CardDisplay display = lastChild.GetComponent<CardDisplay>();
            if (display == null || display == card) continue;
            if (display.IsFaceUp && !display.IsMystery && display.cardData != null && display.cardData.rank != 1)
                candidates.Add(display);
        }

        if (candidates.Count == 0) return;

        CardDisplay target = candidates[Random.Range(0, candidates.Count)];
        target.SetMystery(true);

        if (CelestialVFXManager.Instance != null)
            CelestialVFXManager.Instance.PlayNebulaEffect(true);
        if (CelestialJuiceManager.Instance != null)
            CelestialJuiceManager.Instance.PulseBloom(1.5f, 0.35f);
    }
}
