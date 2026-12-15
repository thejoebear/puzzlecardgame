using UnityEngine;

public class ScreenShake : MonoBehaviour
{
    public static ScreenShake Instance;

    private Vector3 originalPos;
    private float currentDuration;
    private float currentAmount;
    private float totalDuration;

    void Awake()
    {
        Instance = this;
        originalPos = transform.localPosition;
    }

    public void Shake(float duration = 0.2f, float amount = 5f)
    {
        // Keep the strongest request if overlapping shakes fire in the same beat.
        if (duration >= currentDuration)
        {
            currentDuration = duration;
            totalDuration = Mathf.Max(duration, 0.01f);
            currentAmount = amount;
        }
        else
        {
            currentAmount = Mathf.Max(currentAmount, amount);
        }
    }

    void Update()
    {
        if (currentDuration > 0)
        {
            float falloff = Mathf.Clamp01(currentDuration / totalDuration);
            transform.localPosition = originalPos + (Vector3)(Random.insideUnitCircle * currentAmount * falloff);
            currentDuration -= Time.deltaTime;

            if (currentDuration <= 0)
            {
                transform.localPosition = originalPos;
                currentAmount = 0f;
            }
        }
    }
}
