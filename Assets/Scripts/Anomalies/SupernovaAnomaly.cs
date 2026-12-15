using UnityEngine;

[CreateAssetMenu(fileName = "SupernovaAnomaly", menuName = "Solitaire/Anomalies/Supernova")]
public class SupernovaAnomaly : AnomalyEffect
{
    public override void OnCardPlayed(SolitaireManager manager, CardDisplay card, Pile targetPile)
    {
        if (targetPile.type != PileType.Foundation) return;

        ShipLog.Info("<color=orange>[Anomaly]</color> Supernova triggered!");
        
        if (CelestialJuiceManager.Instance != null)
        {
            CelestialJuiceManager.Instance.PulseBloom(3.0f, 0.8f);
        }

        if (CelestialVFXManager.Instance != null)
{
            CelestialVFXManager.Instance.PlayFocusEffect(card.transform.position);
        }

        // Reveal top face-down tableau cards. These reveals are not undo-tracked
        // (anomaly side-effect); flipping is still preferable to leaving softlocks.
        if (manager.tableauPiles == null) return;

        for (int i = 0; i < manager.tableauPiles.Length; i++)
        {
            if (manager.tableauPiles[i] == null || manager.tableauPiles[i].childCount <= 0) continue;

            Transform lastChild = manager.tableauPiles[i].GetChild(manager.tableauPiles[i].childCount - 1);
            CardDisplay display = lastChild.GetComponent<CardDisplay>();
            if (display != null && !display.IsFaceUp)
            {
                display.Flip(true);
                if (lastChild.GetComponent<CardDraggable>() == null)
                    lastChild.gameObject.AddComponent<CardDraggable>();
            }
        }
    }
}
