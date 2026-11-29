using System.Collections;
using System.Linq;
using UnityEngine;

// Новый интерфейс: ячейки заклинаний, книга наборов, настройки, пауза, карта, «выпить всё», машины и гиппогрифы.
public partial class SmokeTest
{
    // Все окна подряд при заданном размере шрифта — для проверки, что текст нигде не налезает.
    IEnumerator HugeFontTour(string tag)
    {
        ShopUI.Open(ItemDB.Shops.Keys.First());
        yield return Shot($"font-{tag}-shop");
        GameState.Set(GameMode.Play);
        Dialogue.Choice("Профессор Фиг", "Длинная реплика для проверки переносов: Хранители оставили после себя карту, и теперь нам предстоит решить, с чего начать — с сюжета или с урока?", new[] { "Продолжить сюжет главы", "Взять урок или поручение у преподавателя", "Спросить про Пятого Хранителя" }, _ => { });
        yield return Shot($"font-{tag}-dialogue");
        Dialogue.Reset();
        GameState.Set(GameMode.Play);
        Activities.I.OpenJournal();
        yield return Shot($"font-{tag}-journal");
        Activities.I.CloseJournal();
        CastleMap.I.Open(); CastleMap.I.level = 3;
        yield return Shot($"font-{tag}-map");
        CastleMap.I.level = 0;
        yield return Shot($"font-{tag}-map-ground");
        CastleMap.I.Close();
        SpellbookUI.Open();
        yield return Shot($"font-{tag}-spellbook");
        SpellbookUI.Close();
        GameState.Set(GameMode.Paused);
        yield return Shot($"font-{tag}-pause");
        SettingsUI.Open();
        for (int t = 0; t < 3; t++) { SettingsUI.I.tab = t; yield return Shot($"font-{tag}-settings-{t}"); }
        SettingsUI.Close();
        GameState.Set(GameMode.Title);
        yield return Shot($"font-{tag}-title");
        GameState.Set(GameMode.Play);
        Camera.main.GetComponent<CameraRig>().SnapBehind();
    }

    IEnumerator UiTest()
    {
        SaveGame.TestPath = System.IO.Path.Combine(Application.dataPath, "../Verification/ui-save.json");
        p.health.invulnerable = true;
        DayNight.I.SetHour(12); DayNight.I.raining = false;
        GameState.Set(GameMode.Play);
        q.SetStep(QuestManager.Step.Free, false);
        p.hasBroom = true; p.ancientUnlocked = true; p.caster.LearnProtego();
        foreach (var s in p.caster.catalog.ToArray()) if (!s.unforgivable) p.caster.Learn(s.type, true);
        var c = p.caster;
        CheckLocation(c.learned.Count >= 30, "Many spells learned: " + c.learned.Count);
        CheckLocation(c.UsedSets >= 7, "Spells spread over sets: " + c.UsedSets);
        p.Teleport(WorldBuilder.Courtyard + new Vector3(0, 0.3f, 4));
        c.page = 0;
        yield return Shot("ui-hud-slots");

        // Tab вперёд и назад по непустым наборам.
        int before = c.page;
        c.NextSet(1);
        CheckLocation(c.page != before && c.SetUsed(c.page), "Tab moves to next used set");
        c.NextSet(-1);
        CheckLocation(c.page == before, "Shift+Tab returns");

        // Своя раскладка: пустой набор 12 с Остолбенеем и Протего-подобной связкой.
        c.Assign(11, 0, SpellType.Stupefy);
        c.Assign(11, 1, SpellType.Confringo);
        c.Assign(11, 3, SpellType.Episkey);
        c.page = 11;
        CheckLocation(c.PageSlot(0)?.type == SpellType.Stupefy && c.PageSlot(2) == null && c.PageSlot(3)?.type == SpellType.Episkey, "Custom set 12 assigned");
        c.basicCd = 0;
        var stup = c.Slot(SpellType.Stupefy); stup.cd = 0;
        var foe = Enemy.Spawn(EnemyKind.DarkWizard, WorldBuilder.Courtyard + new Vector3(0, 0.3f, 14), false);
        yield return Frames(10);
        Aim(foe.transform.position + Vector3.up * 1.3f);
        float hp = foe.health.current;
        c.DebugCast(c.PageSlot(0).type);
        for (int i = 0; i < 60 && Mathf.Approximately(foe.health.current, hp); i++) yield return null;
        CheckLocation(foe.health.current < hp, "Spell from custom set hits");
        Destroy(foe.gameObject);

        SpellbookUI.Open();
        SpellbookUI.I.picked = SpellType.Ventus;
        yield return Shot("ui-spellbook");
        CheckLocation(GameState.Mode == GameMode.Spellbook, "Spellbook opens");
        SpellbookUI.Close();
        CheckLocation(GameState.Mode == GameMode.Play, "Spellbook closes to play");

        // Раскладка переживает сохранение.
        CheckLocation(SaveGame.Save(false), "UI save");
        c.AutoLayout();
        CheckLocation(c.SlotAt(11, 0) == null, "Auto layout clears set 12");
        CheckLocation(SaveGame.Load(), "UI load");
        yield return Frames(20);
        CheckLocation(c.SlotAt(11, 0)?.type == SpellType.Stupefy && c.SlotAt(11, 3)?.type == SpellType.Episkey, "Custom layout restored");
        GameState.Set(GameMode.Play);

        // Пауза, настройки и шрифты.
        GameState.Set(GameMode.Paused);
        yield return Shot("ui-pause");
        SettingsUI.Open();
        SettingsUI.I.tab = 0;
        yield return Shot("ui-settings");
        SettingsUI.I.tab = 1;
        yield return Shot("ui-settings-graphics");
        SettingsUI.I.tab = 2;
        yield return Shot("ui-settings-camera");
        CheckLocation(GameState.Mode == GameMode.Settings, "Settings open from pause");
        GameSettings.ApplyPreset(0); GameSettings.Apply();
        CheckLocation(QualitySettings.shadows == ShadowQuality.Disable && Camera.main.farClipPlane < 500, "Low preset applied");
        GameSettings.ApplyPreset(2); GameSettings.Apply();
        CheckLocation(QualitySettings.shadowCascades == 2 && QualitySettings.antiAliasing == 0, "High preset applied");
        SettingsUI.Close();
        CheckLocation(GameState.Mode == GameMode.Paused, "Settings close back to pause");
        GameState.Set(GameMode.Play);
        GameSettings.Font = 3; GameSettings.ShowFps = true; GameSettings.Apply();
        c.page = 0;
        yield return Shot("ui-hud-font-huge");
        ShopUI.OpenInventory();
        yield return Shot("ui-inventory-font-huge");
        GameState.Set(GameMode.Play);
        yield return HugeFontTour("huge");
        GameSettings.Font = 1; GameSettings.Apply();
        yield return HugeFontTour("normal");
        GameSettings.Font = 3; GameSettings.Apply();
        GameSettings.Font = 1; GameSettings.ShowFps = false; GameSettings.Apply();
        ShopUI.OpenInventory();
        yield return Shot("ui-inventory");
        GameState.Set(GameMode.Play);

        // Бездонная сумка: [X] — все зелья сразу.
        var inv = p.inventory;
        inv.owned.Add("bottomless_satchel");
        inv.Equip(ItemDB.Get("bottomless_satchel"));
        p.health.current = p.health.max * 0.4f;
        CheckLocation(inv.DrinkAll(), "Drink all works with satchel");
        CheckLocation(inv.maximaT > 0 && inv.edurusT > 0 && inv.focusT > 0 && inv.felixT > 0 && inv.regenT > 0 && inv.invisT > 0, "All potion effects active");
        yield return Shot("ui-drink-all");
        inv.BreakInvisibility();
        inv.Unequip(ItemKind.Artifact);
        CheckLocation(!inv.DrinkAll(), "Drink all refused without satchel");

        // Карта: окрестности целиком (арены Хроники внутри снимка), Хогсмид и этаж.
        foreach (var a in WorldBuilder.ChroniclePositions)
            CheckLocation(MapArt.World.Contains(new Vector2(a.x, a.z)) && MapArt.OutskirtsView.Contains(new Vector2(a.x, a.z)), "Arena on map: " + a);
        CastleMap.I.Open();
        CastleMap.I.level = 3;
        yield return Shot("ui-map-outskirts");
        CastleMap.I.SelectWaypoint(0);
        yield return Shot("ui-map-travel");
        CastleMap.I.level = 4;
        yield return Shot("ui-map-hogsmeade");
        CastleMap.I.level = 0; CastleMap.I.Select(0);
        yield return Shot("ui-map-ground");
        CastleMap.I.level = 1;
        yield return Shot("ui-map-upper");
        CastleMap.I.selected = -1; CastleMap.I.selectedWp = -1; CastleMap.I.target = null;
        CastleMap.I.Close();

        // Летающие машины Хогсмида.
        CheckLocation(Rides.CarLot.Count == 3, "Three parked cars");
        var lot = Rides.CarLot[0];
        p.Teleport(lot + new Vector3(-3.5f, 0.3f, 0));
        yield return Frames(5);
        var car = Mount.Nearby(p.transform.position);
        CheckLocation(car != null && !car.hippogriff, "Car nearby");
        CheckLocation(Mount.Hint(p)?.Contains("летающую машину") == true, "Car hint");
        Place(lot + new Vector3(-9f, 0.3f, -6f), lot + Vector3.up);
        yield return Shot("ride-car-lot");
        p.Teleport(lot + new Vector3(-3.5f, 0.3f, 0));
        yield return Frames(3);
        car.Use(p);
        CheckLocation(p.mount == car && p.onBroom && car.transform.IsChildOf(p.transform), "Boarded car");
        p.Teleport(WorldBuilder.HogsmeadeCenter + new Vector3(-20, 30, 30));
        Camera.main.GetComponent<CameraRig>().SnapBehind();
        yield return Frames(30);
        yield return Shot("ride-car-flight");
        var at = p.transform.position;
        p.Dismount();
        CheckLocation(p.mount == null && !p.onBroom && !car.ridden && car.transform.position.y < 3f, "Car parked on ground after exit: " + car.transform.position);

        // Гиппогрифы: поклон, затем полёт.
        p.Teleport(Rides.Paddock + new Vector3(0, 0.3f, -6));
        yield return Frames(5);
        var griff = Mount.Nearby(p.transform.position) ?? Mount.All.First(m => m.hippogriff);
        if (Vector3.Distance(p.transform.position, griff.transform.position) > 4f) p.Teleport(griff.transform.position + griff.transform.forward * 2.5f + Vector3.up * 0.3f);
        yield return Frames(3);
        griff = Mount.Nearby(p.transform.position);
        CheckLocation(griff != null && griff.hippogriff, "Hippogriff nearby");
        Place(griff.transform.position + new Vector3(-6, 0.3f, -7), griff.transform.position + Vector3.up * 1.5f);
        yield return Shot("ride-hippogriff-paddock");
        p.Teleport(griff.transform.position + griff.transform.forward * 2.5f + Vector3.up * 0.3f);
        yield return Frames(3);
        griff.Use(p);
        CheckLocation(p.mount == null, "Hippogriff wants a bow first");
        griff.Use(p);
        CheckLocation(p.mount == griff, "Riding hippogriff after bow");
        p.Teleport(WorldBuilder.LakeCenter + new Vector3(20, 25, -10));
        Camera.main.GetComponent<CameraRig>().SnapBehind();
        yield return Frames(40);
        yield return Shot("ride-hippogriff-flight");
        p.ToggleBroom();
        CheckLocation(p.mount == null && !griff.ridden, "B dismounts hippogriff");

        // Машины над Хогсмидом.
        var skies = FindObjectsByType<SkyCar>(FindObjectsSortMode.None);
        CheckLocation(skies.Length == 4, "Sky cars over Hogsmeade: " + skies.Length);
        yield return ShotFrom("ride-sky-cars", WorldBuilder.HogsmeadeCenter + new Vector3(-60, 14, -60), WorldBuilder.HogsmeadeCenter + Vector3.up * 30);
        Debug.Log($"HM_UI_COVERAGE sets={SpellCaster.SetCount} mounts={Mount.All.Count} learned={c.learned.Count}");
    }
}
