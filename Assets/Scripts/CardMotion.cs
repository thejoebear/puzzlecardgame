using UnityEngine;
using System.Collections;

public class CardMotion : MonoBehaviour
{
    private Coroutine moveCoroutine;
    private Coroutine shakeCoroutine;
    private Coroutine juiceCoroutine;
    private CardDisplay cardDisplay;

    private void Awake()
    {
        cardDisplay = GetComponent<CardDisplay>();
    }
    
    public bool IsMoving => moveCoroutine != null;

    public void MoveTo(Vector3 localPosition, float duration = 0.2f, System.Action onComplete = null, Quaternion? localRotation = null, Vector3? localScale = null)
    {
        StopAll();
        moveCoroutine = StartCoroutine(MoveRoutine(localPosition, localRotation, localScale, duration, onComplete, false));
    }

    public void MoveToWorld(Vector3 worldPosition, float duration = 0.2f, System.Action onComplete = null, Quaternion? worldRotation = null, Vector3? targetScale = null)
    {
        StopAll();
        moveCoroutine = StartCoroutine(MoveRoutine(worldPosition, worldRotation, targetScale, duration, onComplete, true));
    }

    public void Cancel()
    {
        StopAll();
        cardDisplay?.SetLift(0);
    }

    private void StopAll()
    {
        if (moveCoroutine != null) StopCoroutine(moveCoroutine);
        if (shakeCoroutine != null) StopCoroutine(shakeCoroutine);
        if (juiceCoroutine != null) StopCoroutine(juiceCoroutine);
        moveCoroutine = null;
        shakeCoroutine = null;
        juiceCoroutine = null;
    }

    private IEnumerator MoveRoutine(Vector3 targetPos, Quaternion? targetRot, Vector3? targetScale, float duration, System.Action onComplete, bool worldSpace)
    {
        Vector3 startPos = worldSpace ? transform.position : transform.localPosition;
        Quaternion startRot = worldSpace ? transform.rotation : transform.localRotation;
        Vector3 startScale = transform.localScale;

        Quaternion endRot = targetRot ?? startRot;
        Vector3 endScale = targetScale ?? startScale;

        float elapsed = 0;

        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float t = elapsed / duration;
            // Back-Out easing formula
            float c1 = 1.70158f;
            float c3 = c1 + 1f;
            float easedT = 1f + c3 * Mathf.Pow(t - 1f, 3f) + c1 * Mathf.Pow(t - 1f, 2f);
            
            float lift = Mathf.Sin(t * Mathf.PI);
            cardDisplay?.SetLift(lift);

            if (worldSpace)
            {
                transform.position = Vector3.Lerp(startPos, targetPos, easedT);
                transform.rotation = Quaternion.Lerp(startRot, endRot, easedT);
            }
            else
            {
                transform.localPosition = Vector3.Lerp(startPos, targetPos, easedT);
                transform.localRotation = Quaternion.Lerp(startRot, endRot, easedT);
            }
            
            float liftScale = 1f + (lift * 0.07f);
            transform.localScale = Vector3.Lerp(startScale, endScale, easedT) * liftScale;
            yield return null;
        }

        cardDisplay?.SetLift(0);

        if (worldSpace)
        {
            transform.position = targetPos;
            transform.rotation = endRot;
        }
        else
        {
            transform.localPosition = targetPos;
            transform.localRotation = endRot;
        }
        transform.localScale = endScale;
        moveCoroutine = null;
        onComplete?.Invoke();
    }

    public void Shake()
    {
        // Never abort an in-flight MoveTo — that drops onComplete (stack reparent / snap)
        if (IsMoving) return;
        if (shakeCoroutine != null) StopCoroutine(shakeCoroutine);
        shakeCoroutine = StartCoroutine(ShakeRoutine());
    }

    /// <summary>Satisfying land pop after a legal drop — short overshoot, no clutter.</summary>
    public void PopSnap(float strength = 0.15f)
    {
        if (!isActiveAndEnabled) return;
        if (juiceCoroutine != null) StopCoroutine(juiceCoroutine);
        juiceCoroutine = StartCoroutine(PopSnapRoutine(strength));
    }

    /// <summary>Soft pop when a face-down card flips into play.</summary>
    public void RevealPop()
    {
        if (!isActiveAndEnabled) return;
        if (juiceCoroutine != null) StopCoroutine(juiceCoroutine);
        juiceCoroutine = StartCoroutine(PopSnapRoutine(0.76f));
    }

    /// <summary>Quick Y-squash flip cue when a buried card turns face-up.</summary>
    public void FlipReveal()
    {
        if (!isActiveAndEnabled) return;
        if (juiceCoroutine != null) StopCoroutine(juiceCoroutine);
        juiceCoroutine = StartCoroutine(FlipRevealRoutine());
    }

    private IEnumerator FlipRevealRoutine()
    {
        Vector3 baseScale = transform.localScale;
        if (baseScale == Vector3.zero) baseScale = Vector3.one;
        float elapsed = 0f;
        float duration = 0.12f;
        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / duration);
            float squash = t < 0.4f
                ? Mathf.Lerp(1f, 0.06f, t / 0.4f)
                : Mathf.Lerp(0.06f, 1f, (t - 0.4f) / 0.6f);
            transform.localScale = new Vector3(baseScale.x * (1.1f - squash * 0.1f), baseScale.y * squash, baseScale.z);
            yield return null;
        }
        transform.localScale = baseScale;
        yield return PopSnapRoutine(0.26f);
        juiceCoroutine = null;
    }

    private IEnumerator PopSnapRoutine(float strength)
    {
        Vector3 baseScale = transform.localScale;
        if (baseScale == Vector3.zero) baseScale = Vector3.one;
        float elapsed = 0f;
        float duration = 0.12f;
        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / duration);
            // Quick up then settle: 1 → 1+strength → 1
            float bump = t < 0.3f
                ? Mathf.Lerp(1f, 1f + strength, t / 0.3f)
                : Mathf.Lerp(1f + strength, 1f, (t - 0.3f) / 0.7f);
            transform.localScale = baseScale * bump;
            yield return null;
        }
        transform.localScale = baseScale;
        juiceCoroutine = null;
    }

    private IEnumerator ShakeRoutine()
    {
        Vector3 originalPos = transform.localPosition;
        Quaternion originalRot = transform.localRotation;
        float elapsed = 0;
        float duration = 0.24f;
        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float t = elapsed / duration;
            float damp = 1f - t;
            float x = Mathf.Sin(elapsed * 78f) * 9.5f * damp;
            float z = Mathf.Sin(elapsed * 60f) * 5.2f * damp;
            transform.localPosition = originalPos + new Vector3(x, 0, 0);
            transform.localRotation = originalRot * Quaternion.Euler(0, 0, z);
            yield return null;
        }
        transform.localPosition = originalPos;
        transform.localRotation = originalRot;
        shakeCoroutine = null;
    }
}
