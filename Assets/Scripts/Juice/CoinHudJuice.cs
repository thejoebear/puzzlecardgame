using UnityEngine;
using TMPro;
using System.Collections;

/// <summary>
/// Pops coin HUD text when astral coins change. Pure presentation.
/// </summary>
public class CoinHudJuice : MonoBehaviour
{
    private static readonly System.Collections.Generic.List<CoinHudJuice> Active = new();

    public TextMeshProUGUI coinText;
    public float popScale = 1.25f;
    public float duration = 0.28f;
    public Color gainColor = new Color(1f, 0.92f, 0.45f, 1f);
    public Color spendColor = new Color(1f, 0.55f, 0.55f, 1f);

    private Color _baseColor = Color.white;
    private Coroutine _routine;

    void Awake()
    {
        if (coinText == null) coinText = GetComponentInChildren<TextMeshProUGUI>();
        if (coinText != null) _baseColor = coinText.color;
    }

    void OnEnable() => Active.Add(this);
    void OnDisable() => Active.Remove(this);

    public static void PulseAll(int signedDelta)
    {
        for (int i = Active.Count - 1; i >= 0; i--)
        {
            if (Active[i] == null) { Active.RemoveAt(i); continue; }
            Active[i].Pulse(signedDelta);
        }

        // Also refresh any CoinDisplayUI / ability HUD coin texts in scene.
        foreach (var ui in Object.FindObjectsByType<CoinDisplayUI>(FindObjectsInactive.Exclude, FindObjectsSortMode.None))
            ui.Refresh();
        if (AbilitySystem.Instance != null)
            AbilitySystem.Instance.UpdateHUDCoins();
    }

    public void Pulse(int signedDelta)
    {
        if (coinText == null) return;
        if (_routine != null) StopCoroutine(_routine);
        _routine = StartCoroutine(PulseRoutine(signedDelta));
    }

    private IEnumerator PulseRoutine(int signedDelta)
    {
        if (ProgressionManager.Instance != null)
            coinText.text = ProgressionManager.Instance.GetCoins().ToString();

        Color flash = signedDelta >= 0 ? gainColor : spendColor;
        Vector3 baseScale = Vector3.one;
        float elapsed = 0f;
        while (elapsed < duration)
        {
            elapsed += Time.unscaledDeltaTime;
            float t = elapsed / duration;
            float wave = Mathf.Sin(t * Mathf.PI);
            coinText.transform.localScale = baseScale * (1f + wave * (popScale - 1f));
            coinText.color = Color.Lerp(flash, _baseColor, t);
            yield return null;
        }
        coinText.transform.localScale = baseScale;
        coinText.color = _baseColor;
        _routine = null;
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Boot()
    {
        foreach (var ui in Object.FindObjectsByType<CoinDisplayUI>(FindObjectsInactive.Exclude, FindObjectsSortMode.None))
        {
            if (ui.GetComponent<CoinHudJuice>() == null)
            {
                var juice = ui.gameObject.AddComponent<CoinHudJuice>();
                juice.coinText = ui.coinText;
            }
        }

        if (AbilitySystem.Instance != null && AbilitySystem.Instance.hudCoinText != null)
        {
            var host = AbilitySystem.Instance.hudCoinText.gameObject;
            if (host.GetComponent<CoinHudJuice>() == null)
            {
                var juice = host.AddComponent<CoinHudJuice>();
                juice.coinText = AbilitySystem.Instance.hudCoinText;
            }
        }
    }
}
