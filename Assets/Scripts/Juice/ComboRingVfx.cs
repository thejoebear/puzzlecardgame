using UnityEngine;
using System.Collections;

/// <summary>
/// Expanding ring burst at combo land points — visual amp, no copy.
/// </summary>
public class ComboRingVfx : MonoBehaviour
{
    public static ComboRingVfx Ensure()
    {
        var existing = FindFirstObjectByType<ComboRingVfx>();
        if (existing != null) return existing;
        var host = FeelFeedback.Ensure();
        if (host == null) return null;
        return host.gameObject.AddComponent<ComboRingVfx>();
    }

    public void Pulse(Vector3 worldPos, int step)
    {
        if (FeelFeedback.Instance != null && !FeelFeedback.Instance.vfxEnabled) return;
        StartCoroutine(RingRoutine(worldPos, step));
    }

    private IEnumerator RingRoutine(Vector3 worldPos, int step)
    {
        var go = new GameObject("ComboRing");
        go.transform.position = worldPos;
        var lr = go.AddComponent<LineRenderer>();
        lr.useWorldSpace = true;
        lr.loop = true;
        lr.widthMultiplier = 3f + step * 0.6f;
        lr.positionCount = 32;
        lr.material = new Material(Shader.Find("Sprites/Default") ?? Shader.Find("Universal Render Pipeline/2D/Sprite-Unlit-Default"));
        Color baseColor = step >= 3
            ? new Color(0.65f, 0.9f, 1f, 0.9f)
            : new Color(1f, 0.9f, 0.45f, 0.85f);
        lr.startColor = baseColor;
        lr.endColor = baseColor;
        lr.sortingOrder = 130;

        float maxRadius = 28f + step * 10f;
        float duration = 0.35f + step * 0.04f;
        float elapsed = 0f;
        while (elapsed < duration)
        {
            elapsed += Time.unscaledDeltaTime;
            float t = elapsed / duration;
            float radius = Mathf.Lerp(6f, maxRadius, t);
            float alpha = 1f - t;
            Color c = new Color(baseColor.r, baseColor.g, baseColor.b, alpha);
            lr.startColor = c;
            lr.endColor = c;
            for (int i = 0; i < 32; i++)
            {
                float ang = (i / 32f) * Mathf.PI * 2f;
                lr.SetPosition(i, worldPos + new Vector3(Mathf.Cos(ang) * radius, Mathf.Sin(ang) * radius, 0f));
            }
            yield return null;
        }
        Destroy(go);
    }
}
