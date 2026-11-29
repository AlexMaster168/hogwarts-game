using UnityEngine;

// Окно лавки и инвентаря (I). Игра на паузе, курсор свободен.
public class ShopUI : MonoBehaviour
{
    public static ShopUI I;
    public static int ChangedFrame = -1;
    string shopId;
    GUIStyle sTitle, sName, sText, sSmall, sBtn;
    int styleH = -1;
    float S;
    Texture2D white;
    Vector2 shopScroll, inventoryScroll;
    float shopContentH = 1000, invContentH = 1000;

    static readonly Color Gold = new(1f, 0.83f, 0.45f);

    void Awake()
    {
        I = this;
        useGUILayout = false;
        white = Texture2D.whiteTexture;
    }

    public static void Open(string id, bool lastItem = false)
    {
        I.shopId = id;
        I.shopScroll = lastItem ? new Vector2(0, 100000) : Vector2.zero;
        ChangedFrame = Time.frameCount;
        SFX.Play("book", 0.6f);
        GameState.Set(GameMode.Shop);
    }

    public static void OpenInventory()
    {
        ChangedFrame = Time.frameCount;
        SFX.Play("book", 0.6f);
        GameState.Set(GameMode.Inventory);
    }

    static void Close()
    {
        ChangedFrame = Time.frameCount;
        SFX.Play("click", 0.4f);
        GameState.Set(GameMode.Play);
    }

    void Update()
    {
        if (ChangedFrame == Time.frameCount) return;
        switch (GameState.Mode)
        {
            case GameMode.Play:
                if (Input.GetKeyDown(KeyCode.I)) OpenInventory();
                break;
            case GameMode.Shop:
                if (Input.GetKeyDown(KeyCode.Escape) || Input.GetKeyDown(KeyCode.E)) Close();
                break;
            case GameMode.Inventory:
                if (Input.GetKeyDown(KeyCode.Escape) || Input.GetKeyDown(KeyCode.I)) Close();
                break;
        }
    }

    void Styles()
    {
        int key = Screen.height * 10 + GameSettings.Font;
        if (styleH == key && sText != null) return;
        styleH = key;
        S = Mathf.Max(0.5f, Screen.height / 1080f);
        float f = GameSettings.FontScale;
        sTitle = new GUIStyle(GUI.skin.label) { fontSize = (int)(40 * S * f), fontStyle = FontStyle.Bold };
        sName = new GUIStyle(GUI.skin.label) { fontSize = (int)(25 * S * f), fontStyle = FontStyle.Bold };
        sText = new GUIStyle(GUI.skin.label) { fontSize = (int)(20 * S * f), wordWrap = true };
        sSmall = new GUIStyle(GUI.skin.label) { fontSize = (int)(17 * S * f), wordWrap = true };
        sBtn = new GUIStyle(GUI.skin.button) { fontSize = (int)(20 * S * Mathf.Min(f, 1.2f)), fontStyle = FontStyle.Bold };
    }

    void Box(Rect r, Color c)
    {
        var o = GUI.color;
        GUI.color = c;
        GUI.DrawTexture(r, white);
        GUI.color = o;
    }

    void Label(Rect r, string t, GUIStyle s, Color c, TextAnchor a = TextAnchor.UpperLeft)
    {
        s.alignment = a;
        r = Grow(r, t, s, a);
        s.normal.textColor = c;
        GUI.Label(r, t, s);
    }


    // Крупный шрифт не обрезается: если текст выше прямоугольника, прямоугольник растёт (по центру — в обе стороны).
    static Rect Grow(Rect r, string t, GUIStyle s, TextAnchor a)
    {
        float need = s.wordWrap ? s.CalcHeight(new GUIContent(t), r.width) : s.lineHeight + 4f;
        if (need <= r.height) return r;
        bool mid = a == TextAnchor.MiddleLeft || a == TextAnchor.MiddleCenter || a == TextAnchor.MiddleRight;
        return new Rect(r.x, mid ? r.y - (need - r.height) / 2 : r.y, r.width, need);
    }

    void OnGUI()
    {
        if (GameState.Mode != GameMode.Shop && GameState.Mode != GameMode.Inventory) return;
        var p = GameManager.I.player;
        if (p == null) return;
        Styles();
        GUI.depth = -10;
        float W = Screen.width, H = Screen.height;
        Box(new Rect(0, 0, W, H), new Color(0, 0, 0, 0.55f));
        var win = new Rect(W / 2 - 600 * S, H / 2 - 400 * S, 1200 * S, 800 * S);
        Box(win, new Color(0.06f, 0.05f, 0.08f, 0.96f));
        Box(new Rect(win.x, win.y, win.width, 5 * S), Gold);
        if (GameState.Mode == GameMode.Shop) DrawShop(win, p);
        else DrawInventory(win, p);
    }

    void DrawShop(Rect win, PlayerController p)
    {
        var inv = p.inventory;
        var shop = ItemDB.Shops[shopId];
        Label(new Rect(win.x + 30 * S, win.y + 20 * S, win.width, 50 * S), shop.title, sTitle, Gold);
        Label(new Rect(win.x, win.y + 26 * S, win.width - 30 * S, 40 * S), $"Галлеоны: {inv.galleons}", sName, new Color(1f, 0.85f, 0.35f), TextAnchor.UpperRight);
        if (GUI.Button(new Rect(win.x + 25 * S, win.yMax - 54 * S, 340 * S, 44 * S), "+1 000 000 галлеонов", sBtn)) inv.Cheat();
        float y = win.y + 95 * S;
        // Высота строки товара считается по тексту: название, тип и описание никогда не налезают друг на друга.
        float textW = 860 * S;
        shopScroll = GUI.BeginScrollView(new Rect(win.x + 10 * S, y, win.width - 20 * S, win.height - 155 * S), shopScroll,
            new Rect(win.x + 10 * S, y, win.width - 45 * S, shopContentH));
        float y0 = y;
        foreach (var id in shop.items)
        {
            var d = ItemDB.Get(id);
            string kind = ItemDB.KindName(d.kind) + (d.kind == ItemKind.Potion ? $" — у тебя {inv.potions[d.id]}/{Inventory.MaxStack}" : "");
            float nameH = sName.CalcHeight(new GUIContent(d.name), 680 * S), kindH = sSmall.lineHeight + 2 * S, descH = sSmall.CalcHeight(new GUIContent(d.desc), textW);
            float rowH = Mathf.Max(88 * S, 12 * S + nameH + kindH + descH + 10 * S);
            var row = new Rect(win.x + 30 * S, y, win.width - 60 * S, rowH);
            Box(row, new Color(1, 1, 1, 0.05f));
            Box(new Rect(row.x, row.y, 6 * S, row.height), d.color);
            float ty = row.y + 8 * S;
            Label(new Rect(row.x + 22 * S, ty, 680 * S, nameH), d.name, sName, d.forbidden ? new Color(0.5f, 1f, 0.5f) : Color.white);
            ty += nameH;
            Label(new Rect(row.x + 22 * S, ty, 700 * S, kindH), kind, sSmall, new Color(0.7f, 0.7f, 0.8f));
            ty += kindH;
            Label(new Rect(row.x + 22 * S, ty, textW, descH), d.desc, sSmall, new Color(0.9f, 0.9f, 0.9f));
            Label(new Rect(row.x + 720 * S, row.y + 8 * S, 200 * S, sName.lineHeight), d.price + " г.", sName, new Color(1f, 0.85f, 0.35f), TextAnchor.UpperRight);
            var reason = inv.CantBuyReason(d);
            var btn = new Rect(row.x + 945 * S, row.y + (rowH - 50 * S) / 2, 180 * S, 50 * S);
            if (reason == null)
            {
                if (GUI.Button(btn, "Купить", sBtn)) inv.Buy(d);
            }
            else Label(btn, reason, sSmall, new Color(1f, 0.6f, 0.5f), TextAnchor.MiddleCenter);
            y += rowH + 8 * S;
        }
        shopContentH = y - y0 + 10 * S;
        GUI.EndScrollView();
        Label(new Rect(win.x, win.yMax - 50 * S, win.width - 30 * S, 40 * S), "Колесо — список товаров     [Esc] или [E] — уйти", sSmall, new Color(0.7f, 0.7f, 0.8f), TextAnchor.MiddleRight);
    }

    void DrawInventory(Rect win, PlayerController p)
    {
        var inv = p.inventory;
        var c = p.caster;
        Label(new Rect(win.x + 30 * S, win.y + 20 * S, win.width, 50 * S), "Инвентарь", sTitle, Gold);
        Label(new Rect(win.x, win.y + 26 * S, win.width - 30 * S, 40 * S), $"Галлеоны: {inv.galleons}", sName, new Color(1f, 0.85f, 0.35f), TextAnchor.UpperRight);
        if (GUI.Button(new Rect(win.x + 25 * S, win.yMax - 54 * S, 340 * S, 44 * S), "+1 000 000 галлеонов", sBtn)) inv.Cheat();

        // Снаряжение. Каждая строка получает высоту по своему шрифту, блоки идут друг за другом.
        float x = win.x + 30 * S, y = win.y + 95 * S, colW = 560 * S, y0 = y;
        float hN = sName.lineHeight + 8 * S, hT = sText.lineHeight + 10 * S, rowT = Mathf.Max(44 * S, sText.lineHeight + 14 * S);
        inventoryScroll = GUI.BeginScrollView(new Rect(win.x + 10 * S, y, win.width - 20 * S, win.height - 155 * S), inventoryScroll,
            new Rect(win.x + 10 * S, y, win.width - 45 * S, invContentH));
        float skinW = sName.CalcSize(new GUIContent("Скин героя")).x + 16 * S;
        Label(new Rect(x, y, skinW, hN), "Скин героя", sName, Gold);
        Label(new Rect(x + skinW, y + (hN - hT) / 2 + 2 * S, colW - skinW, hT), PlayerController.SkinNames[p.skin], sText, Color.white);
        y += hN + 6 * S;
        Label(new Rect(x, y, colW, hN), "Снаряжение", sName, Gold);
        y += hN;
        float kindW = 0;
        foreach (var kind in new[] { ItemKind.Robe, ItemKind.Hat, ItemKind.Gloves, ItemKind.Broom, ItemKind.Artifact })
            kindW = Mathf.Max(kindW, sText.CalcSize(new GUIContent(ItemDB.KindName(kind) + ":")).x);
        foreach (var kind in new[] { ItemKind.Robe, ItemKind.Hat, ItemKind.Gloves, ItemKind.Broom, ItemKind.Artifact })
        {
            inv.equipped.TryGetValue(kind, out var eqId);
            var eq = eqId != null ? ItemDB.Get(eqId) : null;
            Box(new Rect(x, y, colW, rowT), new Color(1, 1, 1, 0.05f));
            Label(new Rect(x + 12 * S, y, kindW + 4 * S, rowT), ItemDB.KindName(kind) + ":", sText, new Color(0.7f, 0.7f, 0.8f), TextAnchor.MiddleLeft);
            Label(new Rect(x + 24 * S + kindW, y, colW - kindW - 150 * S, rowT), eq != null ? eq.name : "—", sText, eq != null ? Color.white : new Color(0.5f, 0.5f, 0.5f), TextAnchor.MiddleLeft);
            if (eq != null && kind != ItemKind.Broom && GUI.Button(new Rect(x + colW - 110 * S, y + (rowT - 32 * S) / 2, 100 * S, 32 * S), "Снять", sBtn)) inv.Unequip(kind);
            y += rowT + 6 * S;
        }
        y += 10 * S;
        Label(new Rect(x, y, colW, hN), "Купленные вещи", sName, Gold);
        y += hN;
        bool any = false;
        foreach (var id in inv.owned)
        {
            var d = ItemDB.Get(id);
            if (d == null) continue;
            any = true;
            bool on = inv.equipped.TryGetValue(d.kind, out var e) && e == id;
            Label(new Rect(x + 12 * S, y, colW - 140 * S, rowT), d.name, sText, on ? Gold : Color.white, TextAnchor.MiddleLeft);
            if (!on && GUI.Button(new Rect(x + colW - 110 * S, y + (rowT - 32 * S) / 2, 100 * S, 32 * S), "Надеть", sBtn)) inv.Equip(d);
            y += rowT;
        }
        if (!any) { Label(new Rect(x + 12 * S, y, colW, hT), "Пусто. Загляни в лавки Хогсмида!", sText, new Color(0.6f, 0.6f, 0.6f)); y += hT; }

        // Характеристики — сразу за купленными вещами.
        y += 14 * S;
        Label(new Rect(x, y, colW, hN), "Характеристики", sName, Gold);
        y += hN;
        string stats = $"Здоровье: {Mathf.CeilToInt(p.health.current)}/{p.health.max}    Урон: x{inv.DamageMult:0.00}\n" +
            $"Входящий урон: x{inv.DefenseMult:0.00}    Перезарядка: x{inv.CooldownMult:0.00}\n" +
            $"Скорость метлы: x{inv.BroomMult:0.00}    Страницы: {QuestManager.I.pages}/{QuestManager.TotalPages}";
        float statsH = sText.CalcHeight(new GUIContent(stats), colW);
        Label(new Rect(x, y, colW, statsH), stats, sText, Color.white);
        float leftEnd = y + statsH;

        // Зелья.
        float x2 = win.x + 630 * S, colW2 = win.xMax - 50 * S - x2;
        y = win.y + 95 * S;
        Label(new Rect(x2, y, colW2, hN), "Зелья", sName, Gold);
        if (inv.InfinitePotions && GUI.Button(new Rect(x2 + colW2 - 250 * S, y, 240 * S, 34 * S), "Выпить всё [X]", sBtn))
        {
            GameState.Set(GameMode.Play);
            inv.DrinkAll();
        }
        y += hN;
        float potH = Mathf.Max(36 * S, sText.lineHeight + 8 * S);
        foreach (var (id, key) in Inventory.PotionKeys)
        {
            var d = ItemDB.Get(id);
            Box(new Rect(x2, y, colW2, potH), new Color(1, 1, 1, 0.05f));
            Box(new Rect(x2, y, 5 * S, potH), d.color);
            Label(new Rect(x2 + 14 * S, y, colW2 - 140 * S, potH), $"{d.name} x{(inv.InfinitePotions ? "∞" : inv.potions[id].ToString())}  [{key}]", sText, Color.white, TextAnchor.MiddleLeft);
            if ((inv.InfinitePotions || inv.potions[id] > 0) && GUI.Button(new Rect(x2 + colW2 - 120 * S, y + (potH - 30 * S) / 2, 110 * S, 30 * S), "Выпить", sBtn))
            {
                GameState.Set(GameMode.Play);
                inv.UsePotion(id);
            }
            y += potH + 4 * S;
        }

        // Заклинания по наборам.
        y += 14 * S;
        Label(new Rect(x2, y, colW2, hN), "Наборы заклинаний", sName, Gold);
        y += hN;
        if (GUI.Button(new Rect(x2, y, colW2, 40 * S), "Настроить наборы [C]", sBtn)) { GUI.EndScrollView(); SpellbookUI.Open(); return; }
        y += 50 * S;
        for (int pg = 0; pg < c.Pages; pg++)
        {
            if (!c.SetUsed(pg)) continue;
            var line = $"Набор {pg + 1}:  ";
            for (int i = 0; i < 4; i++)
            {
                var sl = c.SlotAt(pg, i);
                if (sl != null) line += $"[{i + 1}] {sl.name}   ";
            }
            float lh = sText.CalcHeight(new GUIContent(line), colW2);
            Label(new Rect(x2, y, colW2, lh), line, sText, pg == c.page ? Color.white : new Color(0.65f, 0.65f, 0.7f));
            y += lh + 8 * S;
        }
        if (c.learned.Count == 0) { Label(new Rect(x2, y, colW2, hT), "Пока только базовое заклинание.", sText, new Color(0.6f, 0.6f, 0.6f)); y += hT; }
        invContentH = Mathf.Max(leftEnd, y) - y0 + 20 * S;
        GUI.EndScrollView();
        Label(new Rect(win.x, win.yMax - 50 * S, win.width - 30 * S, 40 * S), "Колесо — прокрутка    [I] или [Esc] — закрыть", sSmall, new Color(0.7f, 0.7f, 0.8f), TextAnchor.MiddleRight);
    }
}
