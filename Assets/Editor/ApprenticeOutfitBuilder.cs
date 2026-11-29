using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

// Menu : Tools > Player > Build Apprentice Outfit
//
// Habille le joueur en apprenti mage, sans toucher aux fichiers d'origine du pack Supercyan :
//  1. Texture du corps recolorée (Assets/Characters/Apprentice/apprentice_body.png) :
//     t-shirt blanc -> tunique violette à liseré doré, logo -> étoile dorée, baskets -> chaussures en cuir.
//  2. Chapeau de sorcier généré (maillage + matériaux) attaché à l'os de la tête.
//  3. Le prefab MaleFree1 (utilisé par toutes les scènes) reçoit le nouveau matériau et le chapeau.
// Relancer le menu après avoir modifié les couleurs ou les dimensions ci-dessous.
public static class ApprenticeOutfitBuilder
{
    const string PlayerPrefab = "Assets/Supercyan Character Pack Free Sample/Prefabs/Base/High Quality/MaleFree1.prefab";
    const string SourceTexture = "Assets/Supercyan Character Pack Free Sample/Textures/free_male_1_body_diffuse.psd";
    const string SourceMaterial = "Assets/Supercyan Character Pack Free Sample/Materials/High Quality/free_male_1_body.mat";
    const string Folder = "Assets/Characters/Apprentice";
    const string HatName = "ApprenticeHat";

    // ---------- Couleurs ----------
    static readonly Color RobeLight = Hex(0x6E47AD), RobeDark = Hex(0x2A1852);
    static readonly Color GoldLight = Hex(0xF2C55C), GoldDark = Hex(0x9C6B1E);
    static readonly Color LeatherLight = Hex(0x8A5A35), LeatherDark = Hex(0x3A2414);
    static readonly Color LaceLight = Hex(0xD8B98F), LaceDark = Hex(0x7A5A3A);
    static readonly Color HatColor = Hex(0x4A2D80), HatBandColor = Hex(0xD9A93A);

    // ---------- Chapeau (mètres, repère du personnage : y haut, z avant) ----------
    const float HatBrimY = 0.95f;         // hauteur du bord (le haut de la tête est vers 1,08)
    const float HatBrimZ = -0.03f;
    const float HatTiltBack = 10f;        // degrés
    const float BrimOuter = 0.27f, BrimInner = 0.15f, BrimDroop = 0.025f, BrimThickness = 0.012f;
    const float ConeRadius = 0.16f, ConeHeight = 0.42f, ConeBend = 0.22f;
    const int Segments = 24, Rings = 14;

    [MenuItem("Tools/Player/Build Apprentice Outfit")]
    public static void Build()
    {
        EnsureFolder(Folder);

        Texture2D bodyTex = BuildBodyTexture();
        Material bodyMat = SaveMaterial("apprentice_body", bodyTex);

        Mesh hatMesh = BuildHatMesh();
        Material hatMat = SaveColorMaterial("apprentice_hat", HatColor, 0f, 0.12f);
        Material bandMat = SaveColorMaterial("apprentice_hat_band", HatBandColor, 0.6f, 0.45f);

        GameObject root = PrefabUtility.LoadPrefabContents(PlayerPrefab);
        try
        {
            var smr = root.GetComponentInChildren<SkinnedMeshRenderer>();
            var mats = smr.sharedMaterials;
            mats[0] = bodyMat;   // 0 = corps, 1 = tête
            smr.sharedMaterials = mats;

            var anim = root.GetComponent<Animator>();
            Transform head = anim.GetBoneTransform(HumanBodyBones.Head);
            Transform old = head.Find(HatName);
            if (old != null) Object.DestroyImmediate(old.gameObject);

            var hat = new GameObject(HatName);
            hat.transform.SetPositionAndRotation(
                root.transform.TransformPoint(new Vector3(0f, HatBrimY, HatBrimZ)),
                root.transform.rotation * Quaternion.Euler(-HatTiltBack, 0f, 0f));
            hat.transform.SetParent(head, true);
            hat.AddComponent<MeshFilter>().sharedMesh = hatMesh;
            var mr = hat.AddComponent<MeshRenderer>();
            mr.sharedMaterials = new[] { hatMat, bandMat };

            PrefabUtility.SaveAsPrefabAsset(root, PlayerPrefab);
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }
        AssetDatabase.SaveAssets();
        Debug.Log("Tenue d'apprenti appliquée au prefab " + PlayerPrefab);
    }

    // ---------- Texture du corps ----------

    static Texture2D BuildBodyTexture()
    {
        var src = AssetDatabase.LoadAssetAtPath<Texture2D>(SourceTexture);
        int w = src.width, h = src.height;
        Color[] px = ReadPixels(src, w, h);
        var outPx = (Color[])px.Clone();

        // Masques : blanc du t-shirt, bleu du logo, rouge des baskets
        var shirt = new float[w * h];
        var logo = new float[w * h];
        int sMinX = w, sMinY = h, sMaxX = 0, sMaxY = 0;   // boîte des baskets
        int lMinX = w, lMinY = h, lMaxX = 0, lMaxY = 0;   // boîte du logo
        for (int i = 0; i < px.Length; i++)
        {
            Color.RGBToHSV(px[i], out float hu, out float s, out float v);
            shirt[i] = v > 0.5f ? 1f - Mathf.InverseLerp(0.08f, 0.2f, s) : 0f;
            bool blue = hu > 0.5f && hu < 0.64f && s > 0.25f && v > 0.45f;
            logo[i] = blue ? Mathf.InverseLerp(0.25f, 0.6f, s) : 0f;
            int x = i % w, y = i / w;
            if (blue && s > 0.6f) { lMinX = Mathf.Min(lMinX, x); lMaxX = Mathf.Max(lMaxX, x); lMinY = Mathf.Min(lMinY, y); lMaxY = Mathf.Max(lMaxY, y); }
            bool red = (hu < 0.04f || hu > 0.95f) && s > 0.45f && v > 0.3f;
            if (red) { sMinX = Mathf.Min(sMinX, x); sMaxX = Mathf.Max(sMaxX, x); sMinY = Mathf.Min(sMinY, y); sMaxY = Mathf.Max(sMaxY, y); }
        }

        // Baskets : la zone des chaussures (rouge + lacets/semelle blancs) ne fait pas partie du t-shirt
        int pad = 12;
        sMinX -= pad; sMinY -= pad; sMaxX += pad; sMaxY += pad;
        bool InShoes(int x, int y) => x >= sMinX && x <= sMaxX && y >= sMinY && y <= sMaxY;

        // Zone du logo (élargie) : entièrement repeinte couleur tunique, sans liseré
        const int logoPad = 10;
        bool hasLogo = lMaxX > lMinX;
        bool InLogo(int x, int y) => hasLogo && x >= lMinX - logoPad && x <= lMaxX + logoPad && y >= lMinY - logoPad && y <= lMaxY + logoPad;

        // Liseré : pixels du t-shirt proches d'un pixel qui n'en fait pas partie
        const int trim = 4;
        var isShirt = new bool[w * h];
        for (int i = 0; i < px.Length; i++)
            isShirt[i] = (shirt[i] > 0.5f || InLogo(i % w, i / w)) && !InShoes(i % w, i / w);
        var border = new bool[w * h];
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                int i = y * w + x;
                if (!isShirt[i]) continue;
                for (int dy = -trim; dy <= trim && !border[i]; dy++)
                    for (int dx = -trim; dx <= trim; dx++)
                    {
                        int nx = x + dx, ny = y + dy;
                        if (nx < 0 || ny < 0 || nx >= w || ny >= h) continue;
                        if (dx * dx + dy * dy > trim * trim) continue;
                        if (!isShirt[ny * w + nx] && logo[ny * w + nx] < 0.3f) { border[i] = true; break; }
                    }
            }

        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                int i = y * w + x;
                Color c = px[i];
                Color.RGBToHSV(c, out float hu, out float s, out float v);

                if (InShoes(x, y))
                {
                    bool red = (hu < 0.06f || hu > 0.93f) && s > 0.3f;
                    if (red)
                        outPx[i] = Shade(LeatherDark, LeatherLight, Mathf.InverseLerp(0.3f, 0.9f, v));
                    else if (s < 0.2f && v > 0.45f)
                        outPx[i] = Color.Lerp(c, Shade(LaceDark, LaceLight, Mathf.InverseLerp(0.5f, 1f, v)), 1f - Mathf.InverseLerp(0.1f, 0.2f, s));
                    continue;
                }

                if (InLogo(x, y))
                {
                    outPx[i] = Shade(RobeDark, RobeLight, 0.95f);
                    continue;
                }

                float robeAmount = Mathf.Max(shirt[i], logo[i]);
                if (robeAmount <= 0f) continue;
                float shade = logo[i] > 0f ? 0.97f : Mathf.InverseLerp(0.6f, 1f, v);
                Color robe = border[i] ? Shade(GoldDark, GoldLight, shade) : Shade(RobeDark, RobeLight, shade);
                outPx[i] = Color.Lerp(c, robe, robeAmount);
            }

        // Étoile dorée à la place du logo
        if (hasLogo)
        {
            Vector2 center = new Vector2((lMinX + lMaxX) * 0.5f, (lMinY + lMaxY) * 0.5f);
            float radius = Mathf.Max(lMaxX - lMinX, lMaxY - lMinY) * 0.42f;
            DrawStar(outPx, w, h, center, radius);
        }

        var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
        tex.SetPixels(outPx);
        tex.Apply();
        string path = Folder + "/apprentice_body.png";
        File.WriteAllBytes(path, tex.EncodeToPNG());
        Object.DestroyImmediate(tex);
        AssetDatabase.ImportAsset(path);
        return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
    }

    static void DrawStar(Color[] px, int w, int h, Vector2 c, float r)
    {
        float inner = r * 0.45f, outline = Mathf.Max(2f, r * 0.06f);
        int x0 = Mathf.FloorToInt(c.x - r - outline - 2), x1 = Mathf.CeilToInt(c.x + r + outline + 2);
        int y0 = Mathf.FloorToInt(c.y - r - outline - 2), y1 = Mathf.CeilToInt(c.y + r + outline + 2);
        for (int y = Mathf.Max(0, y0); y <= Mathf.Min(h - 1, y1); y++)
            for (int x = Mathf.Max(0, x0); x <= Mathf.Min(w - 1, x1); x++)
            {
                Vector2 d = new Vector2(x + 0.5f - c.x, y + 0.5f - c.y);
                float dist = d.magnitude;
                float a = Mathf.Atan2(d.y, d.x) + Mathf.PI / 2f;           // une branche vers le "haut" de l'image
                float sector = Mathf.PI * 2f / 5f;
                float t = Mathf.Abs(Mathf.Repeat(a, sector) / sector - 0.5f) * 2f;   // 1 = branche, 0 = creux
                float edge = Mathf.Lerp(inner, r, t * t);
                int i = y * w + x;
                float outlineA = Mathf.Clamp01(edge + outline - dist + 0.5f);
                float fillA = Mathf.Clamp01(edge - dist + 0.5f);
                px[i] = Color.Lerp(px[i], GoldDark, outlineA);
                px[i] = Color.Lerp(px[i], Shade(GoldDark, GoldLight, 0.75f + 0.25f * (1f - dist / r)), fillA);
            }
    }

    static Color Shade(Color dark, Color light, float t) => Color.Lerp(dark, light, Mathf.Clamp01(t));

    static Color[] ReadPixels(Texture2D src, int w, int h)
    {
        var rt = RenderTexture.GetTemporary(w, h, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
        Graphics.Blit(src, rt);
        var prev = RenderTexture.active;
        RenderTexture.active = rt;
        var copy = new Texture2D(w, h, TextureFormat.RGBA32, false);
        copy.ReadPixels(new Rect(0, 0, w, h), 0, 0);
        copy.Apply();
        RenderTexture.active = prev;
        RenderTexture.ReleaseTemporary(rt);
        Color[] px = copy.GetPixels();
        Object.DestroyImmediate(copy);
        return px;
    }

    // ---------- Chapeau ----------

    static Mesh BuildHatMesh()
    {
        var verts = new List<Vector3>();
        var hatTris = new List<int>();
        var bandTris = new List<int>();

        // Bord : dessus, dessous et tranche (sommets séparés pour des arêtes nettes)
        AddBrim(verts, hatTris);

        // Cône : anneaux le long d'une colonne courbée vers l'arrière, pointe tombante
        int coneStart = verts.Count;
        for (int k = 0; k <= Rings; k++)
        {
            float s = k / (float)Rings;
            Vector3 center = Spine(s);
            Vector3 tangent = (Spine(Mathf.Min(1f, s + 0.01f)) - Spine(Mathf.Max(0f, s - 0.01f))).normalized;
            Quaternion frame = Quaternion.FromToRotation(Vector3.up, tangent);
            float radius = ConeRadius * Mathf.Pow(1f - s, 0.85f);
            if (s < 0.16f) radius *= 1f + 0.03f * Mathf.Sin(s / 0.16f * Mathf.PI);   // léger renflement au niveau du ruban
            for (int j = 0; j <= Segments; j++)
            {
                float a = j / (float)Segments * Mathf.PI * 2f;
                verts.Add(center + frame * new Vector3(Mathf.Cos(a) * radius, 0f, Mathf.Sin(a) * radius));
            }
        }
        for (int k = 0; k < Rings; k++)
        {
            float s = (k + 0.5f) / Rings;
            var tris = s < 0.15f ? bandTris : hatTris;   // ruban doré en bas du cône
            for (int j = 0; j < Segments; j++)
            {
                int a = coneStart + k * (Segments + 1) + j, b = a + 1, c = a + Segments + 1, d = c + 1;
                tris.AddRange(new[] { a, c, b, b, c, d });
            }
        }

        var mesh = new Mesh { name = "ApprenticeHat" };
        mesh.SetVertices(verts);
        mesh.subMeshCount = 2;
        mesh.SetTriangles(hatTris, 0);
        mesh.SetTriangles(bandTris, 1);
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();

        string path = Folder + "/ApprenticeHat.asset";
        var existing = AssetDatabase.LoadAssetAtPath<Mesh>(path);
        if (existing != null)
        {
            existing.Clear();
            EditorUtility.CopySerialized(mesh, existing);
            Object.DestroyImmediate(mesh);
            EditorUtility.SetDirty(existing);
            return existing;
        }
        AssetDatabase.CreateAsset(mesh, path);
        return mesh;
    }

    static Vector3 Spine(float s)
    {
        float back = ConeBend * Mathf.Pow(s, 2.2f);
        float droop = s > 0.75f ? Mathf.Pow((s - 0.75f) / 0.25f, 2f) * 0.06f : 0f;   // la pointe retombe
        return new Vector3(0f, ConeHeight * s - droop, -back);
    }

    static void AddBrim(List<Vector3> verts, List<int> tris)
    {
        int ring = Segments + 1;
        Vector3 P(float r, float a, float y) => new Vector3(Mathf.Cos(a) * r, y, Mathf.Sin(a) * r);
        float Droop(float r) => -BrimDroop * Mathf.Pow(Mathf.InverseLerp(BrimInner, BrimOuter, r), 2f);

        // 4 anneaux pour le dessus (intérieur -> extérieur), puis le dessous, puis la tranche
        float[] radii = { BrimInner, BrimInner + (BrimOuter - BrimInner) * 0.4f, BrimInner + (BrimOuter - BrimInner) * 0.75f, BrimOuter };
        int top = verts.Count;
        foreach (float r in radii)
            for (int j = 0; j <= Segments; j++) verts.Add(P(r, j / (float)Segments * Mathf.PI * 2f, Droop(r) + BrimThickness * 0.5f));
        int bottom = verts.Count;
        foreach (float r in radii)
            for (int j = 0; j <= Segments; j++) verts.Add(P(r, j / (float)Segments * Mathf.PI * 2f, Droop(r) - BrimThickness * 0.5f));
        int edge = verts.Count;
        for (int e = 0; e < 2; e++)
            for (int j = 0; j <= Segments; j++)
                verts.Add(P(BrimOuter, j / (float)Segments * Mathf.PI * 2f, Droop(BrimOuter) + (e == 0 ? 0.5f : -0.5f) * BrimThickness));

        for (int k = 0; k < radii.Length - 1; k++)
            for (int j = 0; j < Segments; j++)
            {
                int a = top + k * ring + j, b = a + 1, c = a + ring, d = c + 1;
                tris.AddRange(new[] { a, b, c, b, d, c });                       // dessus (vers le haut)
                a = bottom + k * ring + j; b = a + 1; c = a + ring; d = c + 1;
                tris.AddRange(new[] { a, c, b, b, c, d });                       // dessous (vers le bas)
            }
        for (int j = 0; j < Segments; j++)
        {
            int a = edge + j, b = a + 1, c = a + ring, d = c + 1;
            tris.AddRange(new[] { a, b, c, b, d, c });
        }
    }

    // ---------- Matériaux ----------

    static Material SaveMaterial(string name, Texture2D tex)
    {
        string path = Folder + "/" + name + ".mat";
        var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
        var source = AssetDatabase.LoadAssetAtPath<Material>(SourceMaterial);
        if (mat == null)
        {
            mat = new Material(source);
            AssetDatabase.CreateAsset(mat, path);
        }
        else
        {
            mat.CopyPropertiesFromMaterial(source);
        }
        mat.mainTexture = tex;
        EditorUtility.SetDirty(mat);
        return mat;
    }

    static Material SaveColorMaterial(string name, Color color, float metallic, float smoothness)
    {
        string path = Folder + "/" + name + ".mat";
        var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (mat == null)
        {
            mat = new Material(Shader.Find("Standard"));
            AssetDatabase.CreateAsset(mat, path);
        }
        mat.color = color;
        mat.SetFloat("_Metallic", metallic);
        mat.SetFloat("_Glossiness", smoothness);
        EditorUtility.SetDirty(mat);
        return mat;
    }

    static Color Hex(int rgb) => new Color(((rgb >> 16) & 0xff) / 255f, ((rgb >> 8) & 0xff) / 255f, (rgb & 0xff) / 255f, 1f);

    static void EnsureFolder(string folder)
    {
        if (AssetDatabase.IsValidFolder(folder)) return;
        string parent = Path.GetDirectoryName(folder).Replace('\\', '/');
        EnsureFolder(parent);
        AssetDatabase.CreateFolder(parent, Path.GetFileName(folder));
    }
}
