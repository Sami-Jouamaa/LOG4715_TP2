using UnityEngine;

/// <summary>
/// One onboarding prompt. Create with Assets > Create > Tutorial > Step,
/// or generate the defaults with Tools > Tutorial > Create Default Steps.
/// </summary>
[CreateAssetMenu(menuName = "Tutorial/Step", fileName = "TutorialStep")]
public class TutorialStep : ScriptableObject
{
    [Header("Text")]
    [TextArea] public string message;
    [TextArea] public string hint;
    public string confirmMessage = "OK!";

    [Header("Completion")]
    [Tooltip("Action that completes the step. None = info only, hides after Info Duration.")]
    public TutorialAction completeOn = TutorialAction.None;
    public float infoDuration = 4f;

    [Header("Escalating hint")]
    public int hintAfterDeaths = 3;
    public float hintAfterSeconds = 20f;

    [Header("Feedback")]
    public AudioClip confirmSound;
}