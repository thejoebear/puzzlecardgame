using UnityEngine;

/// <summary>
/// Builds lightweight UI-space particle bursts at runtime so juice works without prefab wiring.
/// </summary>
public static class RuntimeParticleFactory
{
    public static ParticleSystem CreateBurst(
        string name,
        Transform parent,
        Color color,
        float lifetime = 0.55f,
        float speed = 120f,
        float size = 8f,
        int count = 18,
        float gravity = 40f)
    {
        var go = new GameObject(name);
        if (parent != null) go.transform.SetParent(parent, false);
        go.transform.localPosition = Vector3.zero;

        var ps = go.AddComponent<ParticleSystem>();
        var main = ps.main;
        main.playOnAwake = false;
        main.loop = false;
        main.duration = 0.2f;
        main.startLifetime = lifetime;
        main.startSpeed = speed;
        main.startSize = size;
        main.startColor = color;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.maxParticles = Mathf.Max(count * 2, 32);
        main.gravityModifier = 0f;

        var emission = ps.emission;
        emission.rateOverTime = 0f;
        emission.SetBursts(new[] { new ParticleSystem.Burst(0f, (short)count) });

        var shape = ps.shape;
        shape.enabled = true;
        shape.shapeType = ParticleSystemShapeType.Circle;
        shape.radius = 6f;

        var velocity = ps.velocityOverLifetime;
        velocity.enabled = true;
        velocity.y = new ParticleSystem.MinMaxCurve(-gravity * 0.15f, -gravity);

        var colorOver = ps.colorOverLifetime;
        colorOver.enabled = true;
        var grad = new Gradient();
        grad.SetKeys(
            new[] { new GradientColorKey(color, 0f), new GradientColorKey(color, 1f) },
            new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(0f, 1f) });
        colorOver.color = grad;

        var sizeOver = ps.sizeOverLifetime;
        sizeOver.enabled = true;
        sizeOver.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 1f, 1f, 0.15f));

        var renderer = go.GetComponent<ParticleSystemRenderer>();
        renderer.material = new Material(Shader.Find("Sprites/Default") ?? Shader.Find("Universal Render Pipeline/2D/Sprite-Unlit-Default"));
        renderer.sortingOrder = 120;

        return ps;
    }

    public static void EmitAt(ParticleSystem ps, Vector3 worldPos, int? count = null)
    {
        if (ps == null) return;
        ps.transform.position = worldPos;
        ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        if (count.HasValue)
        {
            var emit = new ParticleSystem.EmitParams();
            ps.Emit(emit, count.Value);
        }
        else
        {
            ps.Play();
        }
    }
}
