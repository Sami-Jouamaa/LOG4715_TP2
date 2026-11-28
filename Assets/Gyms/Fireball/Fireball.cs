using System.Collections;
using UnityEngine;

public class FireballSpell : MonoBehaviour, ISpell
{
    [Header("References")]
    [SerializeField] private PlayerControler player;
    [SerializeField] private GameObject projectilePrefab;
    [Tooltip("Optionnel : point de départ fixe. Par défaut, la boule part des mains du joueur.")]
    [SerializeField] private Transform spawnPoint;
    [SerializeField] private Camera aimCamera;
    [SerializeField] private Sprite SpellIcon;

    [Header("Spell Settings")]
    [SerializeField] private int manaCost = 2;
    [SerializeField] private KeyCode castKey = KeyCode.F;

    [Header("Cast")]
    [Tooltip("Durée de la pose (mains tendues).")]
    [SerializeField] private float castDuration = 0.45f;
    [Tooltip("Délai avant le départ de la boule (le temps que les mains se tendent).")]
    [SerializeField] private float releaseDelay = 0.08f;
    [Tooltip("Distance de départ de la boule devant les mains.")]
    [SerializeField] private float handsOffset = 0.1f;

    [Header("Fireball Recoil")]
    [SerializeField] private float recoilForce = 8f;
    [SerializeField] private float maxVerticalSpeed = 10f;

    private Rigidbody playerRb;
    private bool releasing;

    public Sprite Icon => SpellIcon;
    public int ManaCostValue => manaCost;
    public KeyCode Key => castKey;
    public float CooldownProgress => 0f;

    private void Awake()
    {
        if (player == null)
            player = GetComponentInParent<PlayerControler>();

        if (player != null)
            playerRb = player.GetComponent<Rigidbody>();

        if (aimCamera == null)
            aimCamera = Camera.main;
    }

    private void Update()
    {
        if (Input.GetKeyDown(castKey))
            Cast();
    }

    public void Cast()
    {
        if (player == null || projectilePrefab == null || releasing)
            return;

        if (aimCamera == null)
        {
            Debug.LogError("FireballSpell: Assign your gameplay camera.");
            return;
        }

        if (projectilePrefab.GetComponent<FireballProjectile>() == null)
        {
            Debug.LogError("Fireball prefab needs FireballProjectile on its root.");
            return;
        }

        if (playerRb == null)
            playerRb = player.GetComponent<Rigidbody>();

        // Visée depuis les épaules (et non les pieds) vers la souris, dans le plan de jeu.
        SpellAnimator caster = player.Spells;
        Vector3 origin = caster != null ? caster.ShoulderPoint : player.transform.position + Vector3.up;

        Plane gameplayPlane = new Plane(Vector3.right, player.transform.position);
        Ray mouseRay = aimCamera.ScreenPointToRay(Input.mousePosition);
        if (!gameplayPlane.Raycast(mouseRay, out float distance))
            return;

        Vector3 aimDirection = mouseRay.GetPoint(distance) - origin;
        aimDirection.x = 0f;
        if (aimDirection.sqrMagnitude < 0.001f)
            return;
        aimDirection.Normalize();

        // L'animation est jouée ici (pose propre au sort), pas par TrySpendMana.
        if (!player.TrySpendMana(manaCost, null))
            return;

        player.FaceTowards(aimDirection.z, castDuration);
        if (caster != null)
            caster.PlaySpell(SpellAnimator.Fireball, castDuration, aimDirection);

        StartCoroutine(Release(aimDirection, caster));
    }

    private IEnumerator Release(Vector3 aimDirection, SpellAnimator caster)
    {
        releasing = true;
        if (releaseDelay > 0f)
            yield return new WaitForSeconds(releaseDelay);
        releasing = false;

        if (player == null || player.IsDead)
            yield break;

        Vector3 spawnPosition;
        if (spawnPoint != null)
            spawnPosition = spawnPoint.position;
        else if (caster != null)
            spawnPosition = caster.HandsPoint(aimDirection);
        else
            spawnPosition = player.transform.position + Vector3.up;

        spawnPosition += aimDirection * handsOffset;
        spawnPosition.x = player.transform.position.x;

        GameObject projectile = Instantiate(projectilePrefab, spawnPosition, Quaternion.identity);
        projectile.GetComponent<FireballProjectile>().Launch(aimDirection);

        ApplyRecoil(aimDirection);
    }

    private void ApplyRecoil(Vector3 aimDirection)
    {
        if (playerRb == null || recoilForce <= 0f)
            return;

        Vector3 recoil = -aimDirection * recoilForce;
        Vector3 velocity = playerRb.linearVelocity + recoil;

        if (Mathf.Abs(recoil.y) > 0.001f)
            velocity.y = Mathf.Clamp(velocity.y, -maxVerticalSpeed, maxVerticalSpeed);

        player.ApplyVelocityChange(velocity - playerRb.linearVelocity);
    }
}
