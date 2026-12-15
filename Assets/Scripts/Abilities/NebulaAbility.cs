using UnityEngine;

[CreateAssetMenu(fileName = "NebulaAbility", menuName = "Solitaire/Abilities/Nebula")]
public class NebulaAbility : AbilityEffect
{
    public int movesCount = 5;

    public override void Execute(SolitaireManager manager, AbilitySystem system)
    {
        system.isNebulaActive = true;
        system.nebulaMovesRemaining = movesCount > 0 ? movesCount : AbilityEconomy.NebulaMovesDefault;
        // Cosmic whoosh owned by AbilitySystem.NebulaEngage — avoid double-fire.
        if (CelestialVFXManager.Instance != null) CelestialVFXManager.Instance.PlayNebulaEffect(true);
        if (CelestialJuiceManager.Instance != null) CelestialJuiceManager.Instance.SetNebulaJuice(true, 1.0f);
    }
}
