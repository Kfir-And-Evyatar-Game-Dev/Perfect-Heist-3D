using UnityEngine;

/// <summary>
/// Shows the guard's state above its head, always facing the camera:
/// nothing on patrol, a yellow "?" when suspicious or searching, a red "!" when chasing.
/// The flashlight turns red during a chase too.
/// </summary>
public class GuardAlertIcon : MonoBehaviour
{
    public GuardController guard;
    public TextMesh icon;
    public Light flashlight;

    public Color calmLight = new Color(1f, 0.95f, 0.8f);
    public Color suspiciousColor = new Color(1f, 0.85f, 0.2f);
    public Color chaseColor = new Color(1f, 0.25f, 0.2f);

    [Tooltip("Alertness above this shows a faint \"?\" while the guard still patrols.")]
    public float showQuestionAbove = 0.05f;

    Camera viewCamera;

    void LateUpdate()
    {
        if (guard == null || icon == null) return;
        if (viewCamera == null) viewCamera = Camera.main;

        switch (guard.State)
        {
            case GuardState.Chase: Show("!", chaseColor); break;
            case GuardState.Suspicious:
            case GuardState.Search: Show("?", suspiciousColor); break;
            default: Show(guard.Alertness > showQuestionAbove ? "?" : "", Color.Lerp(Color.white, suspiciousColor, guard.Alertness)); break;
        }
        if (flashlight != null) flashlight.color = guard.State == GuardState.Chase ? chaseColor : calmLight;

        if (viewCamera != null) icon.transform.rotation = viewCamera.transform.rotation;
    }

    void Show(string text, Color color)
    {
        icon.text = text;
        icon.color = color;
    }
}
