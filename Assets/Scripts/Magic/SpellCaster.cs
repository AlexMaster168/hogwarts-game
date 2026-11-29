using System.Collections.Generic;
using UnityEngine;

public class SpellSlot
{
    public SpellType type;
    public string name, hud;
    public float cooldown, cd, damage, speed, size;
    public bool learned, unforgivable, special;
    public bool pending;
    public Color color;
}

// Заклинания игрока. 12 наборов по 4 ячейки (Tab / Shift+Tab — набор, 1–4 — каст). Раскладку игрок меняет в книге наборов [C].
public class SpellCaster : MonoBehaviour
{
    public PlayerController pc;
    public Transform wandTip;
    public Targetable target;
    public readonly List<SpellSlot> catalog = new();
    public readonly List<SpellSlot> learned = new();
    public int page;
    public bool protegoLearned;
    public bool ShieldActive { get; private set; }
    public bool IsAiming => Time.time - lastCast < 0.7f;
    public bool InParryWindow => ShieldActive && Time.time - shieldStart < 0.35f;
    public Vector3 AimFlatDir { get; private set; } = Vector3.forward;
    public float basicCd;
    public const int SetCount = 12, SetSize = 4;
    // Раскладка: тип заклинания в каждой из 48 ячеек (null — пусто). Одно заклинание можно положить в несколько наборов.
    public readonly SpellType?[] layout = new SpellType?[SetCount * SetSize];
    public int Pages => SetCount;
    public int UsedSets { get { int n = 0; for (int i = 0; i < SetCount; i++) if (SetUsed(i)) n++; return n; } }

    public static readonly Color BasicColor = new(1f, 0.85f, 0.45f);
    static readonly KeyCode[] Keys = { KeyCode.Alpha1, KeyCode.Alpha2, KeyCode.Alpha3, KeyCode.Alpha4 };

    float lastProtegoVoice = -10f;
    float lastCast = -10f, shieldStart, armRaise, lastBasic = -10f;
    int combo;
    public int Combo => Time.time - lastBasic < 1.1f ? combo : 0;
    GameObject shield;

    void Awake()
    {
        Def(SpellType.Incendio, "Инсендио", 5f, 25f, 0f, 0f, new Color(1f, 0.5f, 0.1f));
        Def(SpellType.Levioso, "Левиосо", 8f, 8f, 40f, 0.3f, new Color(1f, 0.95f, 0.4f));
        Def(SpellType.Depulso, "Депульсо", 6f, 20f, 44f, 0.35f, new Color(0.7f, 0.35f, 1f));
        Def(SpellType.Confringo, "Конфринго", 7f, 35f, 34f, 0.4f, new Color(1f, 0.25f, 0.1f));
        Def(SpellType.Expelliarmus, "Экспеллиармус", 6f, 15f, 46f, 0.3f, new Color(1f, 0.2f, 0.25f));
        Def(SpellType.Accio, "Акцио", 6f, 5f, 42f, 0.3f, new Color(0.95f, 0.45f, 1f));
        Def(SpellType.Diffindo, "Диффиндо", 5f, 40f, 60f, 0.22f, new Color(0.75f, 1f, 1f));
        Def(SpellType.Glacius, "Глациус", 9f, 15f, 38f, 0.35f, new Color(0.5f, 0.85f, 1f));
        Def(SpellType.Bombarda, "Бомбарда", 10f, 55f, 30f, 0.5f, new Color(1f, 0.6f, 0.15f));
        Def(SpellType.Imperio, "Империо", 25f, 0f, 36f, 0.35f, new Color(0.85f, 0.85f, 0.4f), true);
        Def(SpellType.Crucio, "Круцио", 20f, 10f, 36f, 0.35f, new Color(0.95f, 0.1f, 0.45f), true);
        Def(SpellType.AvadaKedavra, "Авада Кедавра", 40f, 999f, 40f, 0.4f, new Color(0.2f, 1f, 0.25f), true);
        Def(SpellType.Stupefy, "Остолбеней", 7f, 18f, 52f, 0.3f, new Color(0.35f, 0.65f, 1f));
        Def(SpellType.Arresto, "Арресто Моментум", 14f, 6f, 0f, 0f, new Color(0.6f, 0.95f, 0.95f));
        Def(SpellType.Patronus, "Экспекто Патронум", 18f, 70f, 0f, 0f, PatronusSpirit.Silver);
        Slot(SpellType.Patronus).special = true;
        Def(SpellType.Lumos, "Люмос", 3f, 0f, 0f, 0f, new Color(1f, 1f, 0.65f));
        Def(SpellType.Reparo, "Репаро", 6f, 0f, 0f, 0f, new Color(0.5f, 1f, 0.7f));
        Def(SpellType.Aguamenti, "Агуаменти", 5f, 28f, 42f, 0.35f, new Color(0.2f, 0.65f, 1f));
        Def(SpellType.Reducto, "Редукто", 9f, 75f, 46f, 0.4f, new Color(1f, 0.6f, 0.3f));
        Def(SpellType.Incarcerous, "Инкарцеро", 12f, 12f, 38f, 0.35f, new Color(0.7f, 0.5f, 0.25f));
        Def(SpellType.Rictusempra, "Риктусемпра", 7f, 20f, 50f, 0.3f, new Color(1f, 0.6f, 0.95f));
        foreach (var s in catalog) if (s.type >= SpellType.Lumos) s.special = true;
        // Новые чары: обычные книги заклинаний, Сектумсемпра — тёмная (продаётся у тёмных магов).
        Def(SpellType.Sectumsempra, "Сектумсемпра", 11f, 60f, 54f, 0.3f, new Color(0.75f, 0.05f, 0.1f));
        Def(SpellType.Petrificus, "Петрификус Тоталус", 12f, 10f, 44f, 0.32f, new Color(0.85f, 0.85f, 0.95f));
        Def(SpellType.Flipendo, "Флипендо", 5f, 16f, 50f, 0.3f, new Color(0.4f, 0.9f, 0.55f));
        Def(SpellType.Expulso, "Экспульсо", 10f, 45f, 36f, 0.42f, new Color(0.45f, 0.55f, 1f));
        Def(SpellType.Descendo, "Десцендо", 7f, 22f, 46f, 0.32f, new Color(0.8f, 0.55f, 0.25f));
        Def(SpellType.Confundo, "Конфундус", 16f, 0f, 40f, 0.32f, new Color(1f, 0.75f, 0.3f));
        Def(SpellType.Obliviate, "Обливиэйт", 14f, 5f, 42f, 0.32f, new Color(0.7f, 0.95f, 1f));
        Def(SpellType.Finite, "Фините Инкантатем", 6f, 12f, 52f, 0.3f, new Color(1f, 1f, 1f));
        Def(SpellType.Wingardium, "Вингардиум Левиоса", 9f, 6f, 40f, 0.3f, new Color(1f, 0.9f, 0.6f));
        Def(SpellType.Episkey, "Эпискеи", 14f, 0f, 0f, 0f, new Color(1f, 0.55f, 0.7f));
        Def(SpellType.Silencio, "Силенцио", 10f, 8f, 50f, 0.3f, new Color(0.6f, 0.6f, 0.75f));
        Def(SpellType.Tarantallegra, "Таранталлегра", 11f, 10f, 46f, 0.3f, new Color(1f, 0.5f, 0.8f));
        Def(SpellType.Herbivicus, "Гербивикус", 12f, 15f, 40f, 0.38f, new Color(0.35f, 0.85f, 0.3f));
        Def(SpellType.Ventus, "Вентус", 6f, 12f, 50f, 0.36f, new Color(0.8f, 0.95f, 1f));
        // Уроки — единственный источник: библиотека их не преподаёт.
        foreach (var t in new[] { SpellType.Silencio, SpellType.Tarantallegra, SpellType.Herbivicus, SpellType.Ventus }) Slot(t).special = true;
        Slot(SpellType.Tarantallegra).hud = "Тарантал.";
        Slot(SpellType.Sectumsempra).unforgivable = true;
        Slot(SpellType.Petrificus).hud = "Петрификус";
        Slot(SpellType.Finite).hud = "Фините";
        Slot(SpellType.Wingardium).hud = "Вингардиум";
        Slot(SpellType.Patronus).hud = "Патронус";
        Slot(SpellType.Arresto).hud = "Арресто";
        Slot(SpellType.AvadaKedavra).hud = "Авада";
        Slot(SpellType.Expelliarmus).hud = "Экспелли.";
    }

    void Def(SpellType t, string name, float cd, float dmg, float speed, float size, Color c, bool unforgivable = false)
    {
        catalog.Add(new SpellSlot { type = t, name = name, hud = name, cooldown = cd, damage = dmg, speed = speed, size = size, color = c, unforgivable = unforgivable });
    }

    public void Init(PlayerController p, Transform tip)
    {
        pc = p;
        wandTip = tip;
        shield = Prims.Sphere(transform, Vector3.up * 1.0f, 2.5f, MatLib.Fade(new Color(0.45f, 0.75f, 1f, 0.12f), 1.6f, 0.9f));
        shield.SetActive(false);
    }

    public SpellSlot Slot(SpellType t) => catalog.Find(s => s.type == t);
    public bool Knows(SpellType t) { var s = Slot(t); return s != null && s.learned; }
    public SpellSlot PageSlot(int i) => SlotAt(page, i);
    public SpellSlot SlotAt(int set, int i)
    {
        var t = layout[set * SetSize + i];
        if (!t.HasValue) return null;
        var s = Slot(t.Value);
        return s != null && s.learned ? s : null;
    }
    public bool SetUsed(int set) { for (int i = 0; i < SetSize; i++) if (SlotAt(set, i) != null) return true; return false; }
    public int IndexOf(SpellType t) { for (int k = 0; k < layout.Length; k++) if (layout[k] == t) return k; return -1; }
    public string KeyFor(SpellSlot s) { int k = IndexOf(s.type); return k < 0 ? "" : $"{k / 4 + 1}·{k % 4 + 1}"; }

    // Кладёт заклинание в первую свободную ячейку (если его ещё нет ни в одном наборе).
    public int Place(SpellType t)
    {
        int at = IndexOf(t);
        if (at >= 0) return at;
        for (int k = 0; k < layout.Length; k++)
            if (!layout[k].HasValue || SlotAt(k / SetSize, k % SetSize) == null) { layout[k] = t; return k; }
        return -1;
    }

    public void Assign(int set, int i, SpellType? t) { layout[set * SetSize + i] = t; }

    // Раскладка по порядку изучения — как было до книги наборов.
    public void AutoLayout()
    {
        for (int k = 0; k < layout.Length; k++) layout[k] = null;
        for (int k = 0; k < learned.Count && k < layout.Length; k++) layout[k] = learned[k].type;
        page = 0;
    }

    // Tab — следующий непустой набор, Shift+Tab — предыдущий.
    public void NextSet(int dir)
    {
        for (int step = 1; step <= SetCount; step++)
        {
            int k = ((page + dir * step) % SetCount + SetCount) % SetCount;
            if (SetUsed(k)) { page = k; return; }
        }
    }

    public string[] SaveLayout()
    {
        var a = new string[layout.Length];
        for (int k = 0; k < a.Length; k++) a[k] = layout[k].HasValue ? layout[k].Value.ToString() : "";
        return a;
    }

    public void LoadLayout(string[] a)
    {
        if (a == null || a.Length == 0) { AutoLayout(); return; }
        for (int k = 0; k < layout.Length; k++)
            layout[k] = k < a.Length && System.Enum.TryParse(a[k], out SpellType t) && Knows(t) ? t : (SpellType?)null;
        foreach (var s in learned) Place(s.type);
        page = 0;
        if (!SetUsed(0)) NextSet(1);
    }

    public void Learn(SpellType t, bool silent = false)
    {
        var s = Slot(t);
        if (s == null || s.learned) return;
        s.learned = true;
        learned.Add(s);
        int k = Place(t);
        if (silent) return;
        if (k >= 0)
        {
            page = k / SetSize;
            HUD.ShowToast($"Новое заклинание: {s.name} — набор {k / 4 + 1}, клавиша {k % 4 + 1} · [C] — наборы", s.color);
        }
        else HUD.ShowToast($"Новое заклинание: {s.name} — положи его в набор в книге [C]", s.color);
    }

    public void LearnProtego()
    {
        if (protegoLearned) return;
        protegoLearned = true;
        HUD.ShowToast("Новое заклинание: Протего [Q]", new Color(0.5f, 0.8f, 1f));
    }

    void Update()
    {
        float dt = Time.deltaTime;
        if (basicCd > 0) basicCd -= dt;
        foreach (var s in catalog) if (s.cd > 0) s.cd -= dt;
        armRaise = Mathf.MoveTowards(armRaise, 0, dt * 3f);
        if (pc != null && pc.parts.armR != null)
            pc.parts.armR.localRotation = Quaternion.Euler(Mathf.Lerp(-15f, -88f, ShieldActive ? 1f : Mathf.Clamp01(armRaise * 2f)), 0, 0);

        if (!GameState.Playing) return;
        UpdateTarget();

        if (Input.GetKeyDown(KeyCode.Tab) && UsedSets > 1)
        {
            NextSet(Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift) ? -1 : 1);
            SFX.Play("book", 0.4f);
        }

        bool canCast = !pc.onBroom && !pc.Dodging && !pc.health.Dead;
        bool wantShield = protegoLearned && canCast && Input.GetKey(KeyCode.Q);
        if (wantShield && !ShieldActive)
        {
            shieldStart = Time.time;
            SFX.Play("shield", 0.5f);
            if (Time.time - lastProtegoVoice > 3f) { lastProtegoVoice = Time.time; SFX.Voice("Protego"); }
        }
        ShieldActive = wantShield;
        shield.SetActive(ShieldActive);
        if (!canCast || ShieldActive) return;

        if (Input.GetMouseButton(0) && basicCd <= 0)
        {
            // В Акцио-тире ЛКМ — быстрое Акцио.
            if (AccioRange.Active != null && Knows(SpellType.Accio)) CastAccioQuick();
            else CastBasic();
        }
        for (int i = 0; i < 4; i++)
            if (Input.GetKeyDown(Keys[i]))
            {
                var s = PageSlot(i);
                if (s != null) TryCast(s);
            }
        if (Input.GetKeyDown(KeyCode.F)) CastAncient();
    }

    void UpdateTarget()
    {
        var cam = pc.cam.transform;
        target = WandAim.SelectTarget(cam.position, cam.forward, wandTip.position, pc.transform, target);
    }

    public Vector3 AimPoint()
    {
        var cam = pc.cam.transform;
        if (target != null && target.Alive && HasLineTo(target.AimPoint, target.transform))
            return target.AimPoint;
        return WandAim.Trace(cam.position, cam.forward, 150f, pc.transform, 0f, out var hit)
            ? hit.point : cam.position + cam.forward * 150f;
    }
    public Vector3 WandImpact(out bool valid, out bool blocked)
    {
        var aim = AimPoint();
        var from = wandTip.position;
        var delta = aim - from;
        valid = false; blocked = false;
        if (delta.sqrMagnitude < 0.001f) return aim;
        if (WandAim.Trace(from, delta.normalized, delta.magnitude + 0.5f, pc.transform, 0.12f, out var hit))
        {
            valid = hit.collider.GetComponentInParent<ISpellTarget>() != null;
            blocked = !valid && hit.distance < delta.magnitude - 0.6f;
            return hit.point;
        }
        return aim;
    }

    public bool HasLineTo(Vector3 point, Transform destination)
    {
        var from = wandTip.position;
        var delta = point - from;
        if (!WandAim.Trace(from, delta.normalized, delta.magnitude, pc.transform, 0f, out var hit)) return true;
        return hit.collider.transform.IsChildOf(destination);
    }
    void BeginCast(Vector3 aim)
    {
        armRaise = 1f;
        pc.parts.armR.localRotation = Quaternion.Euler(-88f, 0, 0);
        var flat = aim - pc.transform.position;
        flat.y = 0;
        if (flat.sqrMagnitude > 0.01f)
        {
            AimFlatDir = flat.normalized;
            pc.transform.rotation = Quaternion.LookRotation(AimFlatDir);
        }
        lastCast = Time.time;
        if (pc.visual != null) pc.visual.Attack();
        if (pc.inventory != null) pc.inventory.BreakInvisibility();
    }

    float Dmg => pc.inventory != null ? pc.inventory.DamageMult : 1f;

    // Комбо базовой атаки: каждый третий выстрел подряд — усиленный «финишер».
    void CastBasic()
    {
        basicCd = 0.38f;
        combo = Time.time - lastBasic < 1.1f ? combo + 1 : 1;
        lastBasic = Time.time;
        bool finisher = combo % 3 == 0;
        var aim = AimPoint();
        BeginCast(aim);
        var from = wandTip.position;
        var color = finisher ? new Color(1f, 0.65f, 0.25f) : BasicColor;
        var p = SpellProjectile.Spawn(SpellType.Basic, from, aim - from, pc.gameObject, (finisher ? 26f : 10f) * Dmg, finisher ? 56f : 48f, color, false,
            target != null ? target.transform : null, 12f, false, finisher ? 0.4f : 0.22f);
        p.finisher = finisher;
        if (target != null) p.homingHeight = target.aimHeight;
        SFX.Play(finisher ? "heavy" : "cast", finisher ? 0.5f : 0.35f);
        if (finisher) FX.Flash(from, color, 3f, 6f, 0.15f);
    }

    public void TryCast(SpellSlot s)
    {
        if (!s.learned || s.cd > 0 || s.pending) return;
        float cost = pc.inventory != null && pc.inventory.Focused ? 0.25f : s.cooldown * (pc.inventory != null ? pc.inventory.CooldownMult : 1f);
        var aim = AimPoint();
        BeginCast(aim);
        SFX.Voice(s.type.ToString());
        int previousRune = QuestManager.I.sagaOrder;
        if (SagaMagic.Cast(pc, s.type, aim))
        {
            if (s.type == SpellType.Lumos || QuestManager.I.sagaOrder != previousRune) s.cd = cost;
            return;
        }
        if (s.type == SpellType.Incendio)
        {
            if (CastIncendio(aim, s.color)) s.cd = cost;
            return;
        }
        if (s.type == SpellType.Episkey)
        {
            if (pc.health.current >= pc.health.max) { HUD.ShowToast("Здоровье и так полное", s.color); return; }
            pc.health.Heal(35f);
            s.cd = cost;
            FX.Burst(pc.transform.position + Vector3.up, s.color, 40, 3f, 0.5f, 0.8f, -0.6f);
            SFX.Play("pickup", 0.6f);
            HUD.Float(pc.transform.position + Vector3.up * 2.4f, "+35", s.color);
            return;
        }
        if (s.type == SpellType.Finite) pc.ClearDebuffs();
        if (s.type == SpellType.Arresto)
        {
            if (CastArresto(aim, s)) s.cd = cost;
            return;
        }
        if (s.type == SpellType.Patronus)
        {
            s.pending = true;
            PatronusSpirit.Spawn(pc.transform.position + pc.transform.forward * 1.2f, aim - pc.transform.position, s.damage * Dmg, pc.gameObject,
                hit => { s.pending = false; if (hit) s.cd = cost; });
            SFX.Play("ancient", 0.7f);
            HUD.ShowToast("Экспекто Патронум!", s.color);
            return;
        }
        var from = wandTip.position;
        s.pending = true;
        var p = SpellProjectile.Spawn(s.type, from, aim - from, pc.gameObject, s.damage * Dmg, s.speed, s.color, false,
            target != null ? target.transform : null, 12f, false, s.size);
        p.resolved = hit => { s.pending = false; if (hit) s.cd = cost; };
        if (target != null) p.homingHeight = target.aimHeight;
        if (s.unforgivable)
        {
            SFX.Play("curse", 0.7f);
            FX.Flash(from, s.color, 4f, 10f, 0.3f);
        }
        else SFX.Play(s.type == SpellType.Bombarda ? "heavy" : "cast", 0.55f);
    }

    // Арресто Моментум: замедляет всех врагов вокруг точки прицела.
    bool CastArresto(Vector3 aim, SpellSlot s)
    {
        int n = 0;
        foreach (var e in Enemy.All.ToArray())
        {
            if (e == null || e.IsDead || e.Charmed || (e.transform.position - aim).magnitude > 9f) continue;
            if (!HasLineTo(e.targetable.AimPoint, e.transform)) continue;
            e.OnSpellHit(new SpellHit { type = SpellType.Arresto, damage = s.damage * Dmg, point = e.targetable.AimPoint, dir = Vector3.down, source = pc.gameObject });
            n++;
        }
        FX.Shockwave(aim, s.color, 9f);
        FX.Burst(aim + Vector3.up, s.color, 70, 5f, 0.35f, 1.2f, -0.1f);
        FX.Flash(aim + Vector3.up, s.color, 4f, 14f, 0.5f);
        SFX.Play("freeze", 0.7f);
        if (n > 0) HUD.Float(aim + Vector3.up * 2.5f, "Замедлены: " + n, s.color);
        return n > 0;
    }

    bool CastIncendio(Vector3 aim, Color c)
    {
        int hits = 0;
        var origin = pc.transform.position + Vector3.up * 1.2f;
        var dir = aim - origin;
        var flat = new Vector3(dir.x, 0, dir.z).normalized;
        foreach (var t in Targetable.All.ToArray())
        {
            if (!t.Alive) continue;
            var to = t.AimPoint - origin;
            var tf = new Vector3(to.x, 0, to.z);
            if (to.magnitude > 9f || Vector3.Angle(flat, tf) > 55f) continue;
            if (!HasLineTo(t.AimPoint, t.transform)) continue;
            t.Target?.OnSpellHit(new SpellHit { type = SpellType.Incendio, damage = 25f * Dmg, point = t.AimPoint, dir = to.normalized, source = pc.gameObject });
            if (t.Target != null) hits++;
        }
        FX.Cone(wandTip.position, dir.normalized, c);
        FX.Flash(wandTip.position + flat * 3f, c, 5f, 12f, 0.4f);
        SFX.Play("fire", 0.8f);
        return hits > 0;
    }

    public void CastAncient()
    {
        if (!pc.ancientUnlocked || pc.ancient < 100f) return;
        var aim = AimPoint();
        BeginCast(aim);
        var c = new Color(0.4f, 0.8f, 1f);
        int hits = 0;
        foreach (var t in Targetable.All.ToArray())
        {
            if (!t.Alive || (t.AimPoint - aim).magnitude > 7f) continue;
            if (!HasLineTo(t.AimPoint, t.transform)) continue;
            t.Target?.OnSpellHit(new SpellHit { type = SpellType.Ancient, damage = 150f * Dmg, point = t.AimPoint, dir = (t.AimPoint - wandTip.position).normalized, source = pc.gameObject });
            if (t.Target != null) hits++;
        }
        if (hits == 0) return;
        pc.ancient = 0f;
        FX.Burst(aim, c, 120, 16f, 1.4f, 1.1f, -0.3f);
        FX.Burst(aim, new Color(1f, 0.85f, 0.4f), 60, 8f, 0.8f, 1.2f, -0.6f);
        FX.Shockwave(aim - Vector3.up, c, 7f);
        FX.Flash(aim, c, 8f, 25f, 0.7f);
        SFX.Play("ancient", 0.9f);
        SFX.Play("boom", 0.8f);
        pc.cam.Shake(0.7f);
        HUD.ShowToast("ДРЕВНЯЯ МАГИЯ!", c);
    }

    // Для автотеста: кастуем без ввода.
    public void CastAccioQuick()
    {
        basicCd = 0.55f;
        var s = Slot(SpellType.Accio);
        s.cd = 0f;
        TryCast(s);
    }

    public void DebugCast(SpellType t)
    {
        if (t == SpellType.Basic) { CastBasic(); return; }
        if (t == SpellType.Ancient) { CastAncient(); return; }
        var s = Slot(t);
        if (s != null) { s.cd = 0; TryCast(s); }
    }

    public void OnBlocked()
    {
        SFX.Play("shield", 0.6f);
        FX.Burst(transform.position + Vector3.up * 1.2f + transform.forward * 0.8f, new Color(0.5f, 0.8f, 1f), 18, 4f);
        pc.AddAncient(1f);
    }

    public void OnParry()
    {
        SFX.Play("parry", 0.7f);
        FX.Flash(transform.position + Vector3.up * 1.2f, new Color(0.5f, 0.8f, 1f), 5f, 10f, 0.3f);
        HUD.Float(transform.position + Vector3.up * 2.4f, "ОТРАЖЕНО!", new Color(0.5f, 0.85f, 1f));
        pc.AddAncient(6f);
    }
}
