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
    }
}
