using UnityEngine;

/// <summary>
/// Place at the END of a zone (e.g. the far ledge of the combo gap, past the StoneFist,
/// past the anti-magic pit). Raises an action so steps with "ZoneCrossed" complete.
/// </summary>
[RequireComponent(typeof(Collider))]
public class TutorialActionTrigger : MonoBehaviour
{
    [SerializeField] TutorialAction action = TutorialAction.ZoneCrossed;
    [SerializeField] string playerTag = "Player";

    void Reset()
    {
        GetComponent<Collider>().isTrigger = true;
    }

    void OnTriggerEnter(Collider other)
    {
        if (other.CompareTag(playerTag)) TutorialEvents.Raise(action);
    }
}