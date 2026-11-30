using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

/// <summary>
/// Turns a GrimoireTrigger into the end-of-level goal.
/// When the player enters the grimoire: the book opens, a short delay, then the
/// "YOU WIN" image fades in full screen, the player is frozen, and R restarts / Esc quits.
/// Add this component on the same GameObject as GrimoireTrigger and assign the sprite.
/// No other wiring needed: the UI is built at runtime.
/// </summary>
[RequireComponent(typeof(GrimoireTrigger))]
public class GrimoireWin : MonoBehaviour
{
    [Header("Win screen")]
    [SerializeField] private Sprite winSprite;
    [SerializeField] private float delayBeforeWin = 1.5f;  // lets the player see the book open
    [SerializeField] private float fadeDuration = 1.2f;
    [SerializeField] private AudioClip winSound;           // optional
    [SerializeField] private string menuSceneName = "menu";

    [Header("Player")]
    [SerializeField] private GameObject player;
    [SerializeField] private bool freezeTime = true;

    private GrimoireTrigger trigger;
    private CanvasGroup group;
    private bool won;
    private bool screenReady;

    private void Awake()
    {
        trigger = GetComponent<GrimoireTrigger>();
        trigger.onOpened.AddListener(OnGrimoireOpened);
    }

    private void OnDestroy()
    {
        if (trigger) trigger.onOpened.RemoveListener(OnGrimoireOpened);
        if (won && freezeTime) Time.timeScale = 1f; // never leave the next scene frozen
    }

    private void OnGrimoireOpened(string _)
    {
        if (won) return;
        won = true;
        StartCoroutine(WinRoutine());
    }

    private IEnumerator WinRoutine()
    {
        yield return new WaitForSeconds(delayBeforeWin);

        if (!player) player = GameObject.FindGameObjectWithTag("Player");
        if (player)
            foreach (var b in player.GetComponentsInChildren<MonoBehaviour>())
                if (b) b.enabled = false;

        BuildUI();

        if (winSound)
        {
            var cam = Camera.main;
            AudioSource.PlayClipAtPoint(winSound, cam ? cam.transform.position : transform.position);
        }

        if (freezeTime) Time.timeScale = 0f;

        for (float t = 0f; t < fadeDuration; t += Time.unscaledDeltaTime)
        {
            group.alpha = Mathf.Clamp01(t / fadeDuration);
            yield return null;
        }
        group.alpha = 1f;
        screenReady = true;
    }

    private void Update()
    {
        if (!screenReady) return;

        if (RestartPressed())
        {
            Time.timeScale = 1f;
            SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
        }
        else if (QuitPressed())
        {
            if (!string.IsNullOrEmpty(menuSceneName))
            {
                Time.timeScale = 1f;
                SceneManager.LoadScene(menuSceneName);
            }
            else
            {
#if UNITY_EDITOR
                UnityEditor.EditorApplication.isPlaying = false;
#else
                Application.Quit();
#endif
            }
        }
    }

    private static bool RestartPressed()
    {
#if ENABLE_INPUT_SYSTEM && !ENABLE_LEGACY_INPUT_MANAGER
        return Keyboard.current != null && Keyboard.current.rKey.wasPressedThisFrame;
#else
        return Input.GetKeyDown(KeyCode.R);
#endif
    }

    private static bool QuitPressed()
    {
#if ENABLE_INPUT_SYSTEM && !ENABLE_LEGACY_INPUT_MANAGER
        return Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame;
#else
        return Input.GetKeyDown(KeyCode.Escape);
#endif
    }

    // ---------- runtime UI ----------

    private void BuildUI()
    {
        var canvasGo = new GameObject("WinCanvas");
        var canvas = canvasGo.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 999;

        var scaler = canvasGo.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);

        group = canvasGo.AddComponent<CanvasGroup>();
        group.alpha = 0f;

        // Black background so the image letterboxes cleanly on any aspect ratio
        var bg = NewImage("Background", canvasGo.transform);
        bg.color = Color.black;

        var img = NewImage("WinImage", canvasGo.transform);
        img.sprite = winSprite;
        img.preserveAspect = true;

        var hintGo = new GameObject("Hint");
        hintGo.transform.SetParent(canvasGo.transform, false);
        var hint = hintGo.AddComponent<Text>();
        hint.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        hint.text = string.IsNullOrEmpty(menuSceneName)
            ? "R : restart     Esc : quit"
            : "R : restart     Esc : main menu";
        hint.fontSize = 28;
        hint.alignment = TextAnchor.UpperRight;
        hint.color = new Color(1f, 1f, 1f, 0.85f);
        var rt = hint.rectTransform;
        rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(1f, 1f);
        rt.anchoredPosition = new Vector2(-30f, -20f);
        rt.sizeDelta = new Vector2(600f, 50f);
    }

    private static Image NewImage(string name, Transform parent)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        var image = go.AddComponent<Image>();
        image.raycastTarget = false;
        var rt = image.rectTransform;
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = rt.offsetMax = Vector2.zero;
        return image;
    }
}
