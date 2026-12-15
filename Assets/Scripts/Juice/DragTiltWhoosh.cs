using UnityEngine;

/// <summary>
/// Soft whoosh when drag tilt velocity spikes — mid-play sensory only.
/// Attach via CardDraggable OnDrag when |velocityX| is high.
/// </summary>
public static class DragTiltWhoosh
{
    private static float _nextAt;

    public static void MaybePlay(float absVelocityX)
    {
        // Drag lift owns the grab beat — tilt whoosh removed (clarity pass).
    }
}
