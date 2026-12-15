using System.Collections.Generic;
using UnityEngine;

public class AnomalySystem : SceneSingleton<AnomalySystem>
{
    public List<AnomalyEffect> anomalyDefinitions = new List<AnomalyEffect>();
    private readonly Dictionary<AnomalyType, AnomalyEffect> anomalyMap = new Dictionary<AnomalyType, AnomalyEffect>();

    protected override void Awake()
    {
        base.Awake();
        if (Instance != this) return;

        foreach (var def in anomalyDefinitions)
        {
            if (def != null && !anomalyMap.ContainsKey(def.anomalyType))
                anomalyMap.Add(def.anomalyType, def);
        }
    }

    public void TriggerAnomaly(AnomalyType type, SolitaireManager manager, CardDisplay card, Pile targetPile)
    {
        if (anomalyMap.TryGetValue(type, out AnomalyEffect effect))
        {
            Vector3 pos = card != null ? card.transform.position : Vector3.zero;
            FeelFeedback.Ensure()?.AnomalyTrigger(pos);
            effect.OnCardPlayed(manager, card, targetPile);
        }
    }

    public AnomalyEffect GetDefinition(AnomalyType type)
    {
        anomalyMap.TryGetValue(type, out AnomalyEffect effect);
        return effect;
    }
}
