using UnityEngine;
using UnityEngine.InputSystem;

// The "touch and hold to open the menu" prompt shown when the tool starts. It fades in after a moment,
// pulses gently, and fades away for good the first time anyone touches the table.
// Its labels (one facing each operator) are children of this object in the scene.
public sealed class MenuHint : MonoBehaviour {
    [SerializeField] private CanvasGroup canvasGroup;
    [Tooltip("Seconds after the start before the prompt appears, if nobody has touched the table yet.")]
    [SerializeField, Min(0f)] private float showDelay = 2f;
    [SerializeField, Min(0.01f)] private float fadeDuration = 0.5f;
    [Tooltip("Pulses per second.")]
    [SerializeField, Min(0f)] private float pulseSpeed = 0.6f;
    [SerializeField, Range(0f, 1f)] private float pulseMinAlpha = 0.4f;

    private float elapsed;
    private bool dismissed;
    private float dismissElapsed;
    private float dismissStartAlpha;

    private void Awake() {
        canvasGroup.alpha = 0f;
        canvasGroup.interactable = false;
        canvasGroup.blocksRaycasts = false;
    }

    private void Update() {
        float deltaTime = Time.unscaledDeltaTime;

        if (!dismissed && PressedThisFrame()) {
            dismissed = true;
            dismissStartAlpha = canvasGroup.alpha;
        }

        if (dismissed) {
            dismissElapsed += deltaTime;
            float t = Mathf.Clamp01(dismissElapsed / fadeDuration);
            canvasGroup.alpha = Mathf.Lerp(dismissStartAlpha, 0f, t);

            if (t >= 1f)
                gameObject.SetActive(false);
            return;
        }

        elapsed += deltaTime;
        float shown = elapsed - showDelay;

        if (shown < 0f) {
            canvasGroup.alpha = 0f;
            return;
        }

        float fadeIn = Mathf.Clamp01(shown / fadeDuration);
        float wave = (Mathf.Cos(shown * pulseSpeed * 2f * Mathf.PI) + 1f) * 0.5f;
        canvasGroup.alpha = fadeIn * Mathf.Lerp(pulseMinAlpha, 1f, wave);
    }

    // Any finger (or the mouse, when testing in the Editor) going down anywhere on the table.
    private static bool PressedThisFrame() {
        Touchscreen touchscreen = Touchscreen.current;

        if (touchscreen != null) {
            foreach (var touch in touchscreen.touches) {
                if (touch.press.wasPressedThisFrame)
                    return true;
            }
        }

        Mouse mouse = Mouse.current;
        return mouse != null && mouse.leftButton.wasPressedThisFrame;
    }
}
