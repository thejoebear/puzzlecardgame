using UnityEngine;
using System.Collections;
using System.Collections.Generic;

/// <summary>
/// One-shot tips for puzzle modifiers + first-session beats.
/// Queues messages so toasts do not stomp each other during the opening minutes.
/// </summary>
public class OnboardingTipSystem : MonoBehaviour
{
    public static OnboardingTipSystem Instance { get; private set; }

    private struct QueuedTip
    {
        public string tipId;
        public string message;
        public float delay;
        public float duration;
    }

    private readonly Queue<QueuedTip> queue = new Queue<QueuedTip>();
    private bool draining;
    private Coroutine drainRoutine;

    void Awake()
    {
        Instance = this;
    }

    public static OnboardingTipSystem Ensure()
    {
        if (Instance != null) return Instance;
        GameObject go = new GameObject("OnboardingTipSystem");
        Instance = go.AddComponent<OnboardingTipSystem>();
        DontDestroyOnLoad(go);
        return Instance;
    }

    public void TryShow(string tipId, string message, float duration = 3.6f)
    {
        EnqueueTip(tipId, message, 0f, duration);
    }

    public void EnqueueTip(string tipId, string message, float delay, float duration)
    {
        if (string.IsNullOrEmpty(tipId) || string.IsNullOrEmpty(message)) return;
        if (ProgressionManager.Instance != null && ProgressionManager.Instance.HasSeenTip(tipId)) return;

        queue.Enqueue(new QueuedTip
        {
            tipId = tipId,
            message = message,
            delay = Mathf.Max(0f, delay),
            duration = Mathf.Max(1.5f, duration)
        });

        if (!draining)
        {
            if (drainRoutine != null) StopCoroutine(drainRoutine);
            drainRoutine = StartCoroutine(DrainQueue());
        }
    }

    private IEnumerator DrainQueue()
    {
        draining = true;
        while (queue.Count > 0)
        {
            QueuedTip tip = queue.Dequeue();
            if (ProgressionManager.Instance != null && ProgressionManager.Instance.HasSeenTip(tip.tipId))
                continue;

            if (tip.delay > 0f)
                yield return new WaitForSecondsRealtime(tip.delay);

            if (ProgressionManager.Instance != null)
                ProgressionManager.Instance.MarkTipSeen(tip.tipId);

            PlayFeedbackToast toast = PlayFeedbackToast.Ensure();
            if (toast != null)
                toast.Show(tip.message, tip.duration);
            else
                ShipLog.Info($"<color=cyan>[Tip]</color> {tip.message}");

            // Hold the lane slightly past toast fade so the next tip lands clean.
            yield return new WaitForSecondsRealtime(tip.duration + 0.45f);
        }
        draining = false;
        drainRoutine = null;
    }

    public void NotifyLevelStarted(LevelData level, int levelIndex = -1)
    {
        if (level == null) return;

        // During early session on L1/L2, FirstSessionHook owns the first toast lane —
        // delay modifier tips. From L3+, modifiers are the headline so land sooner.
        bool early = FirstSessionHook.Instance != null && FirstSessionHook.Instance.IsEarlySession();
        float delay = early ? (levelIndex <= 1 ? 4.2f : 1.1f) : 0f;

        if (level.useMysteryCards)
            EnqueueTip("tip_mystery", "Mystery cards hide their topic until revealed — try Astral Sight if you get stuck.", delay, 3.6f);
        if (level.lockedFoundationSlots > 0)
            EnqueueTip("tip_locks", "Some foundations are locked. Clear a full category to unlock the next slot.", delay, 3.6f);
        if (level.tableauCapacity > 0)
            EnqueueTip("tip_capacity", $"Columns cap at {level.tableauCapacity} cards this level — plan your stacks.", delay, 3.6f);
        if (level.useAnomalies)
            EnqueueTip("tip_anomaly", "Anomaly cards trigger special effects when sorted.", delay, 3.6f);
        if (level.foundationSlots == 0)
            EnqueueTip("tip_void", "The Void: no foundations. Clear categories as pure runs in the columns.", delay, 3.6f);
        if (level.levelName != null &&
            (level.levelName.IndexOf("Boss", System.StringComparison.OrdinalIgnoreCase) >= 0
             || level.levelName.IndexOf("Final Star", System.StringComparison.OrdinalIgnoreCase) >= 0
             || level.levelName.IndexOf("Nexus", System.StringComparison.OrdinalIgnoreCase) >= 0))
            EnqueueTip("tip_boss", "Boss node — tighter stars, denser modifiers, bigger coin payout.", delay, 3.6f);
    }
}
