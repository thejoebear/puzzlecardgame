using UnityEngine;

public class ScreenShake : SceneSingleton<ScreenShake>
{
    private Vector3 originalPos;
    private float currentDuration;
    private float currentAmount;
    private float totalDuration;

    protected override void Awake()
    {
        base.Awake();
        if (Instance != this) return;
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

    private void Update()
    {
        if (currentDuration <= 0) return;

        transform.localPosition = originalPos + Random.insideUnitSphere * currentAmount;
        currentDuration -= Time.deltaTime;

        if (currentDuration <= 0)
            transform.localPosition = originalPos;
    }
}
