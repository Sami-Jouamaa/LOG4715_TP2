using System.Collections.Generic;

// Poses de sorts générées par code (muscles Mecanim, valeurs de -1 à 1).
// Chaque pose devient Assets/Animations/Spells/SP_<Nom>.anim avec Tools > Spells > Build Spell Animations.
// Les muscles non listés gardent la pose de repos (MF_Idle). Les bras sont souvent repositionnés
// par IK en jeu (SpellAnimator), la pose donne surtout le torse, les poignets et les doigts.
//
// Repères (personnage regardant vers l'avant) :
//   Arm Down-Up : -0.5 = bras le long du corps, 0 = horizontal, +0.5 = levé
//   Arm / Shoulder Front-Back : - = vers l'avant (sur ce modèle)   Forearm Stretch : 1 = bras tendu
//   Hand Down-Up : + = poignet relevé (paume vers l'avant)
//   Doigts "Stretched" : 1 = droit, -1 = replié  ("Spread" est inversé entre gauche et droite)
//   Spine/Chest Front-Back : + = penché vers l'avant
//
// Pour ajouter une pose : écrire une méthode comme Fireball() et l'ajouter à All.
public static class SpellPoses
{
    public static Dictionary<string, Dictionary<string, float>> All => new Dictionary<string, Dictionary<string, float>>
    {
        { "Fireball", Fireball() },
    };

    // Pose finale "kamehameha" : les deux bras tendus vers l'avant, paumes ouvertes qui se touchent.
    static Dictionary<string, float> Fireball()
    {
        var p = new Dictionary<string, float>
        {
            { "Spine Front-Back", 0.25f },
            { "Chest Front-Back", 0.1f },
            { "UpperChest Front-Back", 0.05f },
            { "Head Nod Down-Up", -0.1f },
        };
        Arms(p, shoulderDownUp: -0.2f, shoulderFrontBack: -0.25f, armDownUp: -0.35f, armFrontBack: -0.6f,
             armTwist: 0f, forearmStretch: 1f, forearmTwist: 0f, handDownUp: 0.75f, handInOut: 0f);
        OpenHands(p, curl: 0.85f, spread: 0.45f);
        return p;
    }

    // ---------- Aides ----------

    static void Arms(Dictionary<string, float> p, float shoulderDownUp, float shoulderFrontBack, float armDownUp,
        float armFrontBack, float armTwist, float forearmStretch, float forearmTwist, float handDownUp, float handInOut)
    {
        foreach (string side in new[] { "Left", "Right" })
        {
            p[side + " Shoulder Down-Up"] = shoulderDownUp;
            p[side + " Shoulder Front-Back"] = shoulderFrontBack;
            p[side + " Arm Down-Up"] = armDownUp;
            p[side + " Arm Front-Back"] = armFrontBack;
            p[side + " Arm Twist In-Out"] = armTwist;
            p[side + " Forearm Stretch"] = forearmStretch;
            p[side + " Forearm Twist In-Out"] = forearmTwist;
            p[side + " Hand Down-Up"] = handDownUp;
            p[side + " Hand In-Out"] = handInOut;
        }
    }

    // Mains ouvertes, doigts écartés. curl : 1 = doigts droits. spread : écartement.
    static void OpenHands(Dictionary<string, float> p, float curl, float spread)
    {
        string[] fingers = { "Thumb", "Index", "Middle", "Ring", "Little" };
        float[] spreads = { 0.8f, 0.6f, 0.1f, -0.3f, -0.7f };
        foreach (string side in new[] { "Left", "Right" })
        {
            float mirror = side == "Left" ? 1f : -1f;
            for (int f = 0; f < fingers.Length; f++)
            {
                string prefix = side + "Hand." + fingers[f] + ".";
                p[prefix + "1 Stretched"] = fingers[f] == "Thumb" ? 0.2f : curl;
                p[prefix + "2 Stretched"] = curl;
                p[prefix + "3 Stretched"] = curl;
                p[prefix + "Spread"] = spreads[f] * spread * mirror;
            }
        }
    }
}
