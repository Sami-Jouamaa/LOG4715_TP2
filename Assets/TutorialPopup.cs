using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// "Arcane Journal" onboarding popup: navy panel, double gold border with corner diamonds,
/// kicker + Cinzel title, divider, EB Garamond message, Alegreya hint box.
/// The whole UI is built at runtime (no prefab). Put this component on an empty GameObject
/// named "TutorialPopup" and assign the three TMP font assets. Empty font slots fall back to
/// the TMP default font. Use TutorialPopup.Show(...) / Hide() from anywhere.
/// </summary>
public class TutorialPopup : MonoBehaviour
{
    public enum PanelAnchor { TopLeft, TopCenter, TopRight, BottomLeft, BottomCenter, BottomRight }

    [Header("Fonts (TMP Font Assets)")]
    [SerializeField] private TMP_FontAsset titleFont;   // Cinzel
    [SerializeField] private TMP_FontAsset bodyFont;    // EB Garamond
    [SerializeField] private TMP_FontAsset hintFont;    // Alegreya

    [Header("Palette")]
    [SerializeField] private Color navy = new Color32(0x10, 0x1A, 0x35, 224);   // ~88 % opacity
    [SerializeField] private Color gold = new Color32(0xD6, 0xAC, 0x68, 255);
    [SerializeField] private Color ivory = new Color32(0xF0, 0xE3, 0xC8, 255);
    [SerializeField] private Color arcaneBlue = new Color32(0x66, 0x8D, 0xCB, 255);
    [SerializeField] private Color hintBlue = new Color32(0x9D, 0xB8, 0xE8, 255);

    [Header("Text")]
    [SerializeField] private string kickerText = "FIELD NOTES — DAVID'S JOURNEY";
    [SerializeField] private float kickerSize = 20f;
    [SerializeField] private float titleSize = 36f;
    [SerializeField] private float messageSize = 27f;
    [SerializeField] private float hintSize = 23f;

    [Header("Layout (reference 1920 x 1080)")]
    [SerializeField] private PanelAnchor anchor = PanelAnchor.TopCenter;
    [SerializeField] private Vector2 margin = new Vector2(40f, 40f);
    [SerializeField] private float panelWidth = 780f;
    [SerializeField] private float padding = 30f;

    [Header("Behaviour")]
    [SerializeField] private float fadeIn = 0.3f;
    [SerializeField] private float fadeOut = 0.2f;
    [SerializeField] private float slideDistance = 24f;
    [Tooltip("0 = stays until the player leaves the grimoire zone.")]
    [SerializeField] private float autoHideSeconds = 0f;

    private static TutorialPopup instance;

    private RectTransform panel;
    private CanvasGroup group;
    private TextMeshProUGUI kicker, title, message, hintText;
    private GameObject hintPanel;
    private Vector2 basePos, slideDir;
    private bool visible;
    private Coroutine fadeCo, autoCo;

    // ---------- public API ----------

    public static TutorialPopup Instance
    {
        get
        {
            if (!instance)
            {
                instance = FindFirstObjectByType<TutorialPopup>();
                if (!instance)
                {
                    Debug.LogWarning("No TutorialPopup in the scene: creating one with default fonts.");
                    instance = new GameObject("TutorialPopup").AddComponent<TutorialPopup>();
                }
            }
            return instance;
        }
    }

    public static void Show(string title, string message, string hint = null)
        => Instance.ShowInternal(title, message, hint);

    public static void Hide()
    {
        if (instance) instance.HideInternal();
    }

    // ---------- lifecycle ----------

    private void Awake()
    {
        if (instance && instance != this) { Destroy(gameObject); return; }
        instance = this;
        BuildUI();
        panel.gameObject.SetActive(false);
    }

    private void OnDestroy()
    {
        if (instance == this) instance = null;
    }

    // ---------- show / hide ----------

    private void ShowInternal(string t, string m, string h)
    {
        bool hasTitle = !string.IsNullOrWhiteSpace(t);
        bool hasHint = !string.IsNullOrWhiteSpace(h);

        title.text = t;
        title.gameObject.SetActive(hasTitle);
        message.text = m;
        hintPanel.SetActive(hasHint);
        if (hasHint) hintText.text = h;

        panel.gameObject.SetActive(true);
        LayoutRebuilder.ForceRebuildLayoutImmediate(panel);

        visible = true;
        if (fadeCo != null) StopCoroutine(fadeCo);
        fadeCo = StartCoroutine(Fade(true));

        if (autoCo != null) StopCoroutine(autoCo);
        if (autoHideSeconds > 0f) autoCo = StartCoroutine(AutoHide());
    }

    private void HideInternal()
    {
        if (!visible) return;
        visible = false;
        if (autoCo != null) StopCoroutine(autoCo);
        if (fadeCo != null) StopCoroutine(fadeCo);
        fadeCo = StartCoroutine(Fade(false));
    }

    private IEnumerator AutoHide()
    {
        yield return new WaitForSecondsRealtime(autoHideSeconds);
        HideInternal();
    }

    private IEnumerator Fade(bool show)
    {
        float dur = Mathf.Max(0.01f, show ? fadeIn : fadeOut);
        float start = group.alpha;
        float target = show ? 1f : 0f;
        for (float t = 0f; t < dur; t += Time.unscaledDeltaTime)
        {
            group.alpha = Mathf.Lerp(start, target, t / dur);
            panel.anchoredPosition = basePos + slideDir * slideDistance * (1f - group.alpha);
            yield return null;
        }
        group.alpha = target;
        panel.anchoredPosition = basePos + slideDir * slideDistance * (1f - target);
        if (!show) panel.gameObject.SetActive(false);
    }

    // ---------- UI construction ----------

    private void BuildUI()
    {
        var canvas = GetComponent<Canvas>();
        if (!canvas) canvas = gameObject.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 500;   // below the win screen (999)

        var scaler = GetComponent<CanvasScaler>();
        if (!scaler) scaler = gameObject.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;

        // Panel (auto height)
        panel = NewRect("Panel", transform);
        ApplyAnchor(panel);
        panel.sizeDelta = new Vector2(panelWidth, 0f);
        group = panel.gameObject.AddComponent<CanvasGroup>();
        group.interactable = false;
        group.blocksRaycasts = false;

        var vlg = panel.gameObject.AddComponent<VerticalLayoutGroup>();
        vlg.padding = new RectOffset((int)padding, (int)padding, (int)padding - 4, (int)padding - 4);
        vlg.spacing = 12f;
        vlg.childAlignment = TextAnchor.UpperLeft;
        vlg.childControlWidth = true;
        vlg.childControlHeight = true;
        vlg.childForceExpandWidth = true;
        vlg.childForceExpandHeight = false;
        var fitter = panel.gameObject.AddComponent<ContentSizeFitter>();
        fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
        fitter.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;

        // Decor (ignored by the layout, drawn behind the text)
        var bg = NewDecor("Background", panel);
        bg.gameObject.AddComponent<Image>().color = navy;
        bg.GetComponent<Image>().raycastTarget = false;

        var frame = NewDecor("OrnamentalFrame", panel);
        Border(frame, 2f, 0f, gold);
        Border(frame, 1f, 8f, new Color(gold.r, gold.g, gold.b, 0.55f));
        Corner(frame, new Vector2(0f, 0f));
        Corner(frame, new Vector2(0f, 1f));
        Corner(frame, new Vector2(1f, 0f));
        Corner(frame, new Vector2(1f, 1f));

        // Header
        kicker = NewText("Kicker", panel, titleFont, kickerSize, arcaneBlue, FontStyles.Normal, TextAlignmentOptions.TopLeft, 0.12f);
        kicker.text = kickerText;
        kicker.characterSpacing = 6f;

        title = NewText("Title", panel, titleFont, titleSize, gold, FontStyles.Normal, TextAlignmentOptions.TopLeft, 0.2f);
        title.characterSpacing = 2f;

        // Divider with a centre diamond
        var divider = NewRect("Divider", panel);
        var dImg = divider.gameObject.AddComponent<Image>();
        dImg.color = new Color(gold.r, gold.g, gold.b, 0.7f);
        dImg.raycastTarget = false;
        var dLe = divider.gameObject.AddComponent<LayoutElement>();
        dLe.minHeight = 2f;
        dLe.preferredHeight = 2f;
        var dia = NewRect("Diamond", divider);
        dia.anchorMin = dia.anchorMax = new Vector2(0.5f, 0.5f);
        dia.sizeDelta = new Vector2(12f, 12f);
        dia.localRotation = Quaternion.Euler(0f, 0f, 45f);
        var diaImg = dia.gameObject.AddComponent<Image>();
        diaImg.color = gold;
        diaImg.raycastTarget = false;

        // Message
        message = NewText("Message", panel, bodyFont, messageSize, ivory, FontStyles.Normal, TextAlignmentOptions.TopLeft, 0.15f);
        message.lineSpacing = 6f;

        // Hint panel
        var hp = NewRect("HintPanel", panel);
        hintPanel = hp.gameObject;
        var hpImg = hp.gameObject.AddComponent<Image>();
        hpImg.color = new Color(arcaneBlue.r, arcaneBlue.g, arcaneBlue.b, 0.14f);
        hpImg.raycastTarget = false;
        var hlg = hp.gameObject.AddComponent<HorizontalLayoutGroup>();
        hlg.padding = new RectOffset(14, 16, 10, 10);
        hlg.spacing = 14f;
        hlg.childControlWidth = true;
        hlg.childControlHeight = true;
        hlg.childForceExpandWidth = false;
        hlg.childForceExpandHeight = true;

        var bar = NewRect("HintIcon", hp);
        var barImg = bar.gameObject.AddComponent<Image>();
        barImg.color = arcaneBlue;
        barImg.raycastTarget = false;
        var barLe = bar.gameObject.AddComponent<LayoutElement>();
        barLe.preferredWidth = 3f;
        barLe.flexibleWidth = 0f;

        hintText = NewText("HintText", hp, hintFont, hintSize, hintBlue, FontStyles.Italic, TextAlignmentOptions.TopLeft, 0.12f);
        hintText.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;
    }

    private void ApplyAnchor(RectTransform rt)
    {
        bool left = anchor == PanelAnchor.TopLeft || anchor == PanelAnchor.BottomLeft;
        bool right = anchor == PanelAnchor.TopRight || anchor == PanelAnchor.BottomRight;
        bool top = anchor == PanelAnchor.TopLeft || anchor == PanelAnchor.TopCenter || anchor == PanelAnchor.TopRight;

        float x = left ? 0f : right ? 1f : 0.5f;
        float y = top ? 1f : 0f;
        rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(x, y);

        float px = left ? margin.x : right ? -margin.x : 0f;
        float py = top ? -margin.y : margin.y;
        basePos = new Vector2(px, py);
        slideDir = top ? Vector2.up : Vector2.down;   // slides in from the screen edge
        rt.anchoredPosition = basePos;
    }

    // ---------- helpers ----------

    private static RectTransform NewRect(string name, Transform parent)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        return (RectTransform)go.transform;
    }

    private static RectTransform NewDecor(string name, Transform parent)
    {
        var rt = NewRect(name, parent);
        Stretch(rt, 0f);
        rt.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
        return rt;
    }

    private static void Stretch(RectTransform rt, float inset)
    {
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = new Vector2(inset, inset);
        rt.offsetMax = new Vector2(-inset, -inset);
    }

    private static Image Edge(Transform parent, Vector2 aMin, Vector2 aMax, Vector2 pivot,
                              Vector2 pos, Vector2 size, Color c)
    {
        var rt = NewRect("Edge", parent);
        rt.anchorMin = aMin;
        rt.anchorMax = aMax;
        rt.pivot = pivot;
        rt.anchoredPosition = pos;
        rt.sizeDelta = size;
        var img = rt.gameObject.AddComponent<Image>();
        img.color = c;
        img.raycastTarget = false;
        return img;
    }

    // Four thin rectangles forming a hollow border, inset from the panel edge
    private static void Border(Transform parent, float t, float inset, Color c)
    {
        Edge(parent, new Vector2(0, 1), new Vector2(1, 1), new Vector2(0.5f, 1), new Vector2(0, -inset), new Vector2(-2 * inset, t), c);
        Edge(parent, new Vector2(0, 0), new Vector2(1, 0), new Vector2(0.5f, 0), new Vector2(0, inset), new Vector2(-2 * inset, t), c);
        Edge(parent, new Vector2(0, 0), new Vector2(0, 1), new Vector2(0, 0.5f), new Vector2(inset, 0), new Vector2(t, -2 * inset), c);
        Edge(parent, new Vector2(1, 0), new Vector2(1, 1), new Vector2(1, 0.5f), new Vector2(-inset, 0), new Vector2(t, -2 * inset), c);
    }

    private void Corner(Transform parent, Vector2 corner)
    {
        var rt = NewRect("CornerDiamond", parent);
        rt.anchorMin = rt.anchorMax = corner;
        rt.sizeDelta = new Vector2(12f, 12f);
        rt.localRotation = Quaternion.Euler(0f, 0f, 45f);
        var img = rt.gameObject.AddComponent<Image>();
        img.color = gold;
        img.raycastTarget = false;
    }

    private TextMeshProUGUI NewText(string name, Transform parent, TMP_FontAsset font, float size, Color color,
                                    FontStyles style, TextAlignmentOptions align, float outline)
    {
        var rt = NewRect(name, parent);
        var t = rt.gameObject.AddComponent<TextMeshProUGUI>();
        t.font = font ? font : TMP_Settings.defaultFontAsset;
        t.fontSize = size;
        t.color = color;
        t.fontStyle = style;
        t.alignment = align;
        t.textWrappingMode = TextWrappingModes.Normal;
        t.raycastTarget = false;

        if (outline > 0f)
        {
            // Thin navy outline + soft drop shadow (Underlay) for readability over the game
            t.outlineWidth = outline;
            t.outlineColor = (Color32)new Color(navy.r, navy.g, navy.b, 1f);
            var m = t.fontMaterial;
            if (m.HasProperty("_UnderlayColor"))
            {
                m.EnableKeyword("UNDERLAY_ON");
                m.SetColor("_UnderlayColor", new Color(0f, 0f, 0f, 0.5f));
                m.SetFloat("_UnderlayOffsetX", 0.4f);
                m.SetFloat("_UnderlayOffsetY", -0.4f);
                m.SetFloat("_UnderlaySoftness", 0.2f);
            }
            t.UpdateMeshPadding();
        }
        return t;
    }
}