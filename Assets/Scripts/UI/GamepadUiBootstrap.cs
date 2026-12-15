using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;

/// <summary>
/// Ensures Input System UI module can drive gamepad/keyboard navigation for a11y focus chains.
/// </summary>
public class GamepadUiBootstrap : MonoBehaviour
{
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Bootstrap()
    {
        var es = EventSystem.current ?? Object.FindFirstObjectByType<EventSystem>();
        if (es == null)
        {
            var go = new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
            es = go.GetComponent<EventSystem>();
        }

        var module = es.GetComponent<InputSystemUIInputModule>();
        if (module == null)
            module = es.gameObject.AddComponent<InputSystemUIInputModule>();

        module.enabled = true;
        // Prefer gamepad/keyboard moves over pointer stealing focus on TV / controller play.
        if (Gamepad.current != null)
            module.pointerBehavior = UIPointerBehavior.SingleMouseOrPenButMultiTouchAndTrack;

        // High-impact: dual modules fight for Submit/Cancel and break gamepad focus chains.
        var legacy = es.GetComponent<StandaloneInputModule>();
        if (legacy != null) legacy.enabled = false;

        var oldInput = es.GetComponent("UnityEngine.InputSystem.UI.InputSystemUIInputModule");
        // Ensure only one active UI module remains.
        foreach (var behaviour in es.GetComponents<BaseInputModule>())
        {
            if (behaviour != null && behaviour != module)
                behaviour.enabled = false;
        }
    }
}
