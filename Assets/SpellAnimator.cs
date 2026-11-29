using UnityEngine;

// Animations de sorts et d'états du joueur, jouées par nom depuis le code.
//
// - Couche "Spells" (haut du corps seulement : les jambes continuent de courir / sauter) :
//   un état par sort. PlaySpell("Fireball", durée, direction) joue l'état et peut orienter les mains (IK).
// - Couche "Status" (corps entier) : un état par effet subi (ex. "Frozen", "Stunned").
//   SetStatus("Frozen") / SetStatus(null).
//
// Ajouter une animation :
//   1. Créer Assets/Animations/Spells/SP_<Nom>.anim (ou Assets/Animations/Status/ST_<Nom>.anim),
//      ou ajouter une pose générée dans Assets/Editor/SpellPoses.cs.
//   2. Menu Tools > Spells > Build Spell Animations : un état <Nom> est créé dans la bonne couche.
//   3. Appeler PlaySpell("<Nom>", ...) ou SetStatus("<Nom>").
[RequireComponent(typeof(Animator))]
public class SpellAnimator : MonoBehaviour
{
    public const string SpellLayerName = "Spells";
    public const string StatusLayerName = "Status";

    // Noms d'états (= noms des clips sans le préfixe SP_ / ST_)
    public const string GenericCast = "Cast";
    public const string Fireball = "Fireball";

    [Header("Fondus (secondes)")]
    [SerializeField] float blendIn = 0.06f;
    [SerializeField] float blendOut = 0.2f;
    [SerializeField] float statusBlend = 0.15f;

    [Header("Mains vers la cible (IK) — en fraction de la longueur du bras")]
    [Tooltip("Distance des mains devant les épaules (1 = bras complètement tendu).")]
    [SerializeField] float handReach = 0.9f;
    [Tooltip("Distance des mains au début du geste (près du torse).")]
    [SerializeField] float handReachStart = 0.35f;
    [Tooltip("Durée de la poussée des mains vers l'avant (secondes).")]
    [SerializeField] float thrustTime = 0.09f;
    [Tooltip("Écart entre les deux poignets (paumes qui se touchent).")]
    [SerializeField] float handGap = 0.25f;
    [Tooltip("Hauteur des mains sous les épaules.")]
    [SerializeField] float handsBelowShoulders = 0.35f;

    Animator anim;
    int spellLayer = -1, statusLayer = -1;
    float spellWeight, spellTimeLeft, spellElapsed;
    bool spellActive;
    bool aimHands;
    Vector3 aim = Vector3.forward;
    float statusWeight;
    bool statusActive;
    float shoulderHeight = 1.3f;   // mesurés sur le modèle au démarrage (en unités locales)
    float armLength = 0.5f;

    public bool IsCasting => spellActive;
    public bool HasSpellLayer => spellLayer >= 0;

    // Point entre les épaules (origine de la visée).
    public Vector3 ShoulderPoint => transform.position + Vector3.up * shoulderHeight * transform.lossyScale.y;

    // Point où les mains se rejoignent, bras tendus dans la direction donnée.
    public Vector3 HandsPoint(Vector3 direction) => HandsPoint(direction, handReach);

    Vector3 HandsPoint(Vector3 direction, float reach) =>
        ShoulderPoint + (Vector3.down * handsBelowShoulders + direction.normalized * reach) * armLength * transform.lossyScale.y;

    void Awake()
    {
        anim = GetComponent<Animator>();
        spellLayer = anim.GetLayerIndex(SpellLayerName);
        statusLayer = anim.GetLayerIndex(StatusLayerName);

        Transform l = anim.isHuman ? anim.GetBoneTransform(HumanBodyBones.LeftUpperArm) : null;
        Transform r = anim.isHuman ? anim.GetBoneTransform(HumanBodyBones.RightUpperArm) : null;
        float scale = Mathf.Max(0.01f, transform.lossyScale.y);
        if (l != null && r != null)
            shoulderHeight = ((l.position.y + r.position.y) * 0.5f - transform.position.y) / scale;

        Transform elbow = anim.isHuman ? anim.GetBoneTransform(HumanBodyBones.RightLowerArm) : null;
        Transform hand = anim.isHuman ? anim.GetBoneTransform(HumanBodyBones.RightHand) : null;
        if (r != null && elbow != null && hand != null)
            armLength = (Vector3.Distance(r.position, elbow.position) + Vector3.Distance(elbow.position, hand.position)) / scale;
    }

    // Joue l'animation d'un sort. aimDirection (optionnel) : les deux mains se tendent dans cette direction.
    public void PlaySpell(string state, float duration, Vector3? aimDirection = null)
    {
        if (!HasState(spellLayer, state))
        {
            // Contrôleur pas encore mis à jour : ancienne animation de sort sur la couche de base.
            anim.SetTrigger(GenericCast);
            return;
        }

        anim.CrossFadeInFixedTime(state, blendIn, spellLayer, 0f);
        spellActive = true;
        spellTimeLeft = duration;
        spellElapsed = 0f;
        aimHands = aimDirection.HasValue && aimDirection.Value.sqrMagnitude > 0.0001f;
        if (aimHands) aim = aimDirection.Value.normalized;
    }

    public void StopSpell() => spellActive = false;

    // Effet subi (corps entier). null ou "" pour revenir à la normale.
    public void SetStatus(string state)
    {
        if (string.IsNullOrEmpty(state) || !HasState(statusLayer, state))
        {
            statusActive = false;
            return;
        }
        anim.CrossFadeInFixedTime(state, statusBlend, statusLayer, 0f);
        statusActive = true;
    }

    bool HasState(int layer, string state)
    {
        if (layer < 0 || string.IsNullOrEmpty(state)) return false;
        return anim.HasState(layer, Animator.StringToHash(state)) ||
               anim.HasState(layer, Animator.StringToHash(anim.GetLayerName(layer) + "." + state));
    }

    void Update()
    {
        float dt = Time.deltaTime;

        if (spellActive)
        {
            spellElapsed += dt;
            spellTimeLeft -= dt;
            if (spellTimeLeft <= 0f) spellActive = false;
        }
        float spellSpeed = spellActive ? 1f / Mathf.Max(0.01f, blendIn) : 1f / Mathf.Max(0.01f, blendOut);
        spellWeight = Mathf.MoveTowards(spellWeight, spellActive ? 1f : 0f, dt * spellSpeed);
        if (!spellActive && spellWeight <= 0f) aimHands = false;
        if (spellLayer >= 0) anim.SetLayerWeight(spellLayer, spellWeight);

        statusWeight = Mathf.MoveTowards(statusWeight, statusActive ? 1f : 0f, dt / Mathf.Max(0.01f, statusBlend));
        if (statusLayer >= 0) anim.SetLayerWeight(statusLayer, statusWeight);
    }

    void OnAnimatorIK(int layerIndex)
    {
        if (layerIndex != spellLayer || !aimHands || spellWeight <= 0f) return;

        float push = thrustTime > 0f ? Mathf.Clamp01(spellElapsed / thrustTime) : 1f;
        push = 1f - (1f - push) * (1f - push);   // départ rapide, fin douce
        Vector3 center = HandsPoint(aim, Mathf.Lerp(handReachStart, handReach, push));
        float unit = armLength * transform.lossyScale.y;
        Vector3 side = transform.right * handGap * 0.5f * unit;

        float w = spellWeight;
        anim.SetIKPositionWeight(AvatarIKGoal.LeftHand, w);
        anim.SetIKPositionWeight(AvatarIKGoal.RightHand, w);
        anim.SetIKPosition(AvatarIKGoal.LeftHand, center - side);
        anim.SetIKPosition(AvatarIKGoal.RightHand, center + side);

        // Coudes légèrement ouverts vers l'extérieur et vers le bas
        Vector3 elbowBase = ShoulderPoint + (Vector3.down * 0.6f + aim * 0.3f) * unit;
        Vector3 elbowSide = transform.right * 0.8f * unit;
        anim.SetIKHintPositionWeight(AvatarIKHint.LeftElbow, w * 0.5f);
        anim.SetIKHintPositionWeight(AvatarIKHint.RightElbow, w * 0.5f);
        anim.SetIKHintPosition(AvatarIKHint.LeftElbow, elbowBase - elbowSide);
        anim.SetIKHintPosition(AvatarIKHint.RightElbow, elbowBase + elbowSide);
    }
}
