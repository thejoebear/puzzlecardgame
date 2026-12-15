using UnityEngine;

/// <summary>
/// Soft ambient juice when the player idles in Play — chime + bloom + stock sparkle.
/// Does not auto-solve or call ShowHint (that stays a deliberate player action).
/// </summary>
public class IdleHintPulse : MonoBehaviour
{
    public static IdleHintPulse Instance { get; private set; }

    [Tooltip("Seconds of no input before a soft ambient pulse.")]
    public float idleSeconds = 8f;

    private float _lastInputAt;
    private SolitaireManager _manager;
    private bool _pulsedThisIdle;

    public static IdleHintPulse Ensure()
    {
        if (Instance != null) return Instance;
        Instance = FindFirstObjectByType<IdleHintPulse>();
        if (Instance != null) return Instance;
        var go = new GameObject(nameof(IdleHintPulse));
        DontDestroyOnLoad(go);
        Instance = go.AddComponent<IdleHintPulse>();
        return Instance;
    }

    void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
        _lastInputAt = Time.unscaledTime;
    }

    void Update()
    {
        if (Input.anyKeyDown || Input.GetMouseButton(0) || Input.touchCount > 0)
            NoteInput();

        if (_manager == null)
            _manager = FindFirstObjectByType<SolitaireManager>();
        if (_manager == null) return;

        if (!IsActivelyPlaying())
        {
            _pulsedThisIdle = false;
            return;
        }

        if (Time.unscaledTime - _lastInputAt < idleSeconds)
        {
            _pulsedThisIdle = false;
            return;
        }

        if (_pulsedThisIdle) return;
        _pulsedThisIdle = true;
        SoftPulse();
    }

    public void NoteInput()
    {
        _lastInputAt = Time.unscaledTime;
        _pulsedThisIdle = false;
    }

    private bool IsActivelyPlaying()
    {
        if (_manager.victoryPanel != null && _manager.victoryPanel.activeSelf) return false;
        if (_manager.gameOverPanel != null && _manager.gameOverPanel.activeSelf) return false;
        if (_manager.activeLevel == null) return false;
        return true;
    }

    private void SoftPulse()
    {
        Vector3 pos = _manager.stockPile != null ? _manager.stockPile.position : Vector3.zero;
        FeelFeedback.Ensure()?.PlayHintFallback();
        CelestialVFXManager.Ensure()?.PlaySoftSpark(pos);
        ComboRingVfx.Ensure()?.Pulse(pos, 1);
        if (CelestialJuiceManager.Instance != null)
            CelestialJuiceManager.Instance.PulseBloom(0.8f, 0.35f);

        // Also wink a random face-up card so the board feels alive.
        if (CardRegistry.Instance == null) return;
        CardDisplay pick = null;
        int seen = 0;
        foreach (var display in CardRegistry.Instance.GetAllCards())
        {
            if (display == null || !display.gameObject.activeInHierarchy || !display.IsFaceUp) continue;
            seen++;
            if (Random.Range(0, seen) == 0) pick = display;
        }
        if (pick != null)
            CelestialVFXManager.Ensure()?.PlaySoftSpark(pick.transform.position);
    }
}
