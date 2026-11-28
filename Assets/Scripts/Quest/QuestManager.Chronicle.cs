using System.Collections.Generic;
using UnityEngine;

// Главы XI–L «Хроника Пятого Хранителя»: 40 глав по пять этапов.
// 0 — разговор с наставником, 1 — стража на арене, 2 — узлы заклинаний или улика, 3 — босс, 4 — доклад наставнику.
// Сюжетные главы: XXX — бой с директором и предательство Шарпа, XXXV — засада Шарпа, XLIX — Шарп Возвышенный, L — Пятый Хранитель.
public partial class QuestManager
{
    public const int ChronicleCount = 40, ChronicleFirst = 11;
    public const int HeadmasterChapter = 19, BridgeChapter = 24, AscendedChapter = 38, FinalChapter = 39;
    public bool ChronicleActive => step == Step.Chronicle;
    public bool chronicleComplete;
    public int chronicleChapter, chronicleStage;
    // 0 — директор, 1 — Шарп после предательства (только глава XXX).
    public int chronicleTwist;
    readonly List<Enemy> chronicleFoes = new();
    readonly List<Pickup> chronicleClues = new();
    GameObject chronicleClue;
    bool chronicleScene, chronicleTaunted;
    public string victoryLine = "Разлом закрыт. Хогвартс спасён.";

    const string Head = "Директор Блэк", Sharp = "Профессор Шарп", Fifth = "Пятый Хранитель";

    public struct ChronicleChapter
    {
        public string title, giver, clue, outro;
        public string[] intro;
        public ChronicleFoe boss;
        public bool puzzle;
    }

    static readonly string[] ArcGivers = { "sharp", "fig", "natsai", "hecat", "headmaster", "ronen", "kogawa", "headmaster" };
    static readonly string[] ArcTitles = { "Шёпот портретов", "Пятый Хранитель", "Серые мантии", "Суд директора", "Бегство изменника", "Тайны мира", "Армия Пятого", "Сердце мира" };
    // Каждой арке — своя свита.
    static readonly ChronicleFoe[] ArcMinions =
    {
        new() { name = "Каменная гаргулья", model = "goblin_male", height = 1.9f, hp = 200, tint = new Color(0.6f, 0.6f, 0.65f), baseKind = EnemyKind.Werewolf, gold = 120 },
        new() { name = "Призрак гробницы", model = "worker_male", height = 1.9f, hp = 170, tint = new Color(0.65f, 0.8f, 0.75f), baseKind = EnemyKind.Inferius, gold = 110 },
        new() { name = "Серая мантия", model = "rpg_rogue", height = 1.85f, hp = 190, tint = new Color(0.55f, 0.55f, 0.6f), baseKind = EnemyKind.DarkWizard, gold = 140 },
        new() { name = "Страж портрета", model = "suit_male", height = 1.9f, hp = 210, tint = new Color(0.95f, 0.8f, 0.45f), baseKind = EnemyKind.DarkWizard, gold = 150 },
        new() { name = "Гомункул Шарпа", model = "goblin_male", height = 1.5f, hp = 160, tint = new Color(0.45f, 0.9f, 0.35f), baseKind = EnemyKind.Goblin, gold = 130 },
        new() { name = "Звёздный дух", model = "kimono_male", height = 2f, hp = 220, tint = new Color(0.55f, 0.8f, 1f), baseKind = EnemyKind.DarkWizard, gold = 170 },
        new() { name = "Пустотный рыцарь", model = "ninja_male", height = 2.1f, hp = 280, tint = new Color(0.55f, 0.35f, 0.85f), baseKind = EnemyKind.Berserker, gold = 190 },
        new() { name = "Осколок Пятого", model = "rpg_wizard", height = 2.1f, hp = 300, tint = new Color(0.4f, 0.2f, 0.55f), baseKind = EnemyKind.Werewolf, gold = 220 },
    };
    // Спеллы, которые Хроника выдаёт по одному в главах XI–XX.
    static readonly SpellType[] ChronicleSpells =
    {
        SpellType.Flipendo, SpellType.Petrificus, SpellType.Sectumsempra, SpellType.Descendo, SpellType.Confundo,
        SpellType.Finite, SpellType.Wingardium, SpellType.Expulso, SpellType.Episkey, SpellType.Obliviate,
    };

    static ChronicleFoe B(string name, string model, float h, Color c, SpellType breaker, int pattern, float minFrac = 0)
        => new() { name = name, model = model, height = h, tint = c, breaker = breaker, pattern = pattern, boss = true, minFrac = minFrac };

    static ChronicleChapter Ch(string title, string a, string b, string clue, string outro, ChronicleFoe boss, bool puzzle)
        => new() { title = title, intro = new[] { a, b }, clue = clue, outro = outro, boss = boss, puzzle = puzzle };

    static ChronicleChapter[] chronicle;
    public static ChronicleChapter[] Chronicle => chronicle ??= BuildChronicle();

    static ChronicleChapter[] BuildChronicle()
    {
        Color grey = new(0.6f, 0.6f, 0.65f), gold = new(1f, 0.8f, 0.35f), green = new(0.3f, 0.85f, 0.35f), blue = new(0.4f, 0.6f, 1f),
            red = new(1f, 0.3f, 0.25f), violet = new(0.7f, 0.35f, 1f), cyan = new(0.35f, 0.9f, 0.95f), dark = new(0.3f, 0.15f, 0.4f);
        var list = new[]
        {
            // ---- Арка I. Шёпот портретов (наставник — Шарп) ----
            Ch("Тени Омута", "Портреты директоров шепчутся по ночам. Повторяют одно слово: «Пятый».", "Я научу тебя Флипендо. Проверь Зал гаргулий на западе — там шёпот громче всего.",
                "В камне выбито: «Хранителей было пятеро. Пятого вычеркнули из всех летописей».", "Пятый Хранитель... Директор Блэк знает больше, чем говорит. Держи ухо востро.",
                B("Безликий страж", "giant", 3.8f, grey, SpellType.Flipendo, 1), false),
            Ch("Каменные гаргульи", "Гаргульи замка оживают и уходят на запад. Кто-то их зовёт.", "Петрификус Тоталус остановит любую тварь. Выучи его как следует.",
                "", "Гаргульи слушались чужого голоса. Голоса, который звучит как... директорский.",
                B("Гаргулья-привратник", "giant", 3.6f, new Color(0.5f, 0.5f, 0.55f), SpellType.Petrificus, 3), true),
            Ch("Немой портрет", "Один портрет в кабинете директора опустел. Его хозяин сбежал из рамы.", "Возьми Сектумсемпру. Тёмные чары — но против того, кто прячется в рамах, иначе нельзя.",
                "На обороте рамы подпись: «Блэк. Последнее предупреждение».", "Видишь? Подпись директора. Я же говорил — он что-то скрывает.",
                B("Рама-пожиратель", "suit_male", 2.4f, gold, SpellType.Sectumsempra, 4), false),
            Ch("Подпись чернилами", "Чернила в архиве ожили и переписывают хроники. Каждую ночь — новые страницы.", "Десцендо сбивает с ног всё, что парит. Пригодится против чернильных теней.",
                "", "Переписанные страницы обвиняют Хранителей в измене. Кто-то готовит почву для лжи.",
                B("Чернильный фантом", "rpg_wizard", 2.4f, new Color(0.15f, 0.15f, 0.25f), SpellType.Descendo, 0), true),
            Ch("Ложный след", "Люди в серых мантиях ищут вход в Колодец звёзд. Их командир — бывший аврор.", "Конфундус собьёт их с толку. Иди, а я займусь бумагами директора.",
                "У командира письмо: «Ключ к Сердцу — в кабинете директора».", "Всё сходится на директоре, ученик. Но доказательств мало. Пока мало.",
                B("Серый командир", "rpg_rogue", 2.3f, grey, SpellType.Confundo, 2), false),
            // ---- Арка II. Пятый Хранитель (наставник — Фиг) ----
            Ch("Забытая гробница", "Шарп прав в одном: Пятый существовал. Его звали Морвейн, и его стёрли из истории.", "Фините Инкантатем снимает чужие чары. Без него в гробнице Морвейна не выжить.",
                "Эпитафия: «Он хотел, чтобы древняя магия служила одному. Мы остановили его ценой своих имён».", "Четверо Хранителей предали Пятого забвению — чтобы спасти мир. Страшная цена.",
                B("Страж гробницы", "giant", 4f, new Color(0.55f, 0.7f, 0.6f), SpellType.Finite, 1), false),
            Ch("Песнь из глубин", "В Затонувшем храме поют. Песня зовёт учеников по ночам — уже трое ходили во сне.", "Вингардиум Левиоса поднимет тебя над страхом. Ну и врагов тоже.",
                "", "Песня стихла. В воде нашли медальон с гербом... Шарпов.",
                B("Сирена глубин", "witch", 2.4f, cyan, SpellType.Wingardium, 3), true),
            Ch("Пепельная летопись", "Курган пепла на юге — место, где сожгли все записи о Морвейне. Но пепел помнит.", "Экспульсо разметёт пепельную стражу. Осторожно: взрывается широко.",
                "Обгоревший лист: «Кровь Морвейна жива. Его потомки носят другое имя».", "Потомки Пятого живы. Нам нужно знать, кто они, раньше, чем они узнают о Сердце.",
                B("Летописец пепла", "oldclassy_male", 2.4f, new Color(1f, 0.45f, 0.15f), SpellType.Expulso, 0), false),
            Ch("Рунный лабиринт", "Руны на Звёздной площади сложились в лабиринт. В центре что-то просыпается.", "Эпискеи залечит раны прямо в бою. Тебе понадобится.",
                "", "Лабиринт охранял имя. Я прочёл его, но пока не скажу. Сначала проверю.",
                B("Рунный минотавр", "giant", 4.2f, gold, SpellType.Reducto, 1), true),
            Ch("Голос Пятого", "Морвейн говорит с кем-то в замке. Через зеркала, через сны. Нужен его голос.", "Обливиэйт заставит забыть. Последнее, чему я учу тебя в этой арке.",
                "Голос из Колодца: «Мой наследник уже рядом с тобой, ученик. Он учит тебя».", "«Он учит тебя»... Будь осторожен. Не доверяй никому. Даже мне.",
                B("Эхо Морвейна", "rpg_wizard", 2.6f, dark, SpellType.Obliviate, 4), false),
            // ---- Арка III. Серые мантии (наставник — Натсай) ----
            Ch("Хогсмид в огне", "Серые мантии подожгли склады в Хогсмиде. Они ищут что-то у людей.", "Их база — бастион на северо-востоке. Я пойду с тобой мысленно, а ты — по-настоящему.",
                "Список фамилий. Все — старые семьи. Одна обведена: «Шарп».", "Они собирают кровь старых семей. Для ритуала Сердца, не иначе.",
                B("Поджигатель", "rpg_rogue", 2.3f, red, SpellType.Aguamenti, 0), false),
            Ch("Подземный рынок", "Под Хогсмидом открылся рынок краденых артефактов. Хозяйка торгует осколками Сердца.", "Осколки нельзя продавать. Найди хозяйку и выбей из неё имя покупателя.",
                "", "Покупатель платил школьными галлеонами. Чеканка Хогвартса. Кто-то из замка.",
                B("Хозяйка рынка", "suit_female", 2.3f, gold, SpellType.Incarcerous, 2), true),
            Ch("Похититель снов", "Ученики видят одинаковые кошмары: тёмная фигура тянет их к колодцу.", "Похититель питается снами. Найди его у Колодца звёзд, пока не поздно.",
                "Сны ведут к одному месту — Сердцу мира под землёй.", "Ученики проснулись. Но каждый помнит запах зелья. Странного, медового.",
                B("Похититель снов", "kimono_female", 2.4f, violet, SpellType.Petrificus, 4), false),
            Ch("Маска палача", "Палач серых мантий казнит предателей культа. Значит, внутри культа раскол.", "Победишь палача — его люди разбегутся. А маска расскажет, кому он служит.",
                "", "Под маской — пустота. Палача сделали зельем. Тем самым, медовым.",
                B("Серый палач", "ninja_male", 2.5f, grey, SpellType.Glacius, 3), true),
            Ch("Верховный жрец", "Жрец серых мантий проводит ритуал в бастионе. Это конец культа — или начало чего-то худшего.", "Сорви ритуал. Я подниму Хогсмид, если что-то вырвется наружу.",
                "Последние слова ритуала: «Во имя директора, что откроет Сердце».", "Жрец назвал директора. Мне не нравится, как удобно всё складывается.",
                B("Верховный жрец мантий", "oldclassy_male", 2.5f, grey, SpellType.Rictusempra, 2), false),
            // ---- Арка IV. Суд директора (наставник — Гекат) ----
            Ch("Письма без подписи", "Шарп собрал «улики» против директора и требует суда. Я ему не верю. Проверь сам.", "Призрак-почтальон носит письма между замком и культом. Перехвати его.",
                "Письма написаны разными почерками. Подделаны — но очень искусно.", "Подделки. Кто-то очень хочет, чтобы мы поверили в вину Блэка.",
                B("Почтовый призрак", "witch", 2.3f, new Color(0.8f, 0.85f, 0.9f), SpellType.Levioso, 4), false),
            Ch("Портретная стража", "Директор закрыл свой кабинет. Портреты не пускают никого. Совет требует ответа.", "Пройди мимо стражи портретов на Звёздной площади, там вход в архив директора.",
                "", "В архиве директора — карта Сердца мира. Он искал его. Но зачем?",
                B("Портретный страж", "suit_male", 2.4f, gold, SpellType.Finite, 1), true),
            Ch("Голем совета", "Совет профессоров собрался. Но голем-охранник взбесился и атакует всех.", "Кто-то испортил голема прямо перед советом. Останови его.",
                "В сердце голема — флакон с медовым зельем.", "Медовое зелье. Его варят только в одной лаборатории замка...",
                B("Голем совета", "giant", 4.2f, new Color(0.7f, 0.6f, 0.5f), SpellType.Depulso, 1), false),
            Ch("Ночь на башне", "Директор вызвал тебя на Звёздную площадь. Один на один. Шарп говорит — это ловушка.", "Шарп будет рядом «на всякий случай». Охотник ночи уже ждёт у обсерватории — расчисти путь.",
                "", "Директор ждёт. Шарп улыбается. Что-то здесь не так.",
                B("Астральный охотник", "rpg_rogue", 2.4f, blue, SpellType.Descendo, 3), true),
            Ch("Битва с директором", "Директор Блэк отказался сдать палочку. Шарп требует, чтобы ты остановил его силой.", "Иди на Звёздную площадь. Будь готов ко всему — к любой правде.",
                "Звёзды над площадью складываются в предупреждение: «Не доверяй учителю зелий».", "Ты жив. Директор жив. А Шарп... Шарп всё это время лгал нам.",
                B(Head, "oldclassy_male", 2.4f, new Color(0.35f, 0.3f, 0.6f), SpellType.Expelliarmus, 2, 0.5f), false),
            // ---- Арка V. Бегство изменника (наставник — директор) ----
            Ch("Пустой кабинет", "Шарп бежал. Его кабинет пуст, но гомункулы, которых он оставил, ещё живы.", "Его лаборатория на юге. Найди, что он варил все эти годы.",
                "Рецепт: «Медовая покорность. Капля — и ученик верит учителю во всём».", "Он поил тебя этим зельем? Нет... он поил им весь замок. Понемногу.",
                B("Ядовитый гомункул", "goblin_male", 2.2f, green, SpellType.Aguamenti, 0), false),
            Ch("Алхимическая химера", "В лаборатории Шарпа ожило чудовище из сотни зелий.", "Химера охраняет его записи. Без записей мы не найдём Шарпа.",
                "", "Записи Шарпа: он потомок Морвейна. Пятый Хранитель — его прапрадед.",
                B("Алхимическая химера", "giant", 4f, green, SpellType.Glacius, 2), true),
            Ch("Тайник в шахте", "Шарп прятал осколки Сердца в старой шахте. Тролли сторожат вход.", "Забери осколки, пока он не вернулся за ними.",
                "Одного осколка не хватает. Самого большого.", "Самый большой осколок у него. Значит, он уже идёт к Сердцу.",
                B("Рудный тролль", "giant", 4.4f, new Color(0.6f, 0.45f, 0.3f), SpellType.Reducto, 1), false),
            Ch("Ледяной след", "Шарп ушёл через Затонувший храм и заморозил за собой воду. Там проснулся змей.", "Растопи путь. Змей — его последняя преграда.",
                "", "След ведёт на юг, к мосту. Он хочет вернуться в замок. Зачем?",
                B("Морозный змей", "ninja_male", 2.6f, new Color(0.6f, 0.85f, 1f), SpellType.Incendio, 3), true),
            Ch("Засада у моста", "Шарп ждёт тебя на Пепельном кургане. Он прислал сову: «Приходи один».", "Это ловушка, но другого шанса не будет. Я буду рядом.",
                "Пепел складывается в слова: «Ученик, ты мог стать моим наследником».", "Он снова ушёл. Но теперь мы знаем куда: к Вратам Сердца.",
                B(Sharp, "doctor_male_young", 2.3f, new Color(0.3f, 0.6f, 0.35f), SpellType.Finite, 0, 0.4f), false),
            // ---- Арка VI. Тайны мира (наставник — Ронен) ----
            Ch("Колодец звёзд", "Древняя магия не из Хогвартса. Она старше. Колодец звёзд — один из её истоков.", "Спустись к Колодцу. Звёздный пожиратель пьёт из него силу.",
                "Надпись на колодце: «Магия — это память мира о себе самом».", "Магия — память мира! Профессор Фиг будет в восторге. А я в ужасе.",
                B("Звёздный пожиратель", "kimono_male", 2.6f, blue, SpellType.Levioso, 4), false),
            Ch("Корни мира", "Под Запретным лесом сплелись корни, которые держат саму землю. Колосс рвёт их.", "Если корни лопнут, лес рухнет в Сердце. Останови колосса!",
                "", "Корни ведут к Сердцу. Все пути магии ведут к нему.",
                B("Древесный колосс", "giant", 4.6f, new Color(0.4f, 0.6f, 0.25f), SpellType.Incendio, 1), true),
            Ch("Затонувший храм", "Храм под водой построили первые волшебники. Там хранится первая палочка.", "Хранитель глубин не отдаст её просто так.",
                "Первая палочка была не палочкой, а ключом. Ключом к Сердцу.", "Ключ... Шарп ищет ключ. А мы только что его нашли первыми!",
                B("Хранитель глубин", "giant", 4.2f, cyan, SpellType.Glacius, 2), false),
            Ch("Небесная обсерватория", "Механический оракул предсказывает падение Хогвартса. Его нужно расспросить — или сломать.", "Оракул защищается. Будь вежлив, пока это помогает.",
                "", "Оракул сказал: «Сердце проснётся в ночь, когда ученик сразит учителя».",
                B("Механический оракул", "giant", 3.8f, gold, SpellType.Reducto, 3), true),
            Ch("Карта мира", "Все тайны сложились в карту. Картограф бездны хочет стереть её.", "Сохрани карту. Это последняя тайна перед битвой.",
                "Карта показывает: Сердце мира — под Вратами на северо-западе.", "Мы знаем всё. Теперь — война. Мадам Когава соберёт летунов.",
                B("Картограф бездны", "oldclassy_female", 2.4f, violet, SpellType.Finite, 4), false),
            // ---- Арка VII. Армия Пятого (наставник — Когава) ----
            Ch("Пробуждение рыцарей", "Шарп поднял пустотных рыцарей Морвейна. Они идут на замок.", "Перехвати их капитана, пока армия не собралась.",
                "", "Капитан пал. Но рыцарей сотни. Нам нужна вся школа.",
                B("Капитан пустоты", "ninja_male", 2.7f, violet, SpellType.Petrificus, 2), true),
            Ch("Осада Бастиона", "Рыцари заняли Бастион серых мантий. Оттуда они бьют по Хогсмиду.", "Сломай осадного великана — и бастион наш.",
                "Знамя Морвейна над бастионом. Под ним — кровь Шарпа на камне.", "Бастион наш! Хогсмид в безопасности. Пока.",
                B("Осадный великан", "giant", 5f, dark, SpellType.Depulso, 1), false),
            Ch("Корни под проклятием", "Рыцари травят Корни мира. Лес гниёт на глазах.", "Очисти корни. Узлы заклинаний вернут им жизнь.",
                "", "Лес дышит снова. Рыцари отступают к Вратам.",
                B("Гнилостный друид", "rpg_wizard", 2.5f, new Color(0.45f, 0.5f, 0.2f), SpellType.Aguamenti, 0), true),
            Ch("Крылатый ужас", "Над обсерваторией кружит тварь Морвейна. Мётлы не могут взлететь.", "Сбей её Десцендо — и небо снова наше.",
                "Перья твари — из пепла сожжённых летописей.", "Небо чистое. Последний бой — у Врат.",
                B("Крылатый ужас", "witch", 2.6f, new Color(0.2f, 0.15f, 0.2f), SpellType.Descendo, 3), false),
            Ch("Генерал Пятого", "Генерал рыцарей держит дорогу к Вратам Сердца.", "Победи его — и путь откроется.",
                "", "Генерал сказал перед смертью: «Шарп — лишь сосуд. Хозяин придёт сам».",
                B("Генерал Пятого", "giant", 4.6f, violet, SpellType.Expulso, 2), true),
            // ---- Арка VIII. Сердце мира (наставник — директор) ----
            Ch("Врата Сердца", "Врата Сердца открыты. Шарп внутри. Привратник не пропустит никого живого.", "Я пойду следом. Директора тоже можно научить храбрости.",
                "На вратах: «Войдёт ученик. Выйдет хранитель».", "Ты прошёл. Дальше — испытание Основателей.",
                B("Привратник Сердца", "giant", 4.8f, new Color(0.85f, 0.3f, 1f), SpellType.Finite, 1), false),
            Ch("Испытание четырёх", "Тень Основателей проверяет каждого, кто идёт к Сердцу.", "Четыре узла — четыре факультета. Пройди их в правильном порядке.",
                "", "Основатели признали тебя. Шарпа — нет. Он прорвался силой.",
                B("Тень Основателей", "oldclassy_male", 2.6f, gold, SpellType.Levioso, 4), true),
            Ch("Зеркало Морвейна", "У Врат стоит зеркало. В нём — ты сам, но с глазами Пятого.", "Морвейн показывает, кем ты мог стать. Разбей отражение.",
                "", "Отражение рассыпалось. Ты выбрал себя, а не его.",
                B("Отражение героя", "rpg_rogue", 2.3f, new Color(0.75f, 0.75f, 0.9f), SpellType.Obliviate, 4), true),
            Ch("Последний урок", "Шарп ждёт у Сердца. Он уже не совсем человек.", "Поговори с ним, если сможешь. Если нет — останови.",
                "Шарп шепчет: «Я хотел, чтобы меня запомнили. Как его забыли...»", "Шарп был сосудом. Пятый Хранитель вышел из него — и он у Сердца.",
                B("Шарп Возвышенный", "doctor_male_young", 2.8f, new Color(0.25f, 0.9f, 0.4f), SpellType.Finite, 2), true),
            Ch("Сердце мира", "Морвейн, Пятый Хранитель, обрёл тело. Это последний бой.", "Всё, чему ты научился — ради этой минуты. Хогвартс с тобой.",
                "Сердце мира бьётся: «Магия принадлежит всем, кто её помнит».", "Пятый Хранитель повержен. Сердце уснуло. А Шарп... жив и свободен от него.",
                B(Fifth, "rpg_wizard", 3.2f, new Color(0.6f, 0.2f, 0.9f), SpellType.Petrificus, 4), false),
        };
        if (list.Length != ChronicleCount) Debug.LogError("Chronicle chapters: " + list.Length);
        for (int i = 0; i < list.Length; i++)
        {
            int arc = i / 5;
            list[i].giver = ArcGivers[arc];
            var b = list[i].boss;
            b.hp = 2400f + i * 70f;
            b.gold = 1800 + i * 60;
            b.minion = ArcMinions[arc];
            if (b.pattern == 2 && b.minion == null) b.pattern = 0;
        }
        list[HeadmasterChapter].boss.hp = 3200;
        list[FinalChapter].boss.hp = 5600;
        list[AscendedChapter].boss.hp = 4800;
        return list;
    }

    public static string ChronicleArc(int ch) => ArcTitles[Mathf.Clamp(ch / 5, 0, ArcTitles.Length - 1)];
    // Арена каждой главы — по сюжету (индексы WorldBuilder.ChroniclePositions).
    static readonly int[] ChronicleSiteOf =
    {
        0, 0, 1, 8, 2,   0, 4, 5, 1, 2,   3, 3, 2, 3, 3,   8, 1, 0, 8, 1,
        6, 6, 5, 4, 5,   2, 7, 4, 8, 1,   0, 3, 7, 8, 9,   9, 9, 9, 9, 9,
    };
    public static Vector3 ChronicleSite(int ch) => WorldBuilder.ChroniclePositions[ChronicleSiteOf[ch]];
    public static string ChronicleSiteName(int ch) => WorldBuilder.ChronicleNames[ChronicleSiteOf[ch]];
    public static string ChronicleChaptersAt(int site)
    {
        var nums = new List<string>();
        for (int i = 0; i < ChronicleSiteOf.Length; i++) if (ChronicleSiteOf[i] == site) nums.Add((i + ChronicleFirst).ToString());
        return "Хроника, главы " + string.Join(", ", nums) + ".";
    }
    // Главы, которые выдаёт директор, кроме того стартовый доклад после XXX тоже ему.
    string ChronicleGiver(int ch, int stage) => ch == HeadmasterChapter && stage == 4 ? "headmaster" : Chronicle[ch].giver;

    public void StartChronicle(int chapter = 0, int stage = 0)
    {
        // Чары саги, на которых держатся щиты боссов, выдаются на случай старого сохранения.
        foreach (var s in new[] { SpellType.Aguamenti, SpellType.Reducto, SpellType.Incarcerous, SpellType.Rictusempra, SpellType.Glacius, SpellType.Depulso, SpellType.Levioso, SpellType.Incendio })
            P.caster.Learn(s);
        chronicleChapter = Mathf.Clamp(chapter, 0, ChronicleCount - 1);
        chronicleStage = Mathf.Clamp(stage, 0, 4);
        SetStep(Step.Chronicle, false);
        SpawnDiary();
    }

    void ClearChronicle()
    {
        foreach (var e in chronicleFoes) if (e != null) Destroy(e.gameObject);
        chronicleFoes.Clear();
        foreach (var c in chronicleClues) if (c != null) Destroy(c.gameObject);
        chronicleClues.Clear();
        if (chronicleClue != null) Destroy(chronicleClue);
        chronicleScene = false;
        chronicleTaunted = false;
    }

    // Шарп пропадает из замка после предательства, директор переезжает во двор после боя.
    public void RefreshChronicleNpcs()
    {
        int ch = chronicleChapter, st = chronicleStage;
        bool arc = ChronicleActive;
        var sharp = Npc("sharp");
        if (sharp != null) sharp.gameObject.SetActive(!(arc && (ch > HeadmasterChapter || (ch == HeadmasterChapter && st >= 3))));
        var head = Npc("headmaster");
        if (head == null) return;
        head.gameObject.SetActive(!(arc && ch == HeadmasterChapter && st == 3));
        bool yard = arc && (ch > HeadmasterChapter || (ch == HeadmasterChapter && st == 4));
        head.transform.position = yard ? WorldBuilder.Courtyard + new Vector3(-3, 0, 6) : HeadmasterHome;
    }
    public static readonly Vector3 HeadmasterHome = new(27f, 6.2f, 41f);

    void ConfigureChronicle()
    {
        ClearChronicle();
        int ch = chronicleChapter, stage = chronicleStage;
        var data = Chronicle[ch];
        var at = ChronicleSite(ch);
        title = $"Глава {ch + ChronicleFirst}. {data.title}";
        checkpoint = at + Vector3.back * 24;
        Marker(at);
        RefreshChronicleNpcs();
        switch (stage)
        {
            case 0: case 4:
            {
                talkTarget = ChronicleGiver(ch, stage);
                var n = Npc(talkTarget);
                objective = stage == 0 ? $"«{ChronicleArc(ch)}»: поговори с наставником ({n.displayName})" : $"Вернись к наставнику ({n.displayName}) с докладом";
                Marker(n.transform.position); checkpoint = WorldBuilder.Courtyard;
                break;
            }
            case 1:
                objective = $"Отправляйся в место «{ChronicleSiteName(ch)}» и победи стражу";
                for (int i = 0; i < 3 + Difficulty.Cur.extra; i++)
                    chronicleFoes.Add(ChronicleSpawn(data.boss.minion, at + new Vector3(-7 + i * 4.5f, 0.5f, 4)));
                break;
            case 2:
                if (data.puzzle)
                {
                    objective = "Зажги три узла по порядку нужными чарами";
                    var spells = ChroniclePuzzle(ch);
                    for (int i = 0; i < 3; i++) sagaRunes.Add(SagaRune.Create(this, at + new Vector3(-8 + i * 8, 0.3f, -5), i, spells[i]));
                }
                else
                {
                    objective = "Изучи древнюю улику в центре арены [E]";
                    Marker(at + Vector3.back * 3);
                    chronicleClue = Prims.Sphere(WorldBuilder.Dynamic, markerPos + Vector3.up * 0.9f, 0.5f, MatLib.Glow(WorldBuilder.ChronicleColors[ChronicleSiteOf[ch]], 2.5f));
                }
                break;
            case 3:
            {
                var foe = data.boss;
                if (ch == HeadmasterChapter && chronicleTwist == 1) foe = SharpTraitor();
                objective = $"{foe.name}: щит снимают чары «{P.caster.Slot(foe.breaker).name}»";
                if (ch == HeadmasterChapter) objective = chronicleTwist == 0 ? "Дуэль с директором Блэком: Экспеллиармус снимает его щит" : "Шарп предал всех! Фините Инкантатем снимает его щит";
                boss = ChronicleSpawn(foe, at + Vector3.forward * 5 + Vector3.up * 0.5f);
                chronicleFoes.Add(boss);
                break;
            }
        }
    }

    static ChronicleFoe SharpTraitor() => B(Sharp + " — изменник", "doctor_male_young", 2.4f, new Color(0.25f, 0.65f, 0.3f), SpellType.Finite, 3, 0.35f).With(3600, ArcMinions[4]);

    public static SpellType[] ChroniclePuzzle(int ch)
    {
        // Только одиночные снаряды: площадные чары задели бы соседние узлы.
        var pool = new List<SpellType> { SpellType.Depulso, SpellType.Levioso, SpellType.Aguamenti, SpellType.Reducto, SpellType.Glacius, SpellType.Incarcerous, SpellType.Rictusempra };
        foreach (var s in new[] { SpellType.Flipendo, SpellType.Petrificus, SpellType.Descendo, SpellType.Finite, SpellType.Wingardium })
            if (System.Array.IndexOf(ChronicleSpells, s) <= ch) pool.Add(s);
        var pick = new List<SpellType>();
        for (int k = ch * 5; pick.Count < 3; k += 3)
        {
            var s = pool[k % pool.Count];
            if (!pick.Contains(s)) pick.Add(s);
        }
        return pick.ToArray();
    }

    Enemy ChronicleSpawn(ChronicleFoe foe, Vector3 at)
    {
        var e = ChronicleEnemy.Spawn(foe, at);
        e.Died += _ => enemiesDefeated++;
        return e;
    }

    bool UpdateChronicle()
    {
        if (!ChronicleActive) return false;
        playTime += Time.deltaTime;
        if (chronicleScene) return true;
        int ch = chronicleChapter;
        if (chronicleStage == 1 || chronicleStage == 3)
        {
            int alive = 0;
            foreach (var e in chronicleFoes)
            {
                if (e == null || e.IsDead) continue;
                alive++;
                if ((P.transform.position - e.transform.position).sqrMagnitude < 1600) e.aggro = true;
            }
            progress = chronicleStage == 3 && boss != null && !boss.IsDead ? $"Босс: {Mathf.CeilToInt(boss.health.Frac * 100)}%" : "Врагов: " + alive;
            if (chronicleStage == 3 && boss != null && !boss.IsDead && !chronicleTaunted && (P.transform.position - boss.transform.position).sqrMagnitude < 26f * 26f)
            {
                chronicleTaunted = true;
                BossTaunt(ch);
                return true;
            }
            if (chronicleStage == 3 && boss != null && !boss.IsDead)
            {
                var cf = boss.GetComponent<ChronicleEnemy>();
                if (cf != null && cf.foe.minFrac > 0 && boss.health.Frac <= cf.foe.minFrac + 0.01f) { ScriptedThreshold(ch); return true; }
            }
            if (alive == 0) AdvanceChronicle();
        }
        else if (chronicleStage == 2 && Chronicle[ch].puzzle)
        {
            progress = $"Узлы: {sagaOrder}/3. Ошибка порядка сбрасывает цепь";
            if (sagaOrder == 3) AdvanceChronicle();
        }
        return true;
    }

    // Сюжетные пороги: директор останавливает бой, Шарп предаёт и сбегает.
    void ScriptedThreshold(int ch)
    {
        chronicleScene = true;
        var b = boss;
        if (ch == HeadmasterChapter && chronicleTwist == 0)
        {
            Dialogue.Show(() =>
                {
                    if (b != null) { FX.Burst(b.transform.position + Vector3.up, new Color(0.25f, 1f, 0.35f), 120, 10f, 0.9f, 1f); Destroy(b.gameObject); }
                    chronicleTwist = 1;
                    ConfigureChronicle();
                    HUD.ShowToast("Предательство! Профессор Шарп атакует", new Color(1f, 0.35f, 0.3f));
                },
                new Line(Head, "Довольно! Опусти палочку, ученик. Посмотри на печать на этих письмах — это не мой герб."),
                new Line(Head, "Это герб Морвейна. Пятого Хранителя. Тот, кто прислал тебя сюда, хочет моей смерти."),
                new Line(Sharp, "Браво, директор. Жаль, что вы догадались так поздно."),
                new Line(Sharp, "(заклятие бьёт директора в спину) Ступефай! ...Ученик, ты был лучшим орудием, что я когда-либо варил."),
                new Line(Sharp, "Медовое зелье, Морвейн, письма — всё моё. Сердце мира откроется для крови Пятого. Для меня."),
                new Line(You, "Вы учили меня... Всё это время вы мне лгали!"),
                new Line(Sharp, "Я учил тебя слушаться. Последний урок — проигрывать. Защищайся!"));
        }
        else
        {
            bool bridge = ch == BridgeChapter;
            Dialogue.Show(() =>
                {
                    if (b != null) { FX.Burst(b.transform.position + Vector3.up, new Color(0.3f, 0.9f, 0.4f), 90, 9f, 0.8f, 1f); Destroy(b.gameObject); }
                    chronicleTwist = 0;
                    AdvanceChronicle(true);
                },
                new Line(Sharp, bridge ? "Ты стал сильнее. Медовое зелье больше не держит тебя... Жаль." : "Достаточно! Ты не сможешь меня удержать, мальчишка."),
                new Line(Sharp, bridge ? "Встретимся у Сердца, ученик. Там я закончу этот урок." : "(вспышка зелёного дыма) Ищи меня у Врат Сердца, если хватит смелости!"),
                new Line(You, "Он снова ушёл..."));
        }
    }

    string ChronicleHint()
    {
        if (!ChronicleActive || chronicleStage != 2 || Chronicle[chronicleChapter].puzzle || chronicleScene) return null;
        return Vector3.Distance(P.transform.position, markerPos) < 4 ? "[E] Изучить улику" : null;
    }
    bool InteractChronicle()
    {
        if (ChronicleHint() == null) return false;
        if (chronicleClue != null) Destroy(chronicleClue);
        SFX.Play("ancient", 0.6f);
        AdvanceChronicle();
        return true;
    }
    bool TalkChronicle(NPC npc)
    {
        if (step == Step.Free && sagaComplete && !chronicleComplete && npc.id == "sharp") { StartChronicle(chronicleChapter, 0); return true; }
        if (!ChronicleActive || npc.id != talkTarget) return false;
        AdvanceChronicle();
        return true;
    }

    void AdvanceChronicle(bool skipLine = false)
    {
        int ch = chronicleChapter, stage = chronicleStage;
        var data = Chronicle[ch];
        string who = Npc(ChronicleGiver(ch, stage))?.displayName ?? Fig;
        Line[] lines = stage switch
        {
            0 => ChronicleIntroLines(ch, new[] { new Line(who, data.intro[0]), new Line(who, data.intro[1]) }),
            1 => new[] { new Line(You, $"Стража «{ChronicleSiteName(ch)}» отступила. {(data.puzzle ? "Узлы ждут заклинаний." : "В центре что-то светится.")}") },
            2 => new[] { new Line("Хроника", data.puzzle ? "Узлы вспыхнули. Земля дрожит: хозяин этого места идёт." : data.clue) },
            3 => new[] { new Line(You, data.clue.Length > 0 && data.puzzle ? data.clue : $"{data.boss.name} повержен. Пора к наставнику.") },
            _ => ChronicleOutroLines(ch, new[] { new Line(who, data.outro) }),
        };
        if (ch == AscendedChapter && stage == 3)
            lines = new[] { new Line(Sharp, "Я... свободен? Он сидел во мне годами. Я слышал его голос в каждом котле."),
                new Line(Fifth, "Сосуд разбит. Неважно. Сердце уже узнало мою кровь. Иди ко мне, ученик."),
                new Line(You, data.outro) };
        System.Action done = () =>
            {
                chronicleScene = false;
                if (stage == 3)
                    foreach (var e in Enemy.All.ToArray())
                        if (e != null && !e.IsDead && e.GetComponent<ChronicleEnemy>() != null) e.Kill();
                if (stage == 0 && ch < ChronicleSpells.Length) P.caster.Learn(ChronicleSpells[ch]);
                int reward = 400 + ch * 40;
                P.inventory.AddGold(reward);
                if (Progression.I != null) Progression.I.Gain(150 + ch * 10);
                if (stage < 4) { chronicleStage = stage + 1; SetStep(Step.Chronicle, false); }
                else if (ch + 1 < ChronicleCount)
                {
                    chronicleChapter = ch + 1; chronicleStage = 0; chronicleTwist = 0;
                    SetStep(Step.Chronicle, false);
                    HUD.ShowToast($"Глава {ch + ChronicleFirst} завершена! Награда: {reward} галлеонов", new Color(1f, 0.8f, 0.3f));
                    SFX.Play("quest", 0.6f);
                }
                else
                {
                    chronicleComplete = true;
                    victoryLine = "Пятый Хранитель повержен. Сердце мира уснуло, а Хогвартс свободен.";
                    SetStep(Step.Free);
                    RefreshChronicleNpcs();
                    GameState.Set(GameMode.Victory);
                }
                if (stage == 0) HUD.ShowToast("Новое задание: " + title, new Color(1f, 0.85f, 0.45f));
            };
        if (skipLine) done(); else Dialogue.Show(done, lines);
    }
}

public static class ChronicleFoeExt
{
    public static ChronicleFoe With(this ChronicleFoe f, float hp, ChronicleFoe minion) { f.hp = hp; f.minion = minion; f.gold = 2500; return f; }
}
