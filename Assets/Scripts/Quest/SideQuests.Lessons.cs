using System.Collections.Generic;
using UnityEngine;

// Уроки преподавателей: по три у каждого из шести, за каждый — заклинание.
// Типы заданий: targets (мишени под конкретные чары), collect (сбор), rings (полёт), defeat (практический бой),
// quiz (устный экзамен прямо в разговоре), brew (варка у котла, [E]).
public partial class SideQuests
{
    public static bool IsLesson(SideQuest q) => q.lesson;
    public readonly List<LessonTarget> lessonTargets = new();
    public readonly List<Pickup> lessonPickups = new();
    public readonly List<BroomRing> lessonRings = new();
    public readonly List<Enemy> lessonFoes = new();
    public int lessonRing;
    public float lessonTime;
    public bool lessonTimer;
    GameObject cauldron;
    SideQuest quizQuest;
    int quizStep;
    // Подсказка тестам: правильный вариант текущего вопроса (или -1).
    public int QuizAnswer => quizQuest != null && quizStep < quizQuest.quiz.Length ? quizQuest.quiz[quizStep].correct : -1;

    void Lesson(string id, string giver, string giverName, string title, string desc, QuestManager.Step unlock, string prereq, string task, int need, int gold,
        SpellType book, Line[] offer, Line[] done, SpellType[] spells = null, Vector3[] spots = null, EnemyKind foe = EnemyKind.DarkWizard,
        (string, string[], int)[] quiz = null, (string, int)[] items = null, float timeLimit = 0f)
    {
        Add(id, giver, giverName, "Урок: " + title, desc, unlock, need, gold, offer, done, items, book);
        var q = all[all.Count - 1];
        q.lesson = true; q.prereq = prereq; q.task = task; q.spells = spells; q.spots = spots; q.foe = foe; q.quiz = quiz; q.timeLimit = timeLimit;
    }

    static Vector3[] Row(Vector3 at, int n, float step, Vector3 dir)
    {
        var r = new Vector3[n];
        for (int i = 0; i < n; i++) r[i] = at + dir * (i - (n - 1) * 0.5f) * step;
        return r;
    }

    void DefineLessons()
    {
        const string Hec = "Профессор Гекат", Sh = "Профессор Шарп", Ro = "Профессор Ронен", Ga = "Профессор Гарлик", Ko = "Мадам Когава", Fi = "Профессор Фиг";
        var yard = WorldBuilder.TrainingCenter + new Vector3(0, 0.05f, 10);
        var court = WorldBuilder.Courtyard + new Vector3(0, 0.05f, -6);
        var pitch = WorldBuilder.KogawaPos + new Vector3(0, 0.05f, 12);
        var S = QuestManager.Step.MeetSebastian;

        // ---------- Гекат: ЗОТИ ----------
        Lesson("lesson_hecat1", "hecat", Hec, "Щит и меч", "Порази 4 мишени на тренировочном дворе любыми чарами", S, null, "targets", 4, 120, SpellType.Expelliarmus,
            new[] { new Line(Hec, "Урок первый. Бой — это не красота, это попадание. Четыре мишени на тренировочном дворе."),
                    new Line(Hec, "Любые чары. Главное — не промахнуться. Справишься — научу обезоруживать.") },
            new[] { new Line(Hec, "Неплохо. Экспеллиармус — первое, чему я учу. Противник без палочки — уже не противник."),
                    new Line(Hec, "Двадцать лет назад я учила одного мальчика... Он был лучшим на курсе. Потом ушёл к Ранроку. Запомни: палочка без совести опаснее любой твари.") },
            new SpellType[] { SpellType.Basic }, Row(yard, 4, 4f, Vector3.right));
        Lesson("lesson_hecat2", "hecat", Hec, "Оглушающие чары", "Победи 4 тёмных магов у восточной стены замка", S, "lesson_hecat1", "defeat", 4, 200, SpellType.Stupefy,
            new[] { new Line(Hec, "Урок второй — практика. У восточной стены засели тёмные маги. Настоящие."),
                    new Line(Hec, "Победи четверых. Я буду смотреть с башни. Если что — кричи погромче.") },
            new[] { new Line(Hec, "Ты вернулся. Целым. Значит, урок усвоен. Держи — Остолбеней."),
                    new Line(Hec, "Тот мальчик... его звали Эдгар. Я нашла его письмо среди вещей пленных. Он пишет, что жалеет. Поздно жалеть, когда уже выбрал сторону.") },
            spots: Row(WorldBuilder.HecatPos + new Vector3(24, 0.3f, -18), 4, 4f, Vector3.right), foe: EnemyKind.DarkWizard);
        Lesson("lesson_hecat3", "hecat", Hec, "Тишина в бою", "Обезоружь 3 мишени Экспеллиармусом", S, "lesson_hecat2", "targets", 3, 300, SpellType.Silencio,
            new[] { new Line(Hec, "Последний урок. Маг, который не может говорить, не может колдовать."),
                    new Line(Hec, "Сначала докажи, что умеешь обезоруживать: три мишени, только Экспеллиармус. Потом научу Силенцио.") },
            new[] { new Line(Hec, "Силенцио. Маги противника замолкают на шесть секунд — больше тебе обычно и не надо."),
                    new Line(Hec, "Эдгар сдался вчера аврорам. Сам. Сказал, что видел, как ты дерёшься, и понял, что проиграл не нам, а себе. Спасибо, ученик.") },
            new[] { SpellType.Expelliarmus }, Row(yard + Vector3.forward * 4, 3, 5f, Vector3.right));

        // ---------- Шарп: зельеварение ----------
        Lesson("lesson_sharp1", "sharp", Sh, "Ингредиенты", "Собери 5 флаконов: зельеварение, лазарет, оранжерея, библиотека, кабинет чар", S, null, "collect", 5, 150, SpellType.Glacius,
            new[] { new Line(Sh, "Зельеварение начинается с кладовой. Мои флаконы разбрелись по замку — студенты опять растащили."),
                    new Line(Sh, "Пять флаконов: зельеварение, лазарет, оранжерея, библиотека, кабинет чар. Принесёшь — научу замораживать испарения.") },
            new[] { new Line(Sh, "Все пять. Аккуратно. Глациус: ледяные чары. Хранит ингредиенты и останавливает врагов."),
                    new Line(Sh, "Мой прадед говаривал: зелье — это воля, налитая во флакон. Странный был человек. Но в зельях понимал.") },
            spots: new[] { new Vector3(14, 1f, 115), new Vector3(-14, 1f, 115), new Vector3(14, 1f, 133), new Vector3(-20, 1f, 47), new Vector3(-14, 1f, 133) });
        Lesson("lesson_sharp2", "sharp", Sh, "Капля удачи", "Свари зелье у котла в классе зельеварения [E]", S, "lesson_sharp1", "brew", 1, 250, SpellType.Diffindo,
            new[] { new Line(Sh, "Сегодня варим основу Феликса Фелициса. Котёл в моём классе, северное крыло."),
                    new Line(Sh, "Три шага, строго по порядку. Перепутаешь — начнёшь заново. Зельеварение не прощает импровизаций.") },
            new[] { new Line(Sh, "Идеальный цвет. Диффиндо — режущие чары; пригодится, чтобы нарезать корни... и не только корни."),
                    new Line(Sh, "Ты заметил, что я не дал тебе медовый сироп? Это мой секрет. Капля — и студент слушает каждое слово учителя. Шучу, конечно.") },
            spots: new[] { new Vector3(16, 0.2f, 116) },
            quiz: new (string, string[], int)[] {
                ("Основа зелья удачи. Что положить первым?", new[] { "Корень асфоделя", "Яйцо огневицы", "Медовый сироп" }, 0),
                ("Теперь — огонь удачи:", new[] { "Медовый сироп", "Яйцо огневицы", "Лунный цветок" }, 1),
                ("Последний штрих:", new[] { "Встряхнуть котёл", "Медовый сироп", "Помешать семь раз по часовой стрелке" }, 2) });
        Lesson("lesson_sharp3", "sharp", Sh, "Холодная голова", "Заморозь 3 мишени-котла Глациусом во дворе", S, "lesson_sharp2", "targets", 3, 350, SpellType.Arresto,
            new[] { new Line(Sh, "Котлы во дворе перегрелись. Три штуки. Только Глациус — огонь их взорвёт."),
                    new Line(Sh, "Справишься — покажу, как замедлить само время вокруг врага.") },
            new[] { new Line(Sh, "Арресто Моментум. Время — тоже ингредиент, ученик. Самый дорогой."),
                    new Line(Sh, "Ты быстро учишься. Слишком быстро для обычного студента. Мне это... нравится. Однажды ты станешь моим лучшим учеником.") },
            new[] { SpellType.Glacius }, Row(court, 3, 5f, Vector3.right));

        // ---------- Ронен: чары ----------
        var K = QuestManager.Step.MeetKogawa;
        Lesson("lesson_ronen1", "ronen", Ro, "Теория чар", "Ответь на вопросы профессора Ронена", K, null, "quiz", 1, 120, SpellType.Accio,
            new[] { new Line(Ro, "Чары — это искусство! Но искусство с правилами. Небольшой устный зачёт, ничего страшного."),
                    new Line(Ro, "Три вопроса. Ошибёшься — спрошу снова, я не злопамятный.") },
            new[] { new Line(Ro, "Браво! Акцио — притягивающие чары. Предмет, враг, потерянный носок — всё летит к тебе."),
                    new Line(Ro, "Знаешь, я ведь стал преподавать из-за брата. Он не мог колдовать — сквиб. Я учил его фокусам без палочки, а он смеялся громче всех. Чары — это радость.") },
            quiz: new (string, string[], int)[] {
                ("Как правильно произносить чары левитации?", new[] { "Левиоса́", "Левио́са", "Левиоз" }, 1),
                ("Что делает Акцио?", new[] { "Отталкивает", "Притягивает", "Поджигает" }, 1),
                ("Какие чары снимают чужое заклинание?", new[] { "Фините Инкантатем", "Люмос", "Риктусемпра" }, 0) });
        Lesson("lesson_ronen2", "ronen", Ro, "Притяжение", "Притяни 4 мишени Акцио во дворе", K, "lesson_ronen1", "targets", 4, 220, SpellType.Tarantallegra,
            new[] { new Line(Ro, "Теория — это хорошо, но Акцио надо почувствовать рукой. Четыре мишени во дворе."),
                    new Line(Ro, "А в награду — мои любимые чары. Враги будут плясать. Буквально!") },
            new[] { new Line(Ro, "Таранталлегра! Ноги противника пускаются в пляс, и ему не до драки."),
                    new Line(Ro, "Этими чарами я развеселил брата в его худший день. Он сказал: «Ты колдуешь не палочкой, а сердцем». Самый лучший комплимент в моей жизни.") },
            new[] { SpellType.Accio }, Row(court + Vector3.left * 2, 4, 4f, Vector3.right));
        Lesson("lesson_ronen3", "ronen", Ro, "Левиоса́ или Левио́са", "Подними 3 мишени Левиосо", K, "lesson_ronen2", "targets", 3, 320, SpellType.Wingardium,
            new[] { new Line(Ro, "Финальный урок! Три мишени, только Левиосо. Поднимаешь — и держишь в голове ударение."),
                    new Line(Ro, "Сдашь — научу настоящей Вингардиум Левиосе.") },
            new[] { new Line(Ro, "Вингардиум Левио́са! Шесть секунд полёта для любого врага."),
                    new Line(Ro, "Брат прислал письмо: открыл в Хогсмиде лавку волшебных фокусов для маггловских детей. Говорит, это я его научил. Нет — это он научил меня.") },
            new[] { SpellType.Levioso }, Row(court + Vector3.forward * 3, 3, 5f, Vector3.right));

        // ---------- Гарлик: травология ----------
        var F = QuestManager.Step.GoForest;
        var gard = new Vector3(36, 0.4f, -32);
        Lesson("lesson_garlick1", "garlick", Ga, "Мандрагоры", "Собери 6 мандрагор у теплиц", F, null, "collect", 6, 150, SpellType.Herbivicus,
            new[] { new Line(Ga, "Мандрагоры разбежались из горшков! Да, они так умеют. Шесть штук прячутся у теплиц."),
                    new Line(Ga, "Собери — и я научу тебя Гербивикусу. Растения станут твоими союзниками.") },
            new[] { new Line(Ga, "Все на месте! Гербивикус: лозы опутывают врагов вокруг цели. Растения помнят доброту."),
                    new Line(Ga, "Знаешь, под Запретным лесом есть корни, которые старше замка. Иногда мне кажется, они шепчут. Глупости, наверное.") },
            spots: new[] { gard + new Vector3(-8, 0, -6), gard + new Vector3(-4, 0, 6), gard + new Vector3(6, 0, -8), gard + new Vector3(9, 0, 4), gard + new Vector3(-10, 0, 2), gard + new Vector3(2, 0, 9) });
        Lesson("lesson_garlick2", "garlick", Ga, "Защита теплиц", "Отбей 4 акромантулов у опушки леса", F, "lesson_garlick1", "defeat", 4, 250, SpellType.Incarcerous,
            new[] { new Line(Ga, "Акромантулы снова тянутся к теплицам с опушки. Четверо уже рядом."),
                    new Line(Ga, "Прогони их — и научу путам. Растения связывают крепче верёвок, но и чары неплохи.") },
            new[] { new Line(Ga, "Инкарцеро — путы, крепкие как корни дуба. Обычного врага держат четыре секунды."),
                    new Line(Ga, "Пауки бежали не к теплицам. Они бежали ОТ леса. Что-то пугает их там, в глубине.") },
            spots: Row(new Vector3(-62, 0.3f, 112), 4, 5f, Vector3.right), foe: EnemyKind.Spider);
        Lesson("lesson_garlick3", "garlick", Ga, "Экзамен травника", "Ответь на вопросы профессора Гарлик", F, "lesson_garlick2", "quiz", 1, 300, SpellType.Aguamenti,
            new[] { new Line(Ga, "Экзамен! Не бойся, я спрашиваю только то, что пригодится в жизни."),
                    new Line(Ga, "Три вопроса о растениях. Поехали!") },
            new[] { new Line(Ga, "Отлично! Агуаменти — вода из палочки. Поливать, тушить, отбиваться от пепельных тварей."),
                    new Line(Ga, "Я посадила у озера лунные цветы в честь тебя. Они светятся только для тех, кто их сажал... и для тех, кто их бережёт.") },
            quiz: new (string, string[], int)[] {
                ("Чем опасен крик взрослой мандрагоры?", new[] { "Он убивает того, кто слышит", "Он усыпляет", "Он безвреден" }, 0),
                ("Что любят Дьявольские силки?", new[] { "Свет и тепло", "Темноту и сырость", "Музыку" }, 1),
                ("Какой цветок светится у озера по ночам?", new[] { "Крапива", "Мандрагора", "Лунный цветок" }, 2) },
            items: new[] { ("rowan", 3), ("wiggenweld", 2) });

        // ---------- Когава: полёты ----------
        var N = QuestManager.Step.MeetNatsai;
        Lesson("lesson_kogawa1", "kogawa", Ko, "Слалом", "Пролети 6 колец над полем [B]", N, null, "rings", 6, 150, SpellType.Ventus,
            new[] { new Line(Ko, "Метла — продолжение тела. Шесть колец над полем, в любом темпе. Просто почувствуй ветер."),
                    new Line(Ko, "Справишься — научу ветер слушаться палочки.") },
            new[] { new Line(Ko, "Хорошая линия! Вентус: порыв ветра, который разбрасывает врагов вокруг точки попадания."),
                    new Line(Ko, "Когда-то я играла ловцом за сборную. Последний матч закончился переломом... и тренерством. Ни о чём не жалею.") },
            spots: new[] { pitch + new Vector3(-10, 9, 6), pitch + new Vector3(-2, 12, 18), pitch + new Vector3(10, 14, 26), pitch + new Vector3(22, 12, 18), pitch + new Vector3(26, 10, 4), pitch + new Vector3(14, 8, -4) });
        Lesson("lesson_kogawa2", "kogawa", Ko, "Скорость ловца", "Пролети 6 колец за 50 секунд", N, "lesson_kogawa1", "rings", 6, 260, SpellType.Flipendo,
            new[] { new Line(Ko, "Теперь — на время. Пятьдесят секунд, шесть колец. Таймер пойдёт с первого кольца."),
                    new Line(Ko, "Shift — твой лучший друг. И не бойся крутых виражей.") },
            new[] { new Line(Ko, "Вот это скорость! Флипендо — подбрасывает врагов, как бладжер."),
                    new Line(Ko, "Ты летаешь, как я в шестнадцать. Только без моих ошибок. Не повторяй их, ладно?") },
            spots: new[] { pitch + new Vector3(-14, 10, 0), pitch + new Vector3(-6, 15, 22), pitch + new Vector3(12, 18, 34), pitch + new Vector3(30, 14, 20), pitch + new Vector3(30, 9, -2), pitch + new Vector3(10, 11, -10) },
            timeLimit: 50f);
        Lesson("lesson_kogawa3", "kogawa", Ko, "Ветер в лицо", "Сбей 4 мишени у поля Вентусом", N, "lesson_kogawa2", "targets", 4, 360, SpellType.Bombarda,
            new[] { new Line(Ko, "Последнее: Вентус на земле. Четыре мишени у поля. Только ветер."),
                    new Line(Ko, "Сдашь — получишь кое-что громкое.") },
            new[] { new Line(Ko, "Бомбарда! Большой взрыв по площади. Осторожно: на поле не применять."),
                    new Line(Ko, "Завтра у сборной отбор. Я написала тебе рекомендацию. Подумай — небо ждёт.") },
            // Южнее Когавы, на открытой тропе: у поля мишени закрывали трибуны.
            new[] { SpellType.Ventus }, Row(WorldBuilder.KogawaPos + new Vector3(0, 0.05f, -12), 4, 4f, Vector3.right));

        // ---------- Фиг: магическая теория ----------
        var R = QuestManager.Step.FigReveal;
        Lesson("lesson_fig1", "fig", Fi, "Теория древней магии", "Ответь на вопросы профессора Фига", R, null, "quiz", 1, 150, SpellType.Lumos,
            new[] { new Line(Fi, "Ты носишь в себе древнюю магию. Пора понимать, что это такое."),
                    new Line(Fi, "Три вопроса. Подумай, прежде чем отвечать: здесь нет случайных ответов.") },
            new[] { new Line(Fi, "Прекрасно. Люмос — свет у палочки. Самые древние тайны начинаются с того, что кто-то зажёг свет."),
                    new Line(Fi, "Хранители верили, что магия — это память мира. Тогда я считал это красивой метафорой. Теперь не уверен.") },
            quiz: new (string, string[], int)[] {
                ("Сколько профессоров-Хранителей берегли древнюю магию?", new[] { "Трое", "Четверо", "Пятеро" }, 2),
                ("Где хранилась реликвия, пробудившая твою магию?", new[] { "В Запретном лесу", "В Хогсмиде", "В подземельях" }, 0),
                ("Что такое древняя магия, по словам Хранителей?", new[] { "Сила без правил", "Память мира о самом себе", "Дар гоблинов" }, 1) });
        Lesson("lesson_fig2", "fig", Fi, "Следы магии", "Найди 4 следа древней магии в библиотеке, Запретной секции, галерее и трофейном зале", R, "lesson_fig1", "collect", 4, 260, SpellType.Reparo,
            new[] { new Line(Fi, "Древняя магия оставляет следы — только ты их видишь. Четыре следа в замке: библиотека, Запретная секция, галерея, трофеи."),
                    new Line(Fi, "Собери их — и я научу тебя восстанавливать то, что сломано.") },
            new[] { new Line(Fi, "Репаро — чары восстановления. Чинят предметы и древние узлы."),
                    new Line(Fi, "Все четыре следа ведут в одну точку — в кабинет директора. Пятый Хранитель... нет, пятеро Хранителей. Странно: в летописи я всегда считал четверых.") },
            spots: new[] { new Vector3(-20, 1f, 47), new Vector3(-26, 7f, 43), new Vector3(-23, 7f, 63), new Vector3(2, 1f, 97) });
        Lesson("lesson_fig3", "fig", Fi, "Три стихии", "Порази мишени огнём, силой и взрывом: Инсендио, Депульсо, Конфринго", R, "lesson_fig2", "targets", 3, 380, SpellType.Finite,
            new[] { new Line(Fi, "Последний урок: три стихии. Каждая мишень во дворе отзывается только на свою."),
                    new Line(Fi, "Инсендио, Депульсо, Конфринго. Найди, где какая, — подписи подскажут.") },
            new[] { new Line(Fi, "Фините Инкантатем — чары, которые отменяют чужое волшебство. Самое скромное и самое важное заклинание."),
                    new Line(Fi, "Ты готов, ученик. Не к экзамену — к правде, которая ждёт за каждым углом этого замка.") },
            new[] { SpellType.Incendio, SpellType.Depulso, SpellType.Confringo }, Row(court + Vector3.forward * 6, 3, 6f, Vector3.right));

        // ---------- Директор: экзамены С.О.В. после всех восемнадцати уроков ----------
        const string Hd = "Директор Блэк";
        string allLessons = string.Join(",", all.FindAll(x => x.lesson).ConvertAll(x => x.id));
        Lesson("owl_theory", "headmaster", Hd, "С.О.В.: теория", "Сдай письменный экзамен у директора", R, allLessons, "quiz", 1, 1500, SpellType.Patronus,
            new[] { new Line(Hd, "Все шесть преподавателей прислали мне отзывы о тебе. Впервые на моей памяти — одинаковые."),
                    new Line(Hd, "Пятый курс заканчивается Стандартами Обучения Волшебству. Пять вопросов по всем предметам. Готов?") },
            new[] { new Line(Hd, "«Превосходно» по теории. Экспекто Патронум — сверх программы. Если ты уже умеешь его вызывать, держи золото."),
                    new Line(Hd, "Остался практический экзамен. Мишени ждут во дворе.") },
            quiz: new (string, string[], int)[] {
                ("ЗОТИ: какие чары обезоруживают противника?", new[] { "Экспеллиармус", "Акцио", "Люмос" }, 0),
                ("Зельеварение: что даёт зелью удачи «огонь»?", new[] { "Корень асфоделя", "Яйцо огневицы", "Лунный цветок" }, 1),
                ("Чары: что делает Таранталлегра?", new[] { "Заставляет плясать", "Замораживает", "Лечит" }, 0),
                ("Травология: что любят Дьявольские силки?", new[] { "Свет и тепло", "Темноту и сырость", "Музыку" }, 1),
                ("Теория магии: какие чары отменяют чужое волшебство?", new[] { "Риктусемпра", "Репаро", "Фините Инкантатем" }, 2) });
        Lesson("owl_practice", "headmaster", Hd, "С.О.В.: практика", "Порази 5 экзаменационных мишеней: Силенцио, Таранталлегра, Гербивикус, Вентус, Фините", R, "owl_theory", "targets", 5, 3000, SpellType.Bombarda,
            new[] { new Line(Hd, "Практика. Пять мишеней во дворе, каждая — чары от своего преподавателя."),
                    new Line(Hd, "Комиссия смотрит из окон. Не волнуйся. Ну, волнуйся, но в меру.") },
            new[] { new Line(Hd, "Двенадцать «Превосходно». Такого не было со времён... впрочем, неважно. Поздравляю."),
                    new Line(Hd, "Хранители когда-то тоже сдавали эти экзамены. Один из них, говорят, сдал лучше всех — и это его погубило. Не повторяй его путь: знание — это ответственность, а не корона.") },
            new[] { SpellType.Silencio, SpellType.Tarantallegra, SpellType.Herbivicus, SpellType.Ventus, SpellType.Finite }, Row(court + Vector3.forward * 9, 5, 4f, Vector3.right),
            items: new[] { ("felix", 3), ("focus", 3) });
    }

    void ClearLesson()
    {
        foreach (var t in lessonTargets) if (t != null) Destroy(t.gameObject);
        lessonTargets.Clear();
        foreach (var p in lessonPickups) if (p != null) Destroy(p.gameObject);
        lessonPickups.Clear();
        foreach (var r in lessonRings) if (r != null) Destroy(r.gameObject);
        lessonRings.Clear();
        foreach (var e in lessonFoes) if (e != null) Destroy(e.gameObject);
        lessonFoes.Clear();
        if (cauldron != null) Destroy(cauldron);
        lessonTimer = false; lessonTime = 0; lessonRing = 0;
        quizQuest = null;
    }

    SideQuest ActiveLesson => all.Find(q => q.lesson && q.state == SQState.Active);

    void AcceptLesson(SideQuest q)
    {
        // Одновременно идёт один урок: старый реквизит убираем.
        foreach (var other in all) if (other != q && other.lesson && other.state == SQState.Active) { other.state = SQState.Available; other.have = 0; }
        ClearLesson();
        q.have = 0;
        switch (q.task)
        {
            case "targets":
                for (int i = 0; i < q.spots.Length; i++)
                    lessonTargets.Add(LessonTarget.Create(q.spots[i], q.spells[i % q.spells.Length], t => Progress(q, 1)));
                break;
            case "collect":
                foreach (var p in q.spots)
                    lessonPickups.Add(Pickup.Spawn(p, new Color(1f, 0.85f, 0.45f), 0.42f, 2.2f, h => { lessonPickups.Remove(h); Progress(q, 1); }, q.giver == "garlick"));
                break;
            case "rings":
                for (int i = 0; i < q.spots.Length; i++)
                {
                    var next = q.spots[(i + 1) % q.spots.Length];
                    var prev = q.spots[(i + q.spots.Length - 1) % q.spots.Length];
                    lessonRings.Add(BroomRing.Spawn(q.spots[i], (next - prev).normalized));
                }
                lessonRings[0].SetActive(true);
                if (!P.hasBroom) HUD.ShowToast("Нужна метла — её выдаёт мадам Когава по сюжету", new Color(1f, 0.6f, 0.4f));
                break;
            case "defeat":
                foreach (var p in q.spots) lessonFoes.Add(Enemy.Spawn(q.foe, p, false));
                break;
            case "brew":
                var at = q.spots[0];
                cauldron = Prims.Cyl(WorldBuilder.Dynamic, at, 0.7f, 0.9f, MatLib.Solid(new Color(0.08f, 0.08f, 0.09f), 0.6f), false);
                Prims.Cyl(cauldron.transform.parent, at + Vector3.up * 0.9f, 0.6f, 0.05f, MatLib.Glow(new Color(1f, 0.8f, 0.3f), 2f), false).transform.SetParent(cauldron.transform, true);
                break;
            case "quiz":
                StartQuiz(q);
                break;
        }
    }

    void StartQuiz(SideQuest q) { quizQuest = q; quizStep = 0; AskQuiz(); }

    void AskQuiz()
    {
        var q = quizQuest;
        if (q == null) return;
        if (quizStep >= q.quiz.Length)
        {
            quizQuest = null;
            Ready(q);
            Dialogue.Show(() => Complete(q), q.done);
            return;
        }
        var (question, options, correct) = q.quiz[quizStep];
        string who = q.task == "brew" ? "Котёл" : q.giverName;
        Dialogue.Choice(who, $"({quizStep + 1}/{q.quiz.Length}) {question}", options, pick =>
        {
            if (pick == correct) { quizStep++; SFX.Play("pickup", 0.4f); }
            else { HUD.ShowToast(q.task == "brew" ? "Зелье зашипело и почернело. Начнём сначала!" : "Неверно. Подумай ещё раз.", new Color(1f, 0.55f, 0.4f)); if (q.task == "brew") quizStep = 0; }
            AskQuiz();
        });
    }

    public string LessonHint()
    {
        var q = ActiveLesson;
        if (q == null || q.task != "brew" || cauldron == null) return null;
        return Vector3.Distance(P.transform.position, q.spots[0]) < 3.2f ? "[E] Варить зелье" : null;
    }

    public bool LessonInteract()
    {
        if (LessonHint() == null) return false;
        StartQuiz(ActiveLesson);
        return true;
    }

    void UpdateLessons()
    {
        var q = ActiveLesson;
        if (q == null) return;
        if (q.task == "defeat")
        {
            int alive = 0;
            foreach (var e in lessonFoes)
            {
                if (e == null || e.IsDead) continue;
                alive++;
                if ((P.transform.position - e.transform.position).sqrMagnitude < 900) e.aggro = true;
            }
            q.have = q.need - alive;
            if (alive == 0 && lessonFoes.Count > 0) { lessonFoes.Clear(); Ready(q); }
        }
        else if (q.task == "rings" && lessonRing < lessonRings.Count)
        {
            if (lessonTimer)
            {
                lessonTime += Time.deltaTime;
                if (q.timeLimit > 0 && lessonTime > q.timeLimit)
                {
                    HUD.ShowToast("Не успел! Кольца начинаются заново.", new Color(1f, 0.5f, 0.4f));
                    AcceptLesson(q);
                    return;
                }
            }
            var ring = lessonRings[lessonRing];
            if (ring != null && (P.transform.position + Vector3.up - ring.transform.position).magnitude < 5.5f)
            {
                ring.Pass();
                lessonRing++;
                lessonTimer = true;
                SFX.Play("ring", 0.7f);
                Progress(q, 1);
                if (lessonRing < lessonRings.Count) lessonRings[lessonRing].SetActive(true);
            }
        }
    }

    public string LessonTimer()
    {
        var q = ActiveLesson;
        return q != null && q.task == "rings" && q.timeLimit > 0 && lessonTimer ? $"Урок: {lessonTime:0.0} / {q.timeLimit:0} с" : null;
    }

    Vector3? LessonMarker(SideQuest q)
    {
        Vector3? best = null; float bd = float.MaxValue;
        void Try(Vector3 v) { float d = (v - P.transform.position).sqrMagnitude; if (d < bd) { bd = d; best = v; } }
        switch (q.task)
        {
            case "targets": foreach (var t in lessonTargets) if (t != null && !t.lit) Try(t.transform.position); break;
            case "collect": foreach (var p in lessonPickups) if (p != null) Try(p.transform.position); break;
            case "rings": return lessonRing < lessonRings.Count && lessonRings[lessonRing] != null ? lessonRings[lessonRing].transform.position : null;
            case "defeat": foreach (var e in lessonFoes) if (e != null && !e.IsDead) Try(e.transform.position); break;
            case "brew": return q.spots[0];
        }
        return best;
    }
}

// Учебная мишень: загорается только от нужных чар (Basic — от любых).
public class LessonTarget : MonoBehaviour, ISpellTarget
{
    public SpellType required;
    public bool lit;
    System.Action<LessonTarget> onLit;
    Renderer disc;
    Targetable target;

    public static LessonTarget Create(Vector3 pos, SpellType spell, System.Action<LessonTarget> cb)
    {
        var go = new GameObject("Мишень урока");
        go.transform.SetParent(WorldBuilder.Dynamic, false);
        go.transform.position = pos;
        var t = go.AddComponent<LessonTarget>();
        t.required = spell; t.onLit = cb;
        var col = go.AddComponent<CapsuleCollider>(); col.center = Vector3.up * 1.1f; col.height = 2.2f; col.radius = 0.5f;
        Prims.Cyl(go.transform, Vector3.zero, 0.08f, 1.2f, MatLib.Solid(new Color(0.3f, 0.2f, 0.1f)), false);
        var color = spell == SpellType.Basic ? SpellCaster.BasicColor : GameManager.I.player.caster.Slot(spell).color;
        t.disc = Prims.Make(PrimitiveType.Cylinder, go.transform, Vector3.up * 1.5f, new Vector3(1f, 0.04f, 1f), MatLib.Glow(color, 1.6f), false, Quaternion.Euler(90, 0, 0)).GetComponent<Renderer>();
        Prims.Make(PrimitiveType.Cylinder, go.transform, Vector3.up * 1.5f + Vector3.forward * -0.03f, new Vector3(0.45f, 0.05f, 0.45f), MatLib.Solid(Color.white), false, Quaternion.Euler(90, 0, 0));
        var hp = go.AddComponent<Health>(); hp.Init(1); hp.invulnerable = true;
        t.target = go.AddComponent<Targetable>(); t.target.health = hp; t.target.displayName = "Мишень: " + (spell == SpellType.Basic ? "любые чары" : GameManager.I.player.caster.Slot(spell).name); t.target.aimHeight = 1.5f;
        return t;
    }

    public void OnSpellHit(SpellHit hit)
    {
        if (lit) return;
        var p = GameManager.I.player;
        if (hit.source != null && hit.source != p.gameObject) return;
        if (required != SpellType.Basic && hit.type != required)
        {
            HUD.Float(transform.position + Vector3.up * 3f, "Нужны чары: " + p.caster.Slot(required).name, Color.white);
            return;
        }
        lit = true;
        disc.sharedMaterial = MatLib.Glow(Color.green, 2.5f);
        target.enabled = false;
        FX.Burst(transform.position + Vector3.up * 1.5f, Color.green, 30, 4f, 0.4f, 0.6f);
        SFX.Play("pickup", 0.5f);
        onLit?.Invoke(this);
    }
}
