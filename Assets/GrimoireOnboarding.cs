using UnityEngine;

/// <summary>
/// Makes a GrimoireTrigger show an onboarding message in the TutorialPopup.
/// Add it on the same GameObject as GrimoireTrigger. The popup shows the grimoire's
/// Title and Message plus the optional hint below, and closes when the player leaves the zone.
/// </summary>
[RequireComponent(typeof(GrimoireTrigger))]
public class GrimoireOnboarding : MonoBehaviour
{
    [Tooltip("Optional tip shown in the blue box under the message (e.g. the key to press).")]
    [SerializeField, TextArea(1, 3)] private string hint = "";
    [SerializeField] private bool hideWhenPlayerLeaves = true;

    private GrimoireTrigger trigger;

    private void Awake()
    {
        trigger = GetComponent<GrimoireTrigger>();
        trigger.onOpened.AddListener(OnOpened);
        trigger.onClosed.AddListener(OnClosed);
    }

    private void OnDestroy()
    {
        if (!trigger) return;
        trigger.onOpened.RemoveListener(OnOpened);
        trigger.onClosed.RemoveListener(OnClosed);
    }

    private void OnOpened(string message) => TutorialPopup.Show(trigger.Title, message, hint);

    private void OnClosed()
    {
        if (hideWhenPlayerLeaves) TutorialPopup.Hide();
    }
}
