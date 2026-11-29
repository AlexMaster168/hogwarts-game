using System.Collections.Generic;
using UnityEngine;

// Весь интерфейс на IMGUI: титульник, HUD, маркер цели, полоски врагов, диалоги, пауза, смерть, победа.
public class HUD : MonoBehaviour
{
    public static HUD I;

    class Floater { public Vector3 pos; public string text; public Color color; public float t; }
    class Toast { public string text; public Color color; public float t; }
    static readonly List<Floater> floaters = new();
    static readonly List<Toast> toasts = new();

    static readonly Color Gold = new(1f, 0.83f, 0.45f);
    static readonly Color Panel = new(0.05f, 0.05f, 0.09f, 0.72f);

    public const string Controls =
        "WASD — движение    Shift — бег    Пробел — прыжок    Ctrl — перекат\n" +
        "ЛКМ — базовое заклинание    1–4 — заклинания    Tab / Shift+Tab — сменить набор    C — наборы заклинаний    Q — Протего\n" +
        "F — Древняя магия    H/J/K — зелья    X — выпить все (бездонная сумка)    E — взаимодействие    I — инвентарь    V — карта    F5/F9 — сохранить/загрузить    B — метла    T — промотать время    O — журнал    Z — сменить задание    Esc — пауза    F10 — настройки";

    Texture2D white, fadeLeft;
    GUIStyle sSmall, sMed, sBig, sHuge, sTiny, sMicro;
    int styleH = -1;
    float S;

    public static void Float(Vector3 pos, string text, Color c)
    {
        floaters.Add(new Floater { pos = pos, text = text, color = c, t = Time.unscaledTime });
        if (floaters.Count > 40) floaters.RemoveAt(0);
    }

    public static void ShowToast(string text, Color? c = null)
    {
        toasts.Add(new Toast { text = Gender.Fix(text), color = c ?? Color.white, t = Time.unscaledTime });
        if (toasts.Count > 4) toasts.RemoveAt(0);
    }

    public static void Clear() { floaters.Clear(); toasts.Clear(); }

    void Awake()
    {
        I = this;
        useGUILayout = false;
        white = Texture2D.whiteTexture;
        fadeLeft = new Texture2D(256, 1, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
        for (int i = 0; i < 256; i++)
        {
            float k = 1f - i / 255f;
            fadeLeft.SetPixel(i, 0, new Color(0.02f, 0.02f, 0.06f, Mathf.Clamp01(k * 1.3f) * 0.85f));
        }
        fadeLeft.Apply();
    }

    void Update()
    {
        bool enter = Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter);
        if (previewCam != null && GameState.Mode != GameMode.Title) { previewCam.enabled = false; previewLight.enabled = false; }
        switch (GameState.Mode)
        {
            case GameMode.Title:
                if (Input.GetKeyDown(KeyCode.Alpha1) || Input.GetKeyDown(KeyCode.LeftArrow) || Input.GetKeyDown(KeyCode.A)) PickGender(false);
                if (Input.GetKeyDown(KeyCode.Alpha2) || Input.GetKeyDown(KeyCode.RightArrow) || Input.GetKeyDown(KeyCode.D)) PickGender(true);
                for (int i = 0; i < 4; i++) if (Input.GetKeyDown(KeyCode.Alpha3 + i)) PickDifficulty(i);
                if (Input.GetKeyDown(KeyCode.Q)) PickSkin(GameManager.I.player.skin - 1);
                if (Input.GetKeyDown(KeyCode.E)) PickSkin(GameManager.I.player.skin + 1);
                if (enter || Input.GetKeyDown(KeyCode.Space)) StartGame();
                break;
            case GameMode.Play:
                if (Input.GetKeyDown(KeyCode.Escape) && ShopUI.ChangedFrame != Time.frameCount && CastleMap.ChangedFrame != Time.frameCount
                    && SpellbookUI.ChangedFrame != Time.frameCount && SettingsUI.ChangedFrame != Time.frameCount) GameState.Set(GameMode.Paused);
                break;
            case GameMode.Paused:
                if (Input.GetKeyDown(KeyCode.Escape) && SettingsUI.ChangedFrame != Time.frameCount && SpellbookUI.ChangedFrame != Time.frameCount) GameState.Set(GameMode.Play);
                break;
            case GameMode.Dialogue:
                if (Dialogue.Choices != null)
                {
                    for (int i = 0; i < Dialogue.Choices.Length; i++)
                        if (Input.GetKeyDown((KeyCode)((int)KeyCode.Alpha1 + i))) Dialogue.Pick(i);
                }
                else if (enter || Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.E) || Input.GetMouseButtonDown(0))
                    Dialogue.Advance();
                break;
            case GameMode.Dead:
                if (enter || Input.GetKeyDown(KeyCode.Space)) QuestManager.I.Respawn();
                break;
            case GameMode.Victory:
                if (enter)
                {
                    GameState.Set(GameMode.Play);
                    GameManager.I.camRig.SnapBehind();
                }
                break;
        }
    }

    const int HeroLayer = 30;
    Camera previewCam;
    Light previewLight;
    RenderTexture previewRT;

    // Живое превью героя справа на титульном экране (отдельная камера в текстуру).
    void DrawHeroPreview(Rect r)
    {
        var p = GameManager.I.player;
        if (previewCam == null)
        {
            previewRT = new RenderTexture(420, 620, 24) { antiAliasing = 4 };
            previewCam = new GameObject("HeroPreviewCam").AddComponent<Camera>();
            previewCam.targetTexture = previewRT;
            previewCam.fieldOfView = 30f;
            previewCam.nearClipPlane = 0.1f;
            previewCam.farClipPlane = 50f;
            // Студийный фон: камера видит только слой героя.
            previewCam.cullingMask = 1 << HeroLayer;
            previewCam.clearFlags = CameraClearFlags.SolidColor;
            previewCam.backgroundColor = new Color(0.07f, 0.08f, 0.14f);
            // Студийный свет только для слоя героя.
            previewLight = new GameObject("HeroPreviewLight").AddComponent<Light>();
            var key = previewLight;
            key.transform.SetParent(previewCam.transform, false);
            key.transform.localPosition = new Vector3(-1.2f, 1.2f, 0.5f);
            key.type = LightType.Point; key.range = 12f; key.intensity = 2.2f;
            key.color = new Color(1f, 0.95f, 0.85f);
            key.cullingMask = 1 << HeroLayer;
        }
        foreach (var tr in p.model.GetComponentsInChildren<Transform>(true)) tr.gameObject.layer = HeroLayer;
        previewCam.enabled = true;
        previewLight.enabled = true;
        var t = p.transform;
        previewCam.transform.position = t.position + t.forward * 4.2f + Vector3.up * 1.15f;
        previewCam.transform.LookAt(t.position + Vector3.up * 0.95f);
        Box(new Rect(r.x - 4 * S, r.y - 4 * S, r.width + 8 * S, r.height + 8 * S), Gold);
        GUI.DrawTexture(r, previewRT, ScaleMode.ScaleAndCrop, false);
        Text(new Rect(r.x, r.yMax - 50 * S, r.width, 40 * S), p.female ? "Студентка пятого курса" : "Студент пятого курса", sSmall, Color.white, TextAnchor.MiddleCenter);
    }

    // Четыре кнопки сложности; под ними — что меняется.
    void DifficultyRow(float x, float y, bool keys)
    {
        for (int i = 0; i < Difficulty.Levels.Length; i++)
        {
            var lv = Difficulty.Levels[i];
            var b = new Rect(x + i * 190 * S, y, 175 * S, 52 * S);
            bool on = Difficulty.Index == i;
            Box(b, on ? new Color(lv.color.r * 0.45f, lv.color.g * 0.45f, lv.color.b * 0.45f, 0.95f) : Panel);
            if (on) Box(new Rect(b.x, b.yMax - 4 * S, b.width, 4 * S), lv.color);
            string label = lv.name + (keys ? $" [{i + 3}]" : "");
            if (sBtnFit == null) sBtnFit = new GUIStyle(sSmall);
            UIText.FitLine(sBtnFit, new Rect(0, 0, b.width - 10 * S, b.height), label, sSmall.fontSize, Mathf.RoundToInt(11 * S));
            Text(b, label, sBtnFit, on ? Color.white : Color.Lerp(lv.color, Color.white, 0.45f), TextAnchor.MiddleCenter);
            if (GUI.Button(b, GUIContent.none, GUIStyle.none)) PickDifficulty(i);
        }
        Text(new Rect(x, y + 56 * S, 760 * S, 30 * S), Difficulty.Cur.desc, sTiny, Difficulty.Cur.color);
    }

    public static void PickDifficulty(int i)
    {
        if (Difficulty.Index == i) return;
        Difficulty.Set(i);
        SFX.Play("click", 0.5f);
        if (GameState.Mode != GameMode.Title) ShowToast("Сложность: " + Difficulty.Cur.name, Difficulty.Cur.color);
    }

    public static void PickGender(bool female)
    {
        var p = GameManager.I.player;
        if (p.female == female) return;
        p.SetGender(female);
        SFX.Voice("Incendio", 0.7f);
    }

    public void StartGame()
    {
        GameState.Set(GameMode.Play);
        GameManager.I.camRig.SnapBehind();
        ShowToast("Добро пожаловать в Хогвартс!", Gold);
    }

    // ---------------- helpers ----------------
    void EnsureStyles()
    {
        int key = Screen.height * 10 + GameSettings.Font;
        if (styleH == key && sMed != null) return;
        styleH = key;
        S = Mathf.Max(0.5f, Screen.height / 1080f);
        sTiny = Mk(17, FontStyle.Normal);
        sMicro = Mk(14, FontStyle.Normal);
        sMicro.wordWrap = false;
        sSmall = Mk(21, FontStyle.Normal);
        sMed = Mk(27, FontStyle.Bold);
        sBig = Mk(44, FontStyle.Bold);
        sHuge = Mk(92, FontStyle.Bold);
    }

    GUIStyle Mk(int size, FontStyle fs)
    {
        var s = new GUIStyle(GUI.skin.label)
        {
            fontSize = Mathf.RoundToInt(size * S * GameSettings.FontScale),
            fontStyle = fs,
            wordWrap = true,
            richText = false,
            alignment = TextAnchor.UpperLeft,
        };
        return s;
    }

    void Box(Rect r, Color c)
    {
        var o = GUI.color;
        GUI.color = c;
        GUI.DrawTexture(r, white);
        GUI.color = o;
    }

    void Text(Rect r, string s, GUIStyle st, Color c, TextAnchor a = TextAnchor.UpperLeft)
    {
        st.alignment = a;
        r = Grow(r, s, st, a);
        float off = Mathf.Max(1f, 2f * S);
        st.normal.textColor = new Color(0, 0, 0, c.a * 0.85f);
        GUI.Label(new Rect(r.x + off, r.y + off, r.width, r.height), s, st);
        st.normal.textColor = c;
        GUI.Label(r, s, st);
    }

    // Текст над врагами: чёрная обводка со всех сторон, чтобы читался на ярком фоне (разломы, огонь).
    void TextO(Rect r, string s, GUIStyle st, Color c, TextAnchor a = TextAnchor.MiddleCenter)
    {
        st.alignment = a;
        float o = Mathf.Max(1f, 1.6f * S);
        st.normal.textColor = new Color(0, 0, 0, c.a * 0.9f);
        for (int dx = -1; dx <= 1; dx++)
            for (int dy = -1; dy <= 1; dy++)
                if (dx != 0 || dy != 0) GUI.Label(new Rect(r.x + dx * o, r.y + dy * o, r.width, r.height), s, st);
        st.normal.textColor = c;
        GUI.Label(r, s, st);
    }

    // Крупный шрифт не обрезается: если текст выше прямоугольника, прямоугольник растёт (по центру — в обе стороны).
    static Rect Grow(Rect r, string t, GUIStyle s, TextAnchor a)
    {
        float need = s.wordWrap ? s.CalcHeight(new GUIContent(t), r.width) : s.lineHeight + 4f;
        if (need <= r.height) return r;
        bool mid = a == TextAnchor.MiddleLeft || a == TextAnchor.MiddleCenter || a == TextAnchor.MiddleRight;
        return new Rect(r.x, mid ? r.y - (need - r.height) / 2 : r.y, r.width, need);
    }

    void Bar(Rect r, float frac, Color fill, Color back)
    {
        Box(r, back);
        Box(new Rect(r.x, r.y, r.width * Mathf.Clamp01(frac), r.height), fill);
    }

    bool ToScreen(Camera cam, Vector3 world, out Vector2 p)
    {
        var sp = cam.WorldToScreenPoint(world);
        p = new Vector2(sp.x, Screen.height - sp.y);
        return sp.z > 0;
    }

    // ---------------- OnGUI ----------------
    void OnGUI()
    {
        EnsureStyles();
        var cam = Camera.main;
        var gm = GameManager.I;
        if (cam == null || gm == null || gm.player == null) return;
        GUI.depth = 0;

        if (GameState.Mode == GameMode.Map || GameState.Mode == GameMode.Service || GameState.Mode == GameMode.Journal
            || GameState.Mode == GameMode.Settings || GameState.Mode == GameMode.Spellbook) return;
        if (GameState.Mode == GameMode.Title) { DrawTitle(); return; }
        if (GameState.Mode == GameMode.Victory) { DrawVictory(); return; }

        DrawWorldUI(cam, gm.player);
        // Во время разговора нижний HUD скрыт: окно диалога занимает низ экрана.
        if (GameState.Mode != GameMode.Dialogue) DrawPlayerHUD(gm.player);
        DrawClock();
        DrawQuest(cam);
        if (GameState.Mode != GameMode.Paused) DrawToasts();
        DrawHurt(gm.player);

        switch (GameState.Mode)
        {
            case GameMode.Dialogue: DrawDialogue(); break;
            case GameMode.Paused: DrawPause(); break;
            case GameMode.Dead: DrawDead(); break;
        }
    }

    public void PickSkin(int value)
    {
        if (GameState.Mode != GameMode.Title) return;
        int count = PlayerController.SkinNames.Length;
        GameManager.I.player.SetSkin((value % count + count) % count);
    }

    void DrawTitle()
    {
        float W = Screen.width, H = Screen.height;
        GUI.DrawTexture(new Rect(0, 0, W * 0.7f, H), fadeLeft);
        float top = H * 0.1f;
        // Заголовок и подзаголовок — до превью героя справа, шрифт уменьшается под ширину.
        var titleR = new Rect(90 * S, top, W - 560 * S - 90 * S - 30 * S, 120 * S);
        if (sTitleFit == null) sTitleFit = new GUIStyle(sHuge);
        UIText.FitLine(sTitleFit, titleR, "HOGWARTS LEGACY", sHuge.fontSize, Mathf.RoundToInt(40 * S));
        Text(titleR, "HOGWARTS LEGACY", sTitleFit, Gold, TextAnchor.MiddleLeft);
        // Подзаголовок в одну строку до превью героя справа.
        var subR = new Rect(96 * S, top + 110 * S, W - 560 * S - 96 * S - 30 * S, 60 * S);
        if (sLine == null) sLine = new GUIStyle(sBig);
        sLine.fontStyle = FontStyle.Bold;
        UIText.FitLine(sLine, subR, "мини-версия: 50 глав, 35 заклинаний, директор и Пятый Хранитель", sBig.fontSize, Mathf.RoundToInt(18 * S));
        Text(subR, "мини-версия: 50 глав, 35 заклинаний, директор и Пятый Хранитель", sLine, new Color(0.85f, 0.85f, 0.95f), TextAnchor.MiddleLeft);
        float pulse = 0.6f + 0.4f * Mathf.Sin(Time.unscaledTime * 3f);
        float enterY = top + 545 * S + 60 * S + sTiny.lineHeight + 14 * S;
        Text(new Rect(96 * S, enterY, W * 0.62f, sMed.lineHeight + 6 * S), "ENTER — новая игра · F9 — загрузить прогресс", sMed, new Color(1, 1, 1, pulse));
        if (sLine == null) sLine = new GUIStyle(sBig);
        UIText.FitLine(sLine, new Rect(0, 0, 145 * S, 40 * S), "Сложность:", sSmall.fontSize, Mathf.RoundToInt(12 * S));
        Text(new Rect(96 * S, top + 551 * S, 150 * S, 40 * S), "Сложность:", sLine, new Color(0.85f, 0.85f, 0.95f), TextAnchor.MiddleLeft);
        DifficultyRow(250 * S, top + 545 * S, true);
        // Выбор героя: мальчик или девочка.
        bool fem = GameManager.I.player.female;
        if (sLine == null) sLine = new GUIStyle(sBig);
        UIText.FitLine(sLine, new Rect(0, 0, 145 * S, 40 * S), "Твой герой:", sSmall.fontSize, Mathf.RoundToInt(12 * S));
        Text(new Rect(96 * S, top + 190 * S, 150 * S, 40 * S), "Твой герой:", sLine, new Color(0.85f, 0.85f, 0.95f), TextAnchor.MiddleLeft);
        string[] opts = { "Мальчик [1]", "Девочка [2]" };
        for (int i = 0; i < 2; i++)
        {
            var b = new Rect(250 * S + i * 250 * S, top + 180 * S, 230 * S, 60 * S);
            bool on = fem == (i == 1);
            Box(b, on ? new Color(0.55f, 0.42f, 0.15f, 0.9f) : Panel);
            if (on) Box(new Rect(b.x, b.yMax - 4 * S, b.width, 4 * S), Gold);
            if (sBtnFit == null) sBtnFit = new GUIStyle(sSmall);
            UIText.FitLine(sBtnFit, new Rect(0, 0, b.width - 12 * S, b.height), opts[i], sMed.fontSize, Mathf.RoundToInt(12 * S));
            Text(b, opts[i], sBtnFit, on ? Color.white : new Color(0.75f, 0.75f, 0.8f), TextAnchor.MiddleCenter);
            if (GUI.Button(b, GUIContent.none, GUIStyle.none)) PickGender(i == 1);
        }
        int skinRows = (PlayerController.SkinNames.Length + 3) / 4;
        Box(new Rect(86 * S, top + 245 * S, 870 * S, (55 + skinRows * 38) * S), new Color(0.035f, 0.045f, 0.075f, 1));
        Text(new Rect(96 * S, top + 250 * S, 800 * S, 35 * S), $"Скин героя ({PlayerController.SkinNames.Length}) · Q / E — переключить", sSmall, Gold);
        for (int i = 0; i < PlayerController.SkinNames.Length; i++)
        {
            var b = new Rect((96 + (i % 4) * 213) * S, top + (288 + (i / 4) * 38) * S, 205 * S, 34 * S);
            bool on = GameManager.I.player.skin == i;
            Box(b, on ? Gold : new Color(0.22f, 0.27f, 0.35f, 1));
            Box(new Rect(b.x + 2 * S, b.y + 2 * S, b.width - 4 * S, b.height - 4 * S),
                on ? new Color(0.35f, 0.23f, 0.065f, 1) : new Color(0.09f, 0.12f, 0.18f, 1));
            if (sLine2 == null) sLine2 = new GUIStyle(sSmall);
            UIText.FitLine(sLine2, new Rect(0, 0, b.width - 10 * S, b.height), PlayerController.SkinNames[i], sSmall.fontSize, Mathf.RoundToInt(11 * S));
            Text(b, PlayerController.SkinNames[i], sLine2, Color.white, TextAnchor.MiddleCenter);
            if (GUI.Button(b, GUIContent.none, GUIStyle.none)) PickSkin(i);
        }
        float setY = enterY + sMed.lineHeight + 14 * S;
        if (MenuButton(new Rect(96 * S, setY, 330 * S, 50 * S), "Настройки (F10)", false)) SettingsUI.Open();
        DrawHeroPreview(new Rect(W - 520 * S, H * 0.12f, 420 * S, 620 * S));
        // Таблица клавиш внизу; если крупный шрифт съел место — она начинается сразу под кнопкой настроек.
        float ctop = Mathf.Max(H - 215 * S, setY + 60 * S);
        var r = new Rect(90 * S, ctop, 1000 * S, Mathf.Max(110 * S, H - 20 * S - ctop));
        Box(r, Panel);
        ControlsGrid(new Rect(r.x + 16 * S, r.y + 10 * S, r.width - 32 * S, r.height - 20 * S), 4);
    }

    void DrawWorldUI(Camera cam, PlayerController pc)
    {
        var q = QuestManager.I;
        // NPC: имена и восклицательный знак над квестовым.
        foreach (var n in NPC.All)
        {
            float d = (n.transform.position - pc.transform.position).magnitude;
            bool quest = q != null && n.id == q.talkTarget;
            string side = SideQuests.I != null ? SideQuests.I.Indicator(n.id) : null;
            if (d > (quest || side != null ? 60f : 14f)) continue;
            if (!ToScreen(cam, n.transform.position + Vector3.up * 2.25f, out var p)) continue;
            if (d < 14f) Text(new Rect(p.x - 150 * S, p.y - 14 * S, 300 * S, 30 * S), n.displayName, sTiny, new Color(0.95f, 0.95f, 1f), TextAnchor.MiddleCenter);
            float bounce = Mathf.Sin(Time.unscaledTime * 4f) * 5f * S;
            if (quest)
                Text(new Rect(p.x - 30 * S, p.y - 70 * S + bounce, 60 * S, 60 * S), "!", sBig, Gold, TextAnchor.MiddleCenter);
            else if (side != null)
                Text(new Rect(p.x - 30 * S, p.y - 70 * S + bounce, 60 * S, 60 * S), side, sBig,
                    side == "!" ? new Color(0.5f, 1f, 0.6f) : new Color(0.5f, 0.8f, 1f), TextAnchor.MiddleCenter);
        }

        // Полоски здоровья врагов.
        foreach (var t in Targetable.All)
        {
            if (!t.Alive || t.isBoss) continue;
            float d = (t.transform.position - cam.transform.position).magnitude;
            if (d > 45f) continue;
            var e = t.GetComponent<Enemy>();
            if (e != null && !e.aggro && t.health.Frac >= 1f) continue;
            if (!ToScreen(cam, t.AimPoint + Vector3.up * 0.95f, out var p)) continue;
            float w = 90 * S;
            TextO(new Rect(p.x - 120 * S, p.y - 32 * S, 240 * S, 26 * S), t.displayName, sTiny, new Color(1f, 0.85f, 0.8f));
            Bar(new Rect(p.x - w / 2, p.y - 6 * S, w, 8 * S), t.health.Frac, new Color(0.85f, 0.15f, 0.12f), new Color(0, 0, 0, 0.6f));
            if (e != null && e.Telegraphing)
                TextO(new Rect(p.x - 30 * S, p.y - 80 * S, 60 * S, 50 * S), "!", sBig, e.TelegraphRed ? new Color(1f, 0.2f, 0.15f) : new Color(1f, 0.85f, 0.2f));
            string status = e == null ? null : e.Charmed ? "под Империо" : e.frozenT > 0f ? "заморожен" : e.crucioT > 0f ? "Круцио" : e.disarmT > 0f ? "обезоружен" : e.slowT > 0f ? "замедлен" : null;
            if (status != null)
                Text(new Rect(p.x - 80 * S, p.y + 4 * S, 160 * S, 24 * S), status, sTiny, e.Charmed ? new Color(0.95f, 0.95f, 0.5f) : new Color(0.7f, 0.9f, 1f), TextAnchor.MiddleCenter);
            else if (e != null && e.levitateT > 0f)
                Text(new Rect(p.x - 80 * S, p.y + 4 * S, 160 * S, 24 * S), "левитация", sTiny, new Color(1f, 0.95f, 0.5f), TextAnchor.MiddleCenter);
            else if (e != null && e.stunT > 0f)
                Text(new Rect(p.x - 80 * S, p.y + 4 * S, 160 * S, 24 * S), "оглушён", sTiny, new Color(0.6f, 0.85f, 1f), TextAnchor.MiddleCenter);
        }

        // Рамка цели.
        var tg = pc.caster.target;
        if (tg != null && GameState.Playing && ToScreen(cam, tg.AimPoint, out var tp))
        {
            float s = 26 * S, l = 10 * S, th = 3 * S;
            var c = new Color(1f, 0.9f, 0.5f, 0.9f);
            Box(new Rect(tp.x - s, tp.y - s, l, th), c); Box(new Rect(tp.x - s, tp.y - s, th, l), c);
            Box(new Rect(tp.x + s - l, tp.y - s, l, th), c); Box(new Rect(tp.x + s - th, tp.y - s, th, l), c);
            Box(new Rect(tp.x - s, tp.y + s - th, l, th), c); Box(new Rect(tp.x - s, tp.y + s - l, th, l), c);
            Box(new Rect(tp.x + s - l, tp.y + s - th, l, th), c); Box(new Rect(tp.x + s - th, tp.y + s - l, th, l), c);
        }

        // Чутьё опасности над головой.
        if ((ThreatSense.Red || ThreatSense.Yellow) && ToScreen(cam, pc.transform.position + Vector3.up * 2.3f, out var hp))
        {
            var c = ThreatSense.Red ? new Color(1f, 0.15f, 0.1f) : new Color(1f, 0.85f, 0.15f);
            c.a = 0.7f + 0.3f * Mathf.Sin(Time.time * 20f);
            TextO(new Rect(hp.x - 50 * S, hp.y - 60 * S, 100 * S, 60 * S), "!!", sBig, c);
        }

        // Всплывающий урон.
        for (int i = floaters.Count - 1; i >= 0; i--)
        {
            var f = floaters[i];
            float age = Time.unscaledTime - f.t;
            if (age > 1.1f) { floaters.RemoveAt(i); continue; }
            if (!ToScreen(cam, f.pos + Vector3.up * age * 1.2f, out var fp)) continue;
            var c = f.color;
            c.a = 1f - age / 1.1f;
            TextO(new Rect(fp.x - 100 * S, fp.y - 20 * S, 200 * S, 40 * S), f.text, sMed, c);
        }

        // Прицел и счётчик комбо базовой атаки.
        if (GameState.Playing && !pc.onBroom)
        {
            var impact = pc.caster.WandImpact(out bool validHit, out bool blocked);
            if (ToScreen(cam, impact, out var aimScreen))
            {
                var color = blocked ? new Color(1f, 0.35f, 0.25f) : validHit ? new Color(0.4f, 1f, 0.5f) : Color.white;
                float gap = 4 * S, arm = 7 * S, thick = 2 * S;
                Box(new Rect(aimScreen.x - gap - arm, aimScreen.y - S, arm, thick), color);
                Box(new Rect(aimScreen.x + gap, aimScreen.y - S, arm, thick), color);
                Box(new Rect(aimScreen.x - S, aimScreen.y - gap - arm, thick, arm), color);
                Box(new Rect(aimScreen.x - S, aimScreen.y + gap, thick, arm), color);
                Box(new Rect(aimScreen.x - S, aimScreen.y - S, thick, thick), color);
            }
            int combo = pc.caster.Combo;
            if (combo > 0)
            {
                int k = (combo - 1) % 3 + 1;
                for (int i = 0; i < 3; i++)
                    Box(new Rect(Screen.width / 2f - 16 * S + i * 12 * S, Screen.height / 2f + 14 * S, 8 * S, 4 * S),
                        i < k ? (k == 3 ? new Color(1f, 0.6f, 0.2f) : new Color(1f, 0.9f, 0.5f)) : new Color(1, 1, 1, 0.25f));
            }
        }
    }

    void DrawPlayerHUD(PlayerController pc)
    {
        float H = Screen.height, W = Screen.width;
        var q = QuestManager.I;

        // Панель заклинаний — считаем заранее, чтобы левый блок не залезал на неё.
        var caster = pc.caster;
        int n = 7;
        float sw = 104 * S, gap = 8 * S, total = n * sw + (n - 1) * gap;
        float sx = (W - total) / 2f, sy = H - sw - 30 * S;

        // Левый нижний блок, снизу вверх: древняя магия → здоровье → опыт → зелья → галлеоны → факультет → баффы.
        // Высота каждой строки берётся из шрифта, поэтому при любом размере шрифта строки не налезают друг на друга.
        float x = 26 * S;
        float colW = Mathf.Min(470 * S, sx - x - 16 * S);
        float lhT = sTiny.lineHeight + 3 * S, lhS = sSmall.lineHeight + 3 * S;
        float bottom = H - 12 * S, y = bottom;
        var inv = pc.inventory;
        var lines = new System.Collections.Generic.List<System.Action>();
        if (pc.ancientUnlocked)
        {
            bool full = pc.ancient >= 100f;
            var c = full ? Color.Lerp(new Color(0.3f, 0.7f, 1f), Color.white, 0.5f + 0.5f * Mathf.Sin(Time.time * 6f)) : new Color(0.3f, 0.7f, 1f);
            y -= lhT; float ty = y;
            lines.Add(() => Text(new Rect(x, ty, colW, lhT), full ? "Древняя магия готова — [F]" : "Древняя магия", sTiny, c));
            y -= 12 * S; float by = y;
            lines.Add(() => Bar(new Rect(x, by, colW, 9 * S), pc.ancient / 100f, c, new Color(0, 0, 0, 0.6f)));
            y -= 6 * S;
        }
        float hpH = Mathf.Max(24 * S, lhT);
        y -= hpH; float hy = y;
        lines.Add(() =>
        {
            Bar(new Rect(x, hy, colW, hpH), pc.health.Frac, new Color(0.75f, 0.12f, 0.12f), new Color(0, 0, 0, 0.6f));
            Text(new Rect(x, hy, colW, hpH), $"{Mathf.CeilToInt(pc.health.current)} / {pc.health.max}", sTiny, Color.white, TextAnchor.MiddleCenter);
        });
        var prog = Progression.I;
        if (prog != null)
        {
            var xc = new Color(0.55f, 0.8f, 1f);
            y -= 10 * S; float xy = y;
            lines.Add(() => Bar(new Rect(x, xy, colW, 6 * S), prog.Frac, xc, new Color(0, 0, 0, 0.6f)));
            y -= lhT + 2 * S; float ly = y;
            lines.Add(() => Text(new Rect(x, ly, colW, lhT), prog.level >= Progression.MaxLevel ? $"Уровень {prog.level} (максимум)" : $"Уровень {prog.level}   ·   опыт {prog.xp}/{prog.XpToNext}", sTiny, xc));
        }

        var sb = new System.Text.StringBuilder();
        foreach (var (pid, key) in Inventory.PotionKeys)
        {
            int cnt = inv.potions[pid];
            if (!inv.InfinitePotions && cnt <= 0 && pid != "wiggenweld") continue;
            if (sb.Length > 0) sb.Append("   ");
            sb.Append(ItemDB.Get(pid).name.Replace("Зелье ", "").Replace("зелье", "").Trim()).Append(' ').Append(inv.InfinitePotions ? "∞" : cnt.ToString()).Append(" [").Append(key).Append(']');
        }
        if (inv.InfinitePotions) sb.Append("   ·   все сразу [X]");
        string potionText = sb.ToString();
        float potH = sTiny.CalcHeight(new GUIContent(potionText), colW);
        y -= potH + 4 * S; float py = y;
        lines.Add(() => Text(new Rect(x, py, colW, potH), potionText, sTiny, new Color(0.6f, 1f, 0.6f)));

        string gold = $"Галлеоны: {inv.galleons}" + (pc.hasBroom ? "   Метла [B]" : "") + "   Инвентарь [I]";
        float goldH = sSmall.CalcHeight(new GUIContent(gold), colW);
        y -= goldH + 2 * S; float gy = y;
        lines.Add(() => Text(new Rect(x, gy, colW, goldH), gold, sSmall, new Color(1f, 0.85f, 0.35f)));
        y -= lhS; float fy = y;
        lines.Add(() => Text(new Rect(x, fy, colW, lhS), q != null && q.house >= 0 ? Houses.Names[q.house] : "Без факультета", sSmall,
            q != null && q.house >= 0 ? Color.Lerp(Houses.Main[q.house], Color.white, 0.35f) : new Color(0.8f, 0.8f, 0.8f)));

        string buffs = (inv.maximaT > 0 ? $"Максима {inv.maximaT:0}с  " : "") + (inv.edurusT > 0 ? $"Эдурус {inv.edurusT:0}с  " : "")
            + (inv.focusT > 0 ? $"Фокус {inv.focusT:0}с  " : "") + (inv.invisT > 0 ? $"Невидимость {inv.invisT:0}с  " : "")
            + (inv.regenT > 0 ? $"Рябина {inv.regenT:0}с  " : "") + (inv.felixT > 0 ? $"Феликс {inv.felixT:0}с" : "");
        if (buffs.Length > 0)
        {
            float bh = sTiny.CalcHeight(new GUIContent(buffs), colW);
            y -= bh + 2 * S; float bby = y;
            lines.Add(() => Text(new Rect(x, bby, colW, bh), buffs, sTiny, new Color(1f, 0.7f, 0.5f)));
        }
        // Полупрозрачная подложка под всем блоком: текст читается на светлой земле и в снегу.
        Box(new Rect(x - 10 * S, y - 6 * S, colW + 20 * S, bottom - y + 12 * S), new Color(0.02f, 0.02f, 0.05f, 0.45f));
        foreach (var l in lines) l();
        DrawSlot(new Rect(sx, sy, sw, sw), "ЛКМ", "Базовое", SpellCaster.BasicColor, true, caster.basicCd, 0.38f);
        for (int i = 0; i < 4; i++)
        {
            var s = caster.PageSlot(i);
            var r = new Rect(sx + (i + 1) * (sw + gap), sy, sw, sw);
            if (s != null) DrawSlot(r, (i + 1).ToString(), s.pending ? "В полёте…" : s.name, s.color, true, s.cd, s.cooldown);
            else DrawSlot(r, (i + 1).ToString(), "пусто", Color.gray, false, 0, 1);
        }
        DrawSetBar(new Rect(sx + sw + gap, sy - 40 * S * Mathf.Lerp(1f, GameSettings.FontScale, 0.7f), 4 * sw + 3 * gap, 34 * S * Mathf.Lerp(1f, GameSettings.FontScale, 0.7f)), caster);
        var prot = new Rect(sx + 5 * (sw + gap), sy, sw, sw);
        DrawSlot(prot, "Q", caster.protegoLearned ? "Протего" : "закрыто", new Color(0.45f, 0.75f, 1f), caster.protegoLearned, 0, 1);
        if (caster.ShieldActive) Box(new Rect(prot.x, prot.y + prot.height - 5 * S, prot.width, 5 * S), new Color(0.5f, 0.85f, 1f));
        DrawSlot(new Rect(sx + 6 * (sw + gap), sy, sw, sw), "F", pc.ancientUnlocked ? "Древняя" : "закрыто", new Color(0.4f, 0.85f, 1f), pc.ancientUnlocked,
            pc.ancientUnlocked ? (100f - pc.ancient) / 100f : 0, 1f, pc.ancientUnlocked && pc.ancient < 100f);

        // Подсказка "поговорить".
        if (pc.nearbyNpc != null && GameState.Playing)
            Text(new Rect(0, H * 0.64f, W, 40 * S), (pc.nearbyNpc.shopId != null && pc.nearbyNpc.id != q.talkTarget ? "[E] Торговать — " : "[E] Говорить — ") + pc.nearbyNpc.displayName, sMed, Gold, TextAnchor.MiddleCenter);
        else if (LockedVault.Nearby(pc.transform.position) != null && GameState.Playing)
            Text(new Rect(0, H * 0.64f, W, 40 * S), pc.alohomora ? "[E] Алохомора — открыть дверь" : "Заперто — нужна Алохомора", sMed,
                pc.alohomora ? Gold : new Color(1f, 0.6f, 0.4f), TextAnchor.MiddleCenter);
        else if (pc.nearbyChest != null && GameState.Playing)
            Text(new Rect(0, H * 0.64f, W, 40 * S), "[E] Открыть сундук", sMed, Gold, TextAnchor.MiddleCenter);

        // Шкала здоровья босса.
        foreach (var t in Targetable.All)
        {
            if (!BossBarVisible(t)) continue;
            float bw = 760 * S;
            var r = new Rect((W - bw) / 2f, 60 * S, bw, 22 * S);
            Text(new Rect(0, 18 * S, W, 40 * S), t.displayName.ToUpper(), sMed, new Color(1f, 0.6f, 0.5f), TextAnchor.MiddleCenter);
            Bar(r, t.health.Frac, new Color(0.8f, 0.15f, 0.1f), new Color(0, 0, 0, 0.7f));
        }
    }

    // Шкала босса видна только рядом с ним, а не через полкарты.
    public static bool BossBarVisible(Targetable t)
    {
        if (t == null || !t.isBoss || !t.Alive || GameManager.I == null || GameManager.I.player == null) return false;
        return (t.transform.position - GameManager.I.player.transform.position).magnitude < 90f;
    }

    void DrawClock()
    {
        if (DayNight.I == null) return;
        var dn = DayNight.I;
        var c = dn.IsNight ? new Color(0.7f, 0.8f, 1f) : new Color(1f, 0.92f, 0.7f);
        // Под мини-картой: она масштабируется вместе с размером шрифта.
        float k = Mathf.Max(0.6f, Screen.height / 1080f) * GameSettings.FontScale;
        Text(new Rect(16 * k, 258 * k, 460 * k, 30 * k), dn.ClockText() + "   [T] ждать", sTiny, c);
    }

    // Набор над ячейками 1–4: номер, подсказка и точки всех 12 наборов (золотая — текущий, белые — заполненные).
    void DrawSetBar(Rect r, SpellCaster caster)
    {
        Box(r, new Color(0.03f, 0.03f, 0.06f, 0.7f));
        Text(new Rect(r.x + 10 * S, r.y, r.width * 0.55f, r.height), $"Набор {caster.page + 1}  ·  Tab", sTiny, Gold, TextAnchor.MiddleLeft);
        float d = 9 * S, g = 5 * S, x = r.xMax - 10 * S - SpellCaster.SetCount * (d + g);
        for (int i = 0; i < SpellCaster.SetCount; i++)
        {
            bool used = caster.SetUsed(i), cur = caster.page == i;
            var c = cur ? Gold : used ? new Color(0.85f, 0.88f, 0.95f) : new Color(1, 1, 1, 0.18f);
            float k = cur ? 1.4f : 1f;
            Box(new Rect(x + i * (d + g) - (k - 1) * d / 2, r.center.y - d * k / 2, d * k, d * k), c);
        }
    }

    GUIStyle sFit, sLine, sLine2, sBtnFit, sTitleFit;

    // Имя заклинания целиком: шрифт уменьшается, пока текст не влезет в ячейку.
    void FitText(Rect r, string t, Color c, GUIStyle baseStyle)
    {
        if (sFit == null) sFit = new GUIStyle(baseStyle);
        sFit.fontStyle = FontStyle.Bold;
        UIText.Fit(sFit, r, t, baseStyle.fontSize, Mathf.RoundToInt(11 * S));
        Text(r, t, sFit, c, TextAnchor.MiddleCenter);
    }

    void DrawSlot(Rect r, string key, string name, Color color, bool learned, float cd, float maxCd, bool chargeMode = false)
    {
        // Рамка цвета заклинания, лёгкий оттенок фона и белое имя: читается на любом фоне и с любым цветом чар.
        var c = learned ? color : new Color(0.35f, 0.35f, 0.38f);
        Box(r, learned ? new Color(c.r * 0.8f, c.g * 0.8f, c.b * 0.8f, 0.95f) : new Color(0.25f, 0.25f, 0.28f, 0.8f));
        var inner = new Rect(r.x + 2 * S, r.y + 2 * S, r.width - 4 * S, r.height - 4 * S);
        Box(inner, learned ? Color.Lerp(new Color(0.03f, 0.03f, 0.06f, 0.92f), new Color(c.r, c.g, c.b, 0.92f), 0.16f) : new Color(0.04f, 0.04f, 0.07f, 0.8f));
        Box(new Rect(inner.x, inner.y, inner.width, 6 * S), c);
        Text(new Rect(r.x + 8 * S, r.y + 8 * S, r.width, 28 * S), key, sSmall, learned ? Color.white : new Color(0.55f, 0.55f, 0.6f));
        FitText(new Rect(inner.x + 4 * S, r.y + r.height * 0.42f, inner.width - 8 * S, r.height * 0.4f), name, learned ? Color.white : new Color(0.5f, 0.5f, 0.55f), sTiny);
        if (learned && cd > 0f)
        {
            float k = Mathf.Clamp01(cd / maxCd);
            Box(new Rect(r.x, r.y + r.height * (1 - k), r.width, r.height * k), new Color(0, 0, 0, 0.6f));
            if (!chargeMode && maxCd > 1f)
                Text(new Rect(r.x, r.y + r.height * 0.62f, r.width, 30 * S), cd.ToString("0.0"), sSmall, Color.white, TextAnchor.MiddleCenter);
        }
    }

    void DrawQuest(Camera cam)
    {
        var q = QuestManager.I;
        if (q == null) return;
        float W = Screen.width, H = Screen.height;
        float w = 470 * S;
        var r = new Rect(W - w - 30 * S, 30 * S, w, 150 * S);
        float objH = sSmall.CalcHeight(new GUIContent(q.objective), w - 30 * S);
        float F = GameSettings.FontScale, titleH = sMed.CalcHeight(new GUIContent(q.title), w - 30 * S);
        r.height = 24 * S + titleH + objH + (string.IsNullOrEmpty(q.progress) ? 0 : 30 * S * F);
        Box(r, Panel);
        Box(new Rect(r.x, r.y, 4 * S, r.height), Gold);
        Text(new Rect(r.x + 16 * S, r.y + 8 * S, w - 30 * S, titleH), q.title, sMed, Gold);
        Text(new Rect(r.x + 16 * S, r.y + 12 * S + titleH, w - 30 * S, objH), q.objective, sSmall, Color.white);
        if (!string.IsNullOrEmpty(q.progress))
            Text(new Rect(r.x + 16 * S, r.y + 14 * S + titleH + objH, w - 30 * S, 28 * S * F), q.progress, sSmall, new Color(0.7f, 0.9f, 1f));

        // Поручения не мешают сюжету: показываем только отслеживаемое и счётчик остальных; [Z] переключает фокус.
        var sq = SideQuests.I;
        bool mainFocus = sq == null || sq.tracked == null;
        if (!mainFocus) Box(new Rect(r.x, r.y, w, r.height), new Color(0, 0, 0, 0.35f));
        if (sq != null)
        {
            float y = r.yMax + 8 * S;
            var open = sq.Open;
            var s = sq.tracked;
            if (s != null)
            {
                float l1 = sTiny.CalcHeight(new GUIContent("Поручение: " + s.title), w - 20 * S), l2 = sTiny.CalcHeight(new GUIContent(s.desc + "  " + s.Progress), w - 20 * S);
                var sr = new Rect(r.x, y, w, l1 + l2 + 8 * S);
                Box(sr, new Color(0.04f, 0.06f, 0.1f, 0.75f));
                Box(new Rect(sr.x, sr.y, 4 * S, sr.height), new Color(0.5f, 0.8f, 1f));
                Text(new Rect(sr.x + 14 * S, sr.y + 3 * S, w - 20 * S, l1), "Поручение: " + s.title, sTiny, s.state == SQState.Ready ? new Color(0.5f, 1f, 0.6f) : new Color(0.75f, 0.88f, 1f));
                Text(new Rect(sr.x + 14 * S, sr.y + 3 * S + l1, w - 20 * S, l2), s.desc + "  " + s.Progress, sTiny, new Color(0.8f, 0.8f, 0.85f));
                y += sr.height + 6 * S;
            }
            if (open.Count > 0)
                Text(new Rect(r.x + 4 * S, y, w, 30 * S * F), (mainFocus ? $"Поручений: {open.Count}" : "Сюжет — в фоне") + "  ·  [Z] сменить задание  ·  [O] журнал", sTiny, new Color(0.7f, 0.75f, 0.85f));
            var rt = sq.RaceTimer() ?? sq.LessonTimer();
            if (rt != null) Text(new Rect(0, 150 * S, W, 40 * S), rt, sBig, new Color(1f, 0.85f, 0.4f), TextAnchor.MiddleCenter);
            if (!mainFocus)
            {
                var tm = sq.TrackedMarker();
                if (tm.HasValue && GameState.Playing) DrawMarker(cam, tm.Value, new Color(0.5f, 0.8f, 1f));
                return;
            }
        }

        if (!q.hasMarker || !GameState.Playing) return;
        DrawMarker(cam, q.markerPos, Gold);
    }

    void DrawMarker(Camera cam, Vector3 target, Color col)
    {
        float W = Screen.width, H = Screen.height;
        var gm = GameManager.I;
        var world = target + Vector3.up * 2.5f;
        var sp = cam.WorldToScreenPoint(world);
        var p = new Vector2(sp.x, H - sp.y);
        bool behind = sp.z < 0f;
        if (behind) p = new Vector2(W - p.x, H - p.y);
        float m = 50 * S;
        var c = new Vector2(W / 2f, H / 2f);
        if (behind || p.x < m || p.x > W - m || p.y < m || p.y > H - m)
        {
            var d = p - c;
            if (d.sqrMagnitude < 1f) d = Vector2.up;
            float k = Mathf.Min((W / 2f - m) / Mathf.Max(1e-3f, Mathf.Abs(d.x)), (H / 2f - m) / Mathf.Max(1e-3f, Mathf.Abs(d.y)));
            p = c + d * k;
        }
        float s = 18 * S;
        var mat = GUI.matrix;
        GUIUtility.RotateAroundPivot(45, p);
        Box(new Rect(p.x - s / 2 - 2 * S, p.y - s / 2 - 2 * S, s + 4 * S, s + 4 * S), new Color(0, 0, 0, 0.6f));
        Box(new Rect(p.x - s / 2, p.y - s / 2, s, s), col);
        GUI.matrix = mat;
        float dist = (target - gm.player.transform.position).magnitude;
        Text(new Rect(p.x - 60 * S, p.y + 14 * S, 120 * S, 26 * S), Mathf.RoundToInt(dist) + " м", sTiny, col, TextAnchor.MiddleCenter);
    }

    void DrawToasts()
    {
        float y = 200 * S;
        for (int i = 0; i < toasts.Count; i++)
        {
            var t = toasts[i];
            float age = Time.unscaledTime - t.t;
            if (age > 4f) { toasts.RemoveAt(i); i--; continue; }
            var c = t.color;
            c.a = Mathf.Clamp01(4f - age) * Mathf.Clamp01(age * 5f);
            float h = Mathf.Max(44 * S, sMed.CalcHeight(new GUIContent(t.text), Screen.width * 0.38f) + 8 * S);
            var r = new Rect(Screen.width * 0.3f, y, Screen.width * 0.38f, h);
            Box(r, new Color(0, 0, 0, 0.45f * c.a));
            Text(r, t.text, sMed, c, TextAnchor.MiddleCenter);
            y += h + 6 * S;
        }
    }

    void DrawHurt(PlayerController pc)
    {
        float cold = Mathf.Clamp01(1f - (Time.time - Enemy.ColdTime) / 0.8f) * 0.28f;
        if (cold > 0.001f)
        {
            float W0 = Screen.width, H0 = Screen.height, b0 = 110 * S;
            var cc = new Color(0.55f, 0.75f, 1f, cold);
            Box(new Rect(0, 0, W0, b0), cc); Box(new Rect(0, H0 - b0, W0, b0), cc);
            Box(new Rect(0, 0, b0, H0), cc); Box(new Rect(W0 - b0, 0, b0, H0), cc);
        }
        float a = Mathf.Clamp01(1f - (Time.time - pc.lastHurt) / 0.4f) * 0.3f;
        if (pc.health.Frac < 0.25f && !pc.health.Dead) a = Mathf.Max(a, 0.12f + 0.08f * Mathf.Sin(Time.time * 5f));
        if (a <= 0.001f) return;
        float W = Screen.width, H = Screen.height, b = 70 * S;
        var c = new Color(0.8f, 0f, 0f, a);
        Box(new Rect(0, 0, W, b), c); Box(new Rect(0, H - b, W, b), c);
        Box(new Rect(0, 0, b, H), c); Box(new Rect(W - b, 0, b, H), c);
    }

    void DrawDialogue()
    {
        float W = Screen.width, H = Screen.height;
        var line = Dialogue.Current;
        var choices = Dialogue.Choices;
        // Высота окна — по тексту реплики и числу вариантов, чтобы варианты не ложились на текст.
        float w = W * 0.72f, tw = w - 60 * S;
        float whoH = sMed.lineHeight + 6 * S, textH = sSmall.CalcHeight(new GUIContent(line.text), tw);
        float choiceH = Mathf.Max(44 * S, sMed.lineHeight + 10 * S);
        float h = 18 * S + whoH + 6 * S + textH + (choices != null ? 14 * S + choices.Length * (choiceH + 6 * S) + 10 * S : 16 * S + sTiny.lineHeight + 14 * S);
        h = Mathf.Min(h, H - 60 * S);
        var r = new Rect(W * 0.14f, H - h - 40 * S, w, h);
        Box(r, new Color(0.03f, 0.03f, 0.07f, 0.96f));
        Box(new Rect(r.x, r.y, r.width, 4 * S), Gold);
        Text(new Rect(r.x + 30 * S, r.y + 18 * S, tw, whoH), line.who, sMed, Gold);
        float ty = r.y + 18 * S + whoH + 6 * S;
        Text(new Rect(r.x + 30 * S, ty, tw, textH), line.text, sSmall, Color.white);
        if (choices == null)
        {
            Text(new Rect(r.x, r.yMax - sTiny.lineHeight - 12 * S, r.width - 30 * S, sTiny.lineHeight + 4 * S), "[Пробел] далее", sTiny, new Color(0.7f, 0.7f, 0.8f), TextAnchor.MiddleRight);
            return;
        }
        float cy = ty + textH + 14 * S;
        for (int i = 0; i < choices.Length; i++)
        {
            var cr = new Rect(r.x + 30 * S, cy + i * (choiceH + 6 * S), Mathf.Min(tw, 900 * S), choiceH);
            bool hover = cr.Contains(Event.current.mousePosition);
            Box(cr, hover ? new Color(1f, 1f, 1f, 0.15f) : new Color(1f, 1f, 1f, 0.05f));
            var col = i < Houses.Main.Length ? Color.Lerp(Houses.Main[i], Color.white, 0.45f) : Color.white;
            string label = $"[{i + 1}]  {choices[i]}";
            if (sLine2 == null) sLine2 = new GUIStyle(sSmall);
            UIText.FitLine(sLine2, new Rect(0, 0, cr.width - 28 * S, cr.height), label, sMed.fontSize, Mathf.RoundToInt(12 * S));
            Text(new Rect(cr.x + 14 * S, cr.y, cr.width - 20 * S, cr.height), label, sLine2, col, TextAnchor.MiddleLeft);
            if (Event.current.type == EventType.MouseDown && hover) { Dialogue.Pick(i); Event.current.Use(); return; }
        }
    }

    // Клавиши для паузы и титульного экрана: таблица «клавиша — действие» вместо сплошного текста.
    public static readonly (string key, string what)[] Keys =
    {
        ("WASD", "движение"), ("Shift", "бег"), ("Пробел", "прыжок"), ("Ctrl", "перекат"),
        ("ЛКМ", "базовое заклинание"), ("1–4", "заклинания набора"), ("Tab / Shift+Tab", "сменить набор"), ("C", "книга наборов"),
        ("Q", "Протего"), ("F", "Древняя магия"), ("H G J K L N M U", "зелья"), ("X", "все зелья (бездонная сумка)"),
        ("E", "взаимодействие"), ("B", "метла / сойти"), ("I", "инвентарь"), ("V", "карта"),
        ("O", "журнал"), ("Z", "сменить задание"), ("T", "промотать время"), ("F5 / F9", "сохранить / загрузить"),
        ("F10", "настройки"), ("Esc", "пауза"),
    };

    void ControlsGrid(Rect r, int cols)
    {
        int rows = (Keys.Length + cols - 1) / cols;
        float rowH = r.height / rows, colW = r.width / cols, keyW = colW * 0.42f;
        for (int i = 0; i < Keys.Length; i++)
        {
            int col = i / rows, row = i % rows;
            var cell = new Rect(r.x + col * colW, r.y + row * rowH, colW, rowH);
            var kr = new Rect(cell.x, cell.y + 2 * S, keyW - 8 * S, rowH - 4 * S);
            Box(kr, new Color(1f, 1f, 1f, 0.08f));
            if (sFit == null) sFit = new GUIStyle(sTiny);
            sFit.fontStyle = FontStyle.Bold;
            UIText.Fit(sFit, new Rect(kr.x + 4 * S, kr.y, kr.width - 8 * S, kr.height), Keys[i].key, sTiny.fontSize, Mathf.RoundToInt(11 * S));
            Text(kr, Keys[i].key, sFit, Gold, TextAnchor.MiddleCenter);
            sFit.wordWrap = false;
            UIText.Fit(sFit, new Rect(0, 0, colW - keyW - 6 * S, rowH), Keys[i].what, sTiny.fontSize, Mathf.RoundToInt(11 * S));
            sFit.fontStyle = FontStyle.Normal;
            Text(new Rect(cell.x + keyW, cell.y, colW - keyW - 6 * S, rowH), Keys[i].what, sFit, new Color(0.9f, 0.9f, 0.95f), TextAnchor.MiddleLeft);
        }
    }

    void DrawPause()
    {
        float W = Screen.width, H = Screen.height;
        Box(new Rect(0, 0, W, H), new Color(0, 0, 0, 0.65f));
        var panel = new Rect(W / 2 - 760 * S, Mathf.Max(10 * S, H / 2 - 420 * S), 1520 * S, Mathf.Min(840 * S, H - 20 * S));
        Box(panel, new Color(0.05f, 0.045f, 0.075f, 0.96f));
        Box(new Rect(panel.x, panel.y, panel.width, 5 * S), Gold);
        Text(new Rect(panel.x + 40 * S, panel.y + 14 * S, 600 * S, 70 * S), "ПАУЗА", sBig, Gold, TextAnchor.MiddleLeft);
        var bw = 470 * S;
        float bx = panel.x + 40 * S, by = panel.y + 100 * S, step = 66 * S;
        if (MenuButton(new Rect(bx, by, bw, 56 * S), "Продолжить (Esc)", true)) GameState.Set(GameMode.Play);
        if (MenuButton(new Rect(bx, by + step, bw, 56 * S), "Настройки (F10)", false)) SettingsUI.Open();
        if (MenuButton(new Rect(bx, by + step * 2, bw, 56 * S), "Наборы заклинаний (C)", false)) SpellbookUI.Open();
        if (MenuButton(new Rect(bx, by + step * 3, bw, 56 * S), "+1 000 000 галлеонов", false))
            GameManager.I.player.inventory.Cheat();
        if (MenuButton(new Rect(bx, by + step * 4, bw, 56 * S), "Выйти из игры", false))
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }
        float cx = bx + bw + 50 * S, cw = panel.xMax - 40 * S - cx;
        Text(new Rect(cx, panel.y + 100 * S - 46 * S, cw, 40 * S), "Управление", sMed, Gold);
        ControlsGrid(new Rect(cx, by, cw, step * 5 - 10 * S), 2);
        float dy = by + step * 5 + 30 * S;
        Text(new Rect(bx, dy, 900 * S, 36 * S), "Сложность (можно менять в любой момент):", sSmall, new Color(0.85f, 0.85f, 0.95f));
        DifficultyRow(bx, dy + 42 * S, false);
    }

    // Крупная кнопка меню в стиле игры (стандартная кнопка Unity с мелким шрифтом плохо читалась).
    bool MenuButton(Rect r, string text, bool primary)
    {
        bool hover = r.Contains(Event.current.mousePosition);
        Box(r, primary ? new Color(0.55f, 0.42f, 0.15f, hover ? 1f : 0.9f) : new Color(0.12f, 0.14f, 0.2f, hover ? 1f : 0.92f));
        Box(new Rect(r.x, r.yMax - 3 * S, r.width, 3 * S), primary ? Gold : new Color(0.5f, 0.55f, 0.7f));
        if (sBtnFit == null) sBtnFit = new GUIStyle(sSmall);
        UIText.FitLine(sBtnFit, new Rect(0, 0, r.width - 16 * S, r.height), text, sSmall.fontSize, Mathf.RoundToInt(11 * S));
        Text(r, text, sBtnFit, Color.white, TextAnchor.MiddleCenter);
        return GUI.Button(r, GUIContent.none, GUIStyle.none);
    }

    void DrawDead()
    {
        float W = Screen.width, H = Screen.height;
        Box(new Rect(0, 0, W, H), new Color(0.25f, 0f, 0f, 0.6f));
        Text(new Rect(0, H * 0.35f, W, 110 * S), "ТЫ ПОВЕРЖЕН", sHuge, new Color(1f, 0.4f, 0.35f), TextAnchor.MiddleCenter);
        Text(new Rect(0, H * 0.35f + 120 * S, W, 50 * S), "[Enter] — вернуться к последней точке", sMed, Color.white, TextAnchor.MiddleCenter);
    }

    void DrawVictory()
    {
        var q = QuestManager.I;
        float W = Screen.width, H = Screen.height;
        Box(new Rect(0, 0, W, H), new Color(0.02f, 0.02f, 0.06f, 0.55f));
        Text(new Rect(0, H * 0.2f, W, 120 * S), "ПОБЕДА!", sHuge, Gold, TextAnchor.MiddleCenter);
        Text(new Rect(0, H * 0.2f + 120 * S, W, 60 * S), q.victoryLine, sBig, Color.white, TextAnchor.MiddleCenter);
        int sec = Mathf.RoundToInt(q.playTime);
        string stats = $"Факультет: {(q.house >= 0 ? Houses.Names[q.house] : "—")}\n" +
                       $"Время: {sec / 60}:{sec % 60:00}\n" +
                       $"Повержено врагов: {q.enemiesDefeated}\n" +
                       $"Заработано галлеонов: {GameManager.I.player.inventory.earnedTotal}\n" +
                       $"Страниц путеводителя: {q.pages}/{QuestManager.TotalPages}";
        Text(new Rect(0, H * 0.45f, W, 200 * S), stats, sMed, new Color(0.85f, 0.9f, 1f), TextAnchor.UpperCenter);
        Text(new Rect(0, H * 0.78f, W, 50 * S), "[Enter] — свободная прогулка по миру", sMed, new Color(1, 1, 1, 0.6f + 0.4f * Mathf.Sin(Time.unscaledTime * 3f)), TextAnchor.MiddleCenter);
    }
}
