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

    void Awake()
    {
        Instance = this;
        // Generate some random points in background space if not assigned
        EnsureConstellationPointCapacity(50);

        if (hintPathRenderer != null)
        {
            hintPathRenderer.enabled = false;
            hintPathRenderer.sortingOrder = 100; // Above UI
            hintPathRenderer.startWidth = 0.2f;
            hintPathRenderer.endWidth = 0.05f;
        }
        if (nebulaOverlay != null) nebulaOverlay.SetActive(false);

        InitializePools();
    }

    private void EnsureConstellationPointCapacity(int count)
    {
        while (constellationPoints.Count < count)
        {
            constellationPoints.Add(new Vector3(Random.Range(-800f, 800f), Random.Range(-500f, 500f), 0f));
        }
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

        if (ProgressionManager.Instance == null) return;
        int totalStars = ProgressionManager.Instance.GetTotalStars();
        EnsureConstellationPointCapacity(totalStars);

        ParticleSystem.EmitParams emitParams = new ParticleSystem.EmitParams();
        for (int i = 0; i < totalStars; i++)
        {
            emitParams.position = constellationPoints[i];
            emitParams.startColor = new Color(1, 0.9f, 0.5f, 0.8f);
            emitParams.startSize = Random.Range(3f, 6f);
            backgroundStarSystem.Emit(emitParams, 1);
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
    public float bossWinSequenceDelay = 3.2f;

    [Header("Boss Presentation")]
    public Image bossVignette;
    public Color bossVignetteColor = new Color(0.55f, 0.12f, 0.18f, 0.35f);
    private float cachedWinSequenceDelay = -1f;
    private Coroutine bossVignetteRoutine;

    public void FadeHUD(float targetAlpha, float duration)
    {
        if (hudCanvasGroup != null) StartCoroutine(FadeHUDRoutine(targetAlpha, duration));
    }

    public void PlayBossEntrance()
    {
        FadeHUD(1f, 0.2f);
        EnsureBossVignette();
        if (bossVignetteRoutine != null) StopCoroutine(bossVignetteRoutine);
        bossVignetteRoutine = StartCoroutine(BossVignettePulse(true));
        if (CelestialJuiceManager.Instance != null)
            CelestialJuiceManager.Instance.PulseBloom(2.4f, 0.55f);
    }

    public void ClearBossPresentation()
    {
        if (bossVignetteRoutine != null) StopCoroutine(bossVignetteRoutine);
        if (bossVignette != null)
        {
            var c = bossVignette.color;
            c.a = 0f;
            bossVignette.color = c;
            bossVignette.gameObject.SetActive(false);
        }
        if (cachedWinSequenceDelay >= 0f)
        {
            winSequenceDelay = cachedWinSequenceDelay;
            cachedWinSequenceDelay = -1f;
        }
    }

    public void PrepareBossWinSequence()
    {
        if (cachedWinSequenceDelay < 0f) cachedWinSequenceDelay = winSequenceDelay;
        winSequenceDelay = Mathf.Max(winSequenceDelay, bossWinSequenceDelay);
    }

    public void PlayBossWinBurst()
    {
        if (starDustPrefab != null && backgroundContainer != null)
        {
            for (int i = 0; i < 12; i++)
            {
                Vector3 pos = new Vector3(Random.Range(-4f, 4f), Random.Range(-2.5f, 2.5f), 0f);
                ParticleSystem ps = GetFromPool(starDustPrefab, backgroundContainer.TransformPoint(pos));
                if (ps != null)
                {
                    var main = ps.main;
                    main.startColor = new ParticleSystem.MinMaxGradient(new Color(1f, 0.55f, 0.25f, 1f));
                    ps.Play();
                    StartCoroutine(ReturnToPoolAfter(ps, 2.5f));
                }
            }
        }
        if (CelestialJuiceManager.Instance != null)
            CelestialJuiceManager.Instance.PulseBloom(3f, 0.7f);

        // Fade vignette only; keep extended winSequenceDelay until ClearBossPresentation (next init).
        if (bossVignetteRoutine != null) StopCoroutine(bossVignetteRoutine);
        if (bossVignette != null)
            StartCoroutine(FadeBossVignetteOut());
    }

    private IEnumerator FadeBossVignetteOut()
    {
        if (bossVignette == null) yield break;
        Color start = bossVignette.color;
        float t = 0f;
        while (t < 0.6f)
        {
            t += Time.deltaTime;
            float a = Mathf.Lerp(start.a, 0f, t / 0.6f);
            bossVignette.color = new Color(start.r, start.g, start.b, a);
            yield return null;
        }
        bossVignette.gameObject.SetActive(false);
    }

    private void EnsureBossVignette()
    {
        if (bossVignette != null) return;
        Canvas canvas = Object.FindAnyObjectByType<Canvas>();
        if (canvas == null) return;

        GameObject go = new GameObject("BossVignette", typeof(RectTransform), typeof(Image));
        go.transform.SetParent(canvas.transform, false);
        go.transform.SetAsFirstSibling();
        var rt = go.GetComponent<RectTransform>();
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;
        bossVignette = go.GetComponent<Image>();
        bossVignette.raycastTarget = false;
        bossVignette.color = new Color(bossVignetteColor.r, bossVignetteColor.g, bossVignetteColor.b, 0f);
        go.SetActive(false);
    }

    private IEnumerator BossVignettePulse(bool active)
    {
        EnsureBossVignette();
        if (bossVignette == null) yield break;
        bossVignette.gameObject.SetActive(true);
        Color baseColor = bossVignetteColor;
        float elapsed = 0f;
        while (active)
        {
            elapsed += Time.deltaTime;
            float a = baseColor.a * (0.65f + 0.35f * Mathf.Sin(elapsed * 2.2f));
            bossVignette.color = new Color(baseColor.r, baseColor.g, baseColor.b, a);
            yield return null;
        }
    }

    private IEnumerator FadeHUDRoutine(float target, float duration)
    {
        float start = hudCanvasGroup.alpha;
        float elapsed = 0;
        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            hudCanvasGroup.alpha = Mathf.Lerp(start, target, elapsed / duration);
            yield return null;
        }
        hudCanvasGroup.alpha = target;
        hudCanvasGroup.interactable = target > 0.5f;
        hudCanvasGroup.blocksRaycasts = target > 0.5f;
    }

    public void PlayWinConstellation(List<Transform> cards, List<Vector2> shape)
    {
        Debug.Log($"[WinSequence] Starting constellation with {cards.Count} cards and {shape.Count} points.");
        if (shape == null || shape.Count == 0) 
        {
            Debug.LogWarning("[WinSequence] Shape is null or empty!");
            return;
        }
        
        // Fade HUD out first
        FadeHUD(0, 0.5f);
        
        StartCoroutine(WinConstellationRoutine(cards, shape));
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
    }

    public void ClearWinConstellation()
    {
        if (backgroundContainer == null) return;
        foreach (Transform child in backgroundContainer)
        {
            if (child.name == "WinConstellationLine") Destroy(child.gameObject);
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
    }

    public void PlayCleanupEffect(List<Transform> cards, Vector3 targetPoint)
{
        Vector3 backgroundTarget = constellationPoints[Random.Range(0, constellationPoints.Count)];
        StartCoroutine(CleanupRoutine(cards, backgroundTarget));
    }

    private IEnumerator CleanupRoutine(List<Transform> cards, Vector3 backgroundTarget)
    {
        for (int i = 0; i < cards.Count; i++)
        {
            Transform card = cards[i];
            if (card == null) continue;

            // Keep the card active in hierarchy so CardMotion can coroutine.
            // Parent under this VFX host briefly if the pile/parent was deactivated.
            if (!card.gameObject.activeInHierarchy)
            {
                card.SetParent(transform, true);
                card.gameObject.SetActive(true);
            }
            else if (!card.gameObject.activeSelf)
            {
                card.gameObject.SetActive(true);
            }

            ParticleSystem ps = GetFromPool(starDustPrefab, card.position);
            if (ps != null)
                StartCoroutine(MoveParticleSystem(ps, backgroundTarget));

            CardMotion motion = card.GetComponent<CardMotion>();
            if (motion == null) motion = card.gameObject.AddComponent<CardMotion>();

            Transform captured = card;
            motion.MoveToWorld(backgroundTarget, 0.6f, () =>
            {
                if (captured != null)
                    captured.gameObject.SetActive(false);
                EmitSingleBackgroundStar(backgroundTarget);
            }, null, Vector3.zero);

            yield return new WaitForSeconds(0.05f);
        }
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
