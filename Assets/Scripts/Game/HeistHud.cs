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
        scaler.matchWidthOrHeight = 0.5f;
        canvasGo.AddComponent<GraphicRaycaster>();

        if (FindAnyObjectByType<EventSystem>() == null)
        {
            var es = new GameObject("Event System");
            es.AddComponent<EventSystem>();
            es.AddComponent<InputSystemUIInputModule>();
        }

        Transform root = canvasGo.transform;
        objective = Label(root, "", 34, TextAnchor.UpperLeft, new Vector2(0f, 1f), new Vector2(40f, -30f), new Vector2(1100f, 120f));
        lootText = Label(root, "", 34, TextAnchor.UpperRight, new Vector2(1f, 1f), new Vector2(-40f, -30f), new Vector2(700f, 60f));
        warning = Label(root, "", 40, TextAnchor.UpperCenter, new Vector2(0.5f, 1f), new Vector2(0f, -110f), new Vector2(1200f, 60f));
        prompt = Label(root, "", 40, TextAnchor.LowerCenter, new Vector2(0.5f, 0f), new Vector2(0f, 160f), new Vector2(1200f, 60f));
        seedText = Label(root, "", 26, TextAnchor.LowerRight, new Vector2(1f, 0f), new Vector2(-30f, 20f), new Vector2(600f, 40f));
        Label(root, "Shift run   C sneak   E take   Esc mouse", 26, TextAnchor.LowerLeft, new Vector2(0f, 0f), new Vector2(30f, 20f), new Vector2(900f, 40f));
        warning.color = dangerColor;
        prompt.color = accentColor;

        briefing = Panel(root, "Briefing");
        Text t = Label(briefing.transform, title, 86, TextAnchor.MiddleCenter, new Vector2(0.5f, 0.5f), new Vector2(0f, 330f), new Vector2(1500f, 120f));
        t.color = accentColor;
        t.fontStyle = FontStyle.Bold;
        Label(briefing.transform, story, 36, TextAnchor.MiddleCenter, new Vector2(0.5f, 0.5f), new Vector2(0f, 140f), new Vector2(1400f, 230f));
        Label(briefing.transform, controls, 30, TextAnchor.MiddleCenter, new Vector2(0.5f, 0.5f), new Vector2(0f, -40f), new Vector2(1500f, 110f)).color = accentColor;
        Label(briefing.transform, "Layout seed: " + randomizer.Seed + "  (every seed builds a different store night)", 28,
              TextAnchor.MiddleCenter, new Vector2(0.5f, 0.5f), new Vector2(0f, -140f), new Vector2(1400f, 50f));
        Button(briefing.transform, "Start the heist", new Vector2(-220f, -260f), game.StartHeist);
        Button(briefing.transform, "Another layout", new Vector2(220f, -260f), game.ShowAnotherLayout);

        ending = Panel(root, "Ending");
        endTitle = Label(ending.transform, "", 90, TextAnchor.MiddleCenter, new Vector2(0.5f, 0.5f), new Vector2(0f, 200f), new Vector2(1500f, 130f));
        endTitle.fontStyle = FontStyle.Bold;
        endDetails = Label(ending.transform, "", 38, TextAnchor.MiddleCenter, new Vector2(0.5f, 0.5f), new Vector2(0f, 30f), new Vector2(1400f, 180f));
        Button(ending.transform, "Retry this layout", new Vector2(-240f, -180f), () => game.Restart(false));
        Button(ending.transform, "New layout", new Vector2(240f, -180f), () => game.Restart(true));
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
        outline.effectColor = new Color(0f, 0f, 0f, 0.8f);
        outline.effectDistance = new Vector2(2f, -2f);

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
        rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = position;
        rt.sizeDelta = new Vector2(380f, 90f);

        Text label = Label(go.transform, text, 36, TextAnchor.MiddleCenter, new Vector2(0.5f, 0.5f), Vector2.zero, rt.sizeDelta);
        label.color = new Color(0.08f, 0.08f, 0.1f);
        label.fontStyle = FontStyle.Bold;
        Destroy(label.GetComponent<Outline>());
    }
}
