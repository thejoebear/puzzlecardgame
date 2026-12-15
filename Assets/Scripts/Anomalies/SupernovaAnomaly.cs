using UnityEngine;

[CreateAssetMenu(fileName = "SupernovaAnomaly", menuName = "Solitaire/Anomalies/Supernova")]
public class SupernovaAnomaly : AnomalyEffect
{
    public override void OnCardPlayed(SolitaireManager manager, CardDisplay card, Pile targetPile)
    {
        if (targetPile.type != PileType.Foundation) return;

        Debug.Log("<color=orange>[Anomaly]</color> Supernova triggered!");
        // SFX/VFX/haptics handled by FeelFeedback.AnomalyTrigger via AnomalySystem.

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
