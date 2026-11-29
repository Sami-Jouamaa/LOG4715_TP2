using UnityEngine;

/// <summary>
/// Place on a trigger volume at the start of a zone and assign its TutorialStep.
/// The player needs the tag below and a Rigidbody or CharacterController.
/// </summary>
[RequireComponent(typeof(Collider))]
public class TutorialTrigger : MonoBehaviour
{
    [SerializeField] TutorialStep step;
    [SerializeField] string playerTag = "Player";

    void Reset()
    {
        GetComponent<Collider>().isTrigger = true;
    }

    void OnTriggerEnter(Collider other)
    {
        if (!other.CompareTag(playerTag)) return;
        if (TutorialManager.Instance != null) TutorialManager.Instance.Request(step);
    }

    void OnTriggerExit(Collider other)
    {
        if (!other.CompareTag(playerTag)) return;
        if (TutorialManager.Instance != null) TutorialManager.Instance.Leave(step);
    }
}