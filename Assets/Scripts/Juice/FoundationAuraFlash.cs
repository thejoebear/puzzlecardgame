using UnityEngine;

/// <summary>
/// Brief alpha flash on foundation aura after a land — mid-play presence.
/// </summary>
public static class FoundationAuraFlash
{
    public static void Flash(Pile pile)
    {
        if (pile == null || pile.auraImage == null || !pile.auraImage.gameObject.activeSelf) return;
        FoundationAuraWhoosh.MaybePlay();
        var feel = FeelFeedback.Ensure();
        if (feel != null) feel.StartCoroutine(FlashRoutine(pile));
    }

    private static System.Collections.IEnumerator FlashRoutine(Pile pile)
    {
        var img = pile.auraImage;
        if (img == null) yield break;
        Color c = img.color;
        float startA = c.a;
        c.a = Mathf.Min(0.55f, startA + 0.25f);
        img.color = c;
        yield return new WaitForSecondsRealtime(0.12f);
        if (img == null) yield break;
        c = img.color;
        c.a = startA;
        img.color = c;
    }
}
