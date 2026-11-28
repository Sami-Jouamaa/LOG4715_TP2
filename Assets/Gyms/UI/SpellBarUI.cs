using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Apparence de la barre de sorts (modifiable dans l'Inspecteur, sur l'objet SpellBar).
[System.Serializable]
public class SpellBarStyle
{
    [Header("Disposition")]
    public float slotSize = 76f;
    public float slotSpacing = 12f;
    public float trayPadding = 14f;

    [Header("Plateau")]
    public Color trayColor = new Color32(0x0c, 0x0f, 0x15, 0xd9);
    public Color trayTrim = new Color32(0x6b, 0x57, 0x36, 0xff);

    [Header("Emplacements")]
    public Color slotTrim = new Color32(0xb8, 0x92, 0x4f, 0xff);
    public Color slotTrimReady = new Color32(0xf3, 0xd9, 0x9a, 0xff);
    public Color slotBody = new Color32(0x1a, 0x1e, 0x27, 0xff);
    public Color slotWell = new Color32(0x0a, 0x0c, 0x11, 0xff);
    public Color cooldownShade = new Color(0f, 0f, 0f, 0.62f);
    public Color readyGlow = new Color32(0xf3, 0xd9, 0x9a, 0xff);
    public Color iconNoMana = new Color(0.42f, 0.46f, 0.55f, 1f);
    public Color iconSealed = new Color(0.40f, 0.36f, 0.48f, 1f);

    [Header("Coût en mana (cristaux)")]
    public Color manaPip = new Color32(0x4f, 0xb8, 0xff, 0xff);
    public Color manaPipMissing = new Color32(0x26, 0x34, 0x45, 0xff);
    public Color pipRim = new Color32(0x0a, 0x0c, 0x11, 0xff);

    [Header("Touche")]
    public Color keyText = new Color32(0xf1, 0xe6, 0xc8, 0xff);
    public Color keyPlate = new Color32(0x10, 0x13, 0x1a, 0xff);
    [Tooltip("Optionnel : police TextMeshPro des touches (sinon la police par défaut).")]
    public TMP_FontAsset keyFont;
}

// Barre de sorts : un emplacement par sort (ISpell) présent sur le joueur, généré au démarrage.
public class SpellBarUI : MonoBehaviour
{
    [SerializeField] PlayerControler player;
    [Tooltip("Décalage vertical de la barre par rapport à cet objet.")]
    [SerializeField] float verticalOffset = 14f;
    [SerializeField] SpellBarStyle style = new SpellBarStyle();

    void Start()
    {
        if (player == null) player = FindFirstObjectByType<PlayerControler>();

        // L'ancienne barre plaçait des emplacements à la main : on les remplace par ceux générés.
        var layout = GetComponent<HorizontalOrVerticalLayoutGroup>();
        if (layout != null) layout.enabled = false;
        for (int i = transform.childCount - 1; i >= 0; i--)
            Destroy(transform.GetChild(i).gameObject);

        if (player == null) return;
        ISpell[] spells = player.GetComponents<MonoBehaviour>().OfType<ISpell>().ToArray();
        if (spells.Length > 0) Build(spells);
    }

    void Build(ISpell[] spells)
    {
        int n = spells.Length;
        float s = style.slotSize, gap = style.slotSpacing, pad = style.trayPadding;
        float width = n * s + (n - 1) * gap;

        var bar = UIShapes.NewRect("Bar", transform);
        UIShapes.Place(bar, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
            new Vector2(0f, verticalOffset), new Vector2(width + pad * 2f, s + pad * 2f));

        // Plateau : fond translucide + liseré bronze
        var tray = UIShapes.NewImage("Tray", bar, UIShapes.RoundedSliced(14f), style.trayColor, Image.Type.Sliced);
        UIShapes.Stretch(tray.rectTransform, 0f, 0f);
        var trayTrim = UIShapes.NewImage("TrayTrim", bar, UIShapes.RoundedRingSliced(14f, 1.5f), style.trayTrim, Image.Type.Sliced);
        UIShapes.Stretch(trayTrim.rectTransform, 0f, 0f);

        // Ornements : un losange à chaque extrémité du plateau
        for (int side = 0; side < 2; side++)
        {
            var orn = UIShapes.NewImage("Ornament", bar, UIShapes.Diamond, style.slotTrim);
            UIShapes.Place(orn.rectTransform, new Vector2(side, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(14f, 22f));
            var core = UIShapes.NewImage("Core", orn.rectTransform, UIShapes.Diamond, UIShapes.WithAlpha(style.trayColor, 1f));
            UIShapes.Stretch(core.rectTransform, 3.5f, 3.5f);
        }

        for (int i = 0; i < n; i++)
        {
            var rt = UIShapes.NewRect("Slot " + (i + 1), bar);
            UIShapes.Place(rt, new Vector2(0f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(pad + s * 0.5f + i * (s + gap), 0f), new Vector2(s, s));
            rt.gameObject.AddComponent<SpellSlotUI>().Initialize(spells[i], player, style);
        }
    }
}
