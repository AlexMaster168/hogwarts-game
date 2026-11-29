using UnityEngine;

// Книга наборов [C]: игрок сам раскладывает изученные заклинания по 12 наборам из 4 ячеек.
// Выбери заклинание слева и кликни по ячейке; ПКМ по ячейке — очистить; клик по названию набора — сделать его текущим.
public class SpellbookUI : MonoBehaviour
{
    public static SpellbookUI I;
    public static int ChangedFrame = -1;
    GameMode back = GameMode.Play;
    public SpellType? picked;
    GUIStyle sTitle, sText, sSmall, sTile, sKey, sBtn;
    int styleKey = -1;
    float S;
    Vector2 scroll;

    static readonly Color Gold = new(1f, 0.83f, 0.45f);

    void Awake() { I = this; useGUILayout = false; }

    public static void Open()
    {
        if (GameState.Mode != GameMode.Play && GameState.Mode != GameMode.Paused) return;
        I.back = GameState.Mode;
        I.picked = null;
        ChangedFrame = Time.frameCount;
        SFX.Play("book", 0.6f);
        GameState.Set(GameMode.Spellbook);
    }

    public static void Close()
    {
        ChangedFrame = Time.frameCount;
        SFX.Play("click", 0.4f);
        GameState.Set(I.back);
    }

    void Update()
    {
        if (ChangedFrame == Time.frameCount || SmokeTest.Requested && GameState.Mode != GameMode.Spellbook) return;
        if (GameState.Mode == GameMode.Play && Input.GetKeyDown(KeyCode.C)) Open();
        else if (GameState.Mode == GameMode.Spellbook && (Input.GetKeyDown(KeyCode.C) || Input.GetKeyDown(KeyCode.Escape))) Close();
    }

    void Styles()
    {
        int key = Screen.height * 10 + GameSettings.Font;
        if (key == styleKey && sText != null) return;
        styleKey = key;
        S = Mathf.Max(0.5f, Screen.height / 1080f);
        float f = GameSettings.FontScale;
        sTitle = new GUIStyle(GUI.skin.label) { fontSize = Mathf.RoundToInt(38 * S * f), fontStyle = FontStyle.Bold };
        sText = new GUIStyle(GUI.skin.label) { fontSize = Mathf.RoundToInt(20 * S * f), fontStyle = FontStyle.Bold };
        sSmall = new GUIStyle(GUI.skin.label) { fontSize = Mathf.RoundToInt(16 * S * f), wordWrap = true };
        sTile = new GUIStyle(GUI.skin.label) { fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter, wordWrap = false };
        sKey = new GUIStyle(GUI.skin.label) { fontSize = Mathf.RoundToInt(14 * S * f), fontStyle = FontStyle.Bold };
    }

    static void Box(Rect r, Color c) { var o = GUI.color; GUI.color = c; GUI.DrawTexture(r, Texture2D.whiteTexture); GUI.color = o; }

    static void Label(Rect r, string t, GUIStyle s, Color c, TextAnchor a = TextAnchor.MiddleLeft)
    {
        s.alignment = a;
        s.normal.textColor = c;
        GUI.Label(r, t, s);
    }

    // Название целиком: шрифт уменьшается, пока текст не влезет в ширину плитки.
    void FitLabel(Rect r, string t, Color c, int baseSize)
    {
        var inner = new Rect(r.x + 4 * S, r.y + 2 * S, r.width - 8 * S, r.height - 4 * S);
        UIText.Fit(sTile, inner, t, Mathf.RoundToInt(baseSize * S * GameSettings.FontScale), Mathf.RoundToInt(11 * S));
        Label(inner, t, sTile, c, TextAnchor.MiddleCenter);
    }

    void OnGUI()
    {
        if (GameState.Mode != GameMode.Spellbook || GameManager.I == null || GameManager.I.player == null) return;
        Styles();
        GUI.depth = -25;
        var c = GameManager.I.player.caster;
        float W = Screen.width, H = Screen.height;
        Box(new Rect(0, 0, W, H), new Color(0, 0, 0, 0.6f));
        var win = new Rect(W / 2 - 860 * S, Mathf.Max(8 * S, H / 2 - 515 * S), 1720 * S, Mathf.Min(1030 * S, H - 16 * S));
        Box(win, new Color(0.06f, 0.05f, 0.08f, 0.97f));
        Box(new Rect(win.x, win.y, win.width, 5 * S), Gold);
        Label(new Rect(win.x + 30 * S, win.y + 12 * S, 900 * S, 54 * S), "Книга наборов заклинаний", sTitle, Gold);
        const string help = "1) Выбери заклинание слева   2) Кликни по ячейке набора   ·   ПКМ — очистить ячейку   ·   клик по «Набор N» — сделать текущим   ·   одно заклинание можно класть в разные наборы";
        float helpH = sSmall.CalcHeight(new GUIContent(help), win.width - 60 * S);
        float top = win.y + 66 * S + helpH + 12 * S;
        Label(new Rect(win.x + 30 * S, win.y + 64 * S, win.width - 60 * S, helpH),
            "1) Выбери заклинание слева   2) Кликни по ячейке набора   ·   ПКМ — очистить ячейку   ·   клик по «Набор N» — сделать текущим   ·   одно заклинание можно класть в разные наборы",
            sSmall, new Color(0.8f, 0.82f, 0.9f));

        // Слева — изученные заклинания.
        var left = new Rect(win.x + 25 * S, top, 520 * S, win.yMax - 90 * S - top);
        Box(left, new Color(1, 1, 1, 0.03f));
        Label(new Rect(left.x + 12 * S, left.y + 6 * S, left.width, sText.lineHeight + 4 * S), $"Изученные ({c.learned.Count})", sText, Gold);
        float tw = (left.width - 40 * S) / 2f, th = Mathf.Max(50 * S, sText.lineHeight + 14 * S);
        int rows = (c.learned.Count + 1) / 2;
        var view = new Rect(left.x, left.y + sText.lineHeight + 16 * S, left.width, left.height - sText.lineHeight - 22 * S);
        scroll = GUI.BeginScrollView(view, scroll, new Rect(0, 0, view.width - 20 * S, rows * (th + 8 * S)));
        for (int i = 0; i < c.learned.Count; i++)
        {
            var s = c.learned[i];
            var r = new Rect(12 * S + (i % 2) * (tw + 8 * S), (i / 2) * (th + 8 * S), tw, th);
            bool on = picked == s.type;
            Box(r, on ? Gold : new Color(0.12f, 0.13f, 0.18f));
            var inner = new Rect(r.x + 2 * S, r.y + 2 * S, r.width - 4 * S, r.height - 4 * S);
            Box(inner, on ? new Color(0.35f, 0.25f, 0.08f) : new Color(0.08f, 0.09f, 0.13f));
            Box(new Rect(inner.x, inner.y, 6 * S, inner.height), s.color);
            FitLabel(new Rect(inner.x + 8 * S, inner.y, inner.width - 8 * S, inner.height), s.name, Color.white, 19);
            int at = c.IndexOf(s.type);
            if (at < 0) Label(new Rect(inner.xMax - 60 * S, inner.y, 56 * S, 18 * S), "нет", sKey, new Color(1f, 0.55f, 0.45f), TextAnchor.UpperRight);
            if (GUI.Button(r, GUIContent.none, GUIStyle.none)) { picked = on ? (SpellType?)null : s.type; SFX.Play("click", 0.3f); }
        }
        GUI.EndScrollView();

        // Справа — 12 наборов в две колонки.
        float rx = left.xMax + 25 * S, colW = (win.xMax - 25 * S - rx - 20 * S) / 2f;
        float setH = (win.yMax - 90 * S - top) / 6f;
        float slotGap = 8 * S, labelW = 140 * S;
        float slotW = (colW - labelW - slotGap * 4) / 4f, slotH = Mathf.Min(setH - 14 * S, 120 * S);
        var e = Event.current;
        for (int set = 0; set < SpellCaster.SetCount; set++)
        {
            float sx = rx + (set / 6) * (colW + 20 * S), sy = top + (set % 6) * setH;
            bool cur = c.page == set;
            var row = new Rect(sx, sy, colW, setH - 8 * S);
            Box(row, cur ? new Color(0.3f, 0.23f, 0.08f, 0.6f) : new Color(1, 1, 1, 0.03f));
            var lab = new Rect(sx + 8 * S, sy, labelW - 8 * S, setH - 8 * S);
            Label(lab, $"Набор {set + 1}" + (cur ? "\nтекущий" : ""), sText, cur ? Gold : new Color(0.85f, 0.85f, 0.92f));
            if (GUI.Button(lab, GUIContent.none, GUIStyle.none)) { c.page = set; SFX.Play("book", 0.3f); }
            for (int i = 0; i < SpellCaster.SetSize; i++)
            {
                var r = new Rect(sx + labelW + i * (slotW + slotGap), sy + (setH - 8 * S - slotH) / 2f, slotW, slotH);
                var s = c.SlotAt(set, i);
                bool hover = r.Contains(e.mousePosition);
                Box(r, hover && picked.HasValue ? Gold : new Color(0.2f, 0.22f, 0.3f));
                var inner = new Rect(r.x + 2 * S, r.y + 2 * S, r.width - 4 * S, r.height - 4 * S);
                Box(inner, s != null ? Color.Lerp(new Color(0.05f, 0.05f, 0.09f), s.color, 0.18f) : new Color(0.05f, 0.05f, 0.08f));
                if (s != null) Box(new Rect(inner.x, inner.y, inner.width, 5 * S), s.color);
                Label(new Rect(inner.x + 6 * S, inner.y + 6 * S, 30 * S, sKey.lineHeight + 2 * S), (i + 1).ToString(), sKey, new Color(0.75f, 0.75f, 0.8f), TextAnchor.UpperLeft);
                FitLabel(new Rect(inner.x, inner.y + 10 * S, inner.width, inner.height - 10 * S), s != null ? s.name : "пусто", s != null ? Color.white : new Color(0.4f, 0.4f, 0.45f), 17);
                if (e.type == EventType.MouseDown && hover)
                {
                    if (e.button == 1) c.Assign(set, i, null);
                    else if (picked.HasValue) c.Assign(set, i, picked);
                    else if (s != null) picked = s.type;
                    SFX.Play("click", 0.3f);
                    e.Use();
                }
            }
        }

        // Низ окна.
        float by = win.yMax - 72 * S;
        if (Button(new Rect(win.x + 25 * S, by, 320 * S, 52 * S), "Разложить по порядку", false)) c.AutoLayout();
        if (Button(new Rect(win.x + 360 * S, by, 260 * S, 52 * S), "Очистить все", false)) { for (int k = 0; k < c.layout.Length; k++) c.layout[k] = null; }
        if (picked.HasValue)
            Label(new Rect(win.x + 650 * S, by, 700 * S, 52 * S), "В руке: " + c.Slot(picked.Value).name + " — кликни по ячейке", sText, c.Slot(picked.Value).color);
        if (Button(new Rect(win.xMax - 300 * S, by, 275 * S, 52 * S), "Готово [C / Esc]", true)) Close();
    }

    bool Button(Rect r, string text, bool primary)
    {
        bool hover = r.Contains(Event.current.mousePosition);
        Box(r, primary ? new Color(0.55f, 0.42f, 0.15f, hover ? 1f : 0.9f) : new Color(0.16f, 0.18f, 0.25f, hover ? 1f : 0.9f));
        Box(new Rect(r.x, r.yMax - 3 * S, r.width, 3 * S), primary ? Gold : new Color(0.5f, 0.55f, 0.7f));
        if (sBtn == null) sBtn = new GUIStyle(sText);
        UIText.FitLine(sBtn, new Rect(0, 0, r.width - 16 * S, r.height), text, sText.fontSize, Mathf.RoundToInt(11 * S));
        Label(r, text, sBtn, Color.white, TextAnchor.MiddleCenter);
        return GUI.Button(r, GUIContent.none, GUIStyle.none);
    }
}
