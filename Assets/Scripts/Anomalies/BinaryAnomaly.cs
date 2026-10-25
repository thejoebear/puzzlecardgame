using UnityEngine;

[CreateAssetMenu(fileName = "BinaryAnomaly", menuName = "Solitaire/Anomalies/Binary")]
public class BinaryAnomaly : AnomalyEffect
{
    public override void OnCardPlayed(SolitaireManager manager, CardDisplay card, Pile targetPile)
    {
        if (targetPile.type != PileType.Foundation) return;

        Debug.Log("<color=cyan>[Anomaly]</color> Binary triggered!");

        if (CelestialJuiceManager.Instance != null)
            CelestialJuiceManager.Instance.PulseBloom(2.0f, 0.4f);

        int revealed = 0;
        for (int i = 0; i < manager.tableauPiles.Length && revealed < 2; i++)
        {
            if (manager.tableauPiles[i].childCount == 0) continue;
            Transform lastChild = manager.tableauPiles[i].GetChild(manager.tableauPiles[i].childCount - 1);
            CardDisplay display = lastChild.GetComponent<CardDisplay>();
            if (display == null || display.IsFaceUp) continue;

            display.Flip(true);
            if (lastChild.GetComponent<CardDraggable>() == null)
                lastChild.gameObject.AddComponent<CardDraggable>();
            revealed++;

            if (CelestialVFXManager.Instance != null)
                CelestialVFXManager.Instance.PlayFocusEffect(display.transform.position);
        }
    }
}
