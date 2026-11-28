using UnityEngine;

// Описание врага Хроники (главы XI–L): одна запись данных вместо отдельного вида врага.
public class ChronicleFoe
{
    public string name = "Тень", model = "rpg_rogue";
    public float height = 2f, hp = 180f;
    public Color tint = Color.gray;
    public EnemyKind baseKind = EnemyKind.DarkWizard;
    public bool boss;
    // Чары, снимающие щит босса на 66% и 33% здоровья.
    public SpellType breaker = SpellType.Depulso;
    // 0 — метки под героем, 1 — кольцо ударов вокруг себя, 2 — призыв свиты, 3 — линия меток, 4 — рывок к герою.
    public int pattern;
    // Сюжетный порог: босс не опускается ниже этой доли здоровья (скриптовая сцена берёт управление).
    public float minFrac;
    public ChronicleFoe minion;
    public int gold = 160;

    public static ChronicleFoe Fallback(bool boss) => new() { boss = boss, hp = boss ? 2400f : 180f, height = boss ? 2.3f : 2f };

    public ChronicleFoe Clone() => (ChronicleFoe)MemberwiseClone();
}

// Поведение врагов и боссов Хроники: щиты-уязвимости, телеграфируемые атаки, сюжетные пороги здоровья.
public class ChronicleEnemy : MonoBehaviour
{
    public static ChronicleFoe Pending;
    public Enemy enemy;
    public ChronicleFoe foe;
    float attack = 6f, shield;
    bool second, third;
    GameObject ward;
    int summoned;

    public bool ShieldUp => shield > 0;

    public static Enemy Spawn(ChronicleFoe foe, Vector3 at, bool aggro = false)
    {
        Pending = foe;
        var e = Enemy.Spawn(foe.boss ? EnemyKind.ChronicleBoss : EnemyKind.ChronicleMinion, at, aggro);
        Pending = null;
        return e;
    }

    public static void Bind(Enemy e)
    {
        var c = e.gameObject.AddComponent<ChronicleEnemy>();
        c.enemy = e;
        c.foe = (Pending ?? ChronicleFoe.Fallback(e.kind == EnemyKind.ChronicleBoss)).Clone();
    }

    public static CharacterVisual Visual(Enemy e)
    {
        var c = e.GetComponent<ChronicleEnemy>();
        var f = c != null ? c.foe : ChronicleFoe.Fallback(false);
        bool giant = f.model == "giant";
        return CharacterVisual.Attach(e.model, f.model, f.height, e.parts, !giant, f.tint);
    }

    void Start()
    {
        enemy.targetable.displayName = foe.name;
        enemy.goldDrop = foe.boss ? Mathf.Max(foe.gold, 1800) : foe.gold;
        var ring = Prims.Torus(enemy.model, Vector3.up * (foe.height + 0.5f), foe.boss ? 1.4f : 0.8f, MatLib.Glow(foe.tint));
        if (foe.boss)
        {
            ward = Prims.Sphere(enemy.model, Vector3.up * foe.height * 0.6f, foe.height * 1.8f, MatLib.Fade(new Color(foe.tint.r, foe.tint.g, foe.tint.b, 0.22f)), false);
            ward.SetActive(false);
        }
        ring.name = "ChronicleRing";
    }

    public void Accept(ref SpellHit hit)
    {
        if (shield <= 0 || hit.type == SpellType.Ancient) return;
        if (hit.type == foe.breaker)
        {
            shield = 0;
            FX.Shockwave(transform.position, Color.white, 4f);
            HUD.Float(transform.position + Vector3.up * (foe.height + 1.2f), "Щит разбит!", Color.white);
            return;
        }
        hit.damage *= 0.15f;
        var slot = GameManager.I.player.caster.Slot(foe.breaker);
        HUD.Float(transform.position + Vector3.up * (foe.height + 1.2f), "Щит: " + (slot != null ? slot.name : foe.breaker.ToString()), foe.tint);
    }

    void Update()
    {
        if (enemy == null || enemy.health == null) return;
        // Сложность меняет max в Enemy.Start, поэтому порог пересчитываем каждый кадр.
        enemy.health.minHealth = foe.minFrac > 0 ? enemy.health.max * foe.minFrac : 0f;
        if (!GameState.Playing || enemy.IsDead || !enemy.aggro) return;
        shield = Mathf.Max(0, shield - Time.deltaTime);
        if (ward != null) ward.SetActive(shield > 0);
        if (!foe.boss) return;
        if (!second && enemy.health.Frac < 0.66f) { second = true; shield = 12; attack = 1f; }
        if (!third && enemy.health.Frac < 0.33f) { third = true; shield = 12; attack = 1f; }
        attack -= Time.deltaTime;
        if (attack > 0) return;
        attack = third ? 5f : 7.5f;
        var p = GameManager.I.player;
        if ((p.transform.position - transform.position).sqrMagnitude > 2500) return;
        float dmg = 22 + foe.hp * 0.004f;
        switch (foe.pattern)
        {
            case 0:
                for (int i = -1; i <= 1; i++) FireMark.Spawn(p.transform.position + Vector3.right * i * 3f, 1.8f, 1.5f, dmg);
                break;
            case 1:
                FX.Shockwave(transform.position, foe.tint, 10);
                for (int i = 0; i < 6; i++)
                {
                    float a = i * Mathf.PI / 3;
                    FireMark.Spawn(transform.position + new Vector3(Mathf.Sin(a) * 7, 0, Mathf.Cos(a) * 7), 2.4f, 1.6f, dmg);
                }
                break;
            case 2:
                if (foe.minion != null && summoned < 6)
                {
                    for (int i = 0; i < 2; i++)
                    {
                        var add = Spawn(foe.minion, transform.position + new Vector3(i == 0 ? -5 : 5, 0.3f, -3), true);
                        Destroy(add.gameObject, 25f);
                        summoned++;
                    }
                    FX.Burst(transform.position + Vector3.up * 2, foe.tint, 40, 6f, 0.6f, 0.8f);
                }
                else FireMark.Spawn(p.transform.position, 1.6f, 2.2f, dmg);
                break;
            case 3:
            {
                var dir = p.transform.position - transform.position; dir.y = 0;
                var n = dir.sqrMagnitude > 0.01f ? dir.normalized : Vector3.forward;
                for (int i = 1; i <= 5; i++) FireMark.Spawn(transform.position + n * i * 3.2f, 1.2f + i * 0.15f, 1.4f, dmg);
                break;
            }
            default:
            {
                var to = p.transform.position - transform.position; to.y = 0;
                if (to.magnitude > 6f)
                {
                    FX.Burst(transform.position + Vector3.up, foe.tint, 40, 5f, 0.5f, 0.6f);
                    enemy.cc.enabled = false;
                    transform.position = p.transform.position - to.normalized * 4f + Vector3.up * 0.3f;
                    enemy.cc.enabled = true;
                    FX.Burst(transform.position + Vector3.up, foe.tint, 40, 5f, 0.5f, 0.6f);
                }
                FireMark.Spawn(p.transform.position, 1.4f, 2f, dmg);
                break;
            }
        }
    }
}
