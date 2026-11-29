using UnityEngine;

// Boule de feu : se déplace en ligne droite dans le plan de jeu.
// Visuel (particules + lumière) construit par Tools > Spells > Build Fireball FX.
public class FireballProjectile : MonoBehaviour
{
    [Header("Projectile Settings")]
    [SerializeField] private float speed = 10f;
    [SerializeField] private float lifetime = 3f;
    [SerializeField] private float hitRadius = 0.18f;

    [Header("Visuel")]
    [Tooltip("Durée d'apparition (la boule grossit en sortant des mains).")]
    [SerializeField] private float growTime = 0.08f;
    [SerializeField] private Light glowLight;
    [SerializeField] private float lightFlicker = 0.3f;

    private Vector3 direction;
    private bool launched;
    private Rigidbody body;
    private float age;
    private float baseLightIntensity;
    private Vector3 baseScale;

    public void Launch(Vector3 launchDirection)
    {
        direction = launchDirection.normalized;
        direction.x = 0f;

        if (direction.sqrMagnitude < 0.001f)
        {
            Destroy(gameObject);
            return;
        }

        direction.Normalize();
        gameObject.tag = "Projectile";
        body = GetComponent<Rigidbody>();
        if (body == null)
            body = gameObject.AddComponent<Rigidbody>();

        body.isKinematic = true;
        body.useGravity = false;
        body.collisionDetectionMode = CollisionDetectionMode.ContinuousSpeculative;

        SphereCollider projectileCollider = GetComponent<SphereCollider>();
        if (projectileCollider == null)
            projectileCollider = gameObject.AddComponent<SphereCollider>();
        projectileCollider.isTrigger = true;
        projectileCollider.radius = hitRadius / Mathf.Max(0.01f, transform.lossyScale.x);

        if (glowLight == null)
            glowLight = GetComponentInChildren<Light>();
        if (glowLight != null)
            baseLightIntensity = glowLight.intensity;

        baseScale = transform.localScale;
        if (growTime > 0f)
            transform.localScale = baseScale * 0.3f;

        launched = true;

        if (AudioManager.Instance != null) AudioManager.Instance.Play("Fireball");
        Invoke(nameof(Extinguish), lifetime);
    }

    private void Update()
    {
        if (!launched)
            return;

        age += Time.deltaTime;
        if (growTime > 0f && age <= growTime)
            transform.localScale = baseScale * Mathf.Lerp(0.3f, 1f, age / growTime);
        else
            transform.localScale = baseScale;

        if (glowLight != null)
        {
            float n = Mathf.PerlinNoise(age * 12f, 0.37f) - 0.5f;
            glowLight.intensity = baseLightIntensity * (1f + lightFlicker * 2f * n);
        }
    }

    private void FixedUpdate()
    {
        if (!launched)
            return;

        body.MovePosition(body.position + direction * speed * Time.fixedDeltaTime);
    }

    // Fin de vie : la traînée (fumée, flammes, braises) se dissipe au lieu de disparaître d'un coup.
    public void Extinguish()
    {
        foreach (var ps in GetComponentsInChildren<ParticleSystem>())
        {
            var main = ps.main;
            if (main.simulationSpace != ParticleSystemSimulationSpace.World)
                continue;
            ps.transform.SetParent(null, true);
            ps.Stop(true, ParticleSystemStopBehavior.StopEmitting);
            Destroy(ps.gameObject, main.startLifetime.constantMax + 0.2f);
        }
        Destroy(gameObject);
    }
}
