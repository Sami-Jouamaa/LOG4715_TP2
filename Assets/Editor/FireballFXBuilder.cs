using System.IO;
using UnityEditor;
using UnityEngine;

// Menu : Tools > Spells > Build Fireball FX
//
// Génère les textures (flamme, halo, étincelle) et les matériaux de particules dans Assets/Gyms/Fireball/FX,
// puis reconstruit le visuel du prefab FireballProjectile (même fichier, les références restent valides) :
//   Core    : halo lumineux qui suit la boule (espace local)
//   Flames  : flammes qui laissent une traînée (espace monde)
//   Smoke   : fumée sombre derrière les flammes
//   Embers  : braises étirées qui s'échappent
//   Light   : lumière ponctuelle orange qui vacille (FireballProjectile)
public static class FireballFXBuilder
{
    const string PrefabPath = "Assets/Gyms/Fireball/FireballProjectile.prefab";
    const string FxFolder = "Assets/Gyms/Fireball/FX";
    const float FireballScale = 0.5f;

    [MenuItem("Tools/Spells/Build Fireball FX")]
    public static void Build()
    {
        if (!AssetDatabase.IsValidFolder(FxFolder))
            AssetDatabase.CreateFolder("Assets/Gyms/Fireball", "FX");

        Texture2D flameTex = SaveTexture("FX_Flame", 128, FlameAlpha);
        Texture2D glowTex = SaveTexture("FX_Glow", 128, GlowAlpha);
        Texture2D sparkTex = SaveTexture("FX_Spark", 64, SparkAlpha);

        Material fireMat = SaveMaterial("FX_FireAdditive", "Legacy Shaders/Particles/Additive", flameTex);
        Material glowMat = SaveMaterial("FX_GlowAdditive", "Legacy Shaders/Particles/Additive", glowTex);
        Material sparkMat = SaveMaterial("FX_SparkAdditive", "Legacy Shaders/Particles/Additive", sparkTex);
        Material smokeMat = SaveMaterial("FX_Smoke", "Legacy Shaders/Particles/Alpha Blended", flameTex);

        GameObject root = PrefabUtility.LoadPrefabContents(PrefabPath);
        try
        {
            // Ancien visuel : sprite enfant + particules sur la racine
            for (int i = root.transform.childCount - 1; i >= 0; i--)
                Object.DestroyImmediate(root.transform.GetChild(i).gameObject);
            var oldPs = root.GetComponent<ParticleSystem>();
            if (oldPs != null) Object.DestroyImmediate(oldPs);
            var oldRenderer = root.GetComponent<ParticleSystemRenderer>();
            if (oldRenderer != null) Object.DestroyImmediate(oldRenderer);

            // Personnage chibi (~0,55 m) : boule d'environ 0,3 m de diamètre. Les particules suivent l'échelle.
            root.transform.localScale = Vector3.one * FireballScale;

            BuildSmoke(root.transform, smokeMat);
            BuildFlames(root.transform, fireMat);
            BuildCore(root.transform, glowMat);
            BuildEmbers(root.transform, sparkMat);
            Light light = BuildLight(root.transform);

            var projectile = root.GetComponent<FireballProjectile>();
            if (projectile != null)
            {
                var so = new SerializedObject(projectile);
                so.FindProperty("glowLight").objectReferenceValue = light;
                so.ApplyModifiedPropertiesWithoutUndo();
            }

            PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }
        Debug.Log("Fireball FX reconstruit : " + PrefabPath);
    }

    // ---------- Systèmes de particules ----------

    static void BuildCore(Transform parent, Material mat)
    {
        // Halo extérieur orange
        var outer = NewSystem(parent, "CoreGlow", mat, ParticleSystemSimulationSpace.Local);
        var main = outer.main;
        main.startLifetime = 0.14f;
        main.startSpeed = 0f;
        main.startSize = new ParticleSystem.MinMaxCurve(0.85f, 1.0f);
        main.startColor = new Color(1f, 0.5f, 0.12f, 0.75f);
        main.maxParticles = 12;
        var em = outer.emission;
        em.rateOverTime = 50f;
        var shape = outer.shape;
        shape.enabled = false;
        outer.GetComponent<ParticleSystemRenderer>().sortingFudge = -5f;

        // Cœur blanc-jaune très lumineux
        var inner = NewSystem(parent, "CoreHot", mat, ParticleSystemSimulationSpace.Local);
        main = inner.main;
        main.startLifetime = 0.1f;
        main.startSpeed = 0f;
        main.startSize = new ParticleSystem.MinMaxCurve(0.38f, 0.46f);
        main.startColor = new Color(1f, 0.93f, 0.7f, 1f);
        main.maxParticles = 8;
        em = inner.emission;
        em.rateOverTime = 60f;
        shape = inner.shape;
        shape.enabled = false;
        inner.GetComponent<ParticleSystemRenderer>().sortingFudge = -10f;
    }

    static void BuildFlames(Transform parent, Material mat)
    {
        var ps = NewSystem(parent, "Flames", mat, ParticleSystemSimulationSpace.World);
        var main = ps.main;
        main.startLifetime = new ParticleSystem.MinMaxCurve(0.22f, 0.4f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(0.1f, 0.5f);
        main.startSize = new ParticleSystem.MinMaxCurve(0.35f, 0.6f);
        main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
        main.maxParticles = 300;

        var em = ps.emission;
        em.rateOverTime = 70f;
        em.rateOverDistance = 28f;

        var shape = ps.shape;
        shape.shapeType = ParticleSystemShapeType.Sphere;
        shape.radius = 0.1f;

        var col = ps.colorOverLifetime;
        col.enabled = true;
        col.color = Gradient(
            new[] { Key(1f, 0.95f, 0.75f, 0f), Key(1f, 0.6f, 0.15f, 0.25f), Key(0.85f, 0.22f, 0.04f, 0.6f), Key(0.35f, 0.05f, 0.01f, 1f) },
            new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.08f), new GradientAlphaKey(0.7f, 0.55f), new GradientAlphaKey(0f, 1f) });

        var size = ps.sizeOverLifetime;
        size.enabled = true;
        size.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(new Keyframe(0f, 0.6f), new Keyframe(0.15f, 1f), new Keyframe(1f, 0.2f)));

        var rot = ps.rotationOverLifetime;
        rot.enabled = true;
        rot.z = new ParticleSystem.MinMaxCurve(-2.5f, 2.5f);

        var noise = ps.noise;
        noise.enabled = true;
        noise.strength = 0.5f;
        noise.frequency = 1.8f;
        noise.scrollSpeed = 1.2f;
        noise.quality = ParticleSystemNoiseQuality.Medium;
    }

    static void BuildSmoke(Transform parent, Material mat)
    {
        var ps = NewSystem(parent, "Smoke", mat, ParticleSystemSimulationSpace.World);
        var main = ps.main;
        main.startLifetime = new ParticleSystem.MinMaxCurve(0.5f, 0.85f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(0.05f, 0.25f);
        main.startSize = new ParticleSystem.MinMaxCurve(0.3f, 0.45f);
        main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
        main.gravityModifier = -0.05f;
        main.maxParticles = 150;

        var em = ps.emission;
        em.rateOverTime = 14f;
        em.rateOverDistance = 10f;

        var shape = ps.shape;
        shape.shapeType = ParticleSystemShapeType.Sphere;
        shape.radius = 0.12f;

        var col = ps.colorOverLifetime;
        col.enabled = true;
        col.color = Gradient(
            new[] { Key(0.25f, 0.12f, 0.06f, 0f), Key(0.12f, 0.1f, 0.09f, 1f) },
            new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(0.4f, 0.25f), new GradientAlphaKey(0f, 1f) });

        var size = ps.sizeOverLifetime;
        size.enabled = true;
        size.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(new Keyframe(0f, 0.6f), new Keyframe(1f, 1.7f)));

        var noise = ps.noise;
        noise.enabled = true;
        noise.strength = 0.3f;
        noise.frequency = 1.2f;

        ps.GetComponent<ParticleSystemRenderer>().sortingFudge = 20f;   // dessinée derrière les flammes
    }

    static void BuildEmbers(Transform parent, Material mat)
    {
        var ps = NewSystem(parent, "Embers", mat, ParticleSystemSimulationSpace.World);
        var main = ps.main;
        main.startLifetime = new ParticleSystem.MinMaxCurve(0.3f, 0.7f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(0.6f, 1.8f);
        main.startSize = new ParticleSystem.MinMaxCurve(0.04f, 0.08f);
        main.startColor = new Color(1f, 0.75f, 0.3f, 1f);
        main.gravityModifier = -0.15f;
        main.maxParticles = 100;

        var em = ps.emission;
        em.rateOverTime = 25f;

        var shape = ps.shape;
        shape.shapeType = ParticleSystemShapeType.Sphere;
        shape.radius = 0.15f;

        var col = ps.colorOverLifetime;
        col.enabled = true;
        col.color = Gradient(
            new[] { Key(1f, 0.9f, 0.5f, 0f), Key(1f, 0.4f, 0.08f, 1f) },
            new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(1f, 0.6f), new GradientAlphaKey(0f, 1f) });

        var r = ps.GetComponent<ParticleSystemRenderer>();
        r.renderMode = ParticleSystemRenderMode.Stretch;
        r.velocityScale = 0.06f;
        r.lengthScale = 1.5f;
    }

    static Light BuildLight(Transform parent)
    {
        var go = new GameObject("Light");
        go.transform.SetParent(parent, false);
        var light = go.AddComponent<Light>();
        light.type = LightType.Point;
        light.color = new Color(1f, 0.55f, 0.2f);
        light.range = 2.5f;
        light.intensity = 2f;
        light.shadows = LightShadows.None;
        return light;
    }

    static ParticleSystem NewSystem(Transform parent, string name, Material mat, ParticleSystemSimulationSpace space)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        var ps = go.AddComponent<ParticleSystem>();
        ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

        var main = ps.main;
        main.loop = true;
        main.duration = 1f;
        main.playOnAwake = true;
        main.simulationSpace = space;
        main.scalingMode = ParticleSystemScalingMode.Hierarchy;
        main.startColor = Color.white;

        var r = go.GetComponent<ParticleSystemRenderer>();
        r.sharedMaterial = mat;
        r.renderMode = ParticleSystemRenderMode.Billboard;
        r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        r.receiveShadows = false;
        return ps;
    }

    static GradientColorKey Key(float r, float g, float b, float t) => new GradientColorKey(new Color(r, g, b), t);

    static Gradient Gradient(GradientColorKey[] colors, GradientAlphaKey[] alphas)
    {
        var g = new Gradient();
        g.SetKeys(colors, alphas);
        return g;
    }

    // ---------- Textures et matériaux ----------

    delegate float AlphaFn(float u, float v);

    static Texture2D SaveTexture(string name, int size, AlphaFn alpha)
    {
        var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        var px = new Color32[size * size];
        for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float u = (x + 0.5f) / size * 2f - 1f, v = (y + 0.5f) / size * 2f - 1f;
                px[y * size + x] = new Color32(255, 255, 255, (byte)(Mathf.Clamp01(alpha(u, v)) * 255f));
            }
        tex.SetPixels32(px);
        tex.Apply();

        string path = FxFolder + "/" + name + ".png";
        File.WriteAllBytes(path, tex.EncodeToPNG());
        Object.DestroyImmediate(tex);
        AssetDatabase.ImportAsset(path);

        var importer = (TextureImporter)AssetImporter.GetAtPath(path);
        importer.textureType = TextureImporterType.Default;
        importer.alphaSource = TextureImporterAlphaSource.FromInput;
        importer.alphaIsTransparency = true;
        importer.wrapMode = TextureWrapMode.Clamp;
        importer.mipmapEnabled = true;
        importer.textureCompression = TextureImporterCompression.Uncompressed;
        importer.SaveAndReimport();
        return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
    }

    static Material SaveMaterial(string name, string shaderName, Texture2D tex)
    {
        string path = FxFolder + "/" + name + ".mat";
        var shader = Shader.Find(shaderName);
        var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (mat == null)
        {
            mat = new Material(shader);
            AssetDatabase.CreateAsset(mat, path);
        }
        mat.shader = shader;
        mat.mainTexture = tex;
        if (mat.HasProperty("_TintColor")) mat.SetColor("_TintColor", new Color(0.5f, 0.5f, 0.5f, 0.5f));
        EditorUtility.SetDirty(mat);
        return mat;
    }

    // Flamme : tache douce aux bords irréguliers (bruit).
    static float FlameAlpha(float u, float v)
    {
        float r = Mathf.Sqrt(u * u + v * v);
        float n = 0f, amp = 0.5f, freq = 3f;
        for (int i = 0; i < 4; i++)
        {
            n += amp * Mathf.PerlinNoise(u * freq + 17.3f, v * freq + 5.1f);
            amp *= 0.5f;
            freq *= 2f;
        }
        float body = 1f - Mathf.SmoothStep(0.2f, 1f, r + (n - 0.45f) * 0.5f);
        return body * body;
    }

    static float GlowAlpha(float u, float v)
    {
        float r = Mathf.Sqrt(u * u + v * v);
        float a = Mathf.Clamp01(1f - r);
        return a * a * (3f - 2f * a) * a;   // centre plein, bord très doux
    }

    static float SparkAlpha(float u, float v)
    {
        float r = Mathf.Sqrt(u * u + v * v);
        float a = Mathf.Clamp01(1f - r);
        return Mathf.Pow(a, 2.5f);
    }
}
