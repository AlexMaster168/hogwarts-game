using System.Collections;
using System.Linq;
using UnityEngine;

// Прогон глав XI–L через настоящие механики: разговоры, узлы заклинаний, улики, бои, сюжетные пороги и сохранение.
public partial class SmokeTest
{
    IEnumerator ChronicleTest()
    {
        SaveGame.TestPath = System.IO.Path.Combine(Application.dataPath, "../Verification/chronicle-save.json");
        System.IO.Directory.CreateDirectory(System.IO.Path.GetDirectoryName(SaveGame.TestPath));
        p.health.invulnerable = true;
        DayNight.I.SetHour(13); DayNight.I.raining = false;
        foreach (var e in Enemy.All.ToArray()) if (e != null) Destroy(e.gameObject);
        GameState.Set(GameMode.Play);
        q.sagaComplete = true;
        q.horrorComplete = true;
        // Старые поручения считаем сданными, чтобы их диалоги не перекрывали новые.
        foreach (var task in SideQuests.I.all) if (!SideQuests.IsChronicle(task)) { task.have = task.need; task.state = SQState.Done; }
        q.SetStep(QuestManager.Step.Free, false);
        yield return Frames(5);
        CheckLocation(QuestManager.Chronicle.Length == QuestManager.ChronicleCount, "Chronicle has 40 chapters");
        for (int a = 0; a < WorldBuilder.ChroniclePositions.Length; a++)
        {
            var c0 = WorldBuilder.ChroniclePositions[a];
            var hills = Physics.OverlapSphere(c0 + Vector3.up, 24f).Where(c => c.transform.parent != null && c.transform.parent.name == "Scenery" && c.bounds.extents.x > 30f).ToArray();
            CheckLocation(hills.Length == 0, $"Arena {WorldBuilder.ChronicleNames[a]} is free of mountains: {hills.Length}");
        }
        for (int i = 0; i < QuestManager.ChronicleCount; i++)
        {
            var c = QuestManager.Chronicle[i];
            CheckLocation(c.boss != null && c.boss.boss && c.boss.minion != null && !string.IsNullOrEmpty(c.title) && c.intro.Length == 2 && q.Npc(c.giver) != null, "Chapter data " + (i + 11));
        }
        CheckLocation(QuestManager.Chronicle.Select(c => c.boss.name).Distinct().Count() == QuestManager.ChronicleCount, "Every chapter has its own boss");

        // Старт у Шарпа.
        var sharp = q.Npc("sharp");
        p.Teleport(sharp.transform.position + Vector3.back * 2);
        q.Talk(sharp);
        yield return Frames(3);
        CheckLocation(q.ChronicleActive && q.chronicleChapter == 0 && q.chronicleStage == 0, "Chronicle started by Sharp");
        var from = Arg("-hmChronicleFrom");
        if (from != null) { q.StartChronicle(int.Parse(from) - 11); yield return Frames(3); yield return AcceptChronicleQuests(); }

        int guard = 0, lastKey = -1, stuck = 0;
        bool savedMid = false, sawBetrayal = false, sawEscape = false;
        while (q.ChronicleActive && guard++ < 1200)
        {
            int key = q.chronicleChapter * 10 + q.chronicleStage + q.chronicleTwist * 5;
            if (key == lastKey) { if (++stuck > 6) { CheckLocation(false, $"Stuck at chapter {q.chronicleChapter + 11} stage {q.chronicleStage}: {q.objective}"); break; } }
            else { stuck = 0; lastKey = key; }

            if (!savedMid && from == null && q.chronicleChapter == 12 && q.chronicleStage == 1)
            {
                savedMid = true;
                foreach (var e in Enemy.All.ToArray()) if (e != null && !e.IsDead) e.Kill();
                yield return Frames(3);
                CheckLocation(SaveGame.Save(false), "Chronicle save");
                q.chronicleChapter = 0; q.chronicleStage = 0;
                CheckLocation(SaveGame.Load(), "Chronicle load");
                yield return Frames(20);
                CheckLocation(q.ChronicleActive && q.chronicleChapter == 12 && q.chronicleStage == 1, $"Chronicle restored: {q.chronicleChapter}/{q.chronicleStage}");
                p.health.invulnerable = true;
                // Незавершённые поручения после загрузки начинаются заново — берём их здесь.
                yield return AcceptChronicleQuests();
            }
            yield return ChronicleStep(v => { if (v == 1) sawBetrayal = true; if (v == 2) sawEscape = true; });
        }
        CheckLocation(sawBetrayal, "Sharp betrays during the headmaster battle");
        CheckLocation(sawEscape, "Sharp escapes at the bridge");
        CheckLocation(q.chronicleComplete && q.step == QuestManager.Step.Free, $"Chronicle complete: {q.chronicleComplete} step={q.step} ch={q.chronicleChapter} st={q.chronicleStage}");
        CheckLocation(q.Npc("sharp").gameObject.activeSelf, "Sharp is back after the finale");
        if (GameState.Mode == GameMode.Victory) yield return Shot("chronicle-victory");
        GameState.Set(GameMode.Play);
        // Дневник Морвейна: все десять страниц подбираются настоящими пикапами.
        for (int i = 0; i < QuestManager.DiaryPages.Length; i++)
        {
            if (q.diaryFound.Contains(i)) continue;
            p.Teleport(QuestManager.DiarySpot(i) - Vector3.up * 1.1f);
            for (int f = 0; f < 30 && !q.diaryFound.Contains(i); f++) yield return null;
            yield return RunDialogue();
        }
        CheckLocation(q.diaryFound.Count == QuestManager.DiaryPages.Length && p.inventory.owned.Contains("gloves_keeper"), "Diary complete: " + q.diaryFound.Count);
        yield return Frames(5);
        foreach (var s in SideQuests.I.all.Where(SideQuests.IsChronicle).ToArray())
        {
            CheckLocation(s.state == SQState.Ready, $"Chronicle side quest ready: {s.id} {s.have}/{s.need} {s.state}");
            var n = q.Npc(s.giver);
            p.Teleport(n.transform.position + n.transform.forward * 1.5f);
            q.Talk(n);
            yield return RunDialogue();
            CheckLocation(s.state == SQState.Done, "Chronicle side quest done: " + s.id);
        }
        GameState.Set(GameMode.Play);

        // Новые чары: реальные снаряды по манекену-врагу.
        foreach (var t in new[] { SpellType.Flipendo, SpellType.Petrificus, SpellType.Descendo, SpellType.Wingardium, SpellType.Expulso, SpellType.Confundo, SpellType.Obliviate, SpellType.Finite, SpellType.Sectumsempra })
        {
            CheckLocation(p.caster.Knows(t), "Learned " + t);
            var foe = Enemy.Spawn(EnemyKind.DarkWizard, WorldBuilder.Courtyard + new Vector3(0, 0.3f, 8), false);
            Place(WorldBuilder.Courtyard + new Vector3(0, 0.3f, 0), foe.transform.position + Vector3.up * 1.3f);
            yield return Frames(20);
            Aim(foe.transform.position + Vector3.up * 1.3f);
            yield return Frames(3);
            float hp = foe.health.current;
            p.caster.DebugCast(t);
            for (int i = 0; i < 40 && Mathf.Approximately(foe.health.current, hp); i++) yield return null;
            CheckLocation(foe.health.current < hp || foe.Charmed || foe.IsDead, $"{t} hits: {hp}->{foe.health.current}");
            if (foe != null) Destroy(foe.gameObject);
            yield return Frames(3);
        }
        p.health.invulnerable = false;
        p.health.current = 10;
        p.caster.DebugCast(SpellType.Episkey);
        CheckLocation(p.health.current > 40, "Episkey heals: " + p.health.current);
        p.health.invulnerable = true;

        // Чит-кнопка.
        int g0 = p.inventory.galleons;
        p.inventory.Cheat();
        CheckLocation(p.inventory.galleons == g0 + Inventory.CheatAmount, "Cheat adds a million");
        foreach (var id in new[] { "robe_gryffindor", "robe_invisibility", "hat_headmaster", "gloves_keeper", "relic_timeturner", "relic_heart", "robe_morvain", "book_finite", "book_sectumsempra" })
            CheckLocation(ItemDB.Get(id) != null && ItemDB.Shops.Values.Any(s => s.items.Contains(id)), "Item in shop " + id);
        GameState.Set(GameMode.Play);
        ShopUI.Open("gladrags", true);
        yield return Shot("shop-new-clothes");
        ShopUI.Open("tomes", true);
        yield return Shot("shop-new-books");
        ShopUI.OpenInventory();
        yield return Shot("inventory-cheat");
        GameState.Set(GameMode.Play);
        yield return Frames(3);
        GameState.Set(GameMode.Paused);
        yield return Shot("pause-cheat");
        GameState.Set(GameMode.Play);
        yield return Frames(3);
        var robe = ItemDB.Get("robe_slytherin");
        p.inventory.Buy(robe);
        CheckLocation(p.inventory.owned.Contains("robe_slytherin"), "Bought new robe");
        Debug.Log($"HM_CHRONICLE_COVERAGE chapters={QuestManager.ChronicleCount} skins={PlayerController.SkinNames.Length}");
    }

    IEnumerator AcceptChronicleQuests()
    {
        yield return Frames(3);
        foreach (var s in SideQuests.I.all.Where(SideQuests.IsChronicle).ToArray())
        {
            CheckLocation(s.state == SQState.Available, "Chronicle side quest unlocked: " + s.id);
            var n = q.Npc(s.giver);
            p.Teleport(n.transform.position + n.transform.forward * 1.5f);
            q.Talk(n);
            yield return RunDialogue();
            CheckLocation(s.state == SQState.Active || s.state == SQState.Ready, "Chronicle side quest accepted: " + s.id);
        }
    }

    IEnumerator ChronicleStep(System.Action<int> seen)
    {
        if (q.talkTarget != null)
        {
            var n = q.Npc(q.talkTarget);
            p.Teleport(n.transform.position + n.transform.forward * 1.5f);
            q.Talk(n);
            yield return RunDialogue();
            yield break;
        }
        int ch = q.chronicleChapter, stage = q.chronicleStage;
        var at = QuestManager.ChronicleSite(ch);
        if (stage == 2 && (ch + 11) is 12 or 47 && q.sagaRunes.Count > 0)
        {
            var r0 = q.sagaRunes[0].transform.position;
            yield return ShotFrom($"chronicle-{ch + 11}-runes", r0 + new Vector3(8f, 6f, -14f), r0 + new Vector3(8f, 1.5f, 0));
        }
        if (stage == 1 && (ch + 11) is 13 or 31)
        {
            Place(at + new Vector3(0, 0.5f, -10), at + Vector3.up * 2);
            yield return Frames(10);
            yield return ShotFrom($"chronicle-{ch + 11}-arena", at + new Vector3(-20f, 12f, -26f), at + Vector3.up * 2);
        }
        if (stage == 2 && q.sagaRunes.Count > 0)
        {
            foreach (var rune in q.sagaRunes.ToArray())
            {
                Place(rune.transform.position + Vector3.back * 4, rune.transform.position + Vector3.up * 1.7f);
                rune.OnSpellHit(new SpellHit { type = rune.required, source = p.gameObject });
                yield return Frames(2);
            }
            yield return Frames(3);
            yield return RunDialogue();
            yield break;
        }
        if (stage == 2)
        {
            var before = p.transform.position;
            p.Teleport(q.markerPos);
            var after = p.transform.position;
            for (int f = 0; f < 4; f++)
            {
                yield return null;
                if (Vector3.Distance(p.transform.position, q.markerPos) > 3f)
                {
                    var cols = Physics.OverlapSphere(q.markerPos + Vector3.up, 1.5f, ~0, QueryTriggerInteraction.Collide);
                    Debug.Log($"HM_CLUE_DRIFT frame={f} before={before} after={after} pos={p.transform.position} mode={GameState.Mode} broom={p.onBroom} cols=" + string.Join(",", cols.Select(c => c.name + "@" + c.transform.parent?.name + c.bounds.center + (c.isTrigger ? "T" : ""))));
                    var near = Enemy.All.Where(e => e != null && (e.transform.position - p.transform.position).sqrMagnitude < 900).Select(e => e.name + (e.IsDead ? "(dead)" : "") + e.transform.position);
                    Debug.Log("HM_CLUE_NEAR " + string.Join(",", near));
                    break;
                }
            }
            CheckLocation(q.InteractionHint() != null, $"Clue hint at chapter {ch + 11}: player={p.transform.position} marker={q.markerPos} mode={GameState.Mode}");
            q.InteractExtension();
            yield return RunDialogue();
            yield break;
        }
        // Бой: урон проходит через обработчик заклинаний (щиты и пороги работают как в игре).
        Place(at + new Vector3(0, 0.5f, -10), at + Vector3.up * 2);
        yield return Frames(3);
        if (stage == 3 && q.boss != null)
        {
            var cf = q.boss.GetComponent<ChronicleEnemy>();
            CheckLocation(cf != null && q.boss.targetable.isBoss && q.boss.targetable.displayName == cf.foe.name, "Boss identity " + (ch + 11));
            int num = ch + 11;
            bool photo = num is 11 or 15 or 21 or 28 or 30 or 35 or 42 or 47 or 49 or 50;
            // Для чистого кадра убираем золото, которое тест не подбирает с арены.
            if (photo) foreach (var coin in FindObjectsByType<Coin>(FindObjectsSortMode.None)) Destroy(coin.gameObject);
            if (photo && GameState.Mode == GameMode.Dialogue) { yield return Shot($"chronicle-{num}-taunt{(q.chronicleTwist == 1 ? "-sharp" : "")}"); yield return RunDialogue(); }
            if (photo && q.boss != null)
            {
                var b = q.boss.transform.position;
                bool big = cf != null && cf.foe.height > 3f;
                GameState.Set(GameMode.Paused);
                yield return ShotFrom($"chronicle-{num}-boss{(q.chronicleTwist == 1 ? "-sharp" : "")}", b + new Vector3(big ? 4f : 2.4f, big ? 3.2f : 2f, big ? 8f : 5.5f), b + Vector3.up * (big ? 2.2f : 1.3f));
                GameState.Set(GameMode.Play);
            }
        }
        for (int round = 0; round < 40 && GameState.Mode == GameMode.Play && q.ChronicleActive && q.chronicleStage == stage && q.chronicleChapter == ch; round++)
        {
            foreach (var e in Enemy.All.ToArray())
            {
                if (e == null || e.IsDead || (e.transform.position - at).sqrMagnitude > 2500) continue;
                var cf = e.GetComponent<ChronicleEnemy>();
                if (cf != null && cf.ShieldUp)
                    e.OnSpellHit(new SpellHit { type = cf.foe.breaker, damage = 1, source = p.gameObject, dir = Vector3.forward });
                e.OnSpellHit(new SpellHit { type = SpellType.Ancient, damage = 5000, source = p.gameObject, dir = Vector3.forward });
            }
            yield return Frames(2);
        }
        if (GameState.Mode == GameMode.Dialogue)
        {
            var first = Dialogue.Current.text ?? "";
            if (first.StartsWith("Довольно! Опусти палочку"))
            {
                seen(1);
                yield return Shot("chronicle-30-headmaster-stops");
                for (int i = 0; i < 3; i++) { Dialogue.Advance(); yield return Frames(2); }
                yield return Shot("chronicle-30-betrayal");
            }
            if (first.StartsWith("Ты стал сильнее")) seen(2);
            yield return RunDialogue();
            yield return Frames(3);
        }
    }
}
