#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;

/// <summary>
/// Adds GameObject > Magic > Grimoire Trigger. Builds the whole book from primitives,
/// so you can swap in a real model later: just keep the child names "Visual" and "CoverHinge".
/// Put this file in a folder named "Editor".
/// </summary>
public static class GrimoireMenu
{
    private const string MatFolder = "Assets/Materials/Grimoire";

    [MenuItem("GameObject/Magic/Grimoire Trigger", false, 10)]
    private static void Create(MenuCommand cmd)
    {
        var coverMat = MakeMat("GrimoireCover", new Color(0.35f, 0.1f, 0.5f),
            "Universal Render Pipeline/Lit", "Standard");
        var pagesMat = MakeMat("GrimoirePages", new Color(0.95f, 0.9f, 0.75f),
            "Universal Render Pipeline/Lit", "Standard");
        var sparkMat = MakeMat("GrimoireSparkle", new Color(0.7f, 0.5f, 1f),
            "Universal Render Pipeline/Particles/Unlit", "Particles/Standard Unlit", "Sprites/Default");

        // Root: trigger zone
        var root = new GameObject("Grimoire");
        GameObjectUtility.SetParentAndAlign(root, cmd.context as GameObject);
        Undo.RegisterCreatedObjectUndo(root, "Create Grimoire");

        var zone = root.AddComponent<SphereCollider>();
        zone.isTrigger = true;
        zone.radius = 1.5f;
        zone.center = new Vector3(0f, 1f, 0f);
        root.AddComponent<GrimoireTrigger>();

        // Visual: floating book (width X 0.5, length Z 0.7)
        var visual = new GameObject("Visual").transform;
        visual.SetParent(root.transform, false);
        visual.localPosition = new Vector3(0f, 1f, 0f);

        Piece("BackCover", visual, new Vector3(0f, 0f, 0f), new Vector3(0.5f, 0.04f, 0.7f), coverMat);
        Piece("Pages", visual, new Vector3(0.01f, 0.045f, 0f), new Vector3(0.46f, 0.05f, 0.66f), pagesMat);

        var hinge = new GameObject("CoverHinge").transform;
        hinge.SetParent(visual, false);
        hinge.localPosition = new Vector3(-0.25f, 0.075f, 0f); // left edge of the book
        Piece("FrontCover", hinge, new Vector3(0.25f, 0f, 0f), new Vector3(0.5f, 0.04f, 0.7f), coverMat);

        // Glow
        var lightGo = new GameObject("Glow");
        lightGo.transform.SetParent(root.transform, false);
        lightGo.transform.localPosition = new Vector3(0f, 1.3f, 0f);
        var l = lightGo.AddComponent<Light>();
        l.type = LightType.Point;
        l.color = new Color(0.65f, 0.45f, 1f);
        l.range = 4f;
        l.intensity = 1.5f;

        // Sparkles
        var psGo = new GameObject("Sparkles");
        psGo.transform.SetParent(root.transform, false);
        psGo.transform.localPosition = new Vector3(0f, 1f, 0f);
        var ps = psGo.AddComponent<ParticleSystem>();
        var main = ps.main;
        main.startLifetime = 2f;
        main.startSpeed = 0.2f;
        main.startSize = 0.05f;
        main.startColor = new Color(0.8f, 0.6f, 1f);
        main.gravityModifier = -0.05f;
        var emission = ps.emission;
        emission.rateOverTime = 10f;
        var shape = ps.shape;
        shape.shapeType = ParticleSystemShapeType.Sphere;
        shape.radius = 0.4f;
        var col = ps.colorOverLifetime;
        col.enabled = true;
        var g = new Gradient();
        g.SetKeys(
            new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
            new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.2f), new GradientAlphaKey(0f, 1f) });
        col.color = g;
        psGo.GetComponent<ParticleSystemRenderer>().sharedMaterial = sparkMat;

        Selection.activeGameObject = root;
    }

    private static void Piece(string name, Transform parent, Vector3 localPos, Vector3 scale, Material mat)
    {
        var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
        go.name = name;
        Object.DestroyImmediate(go.GetComponent<Collider>()); // visuals only, the sphere is the trigger
        go.transform.SetParent(parent, false);
        go.transform.localPosition = localPos;
        go.transform.localScale = scale;
        go.GetComponent<MeshRenderer>().sharedMaterial = mat;
    }

    private static Material MakeMat(string name, Color color, params string[] shaderNames)
    {
        if (!AssetDatabase.IsValidFolder("Assets/Materials"))
            AssetDatabase.CreateFolder("Assets", "Materials");
        if (!AssetDatabase.IsValidFolder(MatFolder))
            AssetDatabase.CreateFolder("Assets/Materials", "Grimoire");

        string path = $"{MatFolder}/{name}.mat";
        var existing = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (existing) return existing;

        Shader sh = null;
        foreach (var s in shaderNames)
        {
            sh = Shader.Find(s);
            if (sh) break;
        }
        var m = new Material(sh);
        if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", color);
        if (m.HasProperty("_Color")) m.SetColor("_Color", color);
        AssetDatabase.CreateAsset(m, path);
        return m;
    }
}
#endif
