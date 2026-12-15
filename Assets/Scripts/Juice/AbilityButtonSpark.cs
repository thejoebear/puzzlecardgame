using UnityEngine;

/// <summary>
/// Soft spark on ability buttons when they become affordable mid-play.
/// Complements AbilityAffordShimmer — sensory only, no celebration copy.
/// </summary>
public class AbilityButtonSpark : MonoBehaviour
{
    private AbilitySystem _abilities;
    private readonly bool[] _wasAffordable = new bool[8];
    private float _nextScanAt;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Boot()
    {
        var sys = Object.FindFirstObjectByType<AbilitySystem>();
        if (sys != null && sys.GetComponent<AbilityButtonSpark>() == null)
            sys.gameObject.AddComponent<AbilityButtonSpark>();
    }

    void Update()
    {
        if (Time.unscaledTime < _nextScanAt) return;
        _nextScanAt = Time.unscaledTime + 0.35f;
        if (FeelFeedback.Instance != null && !FeelFeedback.Instance.vfxEnabled) return;
        if (_abilities == null) _abilities = FindFirstObjectByType<AbilitySystem>();
        if (_abilities == null || _abilities.abilities == null) return;
        if (ProgressionManager.Instance == null) return;

        int coins = ProgressionManager.Instance.GetCoins();
        int cost = _abilities.chargeCost;
        for (int i = 0; i < _abilities.abilities.Count && i < _wasAffordable.Length; i++)
        {
            var slot = _abilities.abilities[i];
            bool can = coins >= cost && slot.effect != null;
            if (can && !_wasAffordable[i] && slot.buttonJuice != null)
            {
                CelestialVFXManager.Ensure()?.PlaySoftSpark(slot.buttonJuice.transform.position);
                if (AudioManager.Instance != null)
                {
                    // One clear ready beat per ability flavor (no stacked UI click).
                    if (slot.effect is GravitationalPullAbility)
                        AudioManager.Instance.PlaySoftWhooshDeep();
                    else if (slot.effect is NebulaAbility)
                        AbilityNebulaReadyPulse.Play(slot.buttonJuice.transform.position);
                    else
                        AudioManager.Instance.PlaySoftWhooshBright();
                }
            }
            _wasAffordable[i] = can;
        }
    }
}
