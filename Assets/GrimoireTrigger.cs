using UnityEngine;
using UnityEngine.Events;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

/// <summary>
/// A floating magic grimoire that acts as a trigger zone.
/// The player walks into the collider (or presses a key while inside) and the book opens,
/// fires UnityEvents you can hook to anything: onboarding text, spell unlock, door, cutscene...
///
/// Requirements: a Collider set to "Is Trigger" on this object, and the player must have
/// a Rigidbody or CharacterController plus the tag set in playerTag.
/// </summary>
[RequireComponent(typeof(Collider))]
public class GrimoireTrigger : MonoBehaviour
{
    [Header("Trigger")]
    [SerializeField] private string playerTag = "Player";
    [Tooltip("Off: opens as soon as the player enters. On: the player must press the interact key while inside.")]
    [SerializeField] private bool requireInteract = false;
    [Tooltip("Legacy Input Manager only. With the new Input System the key is E.")]
    [SerializeField] private KeyCode interactKey = KeyCode.E;
    [Tooltip("If true, the grimoire fires its content only once, then stays inert.")]
    [SerializeField] private bool triggerOnce = true;

    [Header("Content (for your HUD / onboarding)")]
    [SerializeField] private string title = "Telekinesis";
    [SerializeField, TextArea(2, 5)] private string message = "Describe the mechanic here.";

    [Header("Visuals (auto-found by child name if left empty)")]
    [SerializeField] private Transform visual;      // child named "Visual": floats and spins
    [SerializeField] private Transform coverHinge;  // child named "CoverHinge": rotates to open
    [SerializeField] private Light glow;
    [SerializeField] private ParticleSystem sparkles;

    [Header("Animation")]
    [SerializeField] private float bobHeight = 0.12f;
    [SerializeField] private float bobSpeed = 1.5f;
    [SerializeField] private float spinSpeed = 30f;      // degrees per second around Y
    [SerializeField] private float openAngle = 160f;
    [SerializeField] private float openSpeed = 360f;     // degrees per second
    [SerializeField] private float idleGlow = 1.5f;
    [SerializeField] private float openGlow = 4f;

    [Header("Events")]
    public UnityEvent onPlayerEnter;            // e.g. show "Press E"
    public UnityEvent<string> onOpened;         // passes the message text
    public UnityEvent onClosed;                 // player left, hide the text

    private bool playerInside;
    private bool isOpen;
    private bool consumed;
    private float coverAngle;
    private Vector3 visualStartPos;
    private Quaternion hingeStartRot;

    public string Title => title;
    public string Message => message;
    public bool IsOpen => isOpen;

    private void Awake()
    {
        if (!visual) visual = transform.Find("Visual");
        if (!coverHinge && visual) coverHinge = visual.Find("CoverHinge");
        if (!glow) glow = GetComponentInChildren<Light>();
        if (!sparkles) sparkles = GetComponentInChildren<ParticleSystem>();

        if (visual) visualStartPos = visual.localPosition;
        if (coverHinge) hingeStartRot = coverHinge.localRotation;

        var col = GetComponent<Collider>();
        if (!col.isTrigger)
        {
            Debug.LogWarning($"{name}: collider was not a trigger, fixing it.", this);
            col.isTrigger = true;
        }
    }

    private void Update()
    {
        if (visual)
        {
            float y = Mathf.Sin(Time.time * bobSpeed) * bobHeight;
            visual.localPosition = visualStartPos + Vector3.up * y;
            visual.Rotate(0f, spinSpeed * Time.deltaTime * (isOpen ? 0.25f : 1f), 0f, Space.Self);
        }

        if (coverHinge)
        {
            coverAngle = Mathf.MoveTowards(coverAngle, isOpen ? openAngle : 0f, openSpeed * Time.deltaTime);
            coverHinge.localRotation = hingeStartRot * Quaternion.Euler(0f, 0f, coverAngle);
        }

        if (glow)
        {
            float target = isOpen ? openGlow : idleGlow;
            float pulse = 1f + 0.2f * Mathf.Sin(Time.time * 3f);
            glow.intensity = Mathf.Lerp(glow.intensity, target * pulse, Time.deltaTime * 6f);
        }

        if (requireInteract && playerInside && !isOpen && InteractPressed())
            Activate();
    }
    private bool IsPlayer(Collider other)
    {
        return other.CompareTag(playerTag) ||
            (other.attachedRigidbody != null && other.attachedRigidbody.CompareTag(playerTag));
    }

    private bool InteractPressed()
    {
#if ENABLE_INPUT_SYSTEM && !ENABLE_LEGACY_INPUT_MANAGER
        return Keyboard.current != null && Keyboard.current.eKey.wasPressedThisFrame;
#else
        return Input.GetKeyDown(interactKey);
#endif
    }

    private void OnTriggerEnter(Collider other)
    {
        if (!IsPlayer(other)) return;   
        //if (!other.CompareTag(playerTag)) return;
        playerInside = true;
        onPlayerEnter?.Invoke();
        if (!requireInteract) Activate();
    }

    private void OnTriggerExit(Collider other)
    {
        if (!IsPlayer(other)) return;  
        //if (!other.CompareTag(playerTag)) return;
        playerInside = false;
        Close();
    }

    /// <summary>Opens the book and fires onOpened. Callable from other scripts too.</summary>
    public void Activate()
    {
        if (isOpen || (triggerOnce && consumed)) return;
        isOpen = true;
        consumed = true;
        if (sparkles) sparkles.Emit(30);
        onOpened?.Invoke(message);
    }

    public void Close()
    {
        if (!isOpen) return;
        isOpen = false;
        onClosed?.Invoke();
    }

    /// <summary>Lets the grimoire fire again (e.g. after a respawn).</summary>
    public void ResetTrigger()
    {
        consumed = false;
        Close();
    }
}
