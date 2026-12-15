using UnityEngine;

/// <summary>
/// Optional inspector catalog for juice SFX. Prefer Resources/JuiceAudio auto-load;
/// this asset is for designers who want explicit overrides without hunting the scene.
/// </summary>
[CreateAssetMenu(fileName = "JuiceAudioCatalog", menuName = "Celestial Solitaire/Juice Audio Catalog")]
public class JuiceAudioCatalog : ScriptableObject
{
    public AudioClip cardReveal;
    public AudioClip foundationLand;
    public AudioClip starPop;
    public AudioClip loseSting;
    public AudioClip uiClick;
    public AudioClip hintChime;
    public AudioClip categoryClear;
    public AudioClip unlockChime;
    public AudioClip emptyStockGrit;
    public AudioClip dragCancelThud;
    public AudioClip abilitySight;
    public AudioClip abilityPull;
    public AudioClip cascadeTick;
    public AudioClip softWhoosh;
    public AudioClip capacityThunk;
    public AudioClip nearMiss;
    public AudioClip nebulaTick;
    public AudioClip dealFlourish;

    public void ApplyTo(AudioManager audio)
    {
        if (audio == null) return;
        if (cardReveal != null) audio.cardReveal = cardReveal;
        if (foundationLand != null) audio.foundationLand = foundationLand;
        if (starPop != null) audio.starPop = starPop;
        if (loseSting != null) audio.loseSting = loseSting;
        if (uiClick != null) audio.uiClick = uiClick;
        if (hintChime != null) audio.hintChime = hintChime;
        if (categoryClear != null) audio.categoryClearAlt = categoryClear;
        if (emptyStockGrit != null) audio.emptyStockGrit = emptyStockGrit;
        if (dragCancelThud != null) audio.dragCancelThud = dragCancelThud;
        if (abilitySight != null) audio.abilitySight = abilitySight;
        if (abilityPull != null) audio.abilityPull = abilityPull;
        if (cascadeTick != null) audio.cascadeTick = cascadeTick;
        if (softWhoosh != null) audio.softWhoosh = softWhoosh;
        if (capacityThunk != null) audio.capacityThunk = capacityThunk;
        if (nearMiss != null) audio.nearMiss = nearMiss;
        if (nebulaTick != null) audio.nebulaTick = nebulaTick;
        if (dealFlourish != null) audio.dealFlourish = dealFlourish;
    }
}
