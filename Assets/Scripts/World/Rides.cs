using System.Collections.Generic;
using UnityEngine;

// Летающие машины Хогсмида и гиппогрифы у Запретного леса.
// На них летают как на метле: WASD, Пробел — вверх, Ctrl — вниз, Shift — быстрее. [E] или [B] — сойти.
public class Mount : MonoBehaviour
{
    public static readonly List<Mount> All = new();
    public string title;
    public bool hippogriff;
    public float speed = 1.3f;
    public bool ridden;
    public Transform wingL, wingR, head;
    public Light[] lamps;
    readonly List<Collider> colliders = new();
    float t;
    bool bowed;

    void Awake() { All.Add(this); }
    void OnDestroy() { All.Remove(this); }

    public void Finish()
    {
        colliders.AddRange(GetComponentsInChildren<Collider>());
        t = Random.value * 10f;
    }

    public static Mount Nearby(Vector3 p)
    {
        Mount best = null; float bd = 4.5f;
        foreach (var m in All)
        {
            if (m == null || m.ridden) continue;
            float d = Vector3.Distance(new Vector3(p.x, 0, p.z), new Vector3(m.transform.position.x, 0, m.transform.position.z));
            if (d < bd && Mathf.Abs(p.y - m.transform.position.y) < 4f) { bd = d; best = m; }
        }
        return best;
    }

    public static string Hint(PlayerController pc)
    {
        if (pc.mount != null) return "[E] / [B] — " + (pc.mount.hippogriff ? "спешиться" : "выйти из машины") + "   ·   Пробел — вверх, Ctrl — вниз";
        var m = Nearby(pc.transform.position);
        if (m == null) return null;
        return m.hippogriff ? (m.bowed ? "[E] Взлететь на гиппогрифе — " + m.title : "[E] Поклониться гиппогрифу — " + m.title) : "[E] Сесть в летающую машину — " + m.title;
    }

    // Гиппогриф сначала принимает поклон, и только потом подпускает к себе.
    public void Use(PlayerController pc)
    {
        if (hippogriff && !bowed)
        {
            bowed = true;
            SFX.Play("pickup", 0.5f);
            FX.Burst(transform.position + Vector3.up * 1.5f, new Color(0.9f, 0.85f, 0.6f), 25, 2.5f);
            HUD.ShowToast($"{title} кланяется в ответ. Можно садиться — нажми [E] ещё раз", new Color(1f, 0.9f, 0.6f));
            return;
        }
        Board(pc);
    }

    public void Board(PlayerController pc)
    {
        ridden = true;
        foreach (var c in colliders) if (c != null) c.enabled = false;
        transform.SetParent(pc.model, false);
        transform.localRotation = Quaternion.identity;
        transform.localPosition = hippogriff ? new Vector3(0, -1.05f, -0.15f) : new Vector3(0.45f, -0.55f, -0.25f);
        pc.Ride(this);
        SFX.Play(hippogriff ? "broom" : "shield", 0.6f);
        HUD.ShowToast(hippogriff ? $"Полёт на гиппогрифе {title}! [E] — спешиться" : $"Летающая машина «{title}» заведена! [E] — выйти", new Color(0.7f, 0.9f, 1f));
    }

    public void Leave(PlayerController pc)
    {
        ridden = false;
        transform.SetParent(Rides.Root, true);
        var p = transform.position;
        float y = Rides.GroundY(p);
        // Машина и гиппогриф остаются там, где их оставили: стоят на земле ровно.
        transform.SetPositionAndRotation(new Vector3(p.x, y, p.z), Quaternion.Euler(0, pc.transform.eulerAngles.y, 0));
        foreach (var c in colliders) if (c != null) c.enabled = true;
        // Герой — рядом, а не внутри.
        pc.Teleport(transform.position + transform.right * (hippogriff ? -1.8f : -2.2f) + Vector3.up * 0.3f);
    }

    void Update()
    {
        t += Time.deltaTime;
        if (hippogriff)
        {
            float flap = ridden ? (Mathf.Sin(t * 7f) * 45f) : Mathf.Sin(t * 1.3f) * 6f - 10f;
            if (wingL != null) wingL.localRotation = Quaternion.Euler(0, 0, 20f + flap);
            if (wingR != null) wingR.localRotation = Quaternion.Euler(0, 0, -20f - flap);
            if (head != null && !ridden) head.localRotation = Quaternion.Euler(Mathf.Sin(t * 0.7f) * 12f + (bowed ? 20f : 0f), Mathf.Sin(t * 0.4f) * 25f, 0);
        }
    }
}

// Машины, кружащие над Хогсмидом: просто летают по кругу на разной высоте.
public class SkyCar : MonoBehaviour
{
    public Vector3 center;
    public float radius, height, speed, phase;
    void Update()
    {
        phase += speed * Time.deltaTime / radius;
        var p = center + new Vector3(Mathf.Cos(phase) * radius, height + Mathf.Sin(phase * 3f) * 2f, Mathf.Sin(phase) * radius);
        var dir = new Vector3(-Mathf.Sin(phase), 0, Mathf.Cos(phase)) * Mathf.Sign(speed);
        transform.SetPositionAndRotation(p, Quaternion.LookRotation(dir) * Quaternion.Euler(0, 0, -12f * Mathf.Sign(speed)));
    }
}

public class Rides : MonoBehaviour
{
    public static Rides I;
    public static Transform Root;
    public static Vector3 Paddock { get; private set; }
    public static readonly List<Vector3> CarLot = new();

    static readonly Color[] CarColors = { new(0.25f, 0.55f, 0.85f), new(0.2f, 0.55f, 0.3f), new(0.75f, 0.2f, 0.18f), new(0.9f, 0.75f, 0.3f), new(0.5f, 0.3f, 0.6f) };
    static readonly string[] CarNames = { "Небесная ласточка", "Зелёный шмель", "Алая комета", "Золотой жук", "Сиреневая сова" };
    static readonly string[] GriffNames = { "Клювокрыл", "Буревестница", "Серебряное перо" };
    static readonly Color[] GriffColors = { new(0.55f, 0.55f, 0.58f), new(0.45f, 0.32f, 0.2f), new(0.85f, 0.85f, 0.88f) };

    void Awake() { I = this; Root = new GameObject("Rides").transform; }

    void Start()
    {
        // Стоянка машин у въезда в Хогсмид и загон гиппогрифов между озером и лесом.
        var lot = FindFree(WorldBuilder.HogsmeadeCenter + new Vector3(-32, 0, 20), 30f, 9f);
        for (int i = 0; i < 3; i++)
        {
            var p = FindFree(lot + new Vector3((i - 1) * 6.5f, 0, 0), 10f, 3.2f);
            CarLot.Add(p);
            var car = BuildCar(CarColors[i], CarNames[i]);
            car.transform.SetPositionAndRotation(new Vector3(p.x, GroundY(p), p.z), Quaternion.Euler(0, 90f, 0));
        }
        // Машины над деревней — для красоты.
        for (int i = 0; i < 4; i++)
        {
            var go = BuildCar(CarColors[(i + 1) % CarColors.Length], CarNames[(i + 3) % CarNames.Length]);
            Destroy(go.GetComponent<Mount>());
            foreach (var c in go.GetComponentsInChildren<Collider>()) Destroy(c);
            var sky = go.AddComponent<SkyCar>();
            sky.center = WorldBuilder.HogsmeadeCenter;
            sky.radius = 35f + i * 14f;
            sky.height = 22f + i * 7f;
            sky.speed = (i % 2 == 0 ? 1f : -1f) * (9f + i * 2f);
            sky.phase = i * 1.7f;
        }
        Paddock = FindFree(new Vector3(-95, 0, 70), 45f, 12f);
        BuildPaddock(Paddock);
        for (int i = 0; i < GriffNames.Length; i++)
        {
            var g = BuildHippogriff(GriffColors[i], GriffNames[i]);
            var p = Paddock + new Vector3((i - 1) * 4.2f, 0, (i % 2) * 2.5f);
            g.transform.SetPositionAndRotation(new Vector3(p.x, GroundY(p), p.z), Quaternion.Euler(0, 160f + i * 25f, 0));
        }
        Debug.Log($"HM_RIDES lot={lot} paddock={Paddock} mounts={Mount.All.Count}");
    }

    public static float GroundY(Vector3 p)
    {
        float y = 0f;
        foreach (var h in Physics.RaycastAll(new Vector3(p.x, 60f, p.z), Vector3.down, 80f, ~0, QueryTriggerInteraction.Ignore))
        {
            if (h.collider is CharacterController || h.collider.GetComponentInParent<Mount>() != null || h.collider.GetComponentInParent<PlayerController>() != null) continue;
            if (h.point.y < 6f) y = Mathf.Max(y, h.point.y);
        }
        return y;
    }

    // Ищет ровное свободное место: в радиусе half нет построек, деревьев и заборов.
    static Vector3 FindFree(Vector3 around, float search, float half)
    {
        for (int ring = 0; ring < 8; ring++)
            for (int k = 0; k < 12; k++)
            {
                float a = k * Mathf.PI * 2f / 12f, r = ring * search / 7f;
                var p = around + new Vector3(Mathf.Cos(a) * r, 0, Mathf.Sin(a) * r);
                bool blocked = false;
                foreach (var c in Physics.OverlapBox(p + Vector3.up * 1.6f, new Vector3(half, 1.4f, half), Quaternion.identity, ~0, QueryTriggerInteraction.Ignore))
                    if (!(c is CharacterController)) { blocked = true; break; }
                if (!blocked) return p;
                if (ring == 0) break;
            }
        return around;
    }

    // Летающая машина: старомодный кабриолет с фарами и мягким свечением снизу.
    static GameObject BuildCar(Color paint, string name)
    {
        var go = new GameObject("FlyingCar_" + name);
        go.transform.SetParent(Root, false);
        var g = go.transform;
        var body = MatLib.Solid(paint, 0.55f);
        var dark = MatLib.Solid(new Color(0.08f, 0.08f, 0.1f), 0.3f);
        var chrome = MatLib.Solid(new Color(0.8f, 0.82f, 0.85f), 0.85f);
        var seat = MatLib.Solid(new Color(0.45f, 0.25f, 0.15f), 0.2f);
        var glass = MatLib.Fade(new Color(0.6f, 0.8f, 1f, 0.35f));
        Prims.Box(g, new Vector3(0, 0.7f, 0), new Vector3(1.9f, 0.7f, 4.1f), body, true);
        Prims.Box(g, new Vector3(0, 1.12f, 1.35f), new Vector3(1.8f, 0.18f, 1.3f), body, false);
        Prims.Box(g, new Vector3(0, 1.12f, -1.45f), new Vector3(1.8f, 0.18f, 1.1f), body, false);
        Prims.Box(g, new Vector3(0, 1.02f, -0.15f), new Vector3(1.7f, 0.12f, 1.6f), seat, false);
        Prims.Box(g, new Vector3(0, 1.3f, -0.9f), new Vector3(1.7f, 0.5f, 0.15f), seat, false);
        Prims.Box(g, new Vector3(0, 1.45f, 0.62f), new Vector3(1.7f, 0.5f, 0.05f), glass, false, Quaternion.Euler(-20, 0, 0));
        Prims.Box(g, new Vector3(0, 0.62f, 2.08f), new Vector3(1.7f, 0.25f, 0.1f), chrome, false);
        Prims.Box(g, new Vector3(0, 0.62f, -2.08f), new Vector3(1.7f, 0.25f, 0.1f), chrome, false);
        foreach (var x in new[] { -0.95f, 0.95f })
            foreach (var z in new[] { -1.35f, 1.35f })
                Prims.Make(PrimitiveType.Cylinder, g, new Vector3(x, 0.38f, z), new Vector3(0.62f, 0.12f, 0.62f), dark, false, Quaternion.Euler(0, 0, 90));
        var lampMat = MatLib.Glow(new Color(1f, 0.95f, 0.7f), 2.5f);
        foreach (var x in new[] { -0.65f, 0.65f }) Prims.Sphere(g, new Vector3(x, 0.85f, 2.1f), 0.28f, lampMat);
        Prims.Box(g, new Vector3(0, 0.3f, 0), new Vector3(1.5f, 0.04f, 3.4f), MatLib.Glow(new Color(0.5f, 0.8f, 1f), 1.6f), false);
        var m = go.AddComponent<Mount>();
        m.title = name;
        m.speed = 1.45f;
        m.Finish();
        return go;
    }

    // Гиппогриф: тело коня, орлиная голова с клювом и крылья, которые машут в полёте.
    static GameObject BuildHippogriff(Color coat, string name)
    {
        var go = new GameObject("Hippogriff_" + name);
        go.transform.SetParent(Root, false);
        var g = go.transform;
        var fur = MatLib.Solid(coat, 0.15f);
        var feather = MatLib.Solid(Color.Lerp(coat, Color.white, 0.25f), 0.2f);
        var beak = MatLib.Solid(new Color(0.85f, 0.65f, 0.25f), 0.4f);
        var eye = MatLib.Glow(new Color(1f, 0.6f, 0.1f), 1.5f);
        var hoof = MatLib.Solid(new Color(0.15f, 0.12f, 0.1f), 0.2f);
        Prims.Make(PrimitiveType.Sphere, g, new Vector3(0, 1.35f, 0), new Vector3(1.1f, 1f, 2.3f), fur, true);
        foreach (var x in new[] { -0.32f, 0.32f })
            foreach (var z in new[] { -0.75f, 0.7f })
            {
                Prims.Make(PrimitiveType.Cylinder, g, new Vector3(x, 0.55f, z), new Vector3(0.22f, 0.5f, 0.22f), z > 0 ? feather : fur, false);
                Prims.Make(PrimitiveType.Cylinder, g, new Vector3(x, 0.07f, z), new Vector3(0.26f, 0.07f, 0.26f), hoof, false);
            }
        Prims.Make(PrimitiveType.Sphere, g, new Vector3(0, 1.95f, 1.15f), new Vector3(0.6f, 0.9f, 0.6f), feather, false, Quaternion.Euler(30, 0, 0));
        var head = Prims.Group(g, "Head");
        head.localPosition = new Vector3(0, 2.45f, 1.45f);
        Prims.Sphere(head, Vector3.zero, 0.62f, feather);
        Prims.Cone(head, new Vector3(0, -0.05f, 0.25f), 0.14f, 0.45f, beak, false, Quaternion.Euler(80, 0, 0));
        foreach (var x in new[] { -0.2f, 0.2f }) Prims.Sphere(head, new Vector3(x, 0.1f, 0.2f), 0.1f, eye);
        Prims.Cone(head, new Vector3(0, 0.25f, -0.1f), 0.12f, 0.4f, feather, false, Quaternion.Euler(-40, 0, 0));
        Prims.Cone(g, new Vector3(0, 1.4f, -1.1f), 0.12f, 0.9f, feather, false, Quaternion.Euler(-120, 0, 0));
        Transform Wing(float side)
        {
            var w = Prims.Group(g, side < 0 ? "WingL" : "WingR");
            w.localPosition = new Vector3(side * 0.45f, 1.75f, 0.25f);
            Prims.Box(w, new Vector3(side * 1.1f, 0, 0), new Vector3(2.2f, 0.08f, 1.1f), feather, false);
            Prims.Box(w, new Vector3(side * 2.3f, -0.05f, -0.2f), new Vector3(1.2f, 0.06f, 0.8f), feather, false, Quaternion.Euler(0, side * 15f, 0));
            return w;
        }
        var m = go.AddComponent<Mount>();
        m.title = name;
        m.hippogriff = true;
        m.speed = 1.25f;
        m.wingL = Wing(-1);
        m.wingR = Wing(1);
        m.head = head;
        m.Finish();
        return go;
    }

    // Загон: низкий деревянный забор, кормушка и табличка.
    static void BuildPaddock(Vector3 c)
    {
        var g = Prims.Group(Root, "HippogriffPaddock");
        g.position = new Vector3(c.x, GroundY(c), c.z);
        var wood = MatLib.Solid(new Color(0.42f, 0.28f, 0.16f), 0.15f);
        float h = 10f;
        for (int i = 0; i < 4; i++)
        {
            var dir = Quaternion.Euler(0, i * 90f, 0);
            for (float s = -h; s <= h; s += 2.5f)
            {
                var post = dir * new Vector3(s, 0, h);
                if (i == 2 && Mathf.Abs(s) < 3f) continue; // вход
                Prims.Box(g, post + Vector3.up * 0.6f, new Vector3(0.2f, 1.2f, 0.2f), wood, false);
            }
            var rail = dir * new Vector3(0, 0, h);
            Prims.Box(g, rail + Vector3.up * 1f, new Vector3(2 * h, 0.12f, 0.12f), wood, false, dir);
        }
        Prims.Box(g, new Vector3(4, 0.45f, 6), new Vector3(2.4f, 0.5f, 0.8f), wood, true);
        Prims.Box(g, new Vector3(0, 1.6f, -h - 0.6f), new Vector3(2.4f, 0.8f, 0.1f), MatLib.Solid(new Color(0.75f, 0.6f, 0.35f), 0.1f), false);
    }
}
