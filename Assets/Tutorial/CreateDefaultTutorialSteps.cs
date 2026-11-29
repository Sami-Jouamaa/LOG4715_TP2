// Put this file in a folder named "Editor" (e.g. Assets/Editor/).
using UnityEditor;
using UnityEngine;

public static class CreateDefaultTutorialSteps
{
    const string Folder = "Assets/Tutorial/Steps";

    [MenuItem("Tools/Tutorial/Create Default Steps")]
    static void Create()
    {
        if (!AssetDatabase.IsValidFolder("Assets/Tutorial")) AssetDatabase.CreateFolder("Assets", "Tutorial");
        if (!AssetDatabase.IsValidFolder(Folder)) AssetDatabase.CreateFolder("Assets/Tutorial", "Steps");

        // Edit the texts below (or the generated assets) to match your key bindings and language.
        Make("Z0_Checkpoint", "Campfires save your progress. You respawn at the last one.", "", TutorialAction.None);
        Make("Z0_Trap", "Traps kill in one hit. Watch their rhythm.", "", TutorialAction.None);
        Make("Z1_Cloudburst", "Cloudburst: dash in mid-air (1 mana)",
            "Jump, then cast Cloudburst before you fall.", TutorialAction.Dash);
        Make("Z2_Fireball", "Fireball: shoot downward in mid-air for a double jump (1 mana)",
            "Jump, aim down, then cast Fireball at the top of your jump.", TutorialAction.Fireball);
        Make("Z3_Combo", "Combine: jump, Fireball, then Cloudburst",
            "Fireball at the top of the jump, then dash toward the ledge.", TutorialAction.ZoneCrossed);
        Make("Z4_Slime", "Conjure Slime on the wall (3 mana). Cling to it to regain mana.",
            "Stand next to the wall and cast Conjure Slime toward it.", TutorialAction.ConjureSlime);
        Make("Z5_Telekinesis", "Telekinesis: freeze metal objects for 30 s (5 mana)",
            "Aim at the metal platform and cast while it is over the ravine.", TutorialAction.Telekinesis);
        Make("Z6_StoneFist", "Stone sentinels slam when you enter their zone.",
            "Wait for the slam, then run, or dash through.", TutorialAction.ZoneCrossed);
        Make("Z7_Absorb", "Absorb Magic blocks a magic orb: +4 mana",
            "Cast Absorb Magic just before the orb hits you.", TutorialAction.AbsorbMagic);
        Make("Z8_AntiMagic", "Spells are disabled inside. Cast before entering.",
            "Jump from the edge and cast the dash just before entering the zone.", TutorialAction.ZoneCrossed);

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
    }

    static void Make(string name, string message, string hint, TutorialAction action)
    {
        string path = $"{Folder}/{name}.asset";
        if (AssetDatabase.LoadAssetAtPath<TutorialStep>(path) != null) return;

        var step = ScriptableObject.CreateInstance<TutorialStep>();
        step.message = message;
        step.hint = hint;
        step.completeOn = action;
        AssetDatabase.CreateAsset(step, path);
    }
}