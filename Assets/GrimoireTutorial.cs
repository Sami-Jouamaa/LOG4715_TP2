using UnityEngine;

/// <summary>
/// Bridges a GrimoireTrigger to the onboarding system.
/// Put it on the same object as GrimoireTrigger and assign the TutorialStep for that zone.
/// Opening the book shows the prompt; walking away hides it.
/// If the step is not completed yet, the book re-arms so the prompt comes back
/// when the player returns or respawns.
/// </summary>
[RequireComponent(typeof(GrimoireTrigger))]
public class GrimoireTutorial : MonoBehaviour
{
    [SerializeField] TutorialStep step;

    GrimoireTrigger grimoire;

    void Awake()
    {
        grimoire = GetComponent<GrimoireTrigger>();
        grimoire.onOpened.AddListener(OnOpened);
        grimoire.onClosed.AddListener(OnClosed);
    }

    void OnEnable() { PlayerControler.Respawned += OnRespawned; }
    void OnDisable() { PlayerControler.Respawned -= OnRespawned; }

    void OnDestroy()
    {
        if (grimoire == null) return;
        grimoire.onOpened.RemoveListener(OnOpened);
        grimoire.onClosed.RemoveListener(OnClosed);
    }

    void OnOpened(string message)
    {
        if (TutorialManager.Instance != null) TutorialManager.Instance.Request(step);
    }

    void OnClosed()
    {
        if (TutorialManager.Instance != null) TutorialManager.Instance.Leave(step);
        ResetIfNotCompleted();
    }

    void OnRespawned(PlayerControler player)
    {
        ResetIfNotCompleted();
    }

    void ResetIfNotCompleted()
    {
        var manager = TutorialManager.Instance;
        if (manager != null && step != null && !manager.IsCompleted(step))
            grimoire.ResetTrigger();
    }
}
