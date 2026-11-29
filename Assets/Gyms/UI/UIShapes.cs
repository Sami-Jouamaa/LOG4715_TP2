using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

// Formes d'interface générées par code (losanges, rectangles arrondis, halos) + petits utilitaires de construction.
// Partagé par la barre de mana et la barre de sorts : aucune image à importer.
// Les textures sont générées en haute résolution avec mipmaps pour rester nettes à toutes les tailles d'écran.
public static class UIShapes
{
    const float Scale = 2f;                     // texels par unité d'interface
    const float SlicedPixelsPerUnit = 100f * Scale; // le Canvas utilise 100 unités de référence par pixel

    static Sprite diamond, diamondFacet, diamondGlow;
    static readonly Dictionary<string, Sprite> cache = new Dictionary<string, Sprite>();

    // ---------- Losanges (cristaux de mana) ----------

    public static Sprite Diamond => diamond != null ? diamond : (diamond = Make(256, 362, DiamondAlpha, Vector4.zero, 100f));
    public static Sprite DiamondFacet => diamondFacet != null ? diamondFacet : (diamondFacet = Make(256, 362, FacetAlpha, Vector4.zero, 100f));
    public static Sprite DiamondGlow => diamondGlow != null ? diamondGlow : (diamondGlow = Make(128, 128, GlowAlpha, Vector4.zero, 100f));

    // ---------- Rectangles arrondis ----------

    // Découpé en 9 (Image.Type.Sliced) : s'étire à n'importe quelle taille en gardant des coins nets.
    public static Sprite RoundedSliced(float radius)
    {
        string key = "sliced" + radius;
        if (cache.TryGetValue(key, out var s) && s != null) return s;
        int r = Mathf.Max(1, Mathf.CeilToInt(radius * Scale));
        int size = 2 * (r + 2);
        float half = size * 0.5f;
        s = Make(size, size, (x, y, w, h) => Edge(RoundedDist(x, y, half, half, half, half, r)),
            new Vector4(r + 1, r + 1, r + 1, r + 1), SlicedPixelsPerUnit);
        cache[key] = s;
        return s;
    }

    // Contour seulement (anneau) découpé en 9 : liseré par-dessus un fond translucide.
    public static Sprite RoundedRingSliced(float radius, float thickness)
    {
        string key = "ring" + radius + "t" + thickness;
        if (cache.TryGetValue(key, out var s) && s != null) return s;
        int r = Mathf.Max(1, Mathf.CeilToInt(radius * Scale));
        float t = thickness * Scale;
        int size = 2 * (r + 2);
        float half = size * 0.5f;
        s = Make(size, size, (x, y, w, h) =>
        {
            float d = RoundedDist(x, y, half, half, half, half, r);
            return Edge(d) * Mathf.Clamp01(0.5f + (d + t) / 1.5f);
        }, new Vector4(r + 1, r + 1, r + 1, r + 1), SlicedPixelsPerUnit);
        cache[key] = s;
        return s;
    }

    // Plein, à la taille exacte (pour Image.Type.Filled, qui ne se découpe pas en 9).
    // feather > 0 donne un bord flou (halo).
    public static Sprite RoundedSolid(float width, float height, float radius, float feather = 0f)
    {
        string key = $"solid{width}x{height}r{radius}f{feather}";
        if (cache.TryGetValue(key, out var s) && s != null) return s;
        int w = Mathf.CeilToInt(width * Scale), h = Mathf.CeilToInt(height * Scale);
        float r = radius * Scale, f = feather * Scale;
        s = Make(w, h, (x, y, tw, th) =>
        {
            float hx = tw * 0.5f - f, hy = th * 0.5f - f;
            float d = RoundedDist(x, y, tw * 0.5f, th * 0.5f, hx, hy, Mathf.Min(r, Mathf.Min(hx, hy)));
            if (f <= 0f) return Edge(d);
            float a = 1f - Mathf.Clamp01(d / f);
            return a * a;
        }, Vector4.zero, SlicedPixelsPerUnit);
        cache[key] = s;
        return s;
    }

    // ---------- Construction d'objets d'interface ----------

    public static RectTransform NewRect(string name, Transform parent)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.layer = parent.gameObject.layer;
        var rt = (RectTransform)go.transform;
        rt.SetParent(parent, false);
        return rt;
    }

    public static Image NewImage(string name, Transform parent, Sprite sprite, Color color, Image.Type type = Image.Type.Simple)
    {
        var img = NewRect(name, parent).gameObject.AddComponent<Image>();
        img.sprite = sprite;
        img.color = color;
        img.type = type;
        img.raycastTarget = false;
        return img;
    }

    // Étire le rectangle sur son parent, avec une marge intérieure (négative = déborde).
    public static void Stretch(RectTransform rt, float insetX, float insetY)
    {
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = new Vector2(insetX, insetY);
        rt.offsetMax = new Vector2(-insetX, -insetY);
    }

    public static void Place(RectTransform rt, Vector2 anchor, Vector2 pivot, Vector2 position, Vector2 size)
    {
        rt.anchorMin = rt.anchorMax = anchor;
        rt.pivot = pivot;
        rt.anchoredPosition = position;
        rt.sizeDelta = size;
    }

    public static Color WithAlpha(Color c, float a) => new Color(c.r, c.g, c.b, a);

    // ---------- Génération ----------

    static Sprite Make(int w, int h, Func<float, float, float, float, float> alpha, Vector4 border, float ppu)
    {
        var tex = new Texture2D(w, h, TextureFormat.RGBA32, true)
        {
            wrapMode = TextureWrapMode.Clamp,
            filterMode = FilterMode.Trilinear,
            mipMapBias = -0.3f,
            name = "UIShapeTex"
        };
        var px = new Color32[w * h];
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
                px[y * w + x] = new Color32(255, 255, 255, (byte)(Mathf.Clamp01(alpha(x + 0.5f, y + 0.5f, w, h)) * 255f));
        tex.SetPixels32(px);
        tex.Apply(true, true);   // génère les mipmaps
        return Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), ppu, 0, SpriteMeshType.FullRect, border);
    }

    // Bord anticrénelé sur ~1,5 texel à partir d'une distance signée (négative = intérieur).
    static float Edge(float dist) => Mathf.Clamp01(0.5f - dist / 1.5f);

    // Distance signée à un rectangle arrondi centré en (cx, cy), demi-tailles (hx, hy), rayon r.
    static float RoundedDist(float x, float y, float cx, float cy, float hx, float hy, float r)
    {
        float qx = Mathf.Abs(x - cx) - (hx - r);
        float qy = Mathf.Abs(y - cy) - (hy - r);
        float ox = Mathf.Max(qx, 0f), oy = Mathf.Max(qy, 0f);
        return Mathf.Sqrt(ox * ox + oy * oy) + Mathf.Min(Mathf.Max(qx, qy), 0f) - r;
    }

    static float DiamondAlpha(float x, float y, float w, float h)
    {
        float hw = w * 0.5f, hh = h * 0.5f;
        float d = Mathf.Abs(x - hw) / hw + Mathf.Abs(y - hh) / hh;
        float edge = (1f - d) * (hw * hh) / Mathf.Sqrt(hw * hw + hh * hh);
        return edge / 1.5f + 0.5f;
    }

    // Reflet : quart supérieur gauche du losange.
    static float FacetAlpha(float x, float y, float w, float h)
    {
        float a = Mathf.Clamp01(DiamondAlpha(x, y, w, h));
        float left = Mathf.Clamp01(w * 0.5f - x + 0.5f);
        float top = Mathf.Clamp01(y - h * 0.5f + 0.5f);
        return a * left * top;
    }

    static float GlowAlpha(float x, float y, float w, float h)
    {
        float hw = w * 0.5f, hh = h * 0.5f;
        float d = Mathf.Abs(x - hw) / hw + Mathf.Abs(y - hh) / hh;
        float a = Mathf.Clamp01(1f - d);
        return a * a;
    }
}
