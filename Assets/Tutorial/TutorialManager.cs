using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;

/// <summary>
/// Shows one onboarding prompt at a time, waits for the matching action,
/// confirms it, then never shows that step again (for this play session).
/// Put it on a HUD canvas object with a CanvasGroup and a TMP_Text child.
/// </summary>
public class TutorialManager : MonoBehaviour
{
    public static TutorialManager Instance { get; private set; }

    [Header("UI")]
    [SerializeField] TMP_Text promptText;
    [SerializeField] CanvasGroup promptGroup;
    [SerializeField] AudioSource audioSource;

    [Header("Timing")]
    [SerializeField] float fadeDuration = 0.25f;
    [SerializeField] float confirmDuration = 1f;

    readonly HashSet<TutorialStep> completed = new HashSet<TutorialStep>();
    readonly Dictionary<TutorialStep, int> deathCount = new Dictionary<TutorialStep, int>();

    TutorialStep active;
    TutorialStep lastRequested;
    Coroutine routine;
    bool actionDone;
    bool hintShown;

    void Awake()
    {
        Instance = this;
        if (promptGroup != null) promptGroup.alpha = 0f;
    }

    void OnEnable() { TutorialEvents.OnAction += HandleAction; }
    void OnDisable() { TutorialEvents.OnAction -= HandleAction; }

    // ---- Called by TutorialTrigger ----------------------------------------

    public void Request(TutorialStep step)
    {
        if (step == null || completed.Contains(step) || active == step) return;

        if (routine != null) StopCoroutine(routine);
        active = step;
        lastRequested = step;
        routine = StartCoroutine(RunStep(step));
    }
    public bool IsCompleted(TutorialStep step) { return completed.Contains(step); }
    public void Leave(TutorialStep step)
    {
        // Info-only steps finish on their own timer.
        // if (active != step || step.completeOn == TutorialAction.None) return;
            if (step == null || active != step || step.completeOn == TutorialAction.None) return;


        if (routine != null) StopCoroutine(routine);
        routine = StartCoroutine(HideRoutine());
    }

    // ---- Call this from your respawn code ---------------------------------

    public void NotifyPlayerDied()
    {
        if (lastRequested == null || completed.Contains(lastRequested)) return;
        deathCount.TryGetValue(lastRequested, out int n);
        deathCount[lastRequested] = n + 1;
    }

    // ---- Internals --------------------------------------------------------

    void HandleAction(TutorialAction action)
    {
        if (active != null && active.completeOn != TutorialAction.None && action == active.completeOn)
            actionDone = true;
    }

    IEnumerator RunStep(TutorialStep step)
    {
        actionDone = false;
        hintShown = false;
        promptText.text = step.message;
        yield return Fade(1f);

        if (step.completeOn == TutorialAction.None)
        {
            yield return new WaitForSecondsRealtime(step.infoDuration);
            completed.Add(step);
            yield return Fade(0f);
            active = null;
            routine = null;
            yield break;
        }

        float elapsed = 0f;
        while (!actionDone)
        {
            elapsed += Time.unscaledDeltaTime;
            deathCount.TryGetValue(step, out int deaths);

            bool needHint = elapsed >= step.hintAfterSeconds || deaths >= step.hintAfterDeaths;
            if (!hintShown && needHint && !string.IsNullOrEmpty(step.hint))
            {
                hintShown = true;
                promptText.text = step.hint;
            }
            yield return null;
        }

        completed.Add(step);
        promptText.text = step.confirmMessage;
        if (step.confirmSound != null && audioSource != null)
            audioSource.PlayOneShot(step.confirmSound);

        yield return new WaitForSecondsRealtime(confirmDuration);
        yield return Fade(0f);
        active = null;
        routine = null;
    }

    IEnumerator HideRoutine()
    {
        yield return Fade(0f);
        active = null;
        routine = null;
    }

    IEnumerator Fade(float target)
    {
        float start = promptGroup.alpha;
        float t = 0f;
        while (t < fadeDuration)
        {
            t += Time.unscaledDeltaTime;
            promptGroup.alpha = Mathf.Lerp(start, target, t / fadeDuration);
            yield return null;
        }
        promptGroup.alpha = target;
    }
}