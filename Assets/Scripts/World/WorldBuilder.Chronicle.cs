using UnityEngine;

// Десять арен Хроники (главы XI–L). Каждая арена принимает четыре главы со своими врагами и боссом.
public static partial class WorldBuilder
{
    public static readonly Vector3[] ChroniclePositions =
    {
        // Все арены внутри 315 м от центра: дальше начинаются горы по краю мира.
        new(-305, 0, 50), new(305, 0, -45), new(-120, 0, 290), new(265, 0, 165), new(-255, 0, -180),
        new(40, 0, -300), new(175, 0, -255), new(-175, 0, 255), new(140, 0, 280), new(255, 0, -185),
    };
    public static readonly string[] ChronicleNames =
    {
        "Зал гаргулий", "Звёздная площадь", "Колодец звёзд", "Бастион серых мантий", "Затонувший храм",
        "Пепельный курган", "Лаборатория изменника", "Корни мира", "Небесная обсерватория", "Врата Сердца",
    };
    public static readonly Color[] ChronicleColors =
    {
        new(0.65f, 0.65f, 0.7f), new(1f, 0.85f, 0.35f), new(0.45f, 0.6f, 1f), new(0.55f, 0.55f, 0.6f), new(0.25f, 0.8f, 0.75f),
        new(1f, 0.4f, 0.15f), new(0.35f, 0.9f, 0.3f), new(0.45f, 0.75f, 0.3f), new(0.6f, 0.85f, 1f), new(0.85f, 0.3f, 1f),
    };

    static bool BlockedChronicle(Vector3 p)
    {
        foreach (var c in ChroniclePositions) if ((c - p).sqrMagnitude < 34f * 34f) return true;
        return false;
    }

    static void ChronicleSites()
    {
        for (int i = 0; i < ChroniclePositions.Length; i++)
        {
            var at = ChroniclePositions[i];
            var g = Prims.Group(Root, ChronicleNames[i]);
            var glow = MatLib.Glow(ChronicleColors[i]);
            Prims.Box(g, at + Vector3.down * 0.2f, new Vector3(38, 0.8f, 38), stoneDark);
            Prims.Cyl(g, at + Vector3.up * 0.2f, 6f, 0.15f, stone);
            Prims.Torus(g, at + Vector3.up * 0.4f, 6.2f, glow);
            // Колонны по кругу и светящиеся навершия.
            for (int j = 0; j < 10; j++)
            {
                float a = j * Mathf.PI / 5f;
                var p = at + new Vector3(Mathf.Sin(a) * 17.5f, 0, Mathf.Cos(a) * 17.5f);
                Prims.Cyl(g, p + Vector3.up * 0.2f, 0.75f, 5f + (j % 3), stone);
                Prims.Sphere(g, p + Vector3.up * (5.4f + (j % 3)), 0.7f, glow, false);
            }
            switch (i)
            {
                case 0: // гаргульи на постаментах
                    for (int j = 0; j < 4; j++)
                    {
                        var p = at + new Vector3(j < 2 ? -11 : 11, 0.2f, j % 2 == 0 ? -10 : 10);
                        Prims.Box(g, p, new Vector3(2, 1.6f, 2), stone);
                        Prims.Cone(g, p + Vector3.up * 1.6f, 0.8f, 2f, stoneDark, false);
                    }
                    break;
                case 1: // звёздные дуги
                    for (int j = 0; j < 3; j++) Prims.Torus(g, at + Vector3.up * (5 + j * 2.2f), 6f - j * 1.5f, gold);
                    break;
                case 2: // колодец
                    Prims.Cyl(g, at + new Vector3(0, 0.2f, 12), 2.5f, 1.4f, stone);
                    Prims.Cyl(g, at + new Vector3(0, 1.5f, 12), 2.1f, 0.05f, MatLib.Glow(new Color(0.4f, 0.55f, 1f), 3f), false);
                    break;
                case 3: // зубцы бастиона
                    for (int j = 0; j < 7; j++) Prims.Box(g, at + new Vector3(-12 + j * 4, 1.5f, 14), new Vector3(2.4f, 3f, 1.2f), stone);
                    break;
                case 4: // затопленные плиты
                    Prims.Box(g, at + new Vector3(0, 0.25f, 0), new Vector3(30, 0.05f, 30), MatLib.Fade(new Color(0.2f, 0.6f, 0.65f, 0.35f), 1.2f, 0.9f), false);
                    break;
                case 5: // курганы пепла
                    for (int j = 0; j < 5; j++) Prims.Cone(g, at + new Vector3(-12 + j * 6, 0.2f, 13), 2.2f, 2.5f, MatLib.Solid(new Color(0.25f, 0.22f, 0.2f)), false);
                    break;
                case 6: // котлы изменника
                    for (int j = 0; j < 3; j++)
                    {
                        var p = at + new Vector3(-8 + j * 8, 0.2f, 12);
                        Prims.Cyl(g, p, 1.1f, 1.1f, MatLib.Solid(new Color(0.08f, 0.08f, 0.09f), 0.6f));
                        Prims.Cyl(g, p + Vector3.up * 1.1f, 0.95f, 0.05f, MatLib.Glow(new Color(0.35f, 0.95f, 0.3f), 2.5f), false);
                    }
                    break;
                case 7: // корни
                    for (int j = 0; j < 6; j++)
                        Prims.Box(g, at + new Vector3(Mathf.Sin(j) * 9, 0.4f, Mathf.Cos(j) * 9), new Vector3(0.9f, 0.6f, 7f), woodDark, false, Quaternion.Euler(0, j * 60, 0));
                    break;
                case 8: // телескоп
                    Prims.Cyl(g, at + new Vector3(0, 0.2f, 12), 0.6f, 3f, gold);
                    Prims.Make(PrimitiveType.Cylinder, g, at + new Vector3(0, 3.6f, 12), new Vector3(0.7f, 2f, 0.7f), gold, false, Quaternion.Euler(50, 0, 0));
                    break;
                case 9: // Сердце мира
                    Prims.Sphere(g, at + new Vector3(0, 3.5f, 12), 2.2f, MatLib.Glow(new Color(0.85f, 0.3f, 1f), 3f), false);
                    FX.Loop(g, at + new Vector3(0, 3.5f, 12), new Color(0.85f, 0.4f, 1f, 0.5f), 24, 1.5f, 0.8f);
                    break;
            }
            var l = new GameObject("ArenaLight").AddComponent<Light>();
            l.transform.SetParent(g, false);
            l.transform.position = at + Vector3.up * 8f;
            l.type = LightType.Point; l.color = ChronicleColors[i]; l.range = 30f; l.intensity = 1.4f;
        }
    }
}
