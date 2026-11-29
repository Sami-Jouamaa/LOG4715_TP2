using System;

/// <summary>
/// Everything the onboarding can wait for. Spell and movement scripts raise these.
/// </summary>
public enum TutorialAction
{
    None,           // info-only step, ends on a timer
    Jump,
    Dash,           // Cloudburst
    Fireball,
    ConjureSlime,
    Telekinesis,
    AbsorbMagic,    // raise only on a SUCCESSFUL block
    ZoneCrossed     // raised by a TutorialActionTrigger placed at the end of a zone
}

public static class TutorialEvents
{
    public static event Action<TutorialAction> OnAction;

    public static void Raise(TutorialAction action)
    {
        OnAction?.Invoke(action);
    }
}
