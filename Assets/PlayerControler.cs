using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class PlayerControler : MonoBehaviour
{
    public static event System.Action<PlayerControler> Respawned;
    public Vector3 respawnPosition = new Vector3(0f, 1f, 1f);

    public float MoveSpeedValue => MoveSpeed;
    public float JumpForceValue => JumpForce;

    public bool isMagicSuppressed => antiMagicZoneCount > 0;

    public bool IsGrounded => _Grounded;
    public int CurrentMana => Current_Mana;
    public bool IsFlipped => _Flipped;
    // Déclaration des constantes
    private static readonly Vector3 FlipRotation = new Vector3(0, 180, 0);

    // Déclaration des variables
    bool _Grounded { get; set; }
    bool _Flipped { get; set; }
    Animator _Anim { get; set; }
    Rigidbody _Rb { get; set; }
    Camera _MainCamera { get; set; }
    float horizontalInput;
    float externalHorizontalVelocity;
    float horizontalInputOverrideTimer;

    int antiMagicZoneCount = 0;
    private AudioManager audioManager;

    [Header("Mort et respawn")]
    [Tooltip("Valeur par défaut si le joueur n'a jamais touché l'option.")]
    [SerializeField] bool autoRespawnDefault = false;
    //[SerializeField] float respawnDelay = 2.5f;          // 2 to 3 seconds
    [Tooltip("Panneau 'You died' désactivé par défaut.")]
    [SerializeField] GameObject deathMessage;

    bool _IsDead;
    public bool IsDead => _IsDead;

    // The option is read at the moment of death, so changing it mid-game works.
    bool AutoRespawn => PlayerPrefs.GetInt("AutoRespawn", autoRespawnDefault ? 1 : 0) == 1;

    [Tooltip("Immobilise le joueur pendant l'écran de mort (évite de tomber à l'infini).")]
    [SerializeField] bool freezeWhenDead = true;
    // Variables pour mécaniques
    int HP = 1;
    [SerializeField] public int Max_Mana = 1;
    [SerializeField] public int Current_Mana = 1;
    // À chaque 1.5 seconde, 1 mana est récupéré, seulement au sol.
    // En l'air, la recharge est mise en pause (la progression est conservée).
    [SerializeField] public float Mana_Regen_Delay = 1.5f;
    float manaRegenTimer;

    // Progression (0 à 1) du prochain point de mana, utilisée par la barre de mana.
    public float ManaRegenProgress =>
        (Current_Mana < Max_Mana && Mana_Regen_Delay > 0f) ? Mathf.Clamp01(manaRegenTimer / Mana_Regen_Delay) : 0f;

    // Déclenché quand un sort est refusé (pas assez de mana ou zone anti-magie).
    public event Action ManaSpendFailed;

    // Animations de sorts / d'états (ajouté automatiquement s'il manque).
    SpellAnimator spellAnimator;
    public SpellAnimator Spells => spellAnimator;
    [Tooltip("Durée de l'animation de sort générique (sorts sans animation propre).")]
    [SerializeField] float genericCastDuration = 0.85f;
    float facingLockTimer;


    // Pour des escaliers et petits obstacles
    [SerializeField] float StepHeight = 0.75f;
    [SerializeField] float StepCheckDistance = 0.4f;
    [SerializeField] float StepSmooth = 5f;
    [SerializeField] float StepForwardOffset = 0.05f;
    // Valeurs exposées
    [SerializeField]
    float MoveSpeed = 5.0f;

    [SerializeField]
    float HorizontalMomentumDamping = 4f;

    [SerializeField]
    float JumpForce = 4f;

    [SerializeField]
    LayerMask WhatIsGround;

    [SerializeField] float FallDeathHeight = -5f;   // below this Y, the player dies by falling
    string deathSound = "Death";

    // Awake se produit avait le Start. Il peut être bien de régler les références dans cette section.
    void Awake()
    {
        _Anim = GetComponent<Animator>();
        _Rb = GetComponent<Rigidbody>();
        _MainCamera = Camera.main;
        Current_Mana = Max_Mana;
        audioManager = FindFirstObjectByType<AudioManager>();
        spellAnimator = GetComponent<SpellAnimator>();
        if (spellAnimator == null) spellAnimator = gameObject.AddComponent<SpellAnimator>();

    }

    // Utile pour régler des valeurs aux objets
    void Start()
    {
        _Grounded = false;
        _Flipped = false;
    }

    // Vérifie les entrées de commandes du joueur
    void Update()
    {
        var horizontal = _IsDead ? 0f : Input.GetAxis("Horizontal") * MoveSpeed;        
        horizontalInput = horizontal;
        _Anim.SetFloat("MoveSpeed", Mathf.Abs(horizontal));
        _Anim.SetFloat("VelocityY", _Rb.linearVelocity.y);   // utilisé par MaleFreeController pour le saut
        FlipCharacter(horizontal);
        CheckJump();
        // CheckFall();
        CheckHP();
        CheckStep();
        UpdateManaRegen();
    }

    void UpdateManaRegen()
    {
        if (Current_Mana >= Max_Mana)
        {
            manaRegenTimer = 0f;
            return;
        }
        if (!_Grounded || _IsDead) return;   // pause en l'air, sans perdre la progression

        manaRegenTimer += Time.deltaTime;
        if (manaRegenTimer >= Mana_Regen_Delay)
        {
            manaRegenTimer -= Mana_Regen_Delay;
            Current_Mana++;
            if (Current_Mana >= Max_Mana) manaRegenTimer = 0f;
        }
    }

    void FixedUpdate()
    {
        if (_IsDead)
        {
            _Rb.linearVelocity = Vector3.zero;   // stays frozen, even if something pushes it
            return;
        }
        externalHorizontalVelocity = Mathf.MoveTowards(
            externalHorizontalVelocity,
            0f,
            HorizontalMomentumDamping * Time.fixedDeltaTime
        );

        if (horizontalInputOverrideTimer > 0f)
            horizontalInputOverrideTimer -= Time.fixedDeltaTime;

        Vector3 velocity = _Rb.linearVelocity;
        velocity.z = (horizontalInputOverrideTimer > 0f ? 0f : horizontalInput) +
            externalHorizontalVelocity;
        _Rb.linearVelocity = velocity;
    }

    public void ApplySlimeJumpImpulse(float horizontalImpulse, float verticalImpulse, float inputOverrideDuration)
    {
        externalHorizontalVelocity += horizontalImpulse;

        Vector3 velocity = _Rb.linearVelocity;
        velocity.y = Mathf.Max(velocity.y, verticalImpulse);
        _Rb.linearVelocity = velocity;

        horizontalInputOverrideTimer = Mathf.Max(
            horizontalInputOverrideTimer, inputOverrideDuration);
    }

    public void ApplyVelocityChange(Vector3 velocityChange)
    {
        _Rb.linearVelocity += new Vector3(
            velocityChange.x,
            velocityChange.y,
            0f
        );
        externalHorizontalVelocity += velocityChange.z;
    }

    // castAnimation : état de la couche "Spells" à jouer si le sort part.
    // Par défaut l'animation générique; null = aucune (le sort joue la sienne lui-même).
    public bool TrySpendMana(int amount, string castAnimation = SpellAnimator.GenericCast)
    {
        if (amount <= 0 || _IsDead)
            return false;

        if (isMagicSuppressed || Current_Mana < amount)
        {
            ManaSpendFailed?.Invoke();
            return false;
        }

        Current_Mana -= amount;

        // Animation de lancer de sort
        if (castAnimation != null)
            spellAnimator.PlaySpell(castAnimation, genericCastDuration);
        return true;
    }
    void CheckStep()
    {
        if (!_Grounded) return;
        Vector3 direction = Vector3.forward * Mathf.Sign(_Rb.linearVelocity.z);
        Vector3 origin = transform.position + Vector3.up * StepHeight;

        if (Physics.Raycast(origin, direction, out RaycastHit hit, StepCheckDistance, WhatIsGround)) return;

        Vector3 lowerOrigin = transform.position + Vector3.up * 0.05f;

        if (Physics.Raycast(lowerOrigin, direction, out hit, StepCheckDistance, WhatIsGround))
        {
            Vector3 upperOrigin = hit.point + Vector3.up * (StepHeight + 0.05f);
            if (!Physics.Raycast(upperOrigin, Vector3.down, out RaycastHit stepHit, StepHeight + 0.1f, WhatIsGround)) return;

            float heightDifference = stepHit.point.y - transform.position.y;

            if (heightDifference > 0.05f && heightDifference <= StepHeight)
            {
                _Rb.position += Vector3.up * heightDifference * Time.fixedDeltaTime * StepSmooth;
            }
        }
    }

    public void RefundMana(int mana)
    {
        Current_Mana = Math.Min(Current_Mana + mana, Max_Mana);
    }

    public void TakeDamage(int damage)
    {
        HP -= damage;

    }

    // void CheckFall()
    // {
    //     if (transform.position.y < FallDeathHeight)
    //     {
    //         //deathSound = "FallDeath";
    //         AudioManager.Instance.Play("FallDeath");
    //     }
    // }

    public void KillByFall() //A Appeler au DeathZone
    {
        // if (HP <= 0) return;
        deathSound = "FallDeath";
        if (AudioManager.Instance != null) AudioManager.Instance.Play(deathSound);
        HP = 0;
    }
    
    public int DeathCount { get; private set; }
    public event System.Action<int> DeathCountChanged;



    void CheckHP()
    {
        if (HP <= 0 && !_IsDead)
        {
            if (TutorialManager.Instance != null)
            {
                TutorialManager.Instance.NotifyPlayerDied();                            
            }

            DeathCount++;
            DeathCountChanged?.Invoke(DeathCount);

            bool auto = AutoRespawn;

            // FallDeath only when the death screen is used, otherwise the default sound.
            if (AudioManager.Instance != null) AudioManager.Instance.Play(auto ? "Death" : deathSound);
            deathSound = "Death";

            if (auto) Respawn();           // instant, no screen
            else ShowDeathScreen();        // waits for the button
        }
    }

    void ShowDeathScreen()
    {
        _IsDead = true;
        if (freezeWhenDead) _Rb.useGravity = false;

        if (deathMessage != null) deathMessage.SetActive(true);

        // Makes sure the mouse is usable to click the button.
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }

    // Called by the Respawn button
    public void RespawnFromButton()
    {
        if (!_IsDead) return;

        if (deathMessage != null) deathMessage.SetActive(false);
        _Rb.useGravity = true;
        Respawn();
        _IsDead = false;
    }



    void Respawn()
    {
        DestroyAllProjectiles();
        Current_Mana = Max_Mana;
        manaRegenTimer = 0f;
        HP = 1;
        // On retourne le joueur au début du niveau ou au dernier checkpoint
        _Rb.linearVelocity = Vector3.zero;
        _Rb.angularVelocity = Vector3.zero;
        _Rb.position = respawnPosition;
        Respawned?.Invoke(this);
    }

    void DestroyAllProjectiles()
    {
        foreach (GameObject projectile in GameObject.FindGameObjectsWithTag("Projectile"))
        {
            Destroy(projectile);
        }
    }

    // Gère le saut du personnage, ainsi que son animation de saut
    void CheckJump()
    {
        if (_IsDead) return;
        if (_Grounded)
        {
            if (Input.GetButtonDown("Jump"))
            {
                _Rb.AddForce(new Vector3(0, JumpForce, 0), ForceMode.Impulse);
                TutorialEvents.Raise(TutorialAction.Jump);
                ConjureSlime slimeSpell = GetComponent<ConjureSlime>();
                if (slimeSpell != null)
                    slimeSpell.ApplyWallJump();

                _Grounded = false;
                _Anim.SetBool("Grounded", false);
                _Anim.SetBool("Jump", true);
                if (AudioManager.Instance != null) AudioManager.Instance.Play("Jump");
            }
        }
    }

    public void EnterAntiMagicZone()
    {
        antiMagicZoneCount++;
        if (antiMagicZoneCount == 1)          // only on the first zone entered
            if (AudioManager.Instance != null) AudioManager.Instance.Play("goofy");
    }

    public void ExitAntiMagicZone()
    {
        antiMagicZoneCount--;
        if (antiMagicZoneCount <= 0)          // only when no zone is left
        {
            antiMagicZoneCount = 0;
            if (AudioManager.Instance != null) AudioManager.Instance.Stop("goofy");
        }
    }

    public void SetGrounded(bool grounded)
    {
        _Grounded = grounded;
        _Anim.SetBool("Grounded", grounded);
    }

    public bool IsStandingOnGround()
    {
        return Physics.Raycast(transform.position + Vector3.up * 0.1f, Vector3.down, 0.25f, WhatIsGround);

    }

    // Gère l'orientation du joueur et les ajustements de la camera
    // Tourne le joueur vers la direction donnée (axe Z) et garde cette orientation pendant lockDuration
    // (ex. pendant un sort, même si le joueur se déplace dans l'autre sens).
    public void FaceTowards(float zDirection, float lockDuration)
    {
        if (zDirection < -0.01f && !_Flipped)
        {
            _Flipped = true;
            transform.Rotate(FlipRotation);
        }
        else if (zDirection > 0.01f && _Flipped)
        {
            _Flipped = false;
            transform.Rotate(-FlipRotation);
        }
        facingLockTimer = Mathf.Max(facingLockTimer, lockDuration);
    }

    void FlipCharacter(float horizontal)
    {
        if (facingLockTimer > 0f)
        {
            facingLockTimer -= Time.deltaTime;
            return;
        }

        if (horizontal < 0 && !_Flipped)
        {
            _Flipped = true;
            transform.Rotate(FlipRotation);
        }
        else if (horizontal > 0 && _Flipped)
        {
            _Flipped = false;
            transform.Rotate(-FlipRotation);
        }
    }

    // Collision avec le sol
    void OnCollisionEnter(Collision coll)
    {
        if (coll.gameObject.layer == 6)
        {
            AbsorbMagic parry = GetComponent<AbsorbMagic>();
            if (parry == null || !parry.TryParry())
                HP--;

            return;
        }

        // Ignore collisions with objects that are not ground.
        if ((WhatIsGround.value & (1 << coll.gameObject.layer)) == 0)
            return;

        // Only count a collision as grounding if the contact
        // surface is underneath the player.
        foreach (ContactPoint contact in coll.contacts)
        {
            if (contact.normal.y > 0.5f)
            {
                _Grounded = true;
                _Anim.SetBool("Grounded", true);
                _Anim.SetBool("Jump", false);
                return;
            }
        }
    }
}