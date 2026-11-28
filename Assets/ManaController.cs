using UnityEngine;
using UnityEngine.UI;

// Barre de mana "chaîne de cristaux".
// Un cristal par point de mana (jusqu'à 6). Les cristaux au-delà du maximum sont verrouillés (sombres).
// Le cristal en recharge se remplit en continu de bas en haut; les cristaux pleins sont ceux qu'on peut dépenser.
// Les formes (losanges) viennent de UIShapes : aucune image à importer.
public class ManaController : MonoBehaviour
{
    [SerializeField] private PlayerControler player;
    [SerializeField] private Transform chunkContainer;

    [Header("Disposition")]
    [SerializeField] private int maxSlots = 6;
    [SerializeField] private Vector2 crystalSize = new Vector2(42f, 59f);
    [SerializeField] private float spacing = 14f;
    [SerializeField] private float rimThickness = 3.5f;
    [SerializeField] private float linkThickness = 3f;

    [Header("Couleurs")]
    [SerializeField] private Color rimLocked = new Color32(0x36, 0x3b, 0x47, 0xff);
    [SerializeField] private Color coreLocked = new Color32(0x14, 0x16, 0x1c, 0xff);
    [SerializeField] private Color rimEmpty = new Color32(0x3f, 0x78, 0xa6, 0xff);
    [SerializeField] private Color rimFull = new Color32(0x9f, 0xdc, 0xff, 0xff);
    [SerializeField] private Color coreEmpty = new Color32(0x0e, 0x18, 0x24, 0xff);
    [SerializeField] private Color fillCharging = new Color32(0x2a, 0x6f, 0xa3, 0xff);
    [SerializeField] private Color fillFull = new Color32(0x4f, 0xb8, 0xff, 0xff);
    [SerializeField] private Color surfaceColor = new Color32(0xd6, 0xf2, 0xff, 0xff);
    [SerializeField] private Color flashColor = new Color32(0xe6, 0xf6, 0xff, 0xff);
    [SerializeField] private Color glowColor = new Color32(0x6f, 0xd0, 0xff, 0xff);
    [SerializeField] private Color failColor = new Color32(0xff, 0x6e, 0x6e, 0xff);
    [SerializeField] private Color linkUnlocked = new Color32(0x2b, 0x4a, 0x66, 0xff);
    [SerializeField] private Color linkLocked = new Color32(0x22, 0x25, 0x2d, 0xff);

    [Header("Animations (secondes)")]
    [SerializeField] private float spendFlashDuration = 0.5f;
    [SerializeField] private float popDuration = 0.35f;
    [SerializeField] private float unlockDuration = 0.7f;
    [SerializeField] private float failDuration = 0.38f;
    [SerializeField] private float shakeAmplitude = 5f;

    class Crystal
    {
        public RectTransform root;
        public Image glow, rim, core, surface, fill, facet, flash;
        public float ghost, pop, unlock;
    }

    Crystal[] crystals;
    RectTransform content;
    Image linkLockedImg, linkUnlockedImg;
    int lastMana = -1, lastMax = -1;
    float fail, failTime;
    PlayerControler subscribed;

    void Awake()
    {
        if (player == null) player = FindFirstObjectByType<PlayerControler>();
        if (chunkContainer == null) chunkContainer = transform;

        // L'ancienne barre utilisait un HorizontalLayoutGroup : on place les cristaux nous-mêmes.
        var layout = chunkContainer.GetComponent<HorizontalOrVerticalLayoutGroup>();
        if (layout != null) layout.enabled = false;

        Build();
    }

    void OnEnable() => Subscribe();
    void OnDisable() => Unsubscribe();

    void Subscribe()
    {
        if (player == null || subscribed == player) return;
        Unsubscribe();
        player.ManaSpendFailed += OnSpendFailed;
        subscribed = player;
    }

    void Unsubscribe()
    {
        if (subscribed == null) return;
        subscribed.ManaSpendFailed -= OnSpendFailed;
        subscribed = null;
    }

    void OnSpendFailed()
    {
        fail = 1f;
        failTime = 0f;
    }

    void Build()
    {
        content = UIShapes.NewRect("Crystals", chunkContainer);
        content.anchorMin = content.anchorMax = new Vector2(0f, 1f);
        content.pivot = new Vector2(0f, 1f);
        content.anchoredPosition = Vector2.zero;
        float pitch = crystalSize.x + spacing;
        content.sizeDelta = new Vector2(maxSlots * pitch - spacing, crystalSize.y);

        // Chaîne derrière les cristaux
        linkLockedImg = UIShapes.NewImage("LinkLocked", content, null, linkLocked);
        linkUnlockedImg = UIShapes.NewImage("LinkUnlocked", content, null, linkUnlocked);
        foreach (var link in new[] { linkLockedImg, linkUnlockedImg })
        {
            var r = link.rectTransform;
            r.anchorMin = r.anchorMax = new Vector2(0f, 1f);
            r.pivot = new Vector2(0f, 0.5f);
            r.anchoredPosition = new Vector2(crystalSize.x * 0.5f, -crystalSize.y * 0.5f);
        }
        SetLinkWidth(linkLockedImg, (maxSlots - 1) * pitch);

        crystals = new Crystal[maxSlots];
        for (int i = 0; i < maxSlots; i++)
        {
            var c = new Crystal();
            c.root = UIShapes.NewRect("Crystal " + (i + 1), content);
            c.root.anchorMin = c.root.anchorMax = new Vector2(0f, 1f);
            c.root.pivot = new Vector2(0.5f, 0.5f);
            c.root.sizeDelta = crystalSize;
            c.root.anchoredPosition = new Vector2(i * pitch + crystalSize.x * 0.5f, -crystalSize.y * 0.5f);

            c.glow = UIShapes.NewImage("Glow", c.root, UIShapes.DiamondGlow, Color.clear);
            UIShapes.Stretch(c.glow.rectTransform, -crystalSize.x * 0.45f, -crystalSize.y * 0.45f);

            c.rim = UIShapes.NewImage("Rim", c.root, UIShapes.Diamond, rimLocked);
            UIShapes.Stretch(c.rim.rectTransform, 0f, 0f);

            c.core = UIShapes.NewImage("Core", c.root, UIShapes.Diamond, coreLocked);
            UIShapes.Stretch(c.core.rectTransform, rimThickness, rimThickness);

            // Surface claire du liquide : remplie un peu plus haut que le liquide lui-même.
            c.surface = NewFilled("Surface", c.root, surfaceColor);
            c.fill = NewFilled("Fill", c.root, fillFull);

            c.facet = UIShapes.NewImage("Facet", c.root, UIShapes.DiamondFacet, new Color(1f, 1f, 1f, 0f));
            UIShapes.Stretch(c.facet.rectTransform, rimThickness, rimThickness);

            c.flash = UIShapes.NewImage("Flash", c.root, UIShapes.Diamond, new Color(1f, 1f, 1f, 0f));
            UIShapes.Stretch(c.flash.rectTransform, rimThickness, rimThickness);

            crystals[i] = c;
        }
    }

    Image NewFilled(string name, Transform parent, Color color)
    {
        var img = UIShapes.NewImage(name, parent, UIShapes.Diamond, color);
        img.type = Image.Type.Filled;
        img.fillMethod = Image.FillMethod.Vertical;
        img.fillOrigin = (int)Image.OriginVertical.Bottom;
        img.fillAmount = 0f;
        UIShapes.Stretch(img.rectTransform, rimThickness, rimThickness);
        return img;
    }

    void Update()
    {
        if (player == null)
        {
            player = FindFirstObjectByType<PlayerControler>();
            if (player == null) return;
        }
        Subscribe();

        float dt = Time.unscaledDeltaTime;
        int max = Mathf.Clamp(player.Max_Mana, 0, maxSlots);
        int cur = Mathf.Clamp(player.Current_Mana, 0, max);

        // Détection des changements pour les animations
        if (lastMax >= 0)
        {
            for (int i = lastMax; i < max; i++) crystals[i].unlock = 1f;
            if (cur < lastMana)
                for (int i = cur; i < Mathf.Min(lastMana, maxSlots); i++) crystals[i].ghost = 1f;
            else if (cur > lastMana)
                for (int i = Mathf.Max(0, lastMana); i < cur; i++) crystals[i].pop = 1f;
        }
        lastMax = max;
        lastMana = cur;

        bool isSealed = player.isMagicSuppressed;
        float progress = player.ManaRegenProgress;

        if (fail > 0f)
        {
            failTime += dt;
            fail = Mathf.Max(0f, 1f - failTime / failDuration);
        }
        float shake = fail > 0f ? Mathf.Sin(failTime * 1000f / 18f) * shakeAmplitude * fail : 0f;
        content.anchoredPosition = new Vector2(shake, 0f);

        float pitch = crystalSize.x + spacing;
        SetLinkWidth(linkUnlockedImg, Mathf.Max(0, max - 1) * pitch);
        linkLockedImg.color = Seal(linkLocked, isSealed);
        linkUnlockedImg.color = Seal(linkUnlocked, isSealed);

        for (int i = 0; i < maxSlots; i++)
        {
            var c = crystals[i];
            c.ghost = Decay(c.ghost, spendFlashDuration, dt);
            c.pop = Decay(c.pop, popDuration, dt);
            c.unlock = Decay(c.unlock, unlockDuration, dt);

            bool unlocked = i < max;
            float amount = 0f;
            if (unlocked)
            {
                if (i < cur) amount = 1f;
                else if (i == cur) amount = progress;
            }
            bool full = amount >= 0.999f;
            bool charging = amount > 0.001f && !full;

            Color rim = !unlocked ? rimLocked : (full ? rimFull : rimEmpty);
            if (unlocked && fail > 0f) rim = Color.Lerp(rim, failColor, Mathf.Max(0.5f, fail));
            c.rim.color = Seal(rim, isSealed);
            c.core.color = Seal(unlocked ? coreEmpty : coreLocked, isSealed);

            // Liquide : une fine bande claire marque la surface pendant la recharge.
            c.fill.color = Seal(full ? fillFull : fillCharging, isSealed);
            c.fill.fillAmount = charging ? Mathf.Max(0f, amount - 0.06f) : amount;
            c.surface.color = Seal(surfaceColor, isSealed);
            c.surface.fillAmount = charging ? amount : 0f;

            c.facet.color = new Color(1f, 1f, 1f, full ? 0.38f : 0f);

            float flashA = Mathf.Max(c.ghost * 0.9f, c.unlock * 0.8f, c.pop * 0.5f);
            c.flash.color = UIShapes.WithAlpha(flashColor, flashA);

            float glowA = isSealed ? 0f : Mathf.Max(c.pop, full ? 0.18f : 0f);
            c.glow.color = UIShapes.WithAlpha(glowColor, glowA);

            float scale = 1f + 0.18f * c.pop + 0.12f * c.unlock;
            c.root.localScale = new Vector3(scale, scale, 1f);
        }
    }

    static float Decay(float v, float duration, float dt) =>
        v <= 0f ? 0f : Mathf.Max(0f, v - dt / Mathf.Max(0.01f, duration));

    // Zone anti-magie : la barre devient grise et plus sombre.
    static Color Seal(Color c, bool isSealed)
    {
        if (!isSealed) return c;
        float l = c.r * 0.3f + c.g * 0.59f + c.b * 0.11f;
        Color g = Color.Lerp(c, new Color(l, l, l, c.a), 0.9f) * 0.7f;
        g.a = c.a;
        return g;
    }

    void SetLinkWidth(Image link, float width)
    {
        link.rectTransform.sizeDelta = new Vector2(width, linkThickness);
        link.enabled = width > 0.5f;
    }
}

