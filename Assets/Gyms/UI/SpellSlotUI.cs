using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Un emplacement de la barre de sorts : cadre bronze, icône, recharge (balayage radial),
// coût en mana (petits cristaux, allumés selon le mana disponible) et touche sur une plaquette.
// Créé par SpellBarUI.
public class SpellSlotUI : MonoBehaviour
{
    PlayerControler player;
    ISpell spell;
    SpellBarStyle style;

    RectTransform root;
    Image glow, trim, icon, cooldown, flash;
    Image[] pipFills = new Image[0];

    float ready;   // flash quand la recharge se termine (1 -> 0)
    float press;   // enfoncement quand la touche est pressée (1 -> 0)
    float lastCooldown;

    public void Initialize(ISpell spell, PlayerControler player, SpellBarStyle style)
    {
        this.spell = spell;
        this.player = player;
        this.style = style;
        root = (RectTransform)transform;
        Build(root.sizeDelta.x);
        lastCooldown = spell.CooldownProgress;
    }

    void Build(float s)
    {
        glow = UIShapes.NewImage("ReadyGlow", root, UIShapes.RoundedSolid(s + 28f, s + 28f, 20f, 12f), UIShapes.WithAlpha(style.readyGlow, 0f));
        UIShapes.Stretch(glow.rectTransform, -14f, -14f);

        trim = NewSliced("Trim", 10f, style.slotTrim, 0f);
        NewSliced("Body", 8.5f, style.slotBody, 2f);

        var well = UIShapes.NewImage("Well", root, UIShapes.RoundedSolid(s - 12f, s - 12f, 6f), style.slotWell);
        UIShapes.Stretch(well.rectTransform, 6f, 6f);

        icon = UIShapes.NewImage("Icon", root, spell.Icon, Color.white);
        icon.preserveAspect = true;
        UIShapes.Stretch(icon.rectTransform, 9f, 9f);

        // Reflet discret sur le haut de l'emplacement
        var gloss = UIShapes.NewImage("Gloss", root, UIShapes.RoundedSliced(5f), new Color(1f, 1f, 1f, 0.06f), Image.Type.Sliced);
        var g = gloss.rectTransform;
        g.anchorMin = new Vector2(0f, 0.55f);
        g.anchorMax = Vector2.one;
        g.offsetMin = new Vector2(7f, 0f);
        g.offsetMax = new Vector2(-7f, -7f);

        cooldown = UIShapes.NewImage("Cooldown", root, UIShapes.RoundedSolid(s - 14f, s - 14f, 5f), style.cooldownShade, Image.Type.Filled);
        cooldown.fillMethod = Image.FillMethod.Radial360;
        cooldown.fillOrigin = (int)Image.Origin360.Top;
        cooldown.fillClockwise = false;
        UIShapes.Stretch(cooldown.rectTransform, 7f, 7f);

        flash = NewSliced("Flash", 8.5f, new Color(1f, 1f, 1f, 0f), 2f);

        BuildManaCost();
        BuildKey();
    }

    Image NewSliced(string name, float radius, Color color, float inset)
    {
        var img = UIShapes.NewImage(name, root, UIShapes.RoundedSliced(radius), color, Image.Type.Sliced);
        UIShapes.Stretch(img.rectTransform, inset, inset);
        return img;
    }

    // Coût : un petit cristal par point de mana, à cheval sur le coin supérieur droit.
    void BuildManaCost()
    {
        int shown = Mathf.Clamp(spell.ManaCostValue, 0, 4);
        pipFills = new Image[shown];
        if (shown == 0) return;

        const float pw = 13f, ph = 18f, gap = 1f;
        var row = UIShapes.NewRect("ManaCost", root);
        UIShapes.Place(row, new Vector2(1f, 1f), new Vector2(1f, 0.5f), new Vector2(-5f, -1f),
            new Vector2(shown * pw + (shown - 1) * gap, ph));

        for (int i = 0; i < shown; i++)
        {
            var rim = UIShapes.NewImage("Pip " + (i + 1), row, UIShapes.Diamond, style.pipRim);
            UIShapes.Place(rim.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(i * (pw + gap), 0f), new Vector2(pw, ph));
            var fill = UIShapes.NewImage("Fill", rim.rectTransform, UIShapes.Diamond, style.manaPip);
            UIShapes.Stretch(fill.rectTransform, 2.5f, 2.5f);
            pipFills[i] = fill;
        }
    }

    // Touche : plaquette bronze centrée sur le bord inférieur.
    void BuildKey()
    {
        var plate = UIShapes.NewImage("KeyPlate", root, UIShapes.RoundedSliced(5f), style.slotTrim, Image.Type.Sliced);
        var inner = UIShapes.NewImage("Inner", plate.rectTransform, UIShapes.RoundedSliced(4f), style.keyPlate, Image.Type.Sliced);
        UIShapes.Stretch(inner.rectTransform, 1.5f, 1.5f);

        var text = UIShapes.NewRect("Key", plate.rectTransform).gameObject.AddComponent<TextMeshProUGUI>();
        if (style.keyFont != null) text.font = style.keyFont;
        text.text = KeyLabel(spell.Key);
        text.fontSize = 13f;
        text.fontStyle = FontStyles.Bold;
        text.characterSpacing = 4f;
        text.alignment = TextAlignmentOptions.Center;
        text.textWrappingMode = TextWrappingModes.NoWrap;
        text.color = style.keyText;
        text.raycastTarget = false;
        UIShapes.Stretch(text.rectTransform, 0f, 0f);

        float w = Mathf.Max(24f, text.GetPreferredValues(text.text).x + 14f);
        UIShapes.Place(plate.rectTransform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0.5f), new Vector2(0f, 1f), new Vector2(w, 20f));
    }

    static string KeyLabel(KeyCode k)
    {
        switch (k)
        {
            case KeyCode.LeftShift: case KeyCode.RightShift: return "SHIFT";
            case KeyCode.LeftControl: case KeyCode.RightControl: return "CTRL";
            case KeyCode.LeftAlt: case KeyCode.RightAlt: return "ALT";
            case KeyCode.Space: return "SPACE";
            case KeyCode.Return: return "ENTER";
            case KeyCode.Tab: return "TAB";
            case KeyCode.Mouse0: return "LMB";
            case KeyCode.Mouse1: return "RMB";
            case KeyCode.Mouse2: return "MMB";
        }
        if (k >= KeyCode.Alpha0 && k <= KeyCode.Alpha9) return ((int)(k - KeyCode.Alpha0)).ToString();
        return k.ToString().ToUpperInvariant();
    }

    void Update()
    {
        if (spell == null || player == null) return;

        float dt = Time.unscaledDeltaTime;
        float cd = spell.CooldownProgress;
        if (lastCooldown > 0f && cd <= 0f) ready = 1f;   // recharge terminée
        lastCooldown = cd;
        if (Input.GetKeyDown(spell.Key)) press = 1f;
        ready = Mathf.Max(0f, ready - dt / 0.6f);
        press = Mathf.Max(0f, press - dt / 0.18f);

        bool isSealed = player.isMagicSuppressed;
        int mana = player.Current_Mana;
        bool affordable = mana >= spell.ManaCostValue;

        cooldown.fillAmount = cd;
        cooldown.enabled = cd > 0f;

        icon.color = isSealed ? style.iconSealed : (affordable ? Color.white : style.iconNoMana);

        Color baseTrim = isSealed ? Desaturate(style.slotTrim) : style.slotTrim;
        trim.color = Color.Lerp(baseTrim, style.slotTrimReady, ready);
        glow.color = UIShapes.WithAlpha(style.readyGlow, ready * 0.55f);
        flash.color = new Color(1f, 1f, 1f, Mathf.Max(ready * 0.25f, press * 0.18f));

        // Cristaux de coût : allumés de gauche à droite selon le mana disponible.
        for (int i = 0; i < pipFills.Length; i++)
            pipFills[i].color = (!isSealed && i < mana) ? style.manaPip : style.manaPipMissing;

        float scale = 1f - 0.07f * press + 0.04f * ready;
        root.localScale = new Vector3(scale, scale, 1f);
    }

    static Color Desaturate(Color c)
    {
        float l = c.r * 0.3f + c.g * 0.59f + c.b * 0.11f;
        Color g = Color.Lerp(c, new Color(l, l, l, c.a), 0.85f) * 0.75f;
        g.a = c.a;
        return g;
    }
}
