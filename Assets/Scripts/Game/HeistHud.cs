using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

/// <summary>
/// The on-screen text and menus, built in code: the briefing screen at the start, the objective,
/// the loot carried, the "Press E" prompt, a warning when guards are alerted, the seed, and the
/// end screen (escaped or caught) with Retry and New layout buttons.
/// </summary>
public class HeistHud : MonoBehaviour
{
    public HeistGame game;
    public LootCollector collector;
    public LevelRandomizer randomizer;

    [Header("Text")]
    public string title = "PERFECT HEIST 3D";
    [TextArea(3, 6)]
    public string story = "Sophie planned this job from her cell. The jewelry store sits against the hill: " +
                          "the front door faces the street, and a dirt path climbs to a back door on the upper floor.\n" +
                          "Take the diamond from the safe upstairs, grab what jewels you can, and get back to the van.";
    [TextArea(3, 6)]
    public string controls = "W A S D - move     Mouse - look     Shift - run (loud)     C / Ctrl - sneak (quiet, low)\n" +
                             "E - take loot     Esc - free the mouse (click to take it back)";

    [Header("Look")]
    public Color textColor = Color.white;
    public Color accentColor = new Color(1f, 0.8f, 0.3f);
    public Color dangerColor = new Color(1f, 0.35f, 0.3f);
    public Color panelColor = new Color(0.03f, 0.04f, 0.08f, 0.88f);
    public Vector2 referenceResolution = new Vector2(1920f, 1080f);

    // ---------- Layout (pixels at the reference resolution) ----------
    const float MatchWidthAndHeight = 0.5f;       // scale with both screen width and height
    const int HudFontSize = 34, WarningFontSize = 40, PromptFontSize = 40, SmallFontSize = 26;
    const int TitleFontSize = 86, StoryFontSize = 36, ControlsFontSize = 30, SeedFontSize = 28;
    const int EndTitleFontSize = 90, EndDetailsFontSize = 38, ButtonFontSize = 36;
    static readonly Vector2 TopLeft = new Vector2(0f, 1f), TopRight = new Vector2(1f, 1f), TopCenter = new Vector2(0.5f, 1f);
    static readonly Vector2 BottomLeft = new Vector2(0f, 0f), BottomRight = new Vector2(1f, 0f), BottomCenter = new Vector2(0.5f, 0f);
    static readonly Vector2 Middle = new Vector2(0.5f, 0.5f);
    static readonly Vector2 ObjectivePos = new Vector2(40f, -30f), ObjectiveBox = new Vector2(1100f, 120f);
    static readonly Vector2 LootPos = new Vector2(-40f, -30f), LootBox = new Vector2(700f, 60f);
    static readonly Vector2 WarningPos = new Vector2(0f, -110f), PromptPos = new Vector2(0f, 160f), CenterLineBox = new Vector2(1200f, 60f);
    static readonly Vector2 SeedPos = new Vector2(-30f, 20f), SeedBox = new Vector2(600f, 40f);
    static readonly Vector2 KeysPos = new Vector2(30f, 20f), KeysBox = new Vector2(900f, 40f);
    static readonly Vector2 TitlePos = new Vector2(0f, 330f), TitleBox = new Vector2(1500f, 120f);
    static readonly Vector2 StoryPos = new Vector2(0f, 140f), StoryBox = new Vector2(1400f, 230f);
    static readonly Vector2 ControlsPos = new Vector2(0f, -40f), ControlsBox = new Vector2(1500f, 110f);
    static readonly Vector2 BriefSeedPos = new Vector2(0f, -140f), BriefSeedBox = new Vector2(1400f, 50f);
    static readonly Vector2 StartButtonPos = new Vector2(-220f, -260f), LayoutButtonPos = new Vector2(220f, -260f);
    static readonly Vector2 EndTitlePos = new Vector2(0f, 200f), EndTitleBox = new Vector2(1500f, 130f);
    static readonly Vector2 EndDetailsPos = new Vector2(0f, 30f), EndDetailsBox = new Vector2(1400f, 180f);
    static readonly Vector2 RetryButtonPos = new Vector2(-240f, -180f), NewLayoutButtonPos = new Vector2(240f, -180f);
    static readonly Vector2 ButtonSize = new Vector2(380f, 90f);
    static readonly Vector2 OutlineOffset = new Vector2(2f, -2f);
    static readonly Color OutlineColor = new Color(0f, 0f, 0f, 0.8f);
    static readonly Color ButtonTextColor = new Color(0.08f, 0.08f, 0.1f);
    const string KeysHint = "Shift run   C sneak   E take   Esc mouse";

    Font font;
    Text objective, lootText, prompt, warning, seedText;
    GameObject briefing, ending;
    Text endTitle, endDetails;

    void Awake()
    {
        font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        BuildCanvas();
        game.StageChanged += OnStageChanged;
    }

    void OnDestroy()
    {
        if (game != null) game.StageChanged -= OnStageChanged;
    }

    void BuildCanvas()
    {
        var canvasGo = new GameObject("HUD Canvas");
        canvasGo.transform.SetParent(transform, false);
        Canvas canvas = canvasGo.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        CanvasScaler scaler = canvasGo.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = referenceResolution;
        scaler.matchWidthOrHeight = MatchWidthAndHeight;
        canvasGo.AddComponent<GraphicRaycaster>();

        if (FindAnyObjectByType<EventSystem>() == null)
        {
            var es = new GameObject("Event System");
            es.AddComponent<EventSystem>();
            es.AddComponent<InputSystemUIInputModule>();
        }

        Transform root = canvasGo.transform;
        objective = Label(root, "", HudFontSize, TextAnchor.UpperLeft, TopLeft, ObjectivePos, ObjectiveBox);
        lootText = Label(root, "", HudFontSize, TextAnchor.UpperRight, TopRight, LootPos, LootBox);
        warning = Label(root, "", WarningFontSize, TextAnchor.UpperCenter, TopCenter, WarningPos, CenterLineBox);
        prompt = Label(root, "", PromptFontSize, TextAnchor.LowerCenter, BottomCenter, PromptPos, CenterLineBox);
        seedText = Label(root, "", SmallFontSize, TextAnchor.LowerRight, BottomRight, SeedPos, SeedBox);
        Label(root, KeysHint, SmallFontSize, TextAnchor.LowerLeft, BottomLeft, KeysPos, KeysBox);
        warning.color = dangerColor;
        prompt.color = accentColor;

        briefing = Panel(root, "Briefing");
        Text t = Label(briefing.transform, title, TitleFontSize, TextAnchor.MiddleCenter, Middle, TitlePos, TitleBox);
        t.color = accentColor;
        t.fontStyle = FontStyle.Bold;
        Label(briefing.transform, story, StoryFontSize, TextAnchor.MiddleCenter, Middle, StoryPos, StoryBox);
        Label(briefing.transform, controls, ControlsFontSize, TextAnchor.MiddleCenter, Middle, ControlsPos, ControlsBox).color = accentColor;
        Label(briefing.transform, "Layout seed: " + randomizer.Seed + "  (every seed builds a different store night)", SeedFontSize,
              TextAnchor.MiddleCenter, Middle, BriefSeedPos, BriefSeedBox);
        Button(briefing.transform, "Start the heist", StartButtonPos, game.StartHeist);
        Button(briefing.transform, "Another layout", LayoutButtonPos, game.ShowAnotherLayout);

        ending = Panel(root, "Ending");
        endTitle = Label(ending.transform, "", EndTitleFontSize, TextAnchor.MiddleCenter, Middle, EndTitlePos, EndTitleBox);
        endTitle.fontStyle = FontStyle.Bold;
        endDetails = Label(ending.transform, "", EndDetailsFontSize, TextAnchor.MiddleCenter, Middle, EndDetailsPos, EndDetailsBox);
        Button(ending.transform, "Retry this layout", RetryButtonPos, () => game.Restart(false));
        Button(ending.transform, "New layout", NewLayoutButtonPos, () => game.Restart(true));
        ending.SetActive(false);
    }

    void OnStageChanged(HeistStage stage)
    {
        briefing.SetActive(stage == HeistStage.Briefing);
        ending.SetActive(stage == HeistStage.Escaped || stage == HeistStage.Caught);
        if (stage == HeistStage.Escaped)
        {
            endTitle.text = "CLEAN GETAWAY";
            endTitle.color = accentColor;
            endDetails.text = $"You escaped with the diamond and {collector.ItemsTaken - 1} more pieces.\n" +
                              $"Take: ${collector.CarriedValue:N0}   Time: {game.ElapsedSeconds:0} s";
        }
        else if (stage == HeistStage.Caught)
        {
            endTitle.text = "CAUGHT";
            endTitle.color = dangerColor;
            endDetails.text = "A guard got you. Stay out of the flashlights, sneak past, and use the bushes and walls as cover.";
        }
    }

    void Update()
    {
        bool playing = game.Stage == HeistStage.Playing;
        objective.text = !playing ? "" : collector.HasDiamond
            ? "You have the diamond! Get back to the van."
            : "Find the safe upstairs and take the diamond.\nThe hill path leads to the back door.";
        lootText.text = playing ? $"Loot: ${collector.CarriedValue:N0}  ({collector.ItemsTaken})" : "";
        prompt.text = playing && collector.InReach != null ? $"Press E to take: {collector.InReach.displayName}" : "";
        int alerted = playing ? game.GuardsAlerted() : 0;
        warning.text = alerted > 0 ? (alerted == 1 ? "A guard is after you!" : $"{alerted} guards are after you!") : "";
        seedText.text = "Seed " + randomizer.Seed;
    }

    // ---------- Building blocks ----------

    Text Label(Transform parent, string text, int size, TextAnchor anchor, Vector2 pivot, Vector2 position, Vector2 boxSize)
    {
        var go = new GameObject("Text");
        go.transform.SetParent(parent, false);
        Text label = go.AddComponent<Text>();
        label.font = font;
        label.text = text;
        label.fontSize = size;
        label.alignment = anchor;
        label.color = textColor;
        label.horizontalOverflow = HorizontalWrapMode.Wrap;
        label.verticalOverflow = VerticalWrapMode.Overflow;
        Outline outline = go.AddComponent<Outline>();
        outline.effectColor = OutlineColor;
        outline.effectDistance = OutlineOffset;

        RectTransform rt = label.rectTransform;
        rt.anchorMin = rt.anchorMax = rt.pivot = pivot;
        rt.anchoredPosition = position;
        rt.sizeDelta = boxSize;
        return label;
    }

    GameObject Panel(Transform parent, string name)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.AddComponent<Image>().color = panelColor;
        RectTransform rt = go.GetComponent<RectTransform>();
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = rt.offsetMax = Vector2.zero;
        return go;
    }

    void Button(Transform parent, string text, Vector2 position, UnityEngine.Events.UnityAction onClick)
    {
        var go = new GameObject(text);
        go.transform.SetParent(parent, false);
        Image image = go.AddComponent<Image>();
        image.color = accentColor;
        Button button = go.AddComponent<Button>();
        button.onClick.AddListener(onClick);
        RectTransform rt = go.GetComponent<RectTransform>();
        rt.anchorMin = rt.anchorMax = rt.pivot = Middle;
        rt.anchoredPosition = position;
        rt.sizeDelta = ButtonSize;

        Text label = Label(go.transform, text, ButtonFontSize, TextAnchor.MiddleCenter, Middle, Vector2.zero, rt.sizeDelta);
        label.color = ButtonTextColor;
        label.fontStyle = FontStyle.Bold;
        Destroy(label.GetComponent<Outline>());
    }
}
