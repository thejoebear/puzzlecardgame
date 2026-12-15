using UnityEngine;
using UnityEngine.UI;
using System.Collections;
using System.Collections.Generic;

public class CelestialVFXManager : MonoBehaviour
{
    public static CelestialVFXManager Instance;

    public ParticleSystem starDustPrefab;
    public Sprite starDustSprite;
    
    [Header("Ability Effects")]
    public ParticleSystem gravityVortexPrefab;
    public GameObject nebulaOverlay;
    public ParticleSystem focusBeamPrefab;

    [Header("Hint Visualization")]
    public LineRenderer hintPathRenderer;
    public ParticleSystem hintSparklePrefab;

    [Header("Background Settings")]
    public ParticleSystem backgroundStarSystem;
    public Transform backgroundContainer;
    public int starsPerConstellation = 5;
    private List<Vector3> constellationPoints = new List<Vector3>();

    private Dictionary<ParticleSystem, List<ParticleSystem>> pools = new Dictionary<ParticleSystem, List<ParticleSystem>>();
    private Coroutine cleanupCoroutine;
    private Coroutine fadeHudCoroutine;
    private Coroutine winConstellationCoroutine;

    // Runtime-built bursts (no prefab wiring required)
    private ParticleSystem _dealSparkle;
    private ParticleSystem _softSpark;
    private ParticleSystem _foundationBurst;
    private ParticleSystem _revealShimmer;
    private ParticleSystem _errorPuff;
    private ParticleSystem _clearBurst;
    private ParticleSystem _starIgnite;
    private ParticleSystem _winFanfare;
    private ParticleSystem _dragTrail;
    private Image _loseDimOverlay;
    private CanvasGroup _loseDimGroup;
    private float _nextDragTrailAt;

    public static CelestialVFXManager Ensure()
    {
        if (Instance != null) return Instance;
        Instance = FindFirstObjectByType<CelestialVFXManager>();
        if (Instance != null) return Instance;

        var go = new GameObject(nameof(CelestialVFXManager));
        Instance = go.AddComponent<CelestialVFXManager>();
        return Instance;
    }

    void Awake()
    {
        Instance = this;
        // Generate some random points in background space if not assigned
        for (int i = 0; i < 50; i++)
        {
            constellationPoints.Add(new Vector3(Random.Range(-800f, 800f), Random.Range(-500f, 500f), 0f));
        }

        if (hintPathRenderer != null)
        {
            hintPathRenderer.enabled = false;
            hintPathRenderer.sortingOrder = 100; // Above UI
            hintPathRenderer.startWidth = 0.2f;
            hintPathRenderer.endWidth = 0.05f;
        }
        if (nebulaOverlay != null) nebulaOverlay.SetActive(false);

        InitializePools();
        EnsureRuntimeBursts();
    }

    private void EnsureRuntimeBursts()
    {
        if (_dealSparkle == null)
            _dealSparkle = RuntimeParticleFactory.CreateBurst("DealSparkle", transform, new Color(0.85f, 0.95f, 1f, 1f), 0.4f, 90f, 6f, 10, 20f);
        if (_softSpark == null)
            _softSpark = RuntimeParticleFactory.CreateBurst("SoftSpark", transform, new Color(1f, 0.95f, 0.75f, 1f), 0.35f, 70f, 5f, 8, 15f);
        if (_foundationBurst == null)
            _foundationBurst = RuntimeParticleFactory.CreateBurst("FoundationBurst", transform, new Color(1f, 0.82f, 0.35f, 1f), 0.55f, 140f, 9f, 22, 30f);
        if (_revealShimmer == null)
            _revealShimmer = RuntimeParticleFactory.CreateBurst("RevealShimmer", transform, new Color(0.7f, 0.9f, 1f, 1f), 0.5f, 100f, 7f, 14, 10f);
        if (_errorPuff == null)
            _errorPuff = RuntimeParticleFactory.CreateBurst("ErrorPuff", transform, new Color(1f, 0.35f, 0.4f, 1f), 0.3f, 60f, 5f, 8, 5f);
        if (_clearBurst == null)
            _clearBurst = RuntimeParticleFactory.CreateBurst("ClearBurst", transform, new Color(0.95f, 0.85f, 1f, 1f), 0.7f, 180f, 11f, 28, 25f);
        if (_starIgnite == null)
            _starIgnite = RuntimeParticleFactory.CreateBurst("StarIgnite", transform, new Color(1f, 0.92f, 0.45f, 1f), 0.6f, 160f, 10f, 20, 18f);
        if (_winFanfare == null)
            _winFanfare = RuntimeParticleFactory.CreateBurst("WinFanfare", transform, new Color(1f, 0.88f, 0.55f, 1f), 1.0f, 220f, 14f, 40, 35f);
        if (_dragTrail == null)
            _dragTrail = RuntimeParticleFactory.CreateBurst("DragTrail", transform, new Color(0.75f, 0.9f, 1f, 0.9f), 0.35f, 40f, 4f, 4, 8f);
    }

    public void EmitDragTrail(Vector3 worldPos)
    {
        if (Time.unscaledTime < _nextDragTrailAt) return;
        _nextDragTrailAt = Time.unscaledTime + 0.045f;
        EnsureRuntimeBursts();
        RuntimeParticleFactory.EmitAt(_dragTrail, worldPos, 3);
    }

    public void PlayDealSparkle(Vector3 worldPos)
    {
        EnsureRuntimeBursts();
        RuntimeParticleFactory.EmitAt(_dealSparkle, worldPos);
    }

    public void PlaySoftSpark(Vector3 worldPos)
    {
        EnsureRuntimeBursts();
        RuntimeParticleFactory.EmitAt(_softSpark, worldPos);
    }

    public void PlayFoundationBurst(Vector3 worldPos)
    {
        EnsureRuntimeBursts();
        RuntimeParticleFactory.EmitAt(_foundationBurst, worldPos);
    }

    public void PlayRevealShimmer(Vector3 worldPos)
    {
        EnsureRuntimeBursts();
        RuntimeParticleFactory.EmitAt(_revealShimmer, worldPos);
    }

    public void PlayErrorPuff(Vector3 worldPos)
    {
        EnsureRuntimeBursts();
        RuntimeParticleFactory.EmitAt(_errorPuff, worldPos);
    }

    public void PlayCategoryClearBurst(Vector3 worldPos)
    {
        EnsureRuntimeBursts();
        RuntimeParticleFactory.EmitAt(_clearBurst, worldPos);
    }

    public void PlayStarIgnite(Vector3 worldPos)
    {
        EnsureRuntimeBursts();
        RuntimeParticleFactory.EmitAt(_starIgnite, worldPos);
    }

    public void PlayWinFanfareBurst()
    {
        EnsureRuntimeBursts();
        Vector3 center = backgroundContainer != null ? backgroundContainer.position : Vector3.zero;
        RuntimeParticleFactory.EmitAt(_winFanfare, center);
        // Extra ring
        StartCoroutine(DelayedBurst(_winFanfare, center + Vector3.up * 40f, 0.18f));
        StartCoroutine(DelayedBurst(_foundationBurst, center + Vector3.left * 80f, 0.32f));
        StartCoroutine(DelayedBurst(_foundationBurst, center + Vector3.right * 80f, 0.32f));
    }

    private IEnumerator DelayedBurst(ParticleSystem ps, Vector3 pos, float delay)
    {
        yield return new WaitForSeconds(delay);
        RuntimeParticleFactory.EmitAt(ps, pos);
    }

    public void PlayLoseDim()
    {
        EnsureLoseOverlay();
        StopCoroutine(nameof(LoseDimRoutine));
        StartCoroutine(LoseDimRoutine());
    }

    private void EnsureLoseOverlay()
    {
        if (_loseDimOverlay != null) return;

        Canvas canvas = FindFirstObjectByType<Canvas>();
        if (canvas == null) return;

        var go = new GameObject("LoseDimOverlay", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(CanvasGroup));
        go.transform.SetParent(canvas.transform, false);
        var rt = go.GetComponent<RectTransform>();
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;
        _loseDimOverlay = go.GetComponent<Image>();
        _loseDimOverlay.color = new Color(0.05f, 0.05f, 0.12f, 0f);
        _loseDimOverlay.raycastTarget = false;
        _loseDimGroup = go.GetComponent<CanvasGroup>();
        _loseDimGroup.blocksRaycasts = false;
        _loseDimGroup.interactable = false;
        go.transform.SetAsLastSibling();
    }

    private IEnumerator LoseDimRoutine()
    {
        if (_loseDimOverlay == null) yield break;
        Color c = _loseDimOverlay.color;
        float elapsed = 0f;
        float inDuration = 0.45f;
        while (elapsed < inDuration)
        {
            elapsed += Time.deltaTime;
            c.a = Mathf.Lerp(0f, 0.45f, elapsed / inDuration);
            _loseDimOverlay.color = c;
            yield return null;
        }

        yield return new WaitForSeconds(1.2f);

        elapsed = 0f;
        float outDuration = 0.6f;
        while (elapsed < outDuration)
        {
            elapsed += Time.deltaTime;
            c.a = Mathf.Lerp(0.45f, 0f, elapsed / outDuration);
            _loseDimOverlay.color = c;
            yield return null;
        }
        c.a = 0f;
        _loseDimOverlay.color = c;
    }

    private void InitializePools()
    {
        if (starDustPrefab != null) pools[starDustPrefab] = new List<ParticleSystem>();
        if (gravityVortexPrefab != null) pools[gravityVortexPrefab] = new List<ParticleSystem>();
        if (focusBeamPrefab != null) pools[focusBeamPrefab] = new List<ParticleSystem>();
        if (hintSparklePrefab != null) pools[hintSparklePrefab] = new List<ParticleSystem>();
    }

    private ParticleSystem GetFromPool(ParticleSystem prefab, Vector3 position)
    {
        if (prefab == null) return null;
        if (!pools.ContainsKey(prefab)) pools[prefab] = new List<ParticleSystem>();
        
        List<ParticleSystem> pool = pools[prefab];
        for (int i = 0; i < pool.Count; i++)
        {
            if (pool[i] != null && !pool[i].gameObject.activeInHierarchy)
            {
                pool[i].transform.position = position;
                pool[i].gameObject.SetActive(true);
                return pool[i];
            }
        }

        ParticleSystem newInstance = Instantiate(prefab, position, Quaternion.identity);
        pool.Add(newInstance);
        return newInstance;
    }

    private IEnumerator ReturnToPoolAfter(ParticleSystem ps, float delay)
    {
        yield return new WaitForSeconds(delay);
        if (ps != null) ps.gameObject.SetActive(false);
    }

    void Start()
    {
        RefreshBackgroundStars();
    }

    public void RefreshBackgroundStars()
    {
        if (backgroundContainer == null || ProgressionManager.Instance == null) return;

        // Clear existing legacy stars
        foreach (Transform child in backgroundContainer)
        {
            if (child.name == "Star") Destroy(child.gameObject);
        }

        if (backgroundStarSystem == null) return;
        backgroundStarSystem.Clear();

        // Calculate total stars earned
        int totalStars = 0;
        for (int i = 0; i < 100; i++)
        {
            totalStars += ProgressionManager.Instance.GetStars(i);
        }

        ParticleSystem.EmitParams emitParams = new ParticleSystem.EmitParams();
        for (int i = 0; i < totalStars; i++)
        {
            if (i < constellationPoints.Count)
            {
                emitParams.position = constellationPoints[i];
                emitParams.startColor = new Color(1, 0.9f, 0.5f, 0.8f);
                emitParams.startSize = Random.Range(3f, 6f);
                backgroundStarSystem.Emit(emitParams, 1);
            }
        }
    }

    public void ShowStarlightPath(Vector3 start, Vector3 end)
    {
        if (hintPathRenderer == null) return;
        StartCoroutine(StarlightPathRoutine(start, end));
    }

    private IEnumerator StarlightPathRoutine(Vector3 start, Vector3 end)
    {
        hintPathRenderer.enabled = true;
        hintPathRenderer.positionCount = 2;
        hintPathRenderer.SetPosition(0, start);
        hintPathRenderer.SetPosition(1, start);

        float elapsed = 0;
        float duration = 0.5f;
        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            hintPathRenderer.SetPosition(1, Vector3.Lerp(start, end, elapsed / duration));
            yield return null;
        }

        ParticleSystem ps = GetFromPool(hintSparklePrefab, end);
        if (ps != null)
        {
            var renderer = ps.GetComponent<ParticleSystemRenderer>();
            if (renderer != null) renderer.sortingOrder = 101;
            ps.Play();
            StartCoroutine(ReturnToPoolAfter(ps, 2f));
        }

        yield return new WaitForSeconds(1f);
        hintPathRenderer.enabled = false;
    }

    public void PlayGravityEffect(Vector3 center)
    {
        ParticleSystem ps = GetFromPool(gravityVortexPrefab, center);
        if (ps != null)
        {
            var renderer = ps.GetComponent<ParticleSystemRenderer>();
            if (renderer != null) renderer.sortingOrder = 101;
            ps.Play();
            StartCoroutine(ReturnToPoolAfter(ps, 3f));
        }
    }

    public void PlayNebulaEffect(bool active)
    {
        if (nebulaOverlay != null)
        {
            nebulaOverlay.SetActive(active);
        }
    }

    public void PlayFocusEffect(Vector3 position)
    {
        ParticleSystem ps = GetFromPool(focusBeamPrefab, position);
        if (ps != null)
        {
            var renderer = ps.GetComponent<ParticleSystemRenderer>();
            if (renderer != null) renderer.sortingOrder = 101;
            ps.Play();
            StartCoroutine(ReturnToPoolAfter(ps, 2f));
        }
    }

    [Header("Win Sequence")]
    public CanvasGroup hudCanvasGroup;
    public GameObject constellationLinePrefab;
    public float winSequenceDelay = 0.5f;

    public void FadeHUD(float targetAlpha, float duration)
    {
        if (hudCanvasGroup == null) return;
        if (fadeHudCoroutine != null)
            StopCoroutine(fadeHudCoroutine);
        fadeHudCoroutine = StartCoroutine(FadeHUDRoutine(targetAlpha, duration));
    }

    private IEnumerator FadeHUDRoutine(float target, float duration)
    {
        float start = hudCanvasGroup.alpha;
        float elapsed = 0;
        float safeDuration = Mathf.Max(0.0001f, duration);
        while (elapsed < safeDuration)
        {
            elapsed += Time.deltaTime;
            hudCanvasGroup.alpha = Mathf.Lerp(start, target, elapsed / safeDuration);
            yield return null;
        }
        hudCanvasGroup.alpha = target;
        hudCanvasGroup.interactable = target > 0.5f;
        hudCanvasGroup.blocksRaycasts = target > 0.5f;
        fadeHudCoroutine = null;
    }

    /// <summary>Stops win constellation + overlapping FadeHUD so menu exit cannot leave HUD dead.</summary>
    public void CancelWinSequence()
    {
        if (winConstellationCoroutine != null)
        {
            StopCoroutine(winConstellationCoroutine);
            winConstellationCoroutine = null;
        }
        CancelCleanupEffects();
        ClearWinConstellation();
        if (fadeHudCoroutine != null)
        {
            StopCoroutine(fadeHudCoroutine);
            fadeHudCoroutine = null;
        }
        if (hudCanvasGroup != null)
        {
            hudCanvasGroup.alpha = 1f;
            hudCanvasGroup.interactable = true;
            hudCanvasGroup.blocksRaycasts = true;
        }
    }

    public void PlayWinConstellation(List<Transform> cards, List<Vector2> shape)
    {
        if (cards == null || cards.Count == 0)
        {
            ShipLog.Warn("[WinSequence] No cards for constellation.");
            return;
        }
        if (shape == null || shape.Count == 0)
        {
            ShipLog.Warn("[WinSequence] Shape is null or empty!");
            return;
        }

        ShipLog.Info($"[WinSequence] Starting constellation with {cards.Count} cards and {shape.Count} points.");

        // Fade HUD out first
        FadeHUD(0, 0.5f);

        if (winConstellationCoroutine != null)
            StopCoroutine(winConstellationCoroutine);
        winConstellationCoroutine = StartCoroutine(WinConstellationRoutine(cards, shape));
    }

    private IEnumerator WinConstellationRoutine(List<Transform> cards, List<Vector2> shape)
    {
        // Optional: Darken the board background slightly to pop the stars
        var board = GameObject.Find("Board")?.GetComponent<UnityEngine.UI.Image>();
        Color originalBoardColor = Color.white;
        if (board != null)
        {
            originalBoardColor = board.color;
            StartCoroutine(FadeBoardColor(board, new Color(0.1f, 0.1f, 0.2f, 1f), 1.0f));
        }

        // 1. Gather target points
        List<Vector3> worldPoints = new List<Vector3>();
        for (int i = 0; i < shape.Count; i++)
        {
            worldPoints.Add(new Vector3(shape[i].x, shape[i].y, 0));
        }

        // 2. Fly cards to points
        int count = Mathf.Min(cards.Count, shape.Count);
        for (int i = 0; i < count; i++)
        {
            Transform card = cards[i];
            Vector3 target = worldPoints[i];

            // Reparent to background or this manager to avoid fading with HUD
            // And ensure they are in front of the background but behind UI
            card.SetParent(backgroundContainer != null ? backgroundContainer : transform, true);

            ParticleSystem ps = GetFromPool(starDustPrefab, card.position);
            if (ps != null) StartCoroutine(MoveParticleSystem(ps, target));

            CardMotion motion = card.GetComponent<CardMotion>();
            if (motion != null)
            {
                motion.MoveToWorld(target, 0.8f, () => {
                    card.gameObject.SetActive(false);
                    EmitSingleBackgroundStar(target);
                }, null, Vector3.zero);
            }
            else
            {
                card.gameObject.SetActive(false);
                EmitSingleBackgroundStar(target);
            }

            yield return new WaitForSeconds(0.1f);
        }

        // Handle remaining cards if any
        if (cards.Count > count)
        {
            for (int i = count; i < cards.Count; i++)
            {
                Transform card = cards[i];
                Vector3 randomTarget = constellationPoints[Random.Range(0, constellationPoints.Count)];
                CardMotion motion = card.GetComponent<CardMotion>();
                if (motion != null)
                {
                    motion.MoveToWorld(randomTarget, 0.6f, () => card.gameObject.SetActive(false), null, Vector3.zero);
                }
                else card.gameObject.SetActive(false);
            }
        }

        yield return new WaitForSeconds(0.5f);

        // 3. Connect dots
        if (constellationLinePrefab != null)
        {
            for (int i = 0; i < worldPoints.Count - 1; i++)
            {
                GameObject lineObj = Instantiate(constellationLinePrefab, backgroundContainer);
                lineObj.name = "WinConstellationLine";
                LineRenderer lr = lineObj.GetComponent<LineRenderer>();
                if (lr != null)
                {
                    lr.sortingOrder = 50; // Above board, below main UI
                    lr.positionCount = 2;
lr.SetPosition(0, worldPoints[i]);
                    lr.SetPosition(1, worldPoints[i]);
                    StartCoroutine(AnimateLine(lr, worldPoints[i], worldPoints[i + 1]));
                }
                yield return new WaitForSeconds(0.2f);
            }
        }

        winConstellationCoroutine = null;
    }

    public void ClearWinConstellation()
    {
        if (backgroundContainer != null)
        {
            foreach (Transform child in backgroundContainer)
            {
                if (child.name == "WinConstellationLine") Destroy(child.gameObject);
            }
        }

        if (_loseDimOverlay != null)
        {
            Color c = _loseDimOverlay.color;
            c.a = 0f;
            _loseDimOverlay.color = c;
        }
    }

    private IEnumerator FadeBoardColor(UnityEngine.UI.Image img, Color target, float duration)
    {
        Color start = img.color;
        float elapsed = 0;
        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            img.color = Color.Lerp(start, target, elapsed / duration);
            yield return null;
        }
        img.color = target;
    }

    private IEnumerator AnimateLine(LineRenderer lr, Vector3 start, Vector3 end)
    {
        float elapsed = 0;
        float duration = 0.5f;
        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            lr.SetPosition(1, Vector3.Lerp(start, end, elapsed / duration));
            yield return null;
        }
        PlaySoftSpark(end);
        if (AudioManager.Instance != null) AudioManager.Instance.PlayStarPop();
    }

    public void PlayCleanupEffect(List<Transform> cards, Vector3 targetPoint)
    {
        if (constellationPoints == null || constellationPoints.Count == 0) return;

        Vector3 backgroundTarget = constellationPoints[Random.Range(0, constellationPoints.Count)];
        if (cleanupCoroutine != null)
            StopCoroutine(cleanupCoroutine);
        cleanupCoroutine = StartCoroutine(CleanupRoutine(cards, backgroundTarget));
    }

    public void CancelCleanupEffects()
    {
        if (cleanupCoroutine != null)
        {
            StopCoroutine(cleanupCoroutine);
            cleanupCoroutine = null;
        }
    }

    private IEnumerator CleanupRoutine(List<Transform> cards, Vector3 backgroundTarget)
    {
        for (int i = 0; i < cards.Count; i++)
        {
            Transform card = cards[i];
            if (card == null) continue;

            ParticleSystem ps = GetFromPool(starDustPrefab, card.position);
            if (ps != null)
            {
                StartCoroutine(MoveParticleSystem(ps, backgroundTarget));
            }

            CardMotion motion = card.GetComponent<CardMotion>();
            if (motion != null)
            {
                // Capture card for callback; Cancel() stops this motion without invoking onComplete
                Transform cardCapture = card;
                Vector3 targetCapture = backgroundTarget;
                motion.MoveToWorld(backgroundTarget, 0.6f, () => {
                    if (cardCapture != null) cardCapture.gameObject.SetActive(false);
                    EmitSingleBackgroundStar(targetCapture);
                }, null, Vector3.zero);
            }
            else
            {
                card.gameObject.SetActive(false);
            }

            yield return new WaitForSeconds(0.05f);
        }

        cleanupCoroutine = null;
    }

    private void EmitSingleBackgroundStar(Vector3 position)
    {
        if (backgroundStarSystem == null) return;
        ParticleSystem.EmitParams emitParams = new ParticleSystem.EmitParams();
        emitParams.position = position;
        emitParams.startColor = new Color(1, 0.9f, 0.5f, 0.8f);
        emitParams.startSize = Random.Range(3f, 6f);
        backgroundStarSystem.Emit(emitParams, 1);
    }

    private IEnumerator MoveParticleSystem(ParticleSystem ps, Vector3 target)
    {
        float elapsed = 0;
        float duration = 0.6f;
        Vector3 startPos = ps.transform.position;
        ps.Play();

        while (elapsed < duration)
        {
            if (ps == null || !ps.gameObject.activeInHierarchy) yield break;
            elapsed += Time.deltaTime;
            ps.transform.position = Vector3.Lerp(startPos, target, elapsed / duration);
            yield return null;
        }
        
        if (ps != null) ps.Stop();
        StartCoroutine(ReturnToPoolAfter(ps, 2f));
    }
}
