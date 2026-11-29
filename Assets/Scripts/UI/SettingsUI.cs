using UnityEngine;

// Окно настроек: шрифт, графика, кадры, камера. Открывается с титульного экрана и из паузы.
// Каждое изменение применяется сразу и запоминается между запусками.
public class SettingsUI : MonoBehaviour
{
    public static SettingsUI I;
    public static int ChangedFrame = -1;
    GameMode back = GameMode.Paused;
    GUIStyle sTitle, sText, sSmall, sOpt;
    int styleKey = -1;
    float S;
    public int tab;
    float fpsSmooth;

    static readonly Color Gold = new(1f, 0.83f, 0.45f);

    void Awake() { I = this; useGUILayout = false; }

    public static void Open()
    {
        I.back = GameState.Mode == GameMode.Title ? GameMode.Title : GameMode.Paused;
        ChangedFrame = Time.frameCount;
        SFX.Play("book", 0.5f);
        GameState.Set(GameMode.Settings);
    }

    public static void Close()
    {
        ChangedFrame = Time.frameCount;
        GameSettings.Save();
        SFX.Play("click", 0.4f);
        GameState.Set(I.back);
    }

    void Update()
    {
        float dt = Time.unscaledDeltaTime;
        if (dt > 0) fpsSmooth = fpsSmooth <= 0 ? 1f / dt : Mathf.Lerp(fpsSmooth, 1f / dt, 1f - Mathf.Exp(-3f * dt));
        if (ChangedFrame == Time.frameCount) return;
        if (GameState.Mode == GameMode.Settings && (Input.GetKeyDown(KeyCode.Escape) || Input.GetKeyDown(KeyCode.F10))) Close();
        else if (Input.GetKeyDown(KeyCode.F10) && (GameState.Mode == GameMode.Title || GameState.Mode == GameMode.Paused || GameState.Mode == GameMode.Play)) Open();
    }

    void Styles()
    {
        int key = Screen.height * 10 + GameSettings.Font;
        if (key == styleKey && sText != null) return;
        styleKey = key;
        S = Mathf.Max(0.5f, Screen.height / 1080f);
        float f = GameSettings.FontScale;
        sTitle = new GUIStyle(GUI.skin.label) { fontSize = Mathf.RoundToInt(40 * S * f), fontStyle = FontStyle.Bold };
        sText = new GUIStyle(GUI.skin.label) { fontSize = Mathf.RoundToInt(21 * S * f), wordWrap = false };
        sSmall = new GUIStyle(GUI.skin.label) { fontSize = Mathf.RoundToInt(16 * S * f), wordWrap = true };
        sOpt = new GUIStyle(GUI.skin.label) { fontSize = Mathf.RoundToInt(18 * S * f), fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter, wordWrap = false };
    }

    static void Box(Rect r, Color c) { var o = GUI.color; GUI.color = c; GUI.DrawTexture(r, Texture2D.whiteTexture); GUI.color = o; }

    void Label(Rect r, string t, GUIStyle s, Color c, TextAnchor a = TextAnchor.MiddleLeft)
    {
        s.alignment = a;
        s.normal.textColor = c;
        GUI.Label(r, t, s);
    }

    void OnGUI()
    {
        if (GameSettings.ShowFps && GameState.Mode != GameMode.Title && GameState.Mode != GameMode.Settings) DrawFps();
        if (GameState.Mode != GameMode.Settings) return;
        Styles();
        GUI.depth = -30;
        float W = Screen.width, H = Screen.height;
        Box(new Rect(0, 0, W, H), new Color(0, 0, 0, 0.6f));
        var win = new Rect(W / 2 - 640 * S, Mathf.Max(10 * S, H / 2 - 500 * S), 1280 * S, Mathf.Min(1000 * S, H - 20 * S));
        Box(win, new Color(0.06f, 0.05f, 0.08f, 0.97f));
        Box(new Rect(win.x, win.y, win.width, 5 * S), Gold);
        Label(new Rect(win.x + 30 * S, win.y + 14 * S, win.width, 56 * S), "Настройки", sTitle, Gold);

        // Вкладки: всё помещается без прокрутки при любом размере шрифта.
        string[] tabs = { "Интерфейс", "Графика", "Кадры и камера" };
        float tx = win.x + 30 * S;
        for (int i = 0; i < tabs.Length; i++)
        {
            var r = new Rect(tx, win.y + 80 * S, 300 * S, 50 * S);
            bool on = tab == i, hover = r.Contains(Event.current.mousePosition);
            Box(r, on ? new Color(0.55f, 0.42f, 0.15f, 1f) : new Color(0.12f, 0.14f, 0.2f, hover ? 1f : 0.9f));
            if (on) Box(new Rect(r.x, r.yMax - 4 * S, r.width, 4 * S), Gold);
            Label(r, tabs[i], sOpt, on ? Color.white : new Color(0.78f, 0.8f, 0.88f), TextAnchor.MiddleCenter);
            if (GUI.Button(r, GUIContent.none, GUIStyle.none)) tab = i;
            tx += 310 * S;
        }
        float rowH = Mathf.Min(64 * S * Mathf.Lerp(1f, GameSettings.FontScale, 0.6f), (win.height - 250 * S) / 8f);
        float y = win.y + 150 * S, x = win.x + 40 * S, labelW = 430 * S, optX = x + labelW, optW = win.xMax - 40 * S - optX;
        if (tab == 0)
        {
            Choice(ref y, x, optX, optW, rowH, "Размер шрифта", GameSettings.FontNames, GameSettings.Font, v => GameSettings.Font = v);
            Toggle(ref y, x, optX, optW, rowH, "Счётчик кадров (FPS)", GameSettings.ShowFps, v => GameSettings.ShowFps = v);
            y += 20 * S;
            Label(new Rect(x, y, win.width - 80 * S, 120 * S), "Размер шрифта меняет весь интерфейс: подсказки, ячейки заклинаний, карту, лавки, журнал и окна услуг. Пример текста: «Новое заклинание: Вингардиум Левиоса — набор 3, клавиша 2».", sSmall, new Color(0.75f, 0.78f, 0.88f));
        }
        else if (tab == 1)
        {
            Choice(ref y, x, optX, optW, rowH, "Качество (пресет)", GameSettings.QualityNames, GameSettings.Quality, v => GameSettings.ApplyPreset(v));
            Choice(ref y, x, optX, optW, rowH, "Тени", GameSettings.ShadowNames, GameSettings.Shadows, v => GameSettings.Shadows = v);
            Choice(ref y, x, optX, optW, rowH, "Дальность прорисовки", GameSettings.DrawNames, GameSettings.Draw, v => GameSettings.Draw = v);
            Toggle(ref y, x, optX, optW, rowH, "Свечение чар (Bloom)", GameSettings.Bloom, v => GameSettings.Bloom = v);
            Toggle(ref y, x, optX, optW, rowH, "Мягкие тени в углах (AO)", GameSettings.AO, v => GameSettings.AO = v);
            Toggle(ref y, x, optX, optW, rowH, "Сглаживание SMAA", GameSettings.Smaa, v => GameSettings.Smaa = v);
            Toggle(ref y, x, optX, optW, rowH, "Сглаживание MSAA ×2 (тяжёлое)", GameSettings.Msaa, v => GameSettings.Msaa = v);
        }
        else
        {
            var fpsNames = new string[GameSettings.FpsLimits.Length];
            for (int i = 0; i < fpsNames.Length; i++) fpsNames[i] = GameSettings.FpsLimits[i] > 0 ? GameSettings.FpsLimits[i].ToString() : "∞";
            Choice(ref y, x, optX, optW, rowH, "Ограничение FPS", fpsNames, GameSettings.Fps, v => GameSettings.Fps = v);
            Toggle(ref y, x, optX, optW, rowH, "Вертикальная синхронизация", GameSettings.VSync, v => GameSettings.VSync = v);
            Slider(ref y, x, optX, optW, rowH, "Поле зрения", GameSettings.Fov, 50f, 90f, "0°", v => GameSettings.Fov = v);
            Slider(ref y, x, optX, optW, rowH, "Чувствительность мыши", GameSettings.Sensitivity, 1f, 8f, "0.0", v => GameSettings.Sensitivity = v);
            Slider(ref y, x, optX, optW, rowH, "Плавность камеры", GameSettings.CameraSmooth, 0f, 1f, "0%", v => GameSettings.CameraSmooth = v, true);
            Toggle(ref y, x, optX, optW, rowH, "Полный экран", Screen.fullScreen, v => Screen.fullScreen = v);
        }

        var hint = $"Сейчас: {fpsSmooth:0} кадров/с · тени {GameSettings.ShadowNames[GameSettings.Shadows].ToLower()} · дальность {GameSettings.DrawDistances[GameSettings.Draw]:0} м";
        Label(new Rect(win.x + 30 * S, win.yMax - 66 * S, win.width - 600 * S, 50 * S), hint, sSmall, new Color(0.7f, 0.75f, 0.85f));
        if (Button(new Rect(win.xMax - 560 * S, win.yMax - 70 * S, 250 * S, 52 * S), "По умолчанию", false))
        {
            GameSettings.ApplyPreset(2); GameSettings.Font = 1; GameSettings.Fps = 3; GameSettings.VSync = false; GameSettings.ShowFps = false;
            GameSettings.Fov = 62f; GameSettings.Sensitivity = 3.2f; GameSettings.CameraSmooth = 0.5f;
            Changed();
        }
        if (Button(new Rect(win.xMax - 290 * S, win.yMax - 70 * S, 260 * S, 52 * S), "Готово [Esc]", true)) Close();
    }

    void Changed()
    {
        GameSettings.Apply();
        GameSettings.Save();
        SFX.Play("click", 0.35f);
    }

    int optSize => Mathf.RoundToInt(18 * S * GameSettings.FontScale);
    GUIStyle sRow;
    // Подпись строки в одну строку: длинная подпись чуть уменьшается, а не залезает на кнопки.
    void RowLabel(Rect r, string label)
    {
        if (sRow == null) sRow = new GUIStyle(sText);
        UIText.FitLine(sRow, r, label, sText.fontSize, Mathf.RoundToInt(12 * S));
        Label(r, label, sRow, Color.white);
    }

    void Section(ref float y, float x, string title)
    {
        y += 8 * S;
        Label(new Rect(x, y, 800 * S, 40 * S), title, sText, Gold);
        y += 44 * S;
    }

    bool Button(Rect r, string text, bool primary)
    {
        bool hover = r.Contains(Event.current.mousePosition);
        Box(r, primary ? new Color(0.55f, 0.42f, 0.15f, hover ? 1f : 0.9f) : new Color(0.16f, 0.18f, 0.25f, hover ? 1f : 0.9f));
        Box(new Rect(r.x, r.yMax - 3 * S, r.width, 3 * S), primary ? Gold : new Color(0.5f, 0.55f, 0.7f));
        Label(r, text, sOpt, Color.white, TextAnchor.MiddleCenter);
        return GUI.Button(r, GUIContent.none, GUIStyle.none);
    }

    void Choice(ref float y, float x, float optX, float optW, float rowH, string label, string[] opts, int cur, System.Action<int> set)
    {
        RowLabel(new Rect(x, y, optX - x - 16 * S, rowH), label);
        float gap = 6 * S, w = (optW - gap * (opts.Length - 1)) / opts.Length;
        for (int i = 0; i < opts.Length; i++)
        {
            var r = new Rect(optX + i * (w + gap), y + 4 * S, w, rowH - 8 * S);
            bool on = i == cur, hover = r.Contains(Event.current.mousePosition);
            Box(r, on ? new Color(0.55f, 0.42f, 0.15f, 0.95f) : new Color(0.12f, 0.14f, 0.2f, hover ? 1f : 0.9f));
            if (on) Box(new Rect(r.x, r.yMax - 4 * S, r.width, 4 * S), Gold);
            UIText.FitLine(sOpt, new Rect(0, 0, r.width - 10 * S, r.height), opts[i], optSize, Mathf.RoundToInt(11 * S));
            Label(r, opts[i], sOpt, on ? Color.white : new Color(0.78f, 0.8f, 0.88f), TextAnchor.MiddleCenter);
            sOpt.fontSize = optSize;
            if (GUI.Button(r, GUIContent.none, GUIStyle.none) && !on) { set(i); Changed(); }
        }
        y += rowH;
    }

    void Toggle(ref float y, float x, float optX, float optW, float rowH, string label, bool cur, System.Action<bool> set)
    {
        int idx = cur ? 1 : 0;
        Choice(ref y, x, optX, Mathf.Min(optW, 420 * S), rowH, label, new[] { "Выкл", "Вкл" }, idx, v => set(v == 1));
    }

    void Slider(ref float y, float x, float optX, float optW, float rowH, string label, float cur, float min, float max, string fmt, System.Action<float> set, bool percent = false)
    {
        RowLabel(new Rect(x, y, optX - x - 16 * S, rowH), label);
        var bar = new Rect(optX, y + rowH / 2 - 5 * S, optW - 150 * S, 10 * S);
        Box(bar, new Color(0.12f, 0.14f, 0.2f));
        float k = Mathf.InverseLerp(min, max, cur);
        Box(new Rect(bar.x, bar.y, bar.width * k, bar.height), new Color(0.55f, 0.42f, 0.15f));
        Box(new Rect(bar.x + bar.width * k - 9 * S, bar.y - 9 * S, 18 * S, 28 * S), Gold);
        string val = percent ? (cur * 100f).ToString("0") + "%" : cur.ToString(fmt);
        Label(new Rect(bar.xMax + 20 * S, y, 130 * S, rowH), val, sText, Gold);
        var hit = new Rect(bar.x - 10 * S, y, bar.width + 20 * S, rowH);
        var e = Event.current;
        if ((e.type == EventType.MouseDown || e.type == EventType.MouseDrag) && e.button == 0 && hit.Contains(e.mousePosition))
        {
            float v = Mathf.Lerp(min, max, Mathf.Clamp01((e.mousePosition.x - bar.x) / bar.width));
            set(v);
            GameSettings.Apply();
            e.Use();
        }
        if (e.type == EventType.MouseUp && hit.Contains(e.mousePosition)) GameSettings.Save();
        y += rowH;
    }

    void DrawFps()
    {
        Styles();
        // Правый нижний угол: там нет панели задания и ячеек заклинаний.
        var r = new Rect(Screen.width - 170 * S, Screen.height - 46 * S, 160 * S, 38 * S);
        Box(r, new Color(0, 0, 0, 0.55f));
        var c = fpsSmooth >= 55 ? new Color(0.5f, 1f, 0.55f) : fpsSmooth >= 30 ? new Color(1f, 0.85f, 0.35f) : new Color(1f, 0.4f, 0.35f);
        Label(r, $"{fpsSmooth:0} FPS", sOpt, c, TextAnchor.MiddleCenter);
    }
}
