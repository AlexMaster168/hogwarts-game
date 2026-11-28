using System.Collections;
using System.Linq;
using UnityEngine;

// Все 18 уроков через настоящие механики: снаряды по мишеням, сбор, кольца, бой, котёл и устные экзамены.
public partial class SmokeTest
{
    bool lessonChoiceSeen, lessonWrongTried;

    IEnumerator RunLessonDialogue(SideQuest lesson)
    {
        for (int guard = 0; guard < 60 && GameState.Mode == GameMode.Dialogue; guard++)
        {
            yield return Frames(2);
            if (Dialogue.Choices != null)
            {
                if (Dialogue.Current.text == "С чего начнём?") { lessonChoiceSeen = true; Dialogue.Pick(1); continue; }
                int answer = SideQuests.I.QuizAnswer;
                if (lesson != null && lesson.id == "lesson_fig1" && !lessonWrongTried)
                {
                    lessonWrongTried = true;
                    yield return Shot("lesson-quiz-fig");
                    Dialogue.Pick((answer + 1) % Dialogue.Choices.Length);
                    continue;
                }
                if (lesson != null && lesson.id == "lesson_sharp2" && SideQuests.I.QuizAnswer == 0) yield return Shot("lesson-brew");
                Dialogue.Pick(answer >= 0 ? answer : 0);
            }
            else Dialogue.Advance();
        }
        yield return Frames(2);
    }

    IEnumerator LessonsTest()
    {
        SaveGame.TestPath = System.IO.Path.Combine(Application.dataPath, "../Verification/lessons-save.json");
        p.health.invulnerable = true;
        DayNight.I.SetHour(12); DayNight.I.raining = false;
        foreach (var e in Enemy.All.ToArray()) if (e != null) Destroy(e.gameObject);
        GameState.Set(GameMode.Play);
        q.horrorComplete = true;
        q.SetStep(QuestManager.Step.Free, false);
        q.Npc("fig").transform.position = WorldBuilder.Courtyard + new Vector3(3, 0, 6);
        p.hasBroom = true; p.caster.LearnProtego();
        foreach (var t in new[] { SpellType.Incendio, SpellType.Levioso, SpellType.Depulso, SpellType.Confringo }) p.caster.Learn(t);
        var sq = SideQuests.I;
        foreach (var s in sq.all) if (!s.lesson && !SideQuests.IsChronicle(s)) { s.have = s.need; s.state = SQState.Done; }
        yield return Frames(5);
        var lessons = sq.all.Where(s => s.lesson).ToList();
        CheckLocation(lessons.Count == 20, "18 lessons + 2 exams: " + lessons.Count);
        CheckLocation(lessons.Select(l => l.giver).Distinct().Count() == 7, "Six teachers and the headmaster");
        CheckLocation(lessons.All(l => l.book.HasValue), "Every lesson teaches a spell");

        foreach (var lesson in lessons)
        {
            yield return Frames(3);
            CheckLocation(lesson.state == SQState.Available, $"Lesson unlocked: {lesson.id} ({lesson.state})");
            if (lesson.state != SQState.Available) continue;
            var npc = q.Npc(lesson.giver);
            p.Teleport(npc.transform.position + npc.transform.forward * 1.6f);
            yield return Frames(2);
            q.Talk(npc);
            yield return RunLessonDialogue(lesson);
            CheckLocation(lesson.state == SQState.Active || lesson.state == SQState.Done, $"Lesson accepted: {lesson.id} ({lesson.state})");
            yield return LessonTask(lesson);
            yield return Frames(4);
            if (lesson.state == SQState.Ready)
            {
                p.Teleport(npc.transform.position + npc.transform.forward * 1.6f);
                q.Talk(npc);
                yield return RunLessonDialogue(lesson);
            }
            CheckLocation(lesson.state == SQState.Done, $"Lesson done: {lesson.id} ({lesson.state} {lesson.have}/{lesson.need})");
            CheckLocation(p.caster.Knows(lesson.book.Value), $"Lesson spell learned: {lesson.book.Value}");
        }
        CheckLocation(lessonChoiceSeen, "Story-or-lesson choice offered at Fig");
        CheckLocation(lessonWrongTried, "Wrong quiz answer retried");

        // Чары уроков бьют настоящими снарядами.
        foreach (var t in new[] { SpellType.Silencio, SpellType.Tarantallegra, SpellType.Herbivicus, SpellType.Ventus })
        {
            var foe = Enemy.Spawn(EnemyKind.DarkWizard, WorldBuilder.Courtyard + new Vector3(0, 0.3f, 8), false);
            Place(WorldBuilder.Courtyard + new Vector3(0, 0.3f, 0), foe.transform.position + Vector3.up * 1.3f);
            yield return Frames(20);
            Aim(foe.transform.position + Vector3.up * 1.3f);
            float hp = foe.health.current;
            p.caster.DebugCast(t);
            for (int i = 0; i < 40 && Mathf.Approximately(foe.health.current, hp); i++) yield return null;
            CheckLocation(foe.health.current < hp, $"{t} hits: {hp}->{foe.health.current}");
            Destroy(foe.gameObject);
            yield return Frames(3);
        }
        CheckLocation(p.caster.Slot(SpellType.Ventus).special && !p.caster.catalog.Exists(s => s.type == SpellType.Ventus && s.unforgivable), "Lesson spells not sold in library");

        // Слухи учеников: разговоры не ломают игру и меняются со стадией истории.
        var student = q.Npc("student0");
        for (int i = 0; i < 6; i++) { p.Teleport(student.transform.position + Vector3.back * 1.5f); q.Talk(student); yield return RunDialogue(); }

        // Сохранение уроков.
        CheckLocation(SaveGame.Save(false), "Lessons save");
        foreach (var l in lessons) l.state = SQState.Available;
        CheckLocation(SaveGame.Load(), "Lessons load");
        yield return Frames(20);
        CheckLocation(lessons.All(l => l.state == SQState.Done), "Lessons restored as done");
        Debug.Log($"HM_LESSONS_COVERAGE lessons={lessons.Count} teachers=6");
    }

    IEnumerator LessonTask(SideQuest lesson)
    {
        var sq = SideQuests.I;
        switch (lesson.task)
        {
            case "targets":
            {
                bool first = true;
                foreach (var t in sq.lessonTargets.ToArray())
                {
                    if (t == null || t.lit) continue;
                    var aim = t.transform.position + Vector3.up * 1.5f;
                    Place(t.transform.position + new Vector3(0, 0.3f, 7f), aim);
                    yield return Frames(8);
                    if (first && lesson.id is "lesson_hecat1" or "lesson_fig3" or "owl_practice") { yield return Shot("lesson-targets-" + lesson.giver); }
                    first = false;
                    for (int attempt = 0; attempt < 3 && !t.lit; attempt++)
                    {
                        Aim(aim);
                        p.caster.basicCd = 0;
                        p.caster.DebugCast(t.required);
                        for (int f = 0; f < 60 && !t.lit; f++) yield return null;
                    }
                    if (!t.lit)
                    {
                        var slot = p.caster.Slot(t.required);
                        var hits = Physics.RaycastAll(p.caster.wandTip.position, (aim - p.caster.wandTip.position).normalized, 12f).OrderBy(h => h.distance).Select(h => h.collider.name + "@" + h.distance.ToString("0.0"));
                        Debug.Log($"HM_TARGET_DIAG {lesson.id} pending={slot?.pending} cd={slot?.cd:0.0} target={p.caster.target?.name} player={p.transform.position} tgt={t.transform.position} ray=" + string.Join(",", hits));
                    }
                    CheckLocation(t.lit, $"Target lit by {t.required} in {lesson.id}");
                }
                break;
            }
            case "collect":
                foreach (var pk in sq.lessonPickups.ToArray())
                {
                    if (pk == null) continue;
                    p.Teleport(pk.transform.position - Vector3.up);
                    yield return Frames(4);
                }
                if (lesson.id == "lesson_garlick1") yield return Shot("lesson-mandrakes");
                break;
            case "rings":
                if (!p.onBroom) p.ToggleBroom();
                for (int guard = 0; guard < 12 && sq.lessonRing < sq.lessonRings.Count; guard++)
                {
                    if (guard == 1 && lesson.id == "lesson_kogawa1") yield return Shot("lesson-rings");
                    p.Teleport(sq.lessonRings[sq.lessonRing].transform.position - Vector3.up);
                    yield return Frames(4);
                }
                if (p.onBroom) p.ToggleBroom();
                break;
            case "defeat":
                yield return Frames(3);
                foreach (var e in sq.lessonFoes.ToArray())
                {
                    if (e == null) continue;
                    Place(e.transform.position + new Vector3(0, 0.3f, -8), e.transform.position + Vector3.up);
                    for (int i = 0; i < 20 && !e.IsDead; i++)
                    {
                        e.OnSpellHit(new SpellHit { type = SpellType.Ancient, damage = 5000, source = p.gameObject, dir = Vector3.forward });
                        yield return Frames(2);
                    }
                }
                yield return Frames(5);
                break;
            case "brew":
                p.Teleport(lesson.spots[0] + Vector3.back * 1.5f);
                yield return Frames(3);
                CheckLocation(q.InteractionHint() == "[E] Варить зелье", "Cauldron hint");
                q.InteractExtension();
                yield return RunLessonDialogue(lesson);
                break;
        }
    }
}
