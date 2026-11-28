using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

// Menu : Tools > Spells > Build Spell Animations
//
// 1. Génère les poses définies dans SpellPoses.cs -> Assets/Animations/Spells/SP_<Nom>.anim
//    (attention : régénère ces fichiers, les retouches manuelles de ces clips sont écrasées).
// 2. Ajoute / met à jour deux couches dans le contrôleur du joueur (sans toucher la couche de base) :
//    - "Spells" : haut du corps (masque UpperBody), IK activé. Un état par clip SP_<Nom>.anim
//      du dossier Spells, plus "Cast" (animation générique MF_Cast).
//    - "Status" : corps entier. Un état par clip ST_<Nom>.anim du dossier Status.
//    Les couches restent à un poids de 0 : SpellAnimator les active en jeu.
public static class SpellAnimationBuilder
{
    const string ControllerPath = "Assets/MaleFreeController.controller";
    const string SpellFolder = "Assets/Animations/Spells";
    const string StatusFolder = "Assets/Animations/Status";
    const string IdleClip = "Assets/Animations/MaleFree/MF_Idle.anim";
    const string GenericCastClip = "Assets/Animations/MaleFree/MF_Cast.anim";
    const string MaskPath = SpellFolder + "/UpperBody.mask";

    [MenuItem("Tools/Spells/Build Spell Animations")]
    public static void BuildMenu()
    {
        var ctrl = AssetDatabase.LoadAssetAtPath<AnimatorController>(ControllerPath);
        if (ctrl == null)
        {
            Debug.LogError("Contrôleur introuvable : " + ControllerPath);
            return;
        }
        GeneratePoses();
        Build(ctrl);
        Debug.Log("Animations de sorts : couches Spells et Status mises à jour dans " + ControllerPath);
    }

    // Appelé aussi par BuildMaleFreeController après la reconstruction de la couche de base.
    public static void Build(AnimatorController ctrl)
    {
        EnsureFolder(SpellFolder);
        EnsureFolder(StatusFolder);

        var spellStates = new List<KeyValuePair<string, Motion>>();
        var cast = AssetDatabase.LoadAssetAtPath<AnimationClip>(GenericCastClip);
        if (cast != null) spellStates.Add(new KeyValuePair<string, Motion>(SpellAnimator.GenericCast, cast));
        spellStates.AddRange(ClipsIn(SpellFolder, "SP_"));

        SetupLayer(ctrl, SpellAnimator.SpellLayerName, UpperBodyMask(), true, spellStates);
        SetupLayer(ctrl, SpellAnimator.StatusLayerName, null, false, ClipsIn(StatusFolder, "ST_"));

        EditorUtility.SetDirty(ctrl);
        AssetDatabase.SaveAssets();
    }

    // ---------- Poses ----------

    static void GeneratePoses()
    {
        EnsureFolder(SpellFolder);
        var idle = AssetDatabase.LoadAssetAtPath<AnimationClip>(IdleClip);

        foreach (var pose in SpellPoses.All)
        {
            // Base : pose de repos (première image de MF_Idle), muscles du haut du corps seulement.
            var values = new Dictionary<string, float>();
            if (idle != null)
            {
                foreach (var b in AnimationUtility.GetCurveBindings(idle))
                {
                    if (b.type != typeof(Animator) || IsLowerBodyOrRoot(b.propertyName)) continue;
                    values[b.propertyName] = AnimationUtility.GetEditorCurve(idle, b).Evaluate(0f);
                }
            }
            foreach (var kv in pose.Value) values[kv.Key] = kv.Value;

            var clip = new AnimationClip { name = "SP_" + pose.Key, frameRate = 30f };
            foreach (var kv in values)
            {
                var binding = EditorCurveBinding.FloatCurve("", typeof(Animator), kv.Key);
                AnimationUtility.SetEditorCurve(clip, binding, AnimationCurve.Constant(0f, 1f, kv.Value));
            }
            var settings = AnimationUtility.GetAnimationClipSettings(clip);
            settings.loopTime = true;
            AnimationUtility.SetAnimationClipSettings(clip, settings);

            string path = SpellFolder + "/SP_" + pose.Key + ".anim";
            var existing = AssetDatabase.LoadAssetAtPath<AnimationClip>(path);
            if (existing != null)
            {
                EditorUtility.CopySerialized(clip, existing);   // garde le même fichier (et ses références)
                existing.name = "SP_" + pose.Key;
                EditorUtility.SetDirty(existing);
            }
            else
            {
                AssetDatabase.CreateAsset(clip, path);
            }
        }
        AssetDatabase.SaveAssets();
    }

    static bool IsLowerBodyOrRoot(string muscle) =>
        muscle.StartsWith("Root") || muscle.StartsWith("Motion") || muscle.Contains("HandT.") || muscle.Contains("HandQ.") ||
        muscle.Contains("Leg") ||
        muscle.Contains("Foot") || muscle.Contains("Toes") || muscle.StartsWith("LeftFoot") || muscle.StartsWith("RightFoot");

    // ---------- Contrôleur ----------

    static List<KeyValuePair<string, Motion>> ClipsIn(string folder, string prefix)
    {
        var list = new List<KeyValuePair<string, Motion>>();
        foreach (string guid in AssetDatabase.FindAssets("t:AnimationClip", new[] { folder }))
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            string file = Path.GetFileNameWithoutExtension(path);
            if (!file.StartsWith(prefix)) continue;
            list.Add(new KeyValuePair<string, Motion>(file.Substring(prefix.Length), AssetDatabase.LoadAssetAtPath<AnimationClip>(path)));
        }
        return list;
    }

    static void SetupLayer(AnimatorController ctrl, string name, AvatarMask mask, bool ikPass, List<KeyValuePair<string, Motion>> states)
    {
        var layers = ctrl.layers;
        int idx = System.Array.FindIndex(layers, l => l.name == name);
        if (idx < 0)
        {
            ctrl.AddLayer(name);
            layers = ctrl.layers;
            idx = layers.Length - 1;
        }

        var layer = layers[idx];
        var sm = layer.stateMachine;
        foreach (var t in sm.anyStateTransitions) sm.RemoveAnyStateTransition(t);
        foreach (var s in sm.states) sm.RemoveState(s.state);

        var empty = sm.AddState("Empty", new Vector3(250f, 0f, 0f));
        sm.defaultState = empty;
        for (int i = 0; i < states.Count; i++)
        {
            var st = sm.AddState(states[i].Key, new Vector3(250f + 220f * (i % 3), 70f + 60f * (i / 3), 0f));
            st.motion = states[i].Value;
        }

        layer.avatarMask = mask;
        layer.iKPass = ikPass;
        layer.defaultWeight = 0f;
        layer.blendingMode = AnimatorLayerBlendingMode.Override;
        layers[idx] = layer;
        ctrl.layers = layers;
    }

    static AvatarMask UpperBodyMask()
    {
        var mask = AssetDatabase.LoadAssetAtPath<AvatarMask>(MaskPath);
        if (mask == null)
        {
            mask = new AvatarMask();
            AssetDatabase.CreateAsset(mask, MaskPath);
        }
        for (int i = 0; i < (int)AvatarMaskBodyPart.LastBodyPart; i++)
        {
            var part = (AvatarMaskBodyPart)i;
            bool upper = part == AvatarMaskBodyPart.Body || part == AvatarMaskBodyPart.Head ||
                         part == AvatarMaskBodyPart.LeftArm || part == AvatarMaskBodyPart.RightArm ||
                         part == AvatarMaskBodyPart.LeftFingers || part == AvatarMaskBodyPart.RightFingers ||
                         part == AvatarMaskBodyPart.LeftHandIK || part == AvatarMaskBodyPart.RightHandIK;
            mask.SetHumanoidBodyPartActive(part, upper);
        }
        EditorUtility.SetDirty(mask);
        return mask;
    }

    static void EnsureFolder(string folder)
    {
        if (AssetDatabase.IsValidFolder(folder)) return;
        string parent = Path.GetDirectoryName(folder).Replace('\\', '/');
        EnsureFolder(parent);
        AssetDatabase.CreateFolder(parent, Path.GetFileName(folder));
    }
}
