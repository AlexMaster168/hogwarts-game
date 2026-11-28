using System.Linq;
using UnityEngine;

public static partial class ItemDB
{
    static void Stock(string shop, params string[] ids)
    {
        var old = Shops[shop]; Shops[shop] = (old.title, old.items.Concat(ids).ToArray());
    }
    static void AddLateStock()
    {
        Add(new ItemDef { id = "bottomless_satchel", name = "Бездонная сумка зелий", kind = ItemKind.Artifact, price = 15000, desc = "Все 8 зелий доступны даже при нулевом запасе и не расходуются. Надень в слот артефакта. Пауза между глотками — 1 сек.", color = new Color(0.5f, 1f, 0.7f) });
        Stock("pippin", "bottomless_satchel");
        Add(new ItemDef { id = "broom_silver", name = "Серебряная стрела", kind = ItemKind.Broom, price = 6500, broomBonus = 1.25f, desc = "Скорость полёта +125%.", color = Color.gray });
        Add(new ItemDef { id = "broom_thunder", name = "Громовой странник", kind = ItemKind.Broom, price = 16000, broomBonus = 1.5f, desc = "Скорость +150%, здоровье +80.", hpBonus = 80, color = Color.cyan });
        Add(new ItemDef { id = "broom_keeper", name = "Наследие Хранителя", kind = ItemKind.Broom, price = 28000, broomBonus = 1.75f, cdBonus = 0.1f, desc = "Скорость +175%, перезарядка −10%.", color = new Color(0.6f, 0.4f, 1f) });
        Stock("spintwitches", "broom_silver", "broom_thunder", "broom_keeper");
        Gear("robe_auror", "Мантия аврора", ItemKind.Robe, 4500, 0.2f, 0.2f, 60, 0, new Color(0.15f, 0.25f, 0.45f));
        Gear("robe_keeper", "Одеяние Хранителя", ItemKind.Robe, 12000, 0.35f, 0.25f, 120, 0, new Color(0.55f, 0.4f, 0.2f));
        Gear("robe_storm", "Мантия грозы", ItemKind.Robe, 18000, 0.6f, 0, 0, 0.15f, new Color(0.25f, 0.45f, 0.7f));
        Gear("hat_archivist", "Капюшон архивариуса", ItemKind.Hat, 5500, 0, 0, 140, 0.15f, new Color(0.7f, 0.65f, 0.5f));
        Gear("hat_auror", "Шляпа старшего аврора", ItemKind.Hat, 9000, 0.25f, 0.15f, 60, 0, new Color(0.15f, 0.2f, 0.3f));
        Gear("gloves_duelist", "Перчатки мастера дуэлей", ItemKind.Gloves, 7000, 0.2f, 0, 0, 0.3f, new Color(0.5f, 0.2f, 0.2f));
        Gear("gloves_warden", "Рукавицы часового", ItemKind.Gloves, 11000, 0, 0.2f, 80, 0.25f, new Color(0.7f, 0.5f, 0.25f));
        Stock("gladrags", "robe_auror", "robe_keeper", "robe_storm", "hat_archivist", "hat_auror", "gloves_duelist", "gloves_warden");
        Gear("relic_phoenix", "Перо феникса", ItemKind.Artifact, 8000, 0.2f, 0, 100, 0, new Color(1f, 0.5f, 0.1f));
        Gear("relic_hourglass", "Песочные часы Хранителя", ItemKind.Artifact, 12500, 0, 0, 0, 0.25f, Color.yellow);
        Gear("relic_aegis", "Печать несокрушимости", ItemKind.Artifact, 20000, 0, 0.3f, 180, 0, Color.cyan);
        Stock("tomes", "relic_phoenix", "relic_hourglass", "relic_aegis");
        Gear("relic_hunger", "Осколок голода", ItemKind.Artifact, 24000, 0.75f, 0, 0, 0, new Color(0.8f, 0.1f, 0.3f));
        Stock("darkgear", "relic_hunger");
        Book("book_lumos", SpellType.Lumos, "Люмос", "Свет на 35 секунд; проявляет узлы и снимает щит Регента.", 1200);
        Book("book_reparo", SpellType.Reparo, "Репаро", "Восстанавливает узлы механизма в радиусе 10 м.", 1800);
        Book("book_aguamenti", SpellType.Aguamenti, "Агуаменти", "Водяной заряд; двойной урон пепельникам, снимает огненный щит.", 2200);
        Book("book_reducto", SpellType.Reducto, "Редукто", "75 урона; пробивает рунную броню.", 4000);
        Book("book_incarcerous", SpellType.Incarcerous, "Инкарцеро", "Связывает обычного врага на 4 с, тяжёлого на 0,8 с.", 3000);
        Book("book_rictusempra", SpellType.Rictusempra, "Риктусемпра", "Прерывает атаку и оглушает на 2,8 с (тяжёлого на 0,6 с).", 2000);
        Stock("tomes", "book_lumos", "book_reparo", "book_aguamenti", "book_reducto", "book_incarcerous", "book_rictusempra");
        AddChronicleStock();
    }

    // Книги новых чар и большая партия одежды и артефактов.
    static void AddChronicleStock()
    {
        Book("book_flipendo", SpellType.Flipendo, "Флипендо", "Подбрасывает и отбрасывает врага, оглушая на 1,5 с.", 900);
        Book("book_petrificus", SpellType.Petrificus, "Петрификус Тоталус", "Оцепенение: обычный враг застывает на 5 с и получает +50% урона.", 2600);
        Book("book_descendo", SpellType.Descendo, "Десцендо", "Обрушивает поднятого врага: ×2,5 урона по левитирующим.", 1800);
        Book("book_wingardium", SpellType.Wingardium, "Вингардиум Левиоса", "Поднимает врага в воздух на 6 с.", 1500);
        Book("book_expulso", SpellType.Expulso, "Экспульсо", "Взрыв по площади 4,5 м с отбрасыванием.", 3200);
        Book("book_confundo", SpellType.Confundo, "Конфундус", "Враг 7 с сражается на твоей стороне (боссы сопротивляются).", 2800);
        Book("book_obliviate", SpellType.Obliviate, "Обливиэйт", "Враг забывает о тебе и стоит в растерянности 3 с.", 2400);
        Book("book_finite", SpellType.Finite, "Фините Инкантатем", "Снимает чары с врага и холод с тебя; разбивает щиты многих боссов Хроники.", 2000);
        Book("book_episkey", SpellType.Episkey, "Эпискеи", "Лечит 35 здоровья прямо в бою.", 3500);
        Book("book_sectumsempra", SpellType.Sectumsempra, "Сектумсемпра", "ТЁМНОЕ. Невидимые клинки: 60 урона и долгое кровотечение.", 4800, true);
        Stock("tomes", "book_flipendo", "book_petrificus", "book_descendo", "book_wingardium", "book_expulso", "book_confundo", "book_obliviate", "book_finite", "book_episkey");
        Stock("darkcamp", "book_sectumsempra");
        Stock("shady", "book_sectumsempra");

        Gear("robe_gryffindor", "Мантия Гриффиндора", ItemKind.Robe, 2500, 0.15f, 0.1f, 40, 0, new Color(0.6f, 0.08f, 0.08f));
        Gear("robe_slytherin", "Мантия Слизерина", ItemKind.Robe, 2500, 0.2f, 0.05f, 20, 0.05f, new Color(0.08f, 0.35f, 0.15f));
        Gear("robe_ravenclaw", "Мантия Когтеврана", ItemKind.Robe, 2500, 0.1f, 0.05f, 20, 0.12f, new Color(0.1f, 0.18f, 0.45f));
        Gear("robe_hufflepuff", "Мантия Пуффендуя", ItemKind.Robe, 2500, 0.05f, 0.15f, 70, 0, new Color(0.75f, 0.6f, 0.1f));
        Gear("robe_invisibility", "Мантия-невидимка (копия)", ItemKind.Robe, 26000, 0.3f, 0.35f, 100, 0.15f, new Color(0.7f, 0.75f, 0.85f));
        Gear("robe_winter", "Зимняя мантия с мехом", ItemKind.Robe, 6000, 0.1f, 0.25f, 90, 0, new Color(0.55f, 0.45f, 0.35f));
        Gear("robe_ball", "Бальная мантия", ItemKind.Robe, 9000, 0.3f, 0.1f, 50, 0.1f, new Color(0.15f, 0.1f, 0.3f));
        Gear("hat_witch", "Остроконечная шляпа ведьмы", ItemKind.Hat, 1200, 0.08f, 0, 30, 0, new Color(0.1f, 0.08f, 0.12f));
        Gear("hat_wizard_star", "Звёздный колпак", ItemKind.Hat, 4800, 0.15f, 0, 60, 0.08f, new Color(0.2f, 0.25f, 0.6f));
        Gear("hat_headmaster", "Шляпа директора", ItemKind.Hat, 15000, 0.2f, 0.15f, 120, 0.1f, new Color(0.3f, 0.2f, 0.45f));
        Gear("hat_hunter", "Шляпа охотника на тварей", ItemKind.Hat, 3500, 0.1f, 0.1f, 50, 0, new Color(0.4f, 0.28f, 0.15f));
        Gear("gloves_dragon", "Перчатки из драконьей кожи", ItemKind.Gloves, 5200, 0.1f, 0.15f, 40, 0.15f, new Color(0.25f, 0.35f, 0.2f));
        Gear("gloves_silk", "Шёлковые перчатки чародея", ItemKind.Gloves, 2600, 0.05f, 0, 0, 0.2f, new Color(0.85f, 0.85f, 0.9f));
        Gear("gloves_keeper", "Перчатки Пятого Хранителя", ItemKind.Gloves, 30000, 0.3f, 0.1f, 60, 0.35f, new Color(0.45f, 0.2f, 0.6f));
        Stock("gladrags", "robe_gryffindor", "robe_slytherin", "robe_ravenclaw", "robe_hufflepuff", "robe_winter", "robe_ball", "robe_invisibility",
            "hat_witch", "hat_wizard_star", "hat_headmaster", "hat_hunter", "gloves_dragon", "gloves_silk", "gloves_keeper");
        Gear("relic_timeturner", "Маховик времени", ItemKind.Artifact, 32000, 0, 0.1f, 0, 0.4f, new Color(1f, 0.85f, 0.4f));
        Gear("relic_deluminator", "Делюминатор", ItemKind.Artifact, 9500, 0.15f, 0.1f, 40, 0.1f, new Color(0.8f, 0.8f, 0.85f));
        Gear("relic_snitch", "Золотой снитч на цепочке", ItemKind.Artifact, 4000, 0.05f, 0.05f, 30, 0.05f, new Color(1f, 0.8f, 0.2f));
        Gear("relic_marauder", "Карта-самописец", ItemKind.Artifact, 7000, 0.1f, 0.15f, 60, 0, new Color(0.75f, 0.65f, 0.45f));
        Gear("relic_heart", "Осколок Сердца мира", ItemKind.Artifact, 45000, 0.5f, 0.2f, 150, 0.2f, new Color(0.85f, 0.3f, 1f));
        Stock("tomes", "relic_timeturner", "relic_deluminator", "relic_snitch", "relic_marauder", "relic_heart");
        Gear("robe_morvain", "Мантия Морвейна", ItemKind.Robe, 38000, 0.7f, 0.1f, 80, 0.1f, new Color(0.25f, 0.1f, 0.35f));
        Gear("hat_grey", "Капюшон серой мантии", ItemKind.Hat, 6500, 0.25f, 0.05f, 40, 0, new Color(0.45f, 0.45f, 0.5f));
        Stock("darkgear", "robe_morvain", "hat_grey");
    }
    static void Gear(string id, string name, ItemKind kind, int price, float damage, float defense, float hp, float cd, Color color)
    {
        Add(new ItemDef { id = id, name = name, kind = kind, price = price, dmgBonus = damage, defBonus = defense, hpBonus = hp, cdBonus = cd, color = color,
            desc = $"Урон +{damage:P0}; защита +{defense:P0}; здоровье +{hp:0}; перезарядка −{cd:P0}." });
    }
}
