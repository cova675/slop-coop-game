#:package Raylib-cs@7.0.2
#:property AllowUnsafeBlocks=true
#:property PublishAot=false
using Raylib_cs;
using static Raylib_cs.Raylib;
using static System.MathF;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Runtime.InteropServices;
using System.Collections.Concurrent;
using V = System.Numerics.Vector2;
using P = System.Numerics.Vector3;
using K = Raylib_cs.KeyboardKey;
/*
 LOST EDEN  •  Каменные реки  •  LAN 10
 Новые острова используют разреженную карту. В старом сохранении M → Дальше → Плыть.
 Фиолетовые метки на общей карте — пещеры, серые — руины и мосты. Входы с юга.
 Выберите именной клинок и нажмите «Надеть» в I, чтобы сменить инструмент на клинок.
 I • Снаряжение и кузница. J • Параллельные задания. M • Архипелаг. E • Алтарь в глубине пещеры.
 F2 • God и Noclip только для хоста. Пробел вверх, Ctrl вниз, Shift ускоряет.
 F2 — панель хоста. T — договор с лагерем. Жёлтый знак — нейтралитет, красный — опасность.
 C — сетка 3 × 3. Выберите материал и нажимайте ячейки. ПКМ снимает единицу.
 Справочник показывает образец. Рецепты можно смещать и зеркалить по горизонтали.
 M — карта биомов. На севере холодно, в болотах сыро, на пепелище быстро уходит вода.
 Все участники используют одну версию. Старые рюкзаки расширяются при загрузке.
 E подбирает ветки и камешки. У дерева или валуна держите E с топором или
 киркой в рюкзаке. Можно работать вместе. В море плывите на WASD, Shift ускоряет.
 На глубине 4 м акула начинает преследование. Вернитесь на мелководье за 6 с.
 После укуса вещи остаются на последнем сухом участке берега.
 LOST EDEN | Берег голосов | Windows x64 | автономный прототип
 Из папки с файлом: dotnet run LostEden.cs   (SDK 10, первая загрузка пакета через NuGet)
 Тест без окна: dotnet run LostEden.cs -- --test
 Сборка для переноса: dotnet publish LostEden.cs -c Release -r win-x64 --self-contained true
 Копируйте всю папку публикации. Во время игры интернет не нужен.
 Откройте хост на одном ПК, на остальных выберите найденный адрес или введите IPv4.
 Только для доверенной частной сети: TCP 38661, поиск UDP 38662. Трафик не шифруется.
 Прогресс привязан к имени в мире хоста. Имя не является подтверждением личности.
 Не используйте одинаковые имена. Один слот на seed, автосохранение раз в 5 минут.
 %LOCALAPPDATA%/LostEden/*.json. Микрофон Windows по умолчанию, удерживайте V.
 Голосовые пакеты не пишутся в сохранения. Для игры в одиночку выберите «Один».
 
 Устройство: World выполняет симуляцию на хосте, Link и Lobby передают команды и
 снимки, Mic и Audio обслуживают речь, Scene и UI отвечают за вывод и ввод.
 Реализованы базовый цикл выживания, бой, кооперация, две концовки, события,
 упрощённые экономика, жители, строительство и специализации. Справка в игре F1.
 За рамками версии: фотореализм UE5, полноценные подземелья, физические ragdoll,
 сложная экология и семьи NPC, все рецепты, боссы, анимации, транспорт и настройки
 из дизайн-документа. Модели процедурные. Производительность зависит от ПК.
*/
class Eden
{
    const int Port = 38661;
    static readonly JsonSerializerOptions Json = new() { IncludeFields = true, IgnoreReadOnlyProperties = true };
    static byte[] Pack<T>(T a) => JsonSerializer.SerializeToUtf8Bytes(a, Json);
    static T Read<T>(byte[] a) => JsonSerializer.Deserialize<T>(a, Json)!;
    static readonly V Beach = new(0, 7961);
    static V Dir(float a) => new(Sin(a), -Cos(a));
    static V Unit(V v) => v.LengthSquared() < .00001f ? V.Zero : V.Normalize(v);
    static float D(V a, V b) => V.Distance(a, b);
    static float Sat(float a) => Math.Clamp(a, 0, 1);
    static float Rand(int x, int y, int seed)
    {
        uint n = unchecked((uint)(x * 73856093 ^ y * 19349663 ^ seed * 83492791));
        n ^= n >> 16;
        n *= 0x7feb352d;
        n ^= n >> 15;
        n *= 0x846ca68b;
        n ^= n >> 16;
        return (n & 0xffffff) / 16777216f;
    }
    static readonly string[] Items = ["Дерево", "Камень", "Ягоды", "Травы", "Мясо", "Жаркое", "Вода", "Бинт", "Кроны", "Копьё", "Топор", "Лук", "Стрелы", "Латы", "Удочка", "Плот", "Кристалл", "Реликт", "Отвар", "Самокат", "Рация", "Кирка"];
    static readonly string[] Stats = ["Сила · урон", "Ловкость · темп", "Живучесть · здоровье", "Выносливость · запас", "Интеллект · выход стрел", "Восприятие · дальность", "Харизма · скидки", "Удача · добыча"];
    static readonly string[] Skills = ["Воин · тяжёлый удар", "Охотник · урон лука", "Защитник · блок", "Инженер · экономия дерева", "Алхимик · сила отвара", "Медик · лечение", "Ассасин · скрытность", "Следопыт · скорость"];
    static readonly string[] Emotes = ["Утята", "Паника", "Гитара", "Поклон", "Обморок", "Салют", "Краб", "Присядка"];
    static readonly string[] Beasts = ["Косуля", "Шипоспин", "Слепой звонарь", "Страж прилива", "Кролик", "Черепаха", "Лиса", "Кабан", "Каменный тролль", "Огненный дракон"];
    static readonly string[] Modes = ["Мирный", "Лёгкий", "Обычный", "Сложный", "Суровый", "Хардкор"];
    static readonly string[] Climate = ["Ясно", "Туман", "Ливень", "Гроза", "Снег"];
    record Recipe(string Name, int Product, int Wood, int Stone, int Herb = 0, int Meat = 0, bool Fire = false, int Count = 1);
    static readonly Recipe[] Craft = [
     new("Копьё",9,2,1),new("Топор",10,2,2),new("Лук",11,4,0,2),new("Стрелы",12,1,1,Count:8),
 new("Бинт",7,0,0,2),new("Жаркое",5,0,0,0,1,true),new("Латы",13,3,5,2),
 new("Удочка",14,3,0,1),new("Плот",15,8,0,2),new("Отвар",18,0,0,3,0,true),new("Самокат",19,9,5),new("Рация",20,2,4,1),new("Кирка",21,1,2)];
    static readonly Recipe[] Build = [new("Костёр", -1, 3, 2), new("Частокол", -2, 3, 0), new("Убежище", -3, 7, 2), new("Ловушка", -4, 2, 2), new("Грядка", -5, 2, 0, 2), new("Колодец", -6, 2, 5)];
    // Строка из девяти знаков — раскладка по рядам. Заглавная буква означает две единицы.
    static readonly string[] Patterns = [
        ".s..w..w.", // копьё
        "ss..w..w.", // топор
        "wh..Whw..", // лук
        "...ws....", // стрелы
        "hh.......", // бинт
        "....m....", // жаркое
        "s.sShswhW", // латы
        "..w.whw..", // удочка
        "whwWwWwh.", // плот
        "h.h.h....", // отвар
        "WwsWWSW.S", // самокат
        "w..shswss", // рация
        "s.s.w...."  // кирка
    ];
    static readonly int[] Materials = [0, 1, 3, 4];
    static int Material(char cell) => char.ToLowerInvariant(cell) switch { 'w' => 0, 's' => 1, 'h' => 3, 'm' => 4, _ => -1 };
    static int Units(char c) => c == '.' ? 0 : char.IsUpper(c) ? 2 : 1;
    static int Used(string grid, int mat) => grid.Sum(c => Material(c) == mat ? Units(c) : 0);
    static string Layout(int index, int rank)
    {
        char[] slots = Patterns[index].ToCharArray();
        int discount = Math.Min(rank, Craft[index].Wood - 1);
        for (int i = 0; i < 9 && discount > 0; i++)
            if (slots[i] == 'W')
            {
                slots[i] = 'w';
                discount--;
            }
        for (int i = 8; i >= 0 && discount > 0; i--)
            if (slots[i] == 'w')
            {
                slots[i] = '.';
                discount--;
            }
        return new string(slots);
    }
    static string Shape(string grid, bool flip = false)
    {
        int left = 3, top = 3, right = -1, bottom = -1;
        for (int i = 0; i < 9; i++)
            if (grid[i] != '.')
            {
                left = Math.Min(left, i % 3);
                top = Math.Min(top, i / 3);
                right = Math.Max(right, i % 3);
                bottom = Math.Max(bottom, i / 3);
            }
        var shape = new StringBuilder();
        for (int y = top; y <= bottom; y++)
        {
            for (int x = left; x <= right; x++)
                shape.Append(grid[3 * y + (flip ? left + right - x : x)]);
            shape.Append('/');
        }
        return shape.ToString();
    }
    static readonly Dictionary<(int, string), int> Recipes = RecipeBook();
    static Dictionary<(int, string), int> RecipeBook()
    {
        var result = new Dictionary<(int, string), int>();
        for (int rank = 0; rank <= 3; rank++)
            for (int i = 0; i < Craft.Length; i++)
            {
                string layout = Layout(i, rank);
                foreach (bool flip in new[] { false, true })
                {
                    var key = (rank, Shape(layout, flip));
                    if (result.TryGetValue(key, out int other) && other != i)
                        throw new InvalidOperationException("Совпали схемы " + other + " и " + i);
                    result[key] = i;
                }
            }
        return result;
    }
    static int Match(string? grid, int rank)
    {
        if (grid == null || grid.Length != 9 || grid.Any(c => !".wWsShHmM".Contains(c)))
            return -1;
        return Recipes.GetValueOrDefault((rank, Shape(grid)), -1);
    }
    class Input
    {
        public float Yaw, Pitch, X, Z;
        public bool Ascend, Work, Sprint, Crouch, Block, Charge;
        public string Act = "", Grid = "";
        public int Arg;
    }
    record struct Plot(int Id, V Pos, int Clan);
    class Vault
    {
        public V Pos; public int Id, Style; public float Ready; public bool Beaten;
        public int Noise;
        float Phase => PhaseAt(Noise, Id);
        static float PhaseAt(int noise, int id) => noise % 87 + id % 77;
        static float Bend(float y, float phase, int id) => (6 * Sin(y * .099f + phase) + 2.3f * Cos(y * .185f + phase)) * (id == 2 ? .4f + .6f * Sat(Abs(y) / 12) : 1);
        public float Bend(float y) => Bend(y, Phase, Id);
        public V Spine(float y) => Pos + new V(Bend(ClampY(y)), y);
        public V Mouth => MouthAt(Pos, Noise, Id);
        public static V MouthAt(V pos, int noise, int id) => pos + new V(Bend(23, PhaseAt(noise, id), id), 23);
        public V Altar => Spine(-22);
        public int OpenedChests;
        public V Chest(int i) => Spine(i == 0 ? 9 : -14) + new V(i == 0 ? 2 : -3, 0);
        public bool ChestOpened(int i) => (OpenedChests & (1 << i)) != 0;
        public float Field(V q)
        {
            V t = q - Pos;
            float y = Math.Clamp(t.Y, -23, 25);
            float x = t.X - Bend(y);
            float width = 5.8f + .9f * Sin(y * .31f + Phase) + 6.8f * Sat(1 - Abs(y + 16) * .064f);
            float main = t.Y > 25 ? width - Abs(x) - Max(0, t.Y - 34) : width - Sqrt(x * x + (y - t.Y) * (y - t.Y));
            float side = (Id + Noise) % 2 == 0 ? 1 : -1;
            float fork = Math.Clamp(side * t.X, 0, 20 + 4 * Cos(Phase));
            float z = t.Y - 6 + fork * .61f - 2 * Sin(fork * .32f + Phase);
            float spur = 5 + 3 * Sat((fork - 10) * .13f) - Sqrt((t.X - fork * side) * (t.X - fork * side) + z * z);
            if (Style != 0)
            {
                float arc = Math.Clamp(-t.X * side, 0, 17 + Style * 3);
                float y2 = t.Y + 14 - arc * .72f - 2 * Sin(Phase + arc * .36f);
                float hollow = 4.5f + 2.6f * Sat((arc - 12) / 7) - Sqrt((t.X + arc * side) * (t.X + arc * side) + y2 * y2);
                spur = Max(hollow, spur);
            }
            return Max(main, spur) + .52f * Sin(q.X * 1.07f) * Sin(q.Y * .71f);
        }
        public bool Contains(V q) => V.DistanceSquared(q, Pos) < 48 * 48 && q.Y < Pos.Y + 22 && Field(q) > 0;
        public bool Wall(V q)
        {
            if (V.DistanceSquared(q, Pos) > 52 * 52)
                return false;
            V d = q - Pos;
            if (d.Y > 20 && Abs(d.X - Bend(ClampY(d.Y))) < 4.2f)
                return false;
            float edge = Field(q);
            return edge < 1.1f && edge > -5.8f;
        }
        static float ClampY(float y) => Math.Clamp(y, -23, 25);
    }
    record struct Trace(V Pos, bool Bridge, int Age);

    class Relic
    {
        public int Id, Slot, Grade, Rank, Tune, Unique;
        public string Effect => Unique switch { 1 => "+45% урона троллям и драконам", 2 => "Удары восполняют 8 выносливости", 3 => "Урон от пламени дракона −65%", 4 => "При здоровье ниже 40% урон по вам −35%", _ => "" };
        public int[] Roll = new int[7];
        public int Value(int i) => Roll[i] == 0 ? 0 : Roll[i] + Tune;
        public string Title => Unique > 0 ? new[] { "", "Клинок Громобой", "Сабля Прибой", "Латы пепла", "Броня глубин" }[Unique] : new[] { "Клинок", "Панцирь", "Талисман" }[Slot] + " " + new[] { "прилива", "углей", "рощи", "инея", "бури", "луны" }[Id % 6];
    }
    class TaskGoal
    {
        public int Kind, Done, Need; public float Until;
    }
    static readonly string[] Goals = ["Соберите ресурсы", "Создайте предмет", "Срубите или расколите", "Победите врагов", "Откройте алтарь", "Убейте дракона", "Постройте лагерь", "Отбейте волну", "Заключите сделку"];
    static readonly int[] GoalIcon = [36, 37, 10, 32, 16, 80, -3, 13, 8];
    static readonly int[] RareColor = [0xb8c5d6, 0x68ecac, 0x58bfff, 0xc187ff, 0xffb346];
    static readonly string[] Grades = ["Обычный", "Необычный", "Редкий", "Эпический", "Легендарный"];
    static readonly string[] Affix = ["Урон", "Защита %", "Крит. шанс %", "Темп атак %", "Здоровье", "Вампиризм %", "Добыча %"];
    static readonly int[] GearIcon = [32, 13, 17];

    class Player
    {
        public List<Relic> Gear = [];
        public int Serial, Shards, Completed, AudioId, Cue;
        public int[] Equipped = new int[3];
        public List<TaskGoal> GoalsNow = [];
        public float NextGoal = 16;
        public int Bonus(int i)
        {
            int n = 0;
            foreach (var g in Gear)
                if (Equipped[g.Slot] == g.Id)
                    n += g.Value(i);
            return n;
        }
        public int Blade => Weapon != 0 ? 0 : Wears(1) ? 1 : Wears(2) ? 2 : 0;
        public bool Wears(int id) => Gear.Any(g => g.Unique == id && Equipped[g.Slot] == g.Id);
        public float Mitigation => Max(.48f, (Hp < .4f * MaxHp && Wears(4) ? .76f : 1)
            * (Bag[13] > 0 ? .77f : 1) * Max(.65f, 1 - Bonus(1) * .008f));
        public void Sound(int id)
        {
            AudioId++;
            Cue = id;
        }
        public void FindGear(int floor = 0, int slot = -1, int unique = 0)
        {
            float draw = Random.Shared.NextSingle() + Min(.13f, Stat[7] * .012f);
            int grade = Math.Max(floor, draw > .987f ? 4 : draw > .92f ? 3 : draw > .71f ? 2 : draw > .36f ? 1 : 0);
            var g = new Relic { Unique = unique, Id = ++Serial, Slot = slot < 0 ? Random.Shared.Next(3) : slot, Grade = grade, Rank = Math.Clamp(Level, 1, 50) };
            int main = g.Slot == 2 ? 4 : g.Slot;
            int[] stats = Enumerable.Range(0, 7).Where(i => i != main).OrderBy(_ => Random.Shared.Next()).Prepend(main).ToArray();
            for (int j = 0; j <= grade; j++)
            {
                int i = stats[j];
                int value = Random.Shared.Next(2, 5) + grade + g.Rank / 3;
                g.Roll[i] = i == 4 ? value * 3 : i == 5 ? Math.Max(1, value / 3) : value;
            }
            if (unique != 0)
                g.Roll[main] += 8;
            if (Gear.Count >= GearLimit)
            {
                var worst = Gear.Where(t => Equipped[t.Slot] != t.Id && t.Unique == 0).MinBy(t => t.Grade * 100 + t.Rank + t.Tune * 5)!;
                if (worst == null || unique == 0 && (worst.Grade > grade || worst.Grade == grade && worst.Rank + worst.Tune >= g.Rank))
                {
                    Shards += grade + 1;
                    Tell("Сумка полна • находка разобрана");
                    return;
                }
                Shards += worst.Grade + 1;
                Gear.Remove(worst);
            }
            Gear.Add(g);
            if (Equipped[g.Slot] == 0)
            {
                Equipped[g.Slot] = g.Id;
                if (g.Unique is 1 or 2)
                    Weapon = 0;
            }
            Tell(Grades[grade] + " • " + g.Title + "   [I]");
            Sound(2);
        }
        public void Manage(string action, int id)
        {
            var g = Gear.Find(r => r.Id == id);
            if (g == null)
                return;
            if (action == "equip")
            {
                Equipped[g.Slot] = g.Id;
                if (g.Unique is 1 or 2)
                    Weapon = 0;
            }
            else if (action == "salvage" && Equipped[g.Slot] != id)
            {
                Shards += 1 + g.Grade;
                Gear.Remove(g);
            }
            else if (action == "temper" && g.Tune < 5 && Shards >= 2 + g.Tune)
            {
                Shards -= 2 + g.Tune;
                g.Tune++;
            }
            else
                return;
            Hp = Min(Hp, MaxHp);
            Sound(3);
        }
        public void Offer(int kind, float timeout = 0)
        {
            if (GoalsNow.Any(g => g.Kind == kind))
                return;
            if (GoalsNow.Count >= 4)
                return;
            GoalsNow.Add(new TaskGoal { Kind = kind, Need = kind switch { 0 => 3, 2 => 2, 3 => 2, 7 => 3, _ => 1 }, Until = timeout });
            Sound(1);
        }
        public void Advance(int kind)
        {
            var g = GoalsNow.Find(o => o.Kind == kind);
            if (g == null || ++g.Done < g.Need)
                return;
            GoalsNow.Remove(g);
            Completed++;
            Gain(kind == 5 ? 140 : 40);
            Shards += kind == 5 ? 4 : 1;
            if (Completed % 2 == 0 || kind is 5 or 7)
                FindGear(kind is 5 or 7 ? 2 : 1);
            Tell("✓ " + Goals[kind] + "   •   +" + (kind == 5 ? 140 : 40) + " XP");
            Sound(4);
            NextGoal = Min(NextGoal, 3);
        }
        public int Damage(int raw)
        {
            bool crit = Random.Shared.Next(100) < Math.Min(70, Bonus(2));
            if (Blade == 2)
                St = Min(MaxSt, St + 8);
            int dealt = (raw + Bonus(0)) * (crit ? 2 : 1);
            Hp = Min(MaxHp, Hp + dealt * Min(25, Bonus(5)) * .01f);
            Sound(crit ? 6 : 5);
            return dealt;
        }

        public string Name = "", Msg = "";
        public int Hue, Hat, Level = 1, Xp, Points, Perks, Weapon, Sharp, Rep, Quest = -1, Need, Amount, Pose;
        public int[] Bag = new int[Items.Length], Stat = new int[8], Skill = new int[8];
        public const int GearLimit = 12;
        public static int StackLimit(int item) => item switch
        {
            0 or 1 => 16,
            2 or 3 => 10,
            4 or 5 or 6 or 7 or 18 => 6,
            12 => 18,
            8 or 16 or 17 => int.MaxValue,
            _ => 1
        };
        public int Room(int item) => Math.Max(0, StackLimit(item) - Bag[item]);
        public int Store(int item, int amount)
        {
            int accepted = Math.Min(amount, Room(item));
            Bag[item] += accepted;
            return accepted;
        }
        public float StrikeWind;
        public float Mantle;
        public bool Hauling;
        [JsonIgnore] public V MantleFrom, MantleTo;
        [JsonIgnore] public float MantleHeight, CarryPress;
        [JsonIgnore] public int PendingWeapon, PendingBlade;
        [JsonIgnore] public bool PendingHeavy;
        [JsonIgnore] public float PendingCharge;
        public V Pos = Beach, Home = Beach, Mark;
        public float Hp = 100, Food = 90, Water = 90, St = 85, Cold, Wet, Bleed, Down, Yaw, Pitch, Y, Vy, Wait, Evade, Anim, Swing, Show, Guard, Hold, Talk, Buff, Flash, Noise, Walk;
        public bool Lamp, Block, Duck, Moving, Ride, Radio;
        public float Battery = 120;
        public bool Swim, Raft, Flying;
        [JsonIgnore] public bool God;
        public bool Immune => God || Flying;
        public float Hunt, Bite, Effort, Stroke, Hobbled;
        public int Job;
        public V Shore = Beach, Drift, Shark;
        [JsonIgnore] public float LastInput;
        [JsonIgnore] public Input Cmd = new();
        public float MaxHp => 100 + Stat[2] * 12 + Bonus(4);
        public float MaxSt => 85 + Stat[3] * 6;
        public bool GuardAgainst(V from) => Block && St >= 8 && V.Dot(Face, Unit(from - Pos)) >= .5f;
        public V Face => Dir(Yaw);
        public void Tell(string s)
        {
            Msg = s;
            Show = 4;
        }
        public void Gain(int n)
        {
            Xp += n;
            while (Xp >= Level * 60)
            {
                Xp -= Level * 60;
                Level++;
                Points += 2;
                Perks++;
                Tell("Уровень " + Level + "   •   K   Выберите навыки");
            }
        }
    }
    class Mob
    {
        public int VaultId; public bool Wave, Trial;
        public V Pos, Home, Target;
        public int Kind, Hp, MaxHp;
        public float Cool, Wind, Yaw, Stun, Alert;
        public float Stride, Motion, Pounce; public bool Running; public bool Boss => Kind is 2 or 3;
    }
    static readonly string[] Clans = ["Маячники", "Хранители рощи", "Алые пики", "Следопыты"];
    // Полуразмеры построек в метрах. Отрисовка и столкновения используют один план.
    readonly record struct Lodge(V Center, float X, float Z, int Form, int Door)
    {
        public bool Wall(V q)
        {
            if (Form is 1 or 2)
                return false;
            V d = q - Center;
            float x = Abs(d.X), z = Abs(d.Y);
            if (x > X + .3f || z > Z + .3f)
                return false;
            return x > X - .3f || z > Z - .3f && (x > 1.18f || d.Y * Door < 0);
        }
    }
    static Lodge Shelter(V q) => new(q, 3.55f, 3.1f, 0, 1);
    // 0 дом, 1 открытый навес, 2 башня, 3 главный зал.
    static Lodge[] District(Site s)
    {
        float flip = s.Pos.X < 0 ? -1 : 1;
        float offset = Sin(s.Pos.Y) * 1.45f;
        Lodge L(float x, float z, int form = 0, float w = 3.45f, float d = 3.22f) =>
            new(s.Pos + new V(flip * (x + offset), z), w, d, form, z < 0 ? 1 : -1);
        return s.Clan switch
        {
            0 => [L(0, -17, 3, 6, 4), L(-14, -16), L(14, -16), L(-11, -5, 1), L(11, -5, 1), L(-11, 6, 1), L(11, 6, 1), L(-14, 17), L(14, 17, 2)],
            1 => [L(-9, -16), L(7, -17, 3, 5, 4), L(17, -6), L(16, 8, 1), L(-17, -4, 2), L(-15, 8), L(-7, 18, 1), L(8, 16)],
            2 => [L(-17, -17, 2), L(17, -17, 2), L(0, -16, 3, 6, 5), L(-14, -5), L(14, -5), L(-14, 6), L(14, 6), L(-17, 17, 2), L(17, 17, 2), L(7, 15, 1)],
            _ => [L(-16, -11, 3, 4, 6), L(-5, -17), L(10, -16, 2), L(17, -5, 1), L(16, 6), L(8, 17), L(-8, 17, 1), L(-17, 6, 2)]
        };
    }

    class Site
    {
        public string Name = "";
        public V Pos;
        [JsonIgnore] Lodge[]? lots;
        [JsonIgnore] public Lodge[] Lots => lots ??= District(this);
        [JsonIgnore] public float? Plateau;
        public int Key; public float SleepAt, Pursue;
        public int Clan; public bool Pact; public float Alarm;
        public int Food = 14, Fort = 2, Rep, Threat;
        public List<Villager> People = [];
    }
    enum Routine { Rest, Gather, Deliver, Patrol, Meet, Chase }
    class Villager
    {
        public Routine Goal;
        public string Name = ""; public V Pos; public int Cargo, Age; public bool Elite, Trained; public bool Hunting, Moving; public int Hp = 60; public float Yaw, Wind, Cool, Rest, Motion, Phase, Recoil;
    }
    class Hut
    {
        public V Pos; public int Type, Hp = 100; public float Timer; public bool Side;
    }
    class Drop
    {
        public V Pos; public int[] Bag = new int[Items.Length]; public int Xp;
    }
    class CarryProp
    {
        public V Pos, Drift;
        public float Y, Fall, Yaw;
        public int Kind;
        public string Holder = "";
    }
    record struct Node(int Id, V Pos, int Type);
    record Falling(V Pos, V Direction, float At, float Height);
    class World
    {
        // Исходные деревни остаются на прежних местах. Остальные районы
        // создаются из seed, в сетевой снимок попадают только активные лагеря.
        // Совместная оборона: три волны и точка, которую нельзя бросить.
        public int Round;
        public float Deadline, RoundAt, RestUntil;
        public V Circle;
        public int Remaining => Mobs.Count(m => m.Trial && m.Hp > 0);
        public string TrialName => Round > 0 ? "Волна " + Round + "/3   •   " + Remaining + " врагов   •   " + (int)Max(0, Deadline - Time) + " с" : RestUntil > Time ? "Отдых   " + (int)(RestUntil - Time + 1) + " с" : "Испытание • 3 волны";
        public void Challenge(Player p)
        {
            if (Mode == 0 || Round > 0 || RestUntil > Time || p.Flying || p.Down > 0 || p.Hunt > 0 || p.Swim || p.Raft || Land(p.Pos) < .25f || Inside(p.Pos) != null || Sites.Any(s => D(p.Pos, s.Pos) < 27))
            {
                p.Tell("Нужна открытая суша вне лагерей и боевой режим");
                return;
            }
            Circle = p.Pos;
            Deadline = Time + 180;
            Round = 1;
            RoundAt = Time + 3;
            NextWave = Deadline + 20;
            Log(p.Name + " • началась оборона");
            foreach (var o in Party.Where(o => D(o.Pos, Circle) < 44))
            {
                o.Sound(1);
                o.Tell("Оборона • оставайтесь внутри круга");
            }
        }
        void TrialStep()
        {
            if (Round == 0)
                return;
            if (Time > Deadline || !Party.Any(p => p.Down <= 0 && !p.Flying && D(p.Pos, Circle) < 26))
            {
                Round = 0;
                RestUntil = Time + 45;
                Mobs.RemoveAll(m => m.Trial);
                Log("Оборона сорвана");
                return;
            }
            if (RoundAt > 0)
            {
                if (Time < RoundAt)
                    return;
                int want = Round == 1 ? 2 + Party.Count : Round == 2 ? Party.Count : 1;
                for (int i = 0; i < 32 && want > 0; i++)
                {
                    V q = Circle + Dir(i * 2.4f + Round) * (12 + i % 6);
                    if (Land(q) < .1f || Solid(q) || Inside(q) != null || !ClearPath(Circle, q))
                        continue;
                    Spawn(Round == 1 ? 1 : Round == 2 ? 8 : 9, q);
                    var m = Mobs[^1];
                    m.Trial = true;
                    m.Alert = 60;
                    m.Target = Circle;
                    m.Cool = .85f;
                    want--;
                }
                RoundAt = 0;
                if (Remaining == 0)
                {
                    Round = 0;
                    Log("Нет места для волны");
                }
                return;
            }
            if (Remaining != 0)
                return;
            if (Round < 3)
            {
                Round++;
                RoundAt = Time + 5;
                foreach (var p in Party.Where(p => D(p.Pos, Circle) < 27))
                {
                    p.St = p.MaxSt;
                    p.Hp = Min(p.MaxHp, p.Hp + 35);
                    p.Sound(4);
                }
            }
            else
            {
                Round = 0;
                RestUntil = Time + 120;
                foreach (var p in Party.Where(p => !p.Flying && p.Down <= 0 && D(p.Pos, Circle) < 26))
                {
                    p.Shards += 6;
                    p.FindGear(3);
                    p.Gain(180);
                }
                Log("Оборона завершена • +6 осколков и эпическая добыча");
            }
        }

        public int Island;
        public List<Vault> Vaults = [];
        [JsonIgnore] public List<Site> Hinterland = [];
        [JsonIgnore] public List<Vault> Deep = [];
        [JsonIgnore] List<Plot>? atlas;
        [JsonIgnore] float streamAt;
        public int Generation, KarstVersion;
        public void UpdateCaverns()
        {
            if (KarstVersion > 0)
                return;
            Vaults.Clear();
            Deep.Clear();
            Mobs.RemoveAll(m => m.VaultId != 0);
            KarstVersion = 1;
        }
        [JsonIgnore] List<Plot> tunnels = [];
        [JsonIgnore] List<Trace> traces = [];
        [JsonIgnore] Dictionary<(int, int), Trace> index = [];
        public List<Trace> Remains()
        {
            Atlas();
            return traces;
        }
        [JsonIgnore]
        public List<Plot> Hollows
        {
            get
            {
                Atlas();
                return tunnels;
            }
        }
        static float Smooth(float u)
        {
            u = Sat(u);
            return u * u * (3 - 2 * u);
        }
        public float River(int lane, float z) => 500 + lane * 1620 + 67 * Sin(z * .0047f + Seed % 91 + lane) + 14 * Cos(z * .015f + lane);
        public float Channel(V q) => Abs(q.X - River((int)RoundLane(q.X), q.Y));
        static float RoundLane(float x) => MathF.Round((x - 500) / 1620);
        public static float Deck(float x) => 29 - 1.6f * (1 - Sat(Abs(x) / 32));
        public V FreeTown(V q, int id)
        {
            if (Generation == 0)
                return q;
            for (int j = 0; j < 800; j++)
            {
                if (Channel(q) > 108 && Sites.All(s => D(s.Pos, q) >= 550) && D(q, Beach + new V(-230, -236)) > 160)
                    return q;
                q = Dir(j * 2.39f + id) * (1300 + Rand(j, id, Seed) * 5900);
            }
            throw new InvalidOperationException("Нет места для поселения");
        }
        public Trace? At(V q)
        {
            Atlas();
            return index.TryGetValue(((int)Floor(q.X / 128), (int)Floor(q.Y / 128)), out var t) ? t : null;
        }
        public bool Reserved(V q) => At(q) is Trace t && D(t.Pos, q) < (t.Bridge ? 39 : 28);
        void Plan(List<Plot> towns)
        {
            var occupied = Sites.Take(19).Select(s => s.Pos).ToList();
            bool Free(V q, float min) => q.Length() < 7830 && occupied.All(pt => V.DistanceSquared(pt, q) >= min * min);
            void TraceAt(V q, bool bridge, int age)
            {
                traces.Add(new(q, bridge, age));
                occupied.Add(q);
                for (int i = -1; i <= 1; i++)
                    for (int j = -1; j <= 1; j++)
                        index[((int)Floor(q.X / 128) + i, (int)Floor(q.Y / 128) + j)] = traces[^1];
            }
            for (int i = -5; i <= 5; i++)
                for (int j = 0; j < 13; j++)
                {
                    float z = Beach.Y - 555 - j * 1220 + (i == 0 && j == 0 ? 0 : 170 * Sin(i + j + Seed % 83));
                    V q = new(River(i, z), z);
                    if (Free(q, 510))
                        TraceAt(q, true, 44 + j);
                }
            V village = Beach + new V(-595, -800);
            if (Channel(village) > 107 && Free(village, 510))
                TraceAt(village, false, 67);
            for (int x = -10; x <= 9; x++)
                for (int z = -10; z <= 9; z++)
                {
                    int id = 10000 + (x + 10) * 20 + z + 10;
                    V q = new V(x + .35f + .3f * Rand(x, z, Seed), z + .35f + .3f * Rand(z, x, Seed + 13)) * 820;
                    if (Channel(q) < 107 || !Free(q, 530))
                        continue;
                    if (Rand(x, z, Seed + 57) < .21f)
                        TraceAt(q, false, 35 + (int)(Rand(x, z, Seed) * 95));
                    else
                    {
                        towns.Add(new(id, q, Math.Min(3, (int)(4 * Rand(x, z, Seed + 4)))));
                        occupied.Add(q);
                    }
                }
        }
        void Karst()
        {
            tunnels.Add(new(2, Arena(2), 0));
            V start = Beach + new V(-225 + Rand(1, 2, Seed) * 24, -218 + Rand(3, 5, Seed) * 28);
            tunnels.Add(new(1, start, 0));
            for (int x = -11; x <= 10; x++)
                for (int z = -11; z <= 10; z++)
                {
                    V q = new V(x + .21f + .58f * Rand(x, z, Seed + 28), z + .21f + .58f * Rand(z, x, Seed + 31)) * 730;
                    if (q.Length() > 7750 || Channel(q) < 129 || D(q, Beach) < 550 || Sites.Take(19).Any(s => D(q, s.Pos) < 260) || atlas!.Any(s => D(q, s.Pos) < 260) || traces.Any(s => D(q, s.Pos) < 260))
                        continue;
                    tunnels.Add(new(20000 + (x + 11) * 22 + z + 11, q, 0));
                }
        }
        public float TunnelFloor(Vault c, V q)
        {
            float bed = Max(4.2f, RawLand(c.Mouth));
            V t = q - c.Pos;
            return bed - 3 * Smooth((27 - t.Y) / 50) + .28f * Sin(t.X * .63f) * Cos(t.Y * .4f);
        }

        const int Cell = 346;
        public List<Plot> Atlas()
        {
            if (atlas != null)
                return atlas;
            atlas = [];
            if (Generation > 0)
            {
                Plan(atlas);
                Karst();
                return atlas;
            }
            for (int x = -24; x <= 23; x++)
                for (int z = -24; z <= 23; z++)
                {
                    int id = (x + 24) * 48 + z + 25;
                    V q = new V(x + .29f + .42f * Rand(x, z, Seed), z + .29f + .42f * Rand(z, x, Seed + 1)) * Cell;
                    if (q.Length() > 7870 || D(q, Beach) < 285 || Sites.Take(19).Any(s => D(s.Pos, q) < 119))
                        continue;
                    int tribe = Math.Min(3, (int)(Rand(x, z, Seed + 4) * 4));
                    atlas.Add(new Plot(id, q, tribe));
                }
            Karst();
            return atlas;
        }
        public string HamletName(Plot lot)
        {
            string[] roots = ["Иней", "Гром", "Туман", "Роса", "Ясень", "Клык", "Соль", "Штиль", "Луна", "Скала", "Пламя", "Бриз"];
            return roots[lot.Id % roots.Length] + " · " + lot.Id;
        }
        void Wake(Plot lot)
        {
            var s = Hinterland.Find(t => t.Key == lot.Id);
            if (s == null)
            {
                s = new Site { Key = lot.Id, Name = HamletName(lot), Clan = lot.Clan, Pos = lot.Pos, Food = 9 + lot.Id % 13 };
                string[] first = ["Нора", "Гай", "Риф", "Эйра", "Вея", "Торн", "Рин", "Лун", "Лея", "Рай", "Юла", "Кит"];
                for (int j = 0; j < 8; j++)
                    s.People.Add(new Villager { Name = first[(j + lot.Id) % 12], Age = 18 + (lot.Id + j * 7) % 46, Pos = Post(s, j) });
            }
            else
            {
                Hinterland.Remove(s);
                s.Alarm = Max(0, s.Alarm - (Time - s.SleepAt));
                foreach (var n in s.People)
                    if (n.Rest > 0 && (n.Rest -= Time - s.SleepAt) <= 0)
                        n.Hp = n.Elite ? 285 : n.Trained ? 145 : 60;
            }
            Sites.Add(s);
        }
        public int Code(Site s) => s.Key == 0 ? Sites.IndexOf(s) : s.Key;
        public Site? Contract(Player p) => p.Quest < 0 ? null : p.Quest < 19 ? Sites.ElementAtOrDefault(p.Quest) : Sites.Find(t => t.Key == p.Quest);
        public void Stream(bool force = false)
        {
            if (!force && Time < streamAt)
                return;
            streamAt = Time + 1;
            bool Near(V pos, float range) => Party.Any(p => V.DistanceSquared(p.Pos, pos) < range * range);
            for (int i = Sites.Count - 1; i >= 19; i--)
            {
                var s = Sites[i];
                if (Near(s.Pos, 380) || Party.Any(p => p.Quest == s.Key))
                    continue;
                s.SleepAt = Time;
                Hinterland.Add(s);
                Sites.RemoveAt(i);
            }
            for (int i = Vaults.Count - 1; i >= 0; i--)
            {
                var v = Vaults[i];
                if (Near(v.Pos, 375))
                    continue;
                Vaults.RemoveAt(i);
                if (v.Ready > Time || v.OpenedChests != 0)
                    Deep.Add(v);
            }
            void Cavern(int id, V q)
            {
                if (!Near(q, 315) || Vaults.Any(v => v.Id == id))
                    return;
                var cave = Deep.Find(v => v.Id == id);
                if (cave != null)
                    Deep.Remove(cave);
                Vaults.Add(cave ?? new Vault { Id = id, Pos = q, Noise = Seed, Style = (int)((uint)(id + Seed) % 3) });
            }
            foreach (var lot in Atlas())
                if ((Near(lot.Pos, 320) || Party.Any(p => p.Quest == lot.Id)) && !Sites.Any(s => s.Key == lot.Id))
                    Wake(lot);
            foreach (var hole in Hollows)
                Cavern(hole.Id, hole.Pos);
        }
        public Vault? Inside(V q)
        {
            foreach (var v in Vaults)
                if (v.Contains(q))
                    return v;
            return null;
        }
        public Vault? Shrine(V q) => Vaults.Find(v => v.Id != 2 && D(v.Altar, q) < 3.2f);
        public V CaveMouth(Plot hole) => Vault.MouthAt(hole.Pos, Seed, hole.Id);
        public (Vault Cave, int Index)? ChestNear(V pos)
        {
            var cave = Inside(pos);
            if (cave == null || cave.Id == 2)
                return null;
            for (int i = 0; i < 2; i++)
                if (D(pos, cave.Chest(i)) < 2.4f)
                    return (cave, i);
            return null;
        }
        void VaultTick()
        {
            foreach (var v in Vaults)
            {
                if (v.Id == 2 || v.Ready > Time || !Party.Any(p => !p.Flying && p.Down <= 0 && v.Contains(p.Pos)))
                    continue;
                if (Mode > 0 && !v.Beaten && !Mobs.Any(m => m.VaultId == v.Id))
                {
                    Spawn(8, v.Spine(-5));
                    Mobs[^1].VaultId = v.Id;
                }
            }
        }
        void OpenVault(Player p, Vault v)
        {
            if (v.Ready > Time)
            {
                p.Tell("Алтарь восстановится через " + (int)(v.Ready - Time + 1) + " с");
                return;
            }
            if (Mode > 0 && !v.Beaten)
            {
                p.Tell("Победите хранителя пещеры");
                return;
            }
            if (Party.Any(o => o.Down <= 0 && v.Contains(o.Pos) && o.Gear.Count >= Player.GearLimit && !o.Gear.Any(g => g.Unique == 0 && o.Equipped[g.Slot] != g.Id)))
            {
                p.Tell("Освободите место для реликвии в группе • I");
                return;
            }
            v.Ready = Time + 240;
            v.Beaten = false;
            foreach (var o in Party.Where(o => o.Down <= 0 && v.Contains(o.Pos)))
            {
                o.Bag[16]++;
                o.Gain(60);
                o.Advance(4);
                int[] missing = Enumerable.Range(1, 4).Where(k => !o.Gear.Any(g => g.Unique == k)).ToArray();
                int key = missing.Length == 0 ? Random.Shared.Next(1, 5) : missing[Random.Shared.Next(missing.Length)];
                o.FindGear(4, key < 3 ? 0 : 1, key);
            }
            Log(p.Name + (Mode > 0 ? " • взят кристалл. Дракон у входа!" : " • взят кристалл"));
            if (Mode > 0)
            {
                Spawn(9, v.Mouth + new V(0, 11));
                foreach (var o in Party.Where(o => v.Contains(o.Pos)))
                    o.Offer(5);
            }
        }
        void Adventures(Player p, float dt)
        {
            if (p.Down > 0 || p.Flying)
                return;
            if (p.GoalsNow.RemoveAll(g => g.Until > 0 && Time >= g.Until) > 0)
                p.Tell("Время задания истекло");
            if (p.GoalsNow.Count == 0 && p.Completed == 0)
            {
                p.Offer(0);
                p.Offer(1);
            }
            if (Inside(p.Pos) is Vault area && area.Id != 2)
                p.Offer(4);
            p.NextGoal -= dt;
            if (p.NextGoal > 0 || p.GoalsNow.Count >= 4)
                return;
            p.NextGoal = Random.Shared.Next(22, 39);
            int[] pool = Mode == 0 ? [0, 1, 2, 4, 6, 8] : [0, 1, 2, 3, 4, 6, 8];
            if (Round == 0 && Mode > 0 && p.Level >= 2 && Land(p.Pos) > 1 && !p.Swim && Inside(p.Pos) == null && Mobs.Count < 80 &&
                Time > NextWave && !Party.Any(o => o.GoalsNow.Any(g => g.Kind == 7)))
            {
                NextWave = Time + 145;
                int count = 0;
                for (int j = 0; j < 12 && count < 3; j++)
                {
                    V q = p.Pos + Dir(j * 2.4f) * 19;
                    if (Solid(q) || Land(q) < .1f || Inside(q) != null)
                        continue;
                    Spawn(1, q);
                    Mobs[^1].Wave = true;
                    Mobs[^1].Target = p.Pos;
                    Mobs[^1].Alert = 28;
                    count++;
                }
                if (count > 0)
                {
                    foreach (var o in Party.Where(o => D(o.Pos, p.Pos) < 42 && o.GoalsNow.Count < 4))
                    {
                        o.Offer(7, Time + 95);
                        o.GoalsNow.First(g => g.Kind == 7).Need = count;
                        o.Tell("Засада!  •  " + count + " врагов  •  95 с");
                    }
                    return;
                }
            }
            int pick = Random.Shared.Next(pool.Length);
            for (int j = 0; j < pool.Length; j++)
            {
                int k = pool[(pick + j) % pool.Length];
                if (p.GoalsNow.Any(g => g.Kind == k))
                    continue;
                p.Offer(k);
                p.Tell("Новая цель • " + Goals[k] + "  [J]");
                break;
            }
        }
        public float NextWave = 54;
        void Award(Player player, Mob m)
        {
            if (m.VaultId != 0 && Vaults.Find(v => v.Id == m.VaultId) is Vault v)
                v.Beaten = true;
            foreach (var o in Party.Where(o => o == player || o.Down <= 0 && D(o.Pos, m.Pos) < 40))
            {
                if (m.Kind is 1 or 2 or 3 or 7 or 8 or 9)
                    o.Advance(3);
                if (m.Wave)
                    o.Advance(7);
                if (m.Kind == 9)
                    o.Advance(5);
                if (m.Kind >= 8 || m.Boss)
                {
                    o.FindGear(m.Kind == 9 ? 3 : 2);
                    o.Gain(m.Kind == 9 ? 180 : 60);
                }
                else if (o == player && Random.Shared.Next(100) < (m.Kind == 1 ? 42 : 16) + Math.Min(30, o.Stat[7] * 2))
                    o.FindGear();
            }
        }
        void Giant(Mob m, Player p, float dt, float d)
        {
            bool dragon = m.Kind == 9;
            if (Mode == 0)
                return;
            V to = Unit(p.Pos - m.Pos);
            if (m.Wind > 0)
            {
                m.Wind -= dt;
                if (m.Wind <= 0)
                {
                    m.Cool = dragon ? 3.5f : 2.1f;
                    foreach (var o in Party)
                    {
                        if (o.Down > 0 || o.Immune || o.Evade > 0 || !ClearPath(m.Pos, o.Pos))
                            continue;
                        V diff = o.Pos - m.Pos;
                        bool inZone = dragon ? diff.Length() < 22 && (diff.Length() < 3 || V.Dot(Unit(diff), Dir(m.Yaw)) > .913f) : diff.Length() < 5.4f;
                        if (!inZone)
                            continue;
                        bool covered = !dragon && o.GuardAgainst(m.Pos);
                        if (covered && o.Guard < .16f)
                        {
                            o.St -= 8;
                            m.Stun = 1.2f;
                            o.Sound(12);
                            continue;
                        }
                        o.Hp -= (dragon ? o.Wears(3) ? 13.65f : 39 : 31) * (.45f + .275f * Mode) * o.Mitigation * (covered ? .47f : 1);
                        o.Flash = .32f;
                        o.Sound(dragon ? 8 : 7);
                        if (covered)
                            o.St = Max(0, o.St - 25);
                        if (o.Hp <= 0)
                        {
                            o.Hp = 0;
                            o.Down = 90;
                        }
                    }
                }
                return;
            }
            if (d > (dragon ? 64 : 28))
                return;
            m.Yaw = Atan2(to.X, -to.Y);
            if (d < (dragon ? 19 : 4.6f) && m.Cool <= 0 && ClearPath(m.Pos, p.Pos))
            {
                m.Wind = dragon ? 1.52f : 1.04f;
                return;
            }
            if (dragon && m.Cool > 1.3f)
                to = new V(-to.Y, to.X);
            else if (d < (dragon ? 7 : 2))
                return;
            V next = m.Pos + to * dt * (dragon ? 7.2f : 3.65f);
            if (m.VaultId > 0 && D(next, m.Home) > 34)
                return;
            if (!Solid(next) && !BodyBlocked(m.Pos, next, mob: m) && Land(next) > 0 && (!dragon || Inside(next) == null))
                m.Pos = next;
        }

        public int Seed, Mode = 2, Weather, Seals, Ending, DayLength = 720;
        public bool Hear = true;
        public float Time, NextEvent = 80, NextLife = 5, NextSpawn = 8;
        public List<Player> Party = [];
        public List<Site> Sites = [];
        public List<Mob> Mobs = [];
        public List<Hut> Huts = [];
        public List<Drop> Drops = [];
        public List<CarryProp> Props = [];
        public List<Falling> FallingTrees = [];
        public Dictionary<int, float> Progress = [];
        public const float Chase = 6;
        public int Tool(Node n) => n.Id < 0 || n.Type > 1 || Rand(n.Id, 37, Seed) < .24f ? 0 : n.Type == 0 ? 10 : 21;
        public string Description(Node n) => Tool(n) switch { 10 => "Дерево", 21 => "Валун", _ => n.Type == 0 ? "Ветки" : Items[n.Type] };
        public float Duration(Node n) => Tool(n) == 10 ? 3.2f : 4.2f;

        // Хост начисляет добычу один раз. Несколько игроков продвигают общий таймер.
        void Loot(Player p, int item, int amount)
        {
            int excess = amount - p.Store(item, amount);
            if (excess <= 0)
                return;
            var pile = Drops.FirstOrDefault(d => d.Xp == 0 && D(d.Pos, p.Pos) < 1.5f);
            if (pile == null)
            {
                pile = new Drop { Pos = p.Pos };
                Drops.Add(pile);
            }
            pile.Bag[item] += excess;
        }
        bool HasRoom(Player p, int item, int amount)
        {
            if (p.Room(item) >= amount)
                return true;
            p.Tell("Нет места • " + Items[item]);
            return false;
        }
        void Work(Player p, float dt)
        {
            p.Job = 0;
            p.Effort = 0;
            if (!p.Cmd.Work || p.Hauling || p.CarryPress > 0 || p.Swim || p.Raft || p.Y > 0 || p.Down > 0 || p.Block || p.Wait > 0 ||
                p.Cmd.Charge || p.Bite > 0 || Time - p.LastInput > .4f || Nearby(p) is not Node target)
                return;
            int tool = Tool(target);
            if (tool == 0 || p.Bag[tool] == 0 || p.St < 1 || V.Dot(p.Face, Unit(target.Pos - p.Pos)) < .42f)
                return;
            p.Job = target.Id;
            p.Weapon = tool;
            p.Anim = 0;
            float prior = Progress.GetValueOrDefault(target.Id);
            float next = prior + dt * (1 + Min(.8f, p.Bonus(6) * .01f)) / Duration(target);
            p.Effort = next;
            if (prior == 0 || (int)(prior * 6) != (int)(next * 6))
            {
                p.Swing = .32f;
                p.Noise = .8f;
            }
            p.St = Max(0, p.St - 5 * dt);
            if (next < 1)
            {
                Progress[target.Id] = next;
                return;
            }
            Cut[target.Id] = Time + 360;
            Progress.Remove(target.Id);
            if (tool == 10)
                FallingTrees.Add(new(target.Pos, p.Face, Time, TreeHeight(target)));
            int amount = tool == 10 ? (Zone(target.Pos) == 2 ? 8 : 6) : (Zone(target.Pos) is 3 or 4 ? 7 : 5);
            Loot(p, target.Type, amount);
            bool fruit = tool == 10 && Species(target) == 2;
            if (fruit)
            {
                Loot(p, 2, 3);
                p.Gain(3);
            }
            foreach (var o in Party.Where(o => o.Job == target.Id))
            {
                o.Job = 0;
                o.Effort = 0;
                o.Gain(12);
                o.Advance(2);
                o.Tell($"{Items[target.Type]} +{amount}   •   Получает {p.Name}" + (fruit ? " • Плоды +3" : ""));
            }
            if (tool == 10)
                Offence(p, target.Pos, 1);
        }
        void Sea(Player p, float dt)
        {
            float ground = Land(p.Pos);
            if (ground > .12f)
                p.Shore = p.Pos;
            bool afloat = ground < -.95f;
            p.Raft = afloat && p.Bag[15] > 0;
            p.Swim = afloat && !p.Raft;
            if (!afloat)
                p.Drift = V.Zero;
            else
            {
                p.Y = p.Vy = p.Evade = 0;
                p.Duck = p.Ride = false;
                p.Anim = 0;
                p.Stroke += dt * (p.Moving ? (p.Cmd.Sprint ? 6 : 4) : 1.6f);
            }
            if (ground > -4 || p.Immune)
            {
                if (p.Hunt > 0)
                    p.Tell("Вы на мелководье. Акула отстала.");
                p.Hunt = 0;
                return;
            }
            if (p.Hunt == 0)
                p.Shark = p.Pos + p.Face * 13;
            p.Hunt += dt;
            float left = Sat(1 - p.Hunt / Chase);
            // Плавник пересекает курс пловца и приближается до конца отсчёта.
            V heading = Unit(p.Shark - p.Pos);
            if (p.Drift.LengthSquared() > .5f)
                heading = Unit(V.Lerp(heading, Unit(p.Drift), Sat(dt * 2)));
            if (heading.LengthSquared() < .1f)
                heading = p.Face;
            p.Shark = p.Pos + heading * (.68f + left * 12) + new V(-heading.Y, heading.X) * Sin(p.Hunt * 2.7f) * left * dt * 4;
            if (p.Hunt >= Chase)
            {
                p.Hp = 0;
                p.Bite = 1.35f;
                p.Flash = .28f;
                p.Hunt = 0;
                p.Down = 1.35f;
                Log(p.Name + " исчезает в пасти акулы.");
            }
        }
        public Dictionary<int, float> Cut = [];
        public List<string> News = [];
        public float ClockShift;
        public const int Border = 32;
        // Новые лагеря дописываются в конец списка, чтобы сохранить номера квестов.
        void Populate()
        {
            foreach (var s in Sites)
            {
                while (s.People.Count < 8)
                {
                    int j = s.People.Count;
                    s.People.Add(new Villager { Name = new[] { "Кедр", "Лея", "Искра", "Север" }[j - 4], Age = 21 + 5 * j, Pos = Post(s, j) });
                }
            }
        }
        static V Post(Site s, int i) => s.Pos + Dir(i * Tau / 8) * (i < 4 ? 4.7f : 6.3f);
        static V Gather(Site s, int i) => s.Pos + Dir((i % 2 == 0 ? 0 : PI) + .055f * (i - 4)) * ((i % 2 == 0) ? 9 : 13);

        public void Camps()
        {
            if (Sites.Any(s => s.Clan != 0))
            {
                Populate();
                return;
            }
            V[] offsets = [new(-730, -244), new(45, -1210), new(-1135, -878)];
            string[] names = ["Зелёный Ярус", "Медный Утёс", "Тихий След", "Ветви", "Ржавый мыс", "Сумерки", "Родник", "Багряная", "Облачная"];
            for (int i = 0; i < names.Length; i++)
            {
                V center = i < 3 ? Beach + offsets[i] : Dir((i - 3) * Tau / 6 + Rand(i, 91, Seed) * .53f) * (2100 + Rand(i, 67, Seed) * 3980);
                center = FreeTown(center, i + 10);
                var s = new Site { Name = names[i], Clan = 1 + i % 3, Pos = center };
                for (int j = 0; j < 4; j++)
                    s.People.Add(new Villager
                    {
                        Name = new[] { "Руна", "Тэй", "Кай", "Мира" }[j],
                        Age = 24 + j * 5,
                        Pos = center + Dir(j * PI / 2) * 4
                    });
                Sites.Add(s);
            }
            Populate();
        }
        public bool Enemy(Site s) => s.Clan == 2 || s.Alarm > 0;
        public bool Open(Site s) => !Enemy(s) && (s.Clan == 0 || s.Pact);
        public int Banner(Site s) => Enemy(s) ? 0xff6253 : Open(s) ? Mint : Gold;
        public int Sign(Site s) => Enemy(s) ? 32 : Open(s) ? 8 : s.Clan == 1 ? 55 : 2;
        public string Rule(Site s) => s.Clan == 2 ? (Mode == 0 ? "Торг закрыт • мирный режим" : "Чужакам вход запрещён") :
            s.Alarm > 0 ? $"Тревога • {(int)MathF.Ceiling(s.Alarm)} с" : s.Clan == 1 ? "Не рубите деревья в радиусе 32 м" : s.Clan == 3 ? "Не охотьтесь в радиусе 32 м" : "Торговля и задания";
        public void Anger(Site s, Player p)
        {
            if (s.Clan == 2)
                return;
            if (s.Alarm <= 0)
                Log(p.Name + " • тревога в лагере " + s.Name);
            s.Pact = false;
            s.Alarm = 120;
            p.Tell(s.Name + " • тревога на 2 минуты");
        }
        void Offence(Player p, V at, int clan)
        {
            foreach (var s in Sites)
                if (s.Clan == clan && D(at, s.Pos) <= Border)
                    Anger(s, p);
        }
        bool ClearPath(V a, V b)
        {
            float d = D(a, b);
            V dir = Unit(b - a);
            for (float i = .4f; i < d; i += .4f)
                if (Solid(a + dir * i))
                    return false;
            return true;
        }
        bool HitResident(Player p, float reach, bool bow, bool heavy, float other)
        {
            Site? camp = null;
            Villager? hit = null;
            foreach (var s in Sites)
            {
                if (D(p.Pos, s.Pos) > reach + 180)
                    continue;
                foreach (var n in s.People)
                {
                    V delta = n.Pos - p.Pos;
                    float d = delta.Length();
                    if (n.Rest > 0 || d > reach || d >= other || V.Dot(Unit(delta), p.Face) < (bow ? .992f : .78f))
                        continue;
                    if (bow && Abs(Land(p.Pos) + 1.55f + Tan(p.Pitch) * d - Land(n.Pos) - 1) > 1.25f)
                        continue;
                    if (!ClearPath(p.Pos, n.Pos))
                        continue;
                    other = d;
                    hit = n;
                    camp = s;
                }
            }
            if (hit == null || camp == null)
                return false;
            Anger(camp, p);
            camp.Pursue = 24;
            bool covered = hit.Elite && camp.People.Skip(1).Take(4).Count(g => g.Rest <= 0 && D(hit.Pos, g.Pos) < 12) >= 2;
            bool flank = Party.Any(o => o != p && !o.Flying && o.Down <= 0 && D(o.Pos, hit.Pos) < 18);
            int strike = p.Damage((int)AttackPower(p, heavy));
            if (covered && !flank)
            {
                strike = Math.Max(1, strike / 4);
                p.Tell("Стена щитов • отвлеките охрану вдвоём");
            }
            hit.Hp -= strike;
            hit.Recoil = .36f;
            if (!hit.Trained || heavy && !hit.Elite)
            {
                hit.Wind = 0;
                hit.Cool = .7f;
            }
            if (hit.Hp <= 0)
            {
                hit.Rest = 125;
                hit.Cargo = 0;
                p.Gain(12);
                if (hit.Elite)
                {
                    p.FindGear(2);
                    p.Advance(3);
                }
            }
            return true;
        }
        V Destination(Site s, Villager n, int i)
        {
            float hour = (Hour + 24 + (i % 5 - 2) * .45f) % 24;
            n.Goal = n.Cargo > 0 ? Routine.Deliver
                : hour < 6 || hour >= 22 ? Routine.Rest
                : i < 5 ? Routine.Patrol
                : hour < 17 && s.Food < 24 ? Routine.Gather : Routine.Meet;
            n.Hunting = n.Goal == Routine.Gather;
            return n.Goal switch
            {
                Routine.Gather => Gather(s, i),
                Routine.Deliver => s.Pos + Dir(i * 2.4f) * 2.8f,
                Routine.Patrol => s.Pos + Dir(i * Tau / 5 + Floor(hour / 2) * Tau / 5) * 11,
                Routine.Meet => s.Pos + Dir(i * 2.4f) * 3.8f,
                _ => Post(s, i)
            };
        }
        public bool TrunkBetween(V from, V to)
        {
            V ray = to - from;
            float length = ray.Length();
            if (length < .6f)
                return false;
            V dir = ray / length;
            for (float sample = Math.Min(2, length * .5f); sample < length; sample += 4)
                foreach (var node in Nodes(from + dir * sample, 1))
                {
                    if (node.Type != 0 || Tool(node) != 10)
                        continue;
                    float along = V.Dot(node.Pos - from, dir);
                    if (along > .22f && along < length - .19f
                        && V.DistanceSquared(node.Pos, from + dir * along) < .42f * .42f)
                        return true;
                }
            return false;
        }
        bool Detect(Player p, V observer, float yaw, float range)
        {
            V delta = p.Pos - observer;
            float distance = delta.Length();
            bool loud = p.Noise > 0 || p.Moving && !p.Duck || Hear && p.Talk > 0;
            if (loud && distance < range * .68f)
                return true;
            float sight = p.Duck ? range * (p.Lamp ? .82f : Night ? .37f : .56f) / (1 + p.Skill[6] * .12f) : range;
            return distance < sight && (distance < 3 || V.Dot(Unit(delta), Dir(yaw)) > .2f)
                && ClearPath(observer, p.Pos) && !TrunkBetween(observer, p.Pos);
        }
        void Patrol(float dt)
        {
            foreach (var s in Sites)
            {
                s.Alarm = Max(0, s.Alarm - dt);
                bool near = Party.Any(o => D(o.Pos, s.Pos) < 195);
                s.Pursue = Max(0, s.Pursue - dt);
                Player? foe = null;
                if (near && Enemy(s) && Mode > 0)
                {
                    foe = Party.Where(o => !o.Flying && o.Down <= 0 && o.Hp > 0 && D(s.Pos, o.Pos) < (s.Pursue > 0 ? 166 : 49)
                            && (s.Pursue > 0 || s.People.Take(5).Any(g => g.Rest <= 0 &&
                                (o.Duck ? Detect(o, g.Pos, g.Yaw, 38) : !TrunkBetween(g.Pos, o.Pos)))))
                        .MinBy(o => D(o.Pos, s.Pos));
                    if (foe != null && (D(s.Pos, foe.Pos) < 49 || s.People.Take(5).Any(g => g.Rest <= 0 && D(g.Pos, foe.Pos) < 20)))
                    {
                        if (s.Pursue == 0)
                        {
                            foe.Tell("Погоня • отряд из лагеря " + s.Name);
                            foe.Sound(7);
                        }
                        s.Pursue = 24;
                    }
                }
                for (int i = 0; i < s.People.Count; i++)
                {
                    var n = s.People[i];
                    V home = Post(s, i);
                    if (!n.Trained && i < 5 && Enemy(s) && Mode > 0 && n.Rest <= 0)
                    {
                        n.Trained = true;
                        n.Elite = s.Clan == 2 && i == 0;
                        n.Hp = n.Elite ? 285 : 145;
                    }
                    if (n.Rest > 0)
                    {
                        n.Rest -= dt;
                        if (n.Rest <= 0)
                        {
                            n.Hp = n.Elite ? 285 : n.Trained ? 145 : 60;
                            n.Pos = home;
                        }
                        continue;
                    }
                    if (!near)
                    {
                        n.Wind = 0;
                        n.Cool = 0;
                        continue;
                    }
                    n.Recoil = Max(0, n.Recoil - dt);
                    n.Motion += ((n.Moving ? 1f : 0f) - n.Motion) * Sat(dt * 13);
                    n.Phase += dt * n.Motion * (n.Moving && foe != null && i < 5 ? 11.8f : 6.5f);
                    n.Cool -= dt;
                    bool chase = foe != null && i < 5;
                    V aim = chase ? foe!.Pos : Destination(s, n, i);
                    if (chase)
                        n.Goal = Routine.Chase;
                    if (chase && i > 0 && D(n.Pos, aim) > 5)
                    {
                        V heading = Unit(foe!.Drift);
                        if (heading == V.Zero)
                            heading = Unit(aim - s.Pos);
                        V flank = new(-heading.Y, heading.X);
                        V intercept = aim + heading * (i <= 2 ? 3.5f : 1) + flank * (i % 2 == 0 ? 1 : -1) * 2.65f;
                        if (!Solid(intercept))
                            aim = intercept;
                    }
                    V dir = Unit(aim - n.Pos);
                    float d = D(aim, n.Pos);
                    n.Moving = false;
                    if (!chase)
                        n.Wind = 0;
                    V facing = d > .15f ? dir : Unit(s.Pos - n.Pos);
                    if (!chase)
                    {
                        var visitor = Party.FirstOrDefault(o => D(o.Pos, n.Pos) < 5 && !o.Flying);
                        if (visitor != null && n.Goal == Routine.Meet)
                        {
                            facing = Unit(visitor.Pos - n.Pos);
                            d = 0;
                        }
                    }
                    float turn = Atan2(facing.X, -facing.Y) - n.Yaw;
                    n.Yaw += Atan2(Sin(turn), Cos(turn)) * Sat(dt * 12);
                    if (chase && n.Wind > 0)
                    {
                        V closing = foe!.Pos - n.Pos;
                        if (closing.Length() > 1.4f)
                        {
                            V lunge = n.Pos + Unit(closing) * Min(closing.Length() - 1.4f, dt * (n.Elite ? 9.8f : 8.1f));
                            if (!Solid(lunge) && !BodyBlocked(n.Pos, lunge, resident: n) && Land(lunge) > .05f)
                            {
                                n.Pos = lunge;
                                n.Moving = true;
                            }
                        }
                        n.Wind -= dt;
                        if (n.Wind <= 0)
                        {
                            n.Cool = n.Elite ? .82f : 1.19f;
                            var o = foe!;
                            if (D(o.Pos, n.Pos) > 3.35f || o.Immune || o.Evade > 0 || !ClearPath(n.Pos, o.Pos))
                                continue;
                            bool covered = o.GuardAgainst(n.Pos);
                            if (covered && o.Guard < .16f)
                            {
                                o.St -= 8;
                                n.Cool = 2.5f;
                                o.Sound(12);
                                continue;
                            }
                            o.Hp -= (n.Elite ? 46 : 24) * (.45f + .275f * Mode) * o.Mitigation * (covered ? .48f : 1);
                            if (!covered)
                            {
                                o.Hobbled = 1.65f;
                                o.St = Max(0, o.St - 15);
                            }
                            o.Flash = .23f;
                            if (covered)
                                o.St = Max(0, o.St - 16);
                            if (o.Hp <= 0)
                            {
                                o.Hp = 0;
                                o.Down = 90;
                            }
                        }
                        continue;
                    }
                    if (chase && d < 2.25f)
                    {
                        if (n.Cool <= 0 && ClearPath(n.Pos, aim))
                            n.Wind = n.Elite ? .28f : .39f;
                        continue;
                    }
                    if (d < .12f)
                        continue;
                    float step = Min(d, dt * (chase ? (n.Elite ? 11.6f : 9.65f) : 1.75f));
                    V next = n.Pos + dir * step;
                    bool Blocked(V q) => Solid(q) || BodyBlocked(n.Pos, q, resident: n);
                    if (Blocked(next))
                    {
                        V side = new(-dir.Y, dir.X);
                        if (i % 2 == 0)
                            side = -side;
                        next = n.Pos + side * step;
                        if (Blocked(next))
                            next = n.Pos - side * step;
                    }
                    if (!Blocked(next) && Land(next) > .05f)
                    {
                        n.Pos = next;
                        n.Moving = true;
                    }
                }
            }
        }
        // Кролики, черепахи, лисы и кабаны. Вся симуляция выполняется хостом.
        public int Wildlife(int zone, float roll) => zone switch
        {
            0 or 5 => roll < .68f ? 5 : 7,
            1 or 2 => roll < .32f ? 6 : roll < .67f ? 4 : 7,
            3 => roll < .5f ? 4 : 6,
            4 => roll < .5f ? 7 : 6,
            _ => roll < .75f ? 4 : 6
        };
        void Forage(Mob m, Player p, float dt, float d)
        {
            Mob? prey = null;
            if (m.Kind == 6 && d > 5)
                prey = Mobs.Where(o => o.Kind == 4 && o.Hp > 0 && D(m.Pos, o.Pos) < 15).MinBy(o => D(m.Pos, o.Pos));
            var predator = m.Kind == 4 ? Mobs.FirstOrDefault(o => o.Kind == 6 && D(m.Pos, o.Pos) < 7) : null;
            float speed = m.Kind == 5 ? .55f : 1.35f;
            V goal = m.Home + Dir(Time * .25f + m.Home.X) * 5;
            if (m.Kind == 7 && Mode > 0 && (d < 5 || m.Alert > 0 && d < 17 || m.Wind > 0))
            {
                if (d < 5)
                    m.Alert = 4;
                goal = p.Pos;
                speed = 4.5f;
                if (d < 1.6f && m.Cool <= 0 && m.Wind <= 0)
                    m.Wind = .52f;
                if (m.Wind > 0)
                {
                    m.Wind -= dt;
                    speed = 0;
                    if (m.Wind <= 0)
                    {
                        m.Cool = 2;
                        if (d < 2.6f && !p.Immune && p.Evade <= 0 && ClearPath(m.Pos, p.Pos))
                        {
                            bool covered = p.GuardAgainst(m.Pos);
                            if (covered && p.Guard < .16f)
                            {
                                p.St -= 8;
                                m.Stun = 1.2f;
                                p.Sound(12);
                            }
                            else
                            {
                                if (covered)
                                    p.St = Max(0, p.St - 13);
                                p.Hp -= 13 * (covered ? .45f : 1) * p.Mitigation;
                                p.Flash = .23f;
                            }
                        }
                    }
                }
            }
            else if (predator != null || d < (m.Kind == 5 ? 3 : 7) || m.Alert > 0)
            {
                goal = m.Pos + Unit(m.Pos - (predator?.Pos ?? p.Pos)) * 6;
                speed = m.Kind == 5 ? 1.1f : 5.2f;
                m.Wind = 0;
            }
            else if (prey != null)
            {
                speed = 4.8f;
                goal = prey.Pos;
                if (D(goal, m.Pos) < 1 && ClearPath(m.Pos, goal))
                {
                    prey.Hp = 0;
                    m.Stun = 2;
                }
            }
            else if (Sin(Time * .87f + m.Home.Y) < -.32f)
                speed = 0;
            m.Target = goal;
            V dir = Unit(goal - m.Pos);
            m.Yaw = Atan2(dir.X, -dir.Y);
            V q = m.Pos + dir * dt * speed;
            m.Running = speed > 0 && !Solid(q) && !BodyBlocked(m.Pos, q, mob: m) && Land(q) > .05f;
            if (m.Running)
                m.Pos = q;
        }

        public int Day => 1 + (int)(Time / DayLength);
        public float Hour => (8 + ClockShift + Time * 24 / DayLength) % 24;
        public bool Night => Hour < 6 || Hour >= 19;
        public V Arena(int k) => Beach + (k == 2 ? new V(-95, -145) : new V(140, -245));
        public void Log(string s)
        {
            News.Insert(0, $"Д{Day}  {(int)Hour:00}ч   " + s);
            if (News.Count > 6)
                News.RemoveAt(6);
        }
        public static World Create(int seed, int mode)
        {
            var w = new World { Seed = seed, Mode = mode, Generation = 1, KarstVersion = 1 };
            string[] titles = ["Маячная", "Соляная", "Медвежья", "Ивовая", "Зольная", "Северная", "Пёстрая", "Медная", "Вышка", "Дальняя"];
            for (int i = 0; i < titles.Length; i++)
            {
                V pos = i == 0 ? Beach + new V(18 + Rand(1, 3, seed) * 20, -58) : Dir(i * 2.4f) * (800 + Rand(i, 2, seed) * 6500);
                pos = w.FreeTown(pos, i);
                Site s = new()
                {
                    Name = titles[i],
                    Pos = pos
                };
                for (int j = 0; j < 4; j++)
                    s.People.Add(new()
                    {
                        Name = new[] { "Лада", "Яр", "Лис", "Эль" }[j],
                        Age = 19 + (int)(Rand(i, j, seed) * 45),
                        Pos = pos + Dir(j * 1.57f) * 3
                    });
                w.Sites.Add(s);
            }
            w.Camps();
            w.Spawn(0, Beach + new V(-7, -17));
            w.Spawn(1, Beach + new V(-21, -37));
            for (int k = 2; k <= 3; k++)
                w.Spawn(k, w.Arena(k));
            w.Spawn(4, Beach + new V(4, -11));
            w.Spawn(5, Beach + new V(-6, -4));
            w.Spawn(6, Beach + new V(17, -26));
            w.Spawn(7, Beach + new V(-33, -56));
            w.Log("Шторм разбил «Астру». На севере виден дым.");
            return w;
        }
        public Player Enter(string name, int hue, int hat, Player? saved = null)
        {
            Player p = saved ?? new()
            {
                Name = name,
                Pos = Beach + new V(Party.Count * 1.4f, 0)
            };
            if (saved == null)
            {
                p.Bag[6] = 2;
                p.Bag[7] = 1;
                p.Bag[2] = 2;
                p.Bag[Random.Shared.Next(4)]++;
            }
            Array.Resize(ref p.Bag, Items.Length);
            p.Job = 0;
            p.Effort = p.StrikeWind = p.Mantle = p.CarryPress = 0;
            p.Hauling = false;
            p.Hue = Math.Clamp(hue, 0, 5);
            p.Hat = Math.Clamp(hat, 0, 3);
            p.Cmd = new()
            {
                Yaw = p.Yaw,
                Pitch = p.Pitch
            };
            Party.Add(p);
            return p;
        }
        // Один и тот же рельеф и идентификаторы объектов вычисляются на всех ПК.
        public float Land(V v, bool deck = true)
        {
            foreach (var cave in Vaults)
            {
                if (V.DistanceSquared(cave.Pos, v) > 64 * 64)
                    continue;
                float field = cave.Field(v);
                if (field < -20)
                    continue;
                float low = TunnelFloor(cave, v);
                float rise = Smooth((-field + .8f) / 6);
                if (v.Y > cave.Pos.Y + 23)
                {
                    float mouth = Smooth((v.Y - cave.Pos.Y - 23) / 17);
                    return low + (RawLand(v) - low) * mouth + rise * 12 * (1 - mouth);
                }
                float blend = Smooth((-field - 7) / 13);
                float ridge = low + rise * (13 + 5 * Sin(v.X * .21f) * Cos(v.Y * .17f));
                return ridge + (RawLand(v) - ridge) * blend;
            }
            if (Generation > 0 && At(v) is Trace t)
            {
                V diff = V.Abs(v - t.Pos);
                if (deck && t.Bridge && diff.X <= 32 && diff.Y < 2.1f)
                    return Deck(diff.X);
                if (!t.Bridge && diff.LengthSquared() < 38 * 38)
                {
                    float baseline = Max(4, RawLand(t.Pos));
                    return baseline + (RawLand(v) - baseline) * Smooth((diff.Length() - 24) / 14);
                }
            }
            foreach (var s in Sites)
            {
                float dist = V.DistanceSquared(s.Pos, v);
                if (dist >= 36 * 36)
                    continue;
                float flat = s.Plateau ??= Max(2.85f, RawLand(s.Pos));
                if (dist <= 25 * 25)
                    return flat;
                float mix = (Sqrt(dist) - 25) / 11;
                return flat + (RawLand(v) - flat) * mix * mix * (3 - 2 * mix);
            }
            return RawLand(v);
        }
        float RawLand(V v)
        {
            float x = v.X, z = v.Y - 7961, d = 7970 - v.Length() + Sin(x * .034f) * 4 + Sin(x * .003f) * 38;
            float a = Seed % 177;
            float hill = Sin(x * .027f + a) * Cos(z * .019f) + .36f * Sin(x * .081f + z * .06f + a);
            float ridge = Max(0, Sin(x * .0022f + a) + Cos(z * .0031f) - .6f);
            float crest = Sat(1 - D(v, Beach + new V(20, -390)) / 145);
            float old = 56 * crest * crest * (3 - 2 * crest) + Min(d * .105f, 6) + Sat((d - 16) / 65) * (hill * 4 + Sat(d / 400) * (9 + ridge * ridge * 80 + 7 * Cos(x * .009f + z * .006f)));
            if (Generation == 0 || d < 1)
                return old;
            float mass = Smooth((d - 100) / 340);
            float teeth = 1 - Abs(Sin(x * .009f + Cos(z * .015f) + a) * Cos(z * .011f));
            float height = old + mass * (11 + teeth * teeth * (14 + 67 * ridge) + 6 * Sin(z * .07f) * Cos(x * .047f));
            float bank = Channel(v);
            if (bank > 105)
                return height;
            float gorge = Smooth((Sin(z * .008f + a) + .5f) * .88f);
            float shore = Smooth((bank - 7) / (43 - 29 * gorge));
            float shelf = 5 + gorge * 28;
            float channel = -2.5f + shore * (shelf + 2.5f);
            if (At(v) is Trace t && t.Bridge)
            {
                V local = V.Abs(v - t.Pos);
                float influence = 1 - Smooth((local.Y - 4) / 28);
                float cut = -2.5f + 31.4f * Smooth((local.X - 9) / 20);
                channel += (cut - channel) * influence;
            }
            float river = channel + (height - channel) * Smooth((bank - 50) / 55);
            return height + (river - height) * Smooth(d / 75);


        }
        // У берега ориентиры воспроизводимы для всех seed. Дальше границы задаёт климат.
        public int Zone(V q) => Biome(q, Land(q));
        public int Biome(V v, float h)
        {
            if (Inside(v) != null)
                return 7;
            if (h < 0)
                return 8;
            V rel = v - Beach;
            if (rel.LengthSquared() < 600 * 600)
            {
                if (D(v, Arena(2)) < 19)
                    return 7;
                if (h < 2.6f && rel.Y > -50)
                    return 0;
                float bend = 9 * Sin(rel.X * .054f + Seed % 73) + 8 * Cos(rel.Y * .042f);
                if (D(rel, new V(20, -390)) < 98 + bend)
                    return 3;
                if (D(rel, new V(226, -289)) < 94 + bend)
                    return 4;
                if (D(rel, new V(-186, -127)) < 86 + bend)
                    return 5;
                if (D(rel, new V(152, -108)) < 74 + bend)
                    return 6;
                if (D(rel, new V(-40, -202)) < 102 + bend)
                    return 2;
                if (rel.LengthSquared() < 255 * 255)
                    return 1;
            }
            if (h < 2.6f && v.Length() > 7870)
                return 0;
            if (h > 65 || v.Y < -5300 && h > 17)
                return 3;
            float seed = Seed % 197;
            float wet = Sin(v.X * .006f + seed) + Cos(v.Y * .008f) + .28f * Sin((v.X + v.Y) * .023f);
            float heat = Sin(v.X * .004f - v.Y * .0036f + seed) + .4f * Cos(v.X * .016f) + v.Y / 12000;
            if (wet > .72f && h < 23)
                return 5;
            if (wet < -.6f && heat > .36f)
                return 4;
            if (heat < -.38f || h > 38)
                return 2;
            if (wet < -.16f || heat > 1.18f)
                return 6;
            return 1;
        }
        public int Species(Node n)
        {
            float r = Rand(n.Id, 49, Seed);
            return Zone(n.Pos) switch
            {
                1 or 6 when r < .24f => 2,
                1 or 6 when r < .44f => 3,
                2 when r < .27f => 1,
                6 when r < .82f => 4,
                0 when r < .24f => 4,
                _ => 0
            };
        }
        public int ShrubKind(Node n) => Zone(n.Pos) switch { 3 => 1, 0 => 2, _ => Math.Min(2, (int)(Rand(n.Id, 24, Seed) * 3)) };

        public float TreeHeight(Node n)
        {
            float h = 4 + Rand(n.Id, 3, Seed) * 5;
            return h * (Zone(n.Pos) switch
            {
                2 => 1.6f,
                3 => 1.12f,
                4 => .86f,
                5 => .8f,
                6 => .72f,
                _ => 1
            });
        }
        public IEnumerable<Node> Nodes(V v, int radius)
        {
            int cx = (int)Floor(v.X / 5), cy = (int)Floor(v.Y / 5);
            for (int x = cx - radius; x <= cx + radius; x++)
                for (int y = cy - radius; y <= cy + radius; y++)
                {
                    float f = Rand(x, y, Seed);
                    V q = new V(x + Rand(x, y, Seed + 1), y + Rand(x, y, Seed + 2)) * 5;
                    int id = (x + 2000) * 5000 + y + 2000;
                    if (f > .72f || Cut.ContainsKey(id) || D(q, Beach) < 6 || D(q, Arena(2)) < 27 || D(q, Arena(3)) < 20 || Land(q) < .1f || Sites.Any(s => D(s.Pos, q) < 24) || Vaults.Any(v => D(q, v.Pos) < 49) || Reserved(q))
                        continue;
                    int zone = Zone(q);
                    float tree = zone switch
                    {
                        0 => .19f,
                        1 => .34f,
                        2 => .55f,
                        3 => .18f,
                        4 => .26f,
                        5 => .18f,
                        6 => .048f,
                        _ => .3f
                    };
                    float rock = zone switch
                    {
                        3 => .44f,
                        4 => .39f,
                        5 => .11f,
                        6 => .08f,
                        2 => .09f,
                        _ => .16f
                    };
                    if (zone == 6 && f > .46f)
                        continue;
                    float berries = zone == 6 ? .19f : zone == 5 ? .08f : (.72f - tree - rock) * .49f;
                    yield return new(id, q, f < tree ? 0 : f < tree + rock ? 1 : f < tree + rock + berries ? 2 : 3);
                }
            if (D(v, Beach) > radius * 5 + 10)
                yield break;
            for (int i = 0; i < 6; i++)
                if (!Cut.ContainsKey(-1 - i))
                    yield return new(-1 - i, Beach + new V(-2.5f + i, -2 - Abs(i - 2) * .48f), new[] { 0, 3, 0, 1, 2, 1 }[i]);
        }
        public static V ShoreGap => Beach + new V(10, -15);
        public IEnumerable<V> CrawlGaps()
        {
            yield return ShoreGap;
            foreach (var cave in Vaults)
                if (cave.Id != 2)
                    yield return cave.Spine(5);
        }
        public bool LowClearance(V pos)
        {
            foreach (V gap in CrawlGaps())
            {
                V offset = V.Abs(pos - gap);
                if (offset.X < 1.03f && offset.Y < .75f)
                    return true;
            }
            return false;
        }
        bool CrawlPier(V pos)
        {
            foreach (V gap in CrawlGaps())
            {
                V offset = V.Abs(pos - gap);
                if (offset.X is >= 1.03f and < 1.64f && offset.Y < .76f)
                    return true;
            }
            return false;
        }
        bool GapOnPath(V from, V to)
        {
            float distance = D(from, to);
            int steps = Math.Max(1, (int)Ceiling(distance / .38f));
            for (int i = 1; i <= steps; i++)
                if (LowClearance(V.Lerp(from, to, i / (float)steps)))
                    return true;
            return false;
        }
        const float BoulderStep = .99f;
        float BoulderFloor(V pos)
        {
            foreach (var node in Nodes(pos, 1))
                if (node.Type == 1 && Tool(node) == 21 && V.DistanceSquared(pos, node.Pos) < .78f * .78f)
                    return Land(node.Pos) + BoulderStep;
            return float.NegativeInfinity;
        }
        bool TryMantle(Player p)
        {
            V to = V.Zero;
            float top = 0, nearest = 2.45f;
            foreach (var node in Nodes(p.Pos, 1))
            {
                V delta = node.Pos - p.Pos;
                float distance = delta.Length();
                if (node.Type != 1 || Tool(node) != 21 || distance >= nearest || distance < .79f
                    || V.Dot(Unit(delta), p.Face) < .65f || !ClearPath(p.Pos, node.Pos) || GapOnPath(p.Pos, node.Pos)
                    || BodyBlocked(p.Pos, node.Pos, p))
                    continue;
                float height = Land(node.Pos) + BoulderStep;
                float rise = height - (Land(p.Pos) + p.Y);
                if (rise < .35f || rise > 1.65f)
                    continue;
                to = node.Pos;
                nearest = distance;
                top = height;
            }
            if (nearest >= 2.45f)
                return false;
            p.Mantle = .34f;
            p.MantleFrom = p.Pos;
            p.MantleTo = to;
            p.MantleHeight = top;
            p.Vy = 0;
            p.St -= 12;
            p.Tell("Подъём на валун");
            return true;
        }
        public CarryProp? LookProp(Player p)
        {
            CarryProp? closest = null;
            float distance = 3.1f;
            foreach (var prop in Props)
            {
                float gap = D(p.Pos, prop.Pos);
                if (prop.Holder.Length > 0 || gap >= distance || V.Dot(Unit(prop.Pos - p.Pos), p.Face) < .64f
                    || !ClearPath(p.Pos, prop.Pos) || TrunkBetween(p.Pos, prop.Pos))
                    continue;
                float eye = Land(p.Pos) + p.Y + (p.Duck ? 1.06f : 1.62f);
                float height = Land(prop.Pos) + prop.Y + .34f;
                if (Abs(eye + Math.Clamp(Tan(p.Pitch) * gap, -4, 4) - height) > 1.45f)
                    continue;
                closest = prop;
                distance = gap;
            }
            return closest;
        }
        void SeedProps()
        {
            if (Props.Count != 0)
                return;
            for (int i = 0; i < 5; i++)
            {
                V q = Beach + new V(i % 2 == 0 ? 3.7f + i : -4.5f - i, -8.5f - i * 2.15f);
                if (Land(q) > -.15f && !Solid(q))
                    Props.Add(new CarryProp { Pos = q, Kind = i % 3, Yaw = i * .73f });
            }
        }
        void MoveProps(float dt)
        {
            foreach (var p in Party)
            {
                var carried = Props.Find(prop => prop.Holder.Length > 0 && prop.Holder == p.Name);
                bool hold = p.Name.Length > 0 && p.Cmd.Work && !p.Flying && !p.Swim && !p.Raft && p.Down <= 0 && p.Mantle <= 0
                    && Time - p.LastInput < .4f;
                p.Hauling = carried != null && hold;
                if (!hold)
                {
                    p.CarryPress = 0;
                    continue;
                }
                if (carried != null)
                    continue;
                var prop = LookProp(p);
                p.CarryPress = prop == null ? 0 : p.CarryPress + dt;
                if (prop != null && p.CarryPress >= .19f)
                {
                    prop.Holder = p.Name;
                    p.Hauling = true;
                    p.CarryPress = 0;
                }
            }
            foreach (var prop in Props)
            {
                Player? owner = prop.Holder.Length == 0 ? null : Party.Find(p => p.Name == prop.Holder && p.Hauling);
                if (owner != null)
                {
                    V target = owner.Pos + owner.Face * 1.38f;
                    if (D(prop.Pos, owner.Pos) < 3.4f && !Solid(target) && ClearPath(owner.Pos, target)
                        && ClearPath(prop.Pos, target) && !TrunkBetween(owner.Pos, target) && !GapOnPath(prop.Pos, target))
                    {
                        prop.Pos = V.Lerp(prop.Pos, target, Sat(dt * 16));
                        prop.Y = Max(0, Land(owner.Pos) + owner.Y + (owner.Duck ? .57f : .91f)
                            + Sin(owner.Pitch) * .63f - Land(prop.Pos));
                        prop.Yaw = owner.Yaw + PI;
                        prop.Fall = 0;
                        prop.Drift = owner.Drift * .3f;
                        continue;
                    }
                    owner.Hauling = false;
                }
                prop.Holder = "";
                if (prop.Y <= 0 && prop.Drift.LengthSquared() < .001f)
                    continue;
                V q = prop.Pos + prop.Drift * dt;
                if (!Solid(q) && !TrunkBetween(prop.Pos, q) && !GapOnPath(prop.Pos, q))
                {
                    prop.Y += Land(prop.Pos) - Land(q);
                    prop.Pos = q;
                }
                else
                    prop.Drift *= -.22f;
                prop.Fall -= 14 * dt;
                prop.Y += prop.Fall * dt;
                if (prop.Y <= 0)
                {
                    prop.Y = 0;
                    prop.Fall = prop.Fall < -1.5f ? -prop.Fall * .25f : 0;
                    prop.Drift *= Max(0, 1 - 7 * dt);
                }
            }
        }
        public Node? Nearby(Player p) => Nodes(p.Pos, 1).Where(n => D(n.Pos, p.Pos) < 3.35f && V.Dot(Unit(n.Pos - p.Pos), p.Face) > -.15f)
           .OrderBy(n => D(n.Pos, p.Pos + p.Face * 1.4f)).Cast<Node?>().FirstOrDefault();
        public Site? Town(Player p) => Sites.FirstOrDefault(s => D(s.Pos, p.Pos) < 23 || s.People.Any(n => n.Rest <= 0 && D(n.Pos, p.Pos) < 2.8f));
        public Hut? Close(Player p, int k, float radius = 3.5f) => Huts.FirstOrDefault(h => h.Type == k && D(p.Pos, h.Pos) < radius);
        public static V Remnant(V q, int j, int age) => q + Dir(j * Tau / 7 + age * .14f) * (14 + 3 * Sin(j + age));
        const float PlayerRadius = .38f, ResidentRadius = .46f;
        static (float Radius, float Height) BodySize(int kind) => kind switch
        {
            0 => (.46f, 1.15f),
            2 or 3 => (.94f, 2.8f),
            4 => (.22f, .52f),
            5 => (.48f, .46f),
            6 => (.44f, .8f),
            7 => (.78f, 1.1f),
            8 => (1.2f, 3.8f),
            9 => (2.45f, 4.2f),
            _ => (.48f, 1.85f)
        };
        static bool CrossesBody(V from, V motion, float motionSquared, V center, float radius)
        {
            V offset = from - center;
            float approach = V.Dot(offset, motion);
            // Разрешаем выйти из пересечения, если существа появились на одной точке.
            if (approach >= 0)
                return false;
            V nearest = offset + motion * Math.Clamp(-approach / motionSquared, 0, 1);
            return nearest.LengthSquared() < radius * radius;
        }
        public bool BodyBlocked(V from, V to, Player? player = null, Mob? mob = null, Villager? resident = null)
        {
            V motion = to - from;
            float motionSquared = motion.LengthSquared();
            if (motionSquared < 1e-8f || player?.Flying == true)
                return false;
            var (radius, height) = mob != null ? BodySize(mob.Kind) : (player != null ? PlayerRadius : ResidentRadius, 1.7f);
            foreach (var other in Mobs)
            {
                if (other == mob || other.Hp <= 0)
                    continue;
                var (otherRadius, otherHeight) = BodySize(other.Kind);
                if (CrossesBody(from, motion, motionSquared, other.Pos, radius + otherRadius)
                    && (player == null || player.Y < otherHeight + Land(other.Pos) - Land(from)))
                    return true;
            }
            foreach (var s in Sites)
            {
                if (V.DistanceSquared(s.Pos, from) > 200 * 200)
                    continue;
                foreach (var other in s.People)
                    if (other != resident && other.Rest <= 0 && other.Hp > 0
                        && CrossesBody(from, motion, motionSquared, other.Pos, radius + ResidentRadius)
                        && (player == null || player.Y < 1.7f + Land(other.Pos) - Land(from)))
                        return true;
            }
            if (player == null)
                foreach (var other in Party)
                    if (!other.Flying && other.Down <= 0 && other.Hp > 0
                        && CrossesBody(from, motion, motionSquared, other.Pos, radius + PlayerRadius)
                        && other.Y < height + Land(from) - Land(other.Pos))
                        return true;
            return false;
        }
        V SlidePastBodies(Player player, V to)
        {
            V from = player.Pos;
            if (!BodyBlocked(from, to, player))
                return to;
            V alongX = new(to.X, from.Y), alongZ = new(from.X, to.Y);
            if (Abs(to.X - from.X) < Abs(to.Y - from.Y))
                (alongX, alongZ) = (alongZ, alongX);
            foreach (V side in new[] { alongX, alongZ })
                if (side != from && side.LengthSquared() < 8140f * 8140 && !Solid(side) && !BodyBlocked(from, side, player))
                    return side;
            return from;
        }
        public bool Solid(V q)
        {
            foreach (var vault in Vaults)
                if (vault.Wall(q))
                    return true;
            foreach (var camp in Sites)
                if (V.DistanceSquared(camp.Pos, q) < 31 * 31)
                {
                    V delta = V.Abs(q - camp.Pos);
                    if (Abs(delta.Y - 22) < .66f && (Abs(delta.X - 4.4f) < .62f || camp.Clan == 2 && delta.X > 4 && delta.X < 19))
                        return true;
                    foreach (var lot in camp.Lots)
                        if (lot.Wall(q))
                            return true;
                }
            foreach (var hut in Huts)
                if (hut.Type == 2 && Shelter(hut.Pos).Wall(q))
                    return true;
            if (At(q) is Trace ruin && !ruin.Bridge && D(ruin.Pos, q) < 26)
            {
                for (int j = 0; j < 7; j++)
                {
                    V delta = q - Remnant(ruin.Pos, j, ruin.Age);
                    if (Abs(delta.Y + 3) < .52f && Abs(delta.X) < 3.3f || delta.LengthSquared() < .55f || Abs(Abs(delta.X) - 3) < .45f && Abs(Abs(delta.Y) - 3) < .45f || D(delta, new V(1.8f, -2)) < .7f)
                        return true;
                }
            }
            foreach (var h in Huts)
                if (h.Type == 1)
                {
                    V d = V.Abs(h.Pos - q);
                    if (d.X < (h.Side ? .51f : 3.32f) && d.Y < (h.Side ? 3.32f : .51f))
                        return true;
                }
            return false;
        }
        public void Spawn(int kind, V q)
        {
            int hp = kind switch
            {
                0 => 24,
                1 => 48,
                2 => 280,
                4 => 10,
                5 => 36,
                6 => 26,
                7 => 65,
                8 => 185 + 30 * Party.Count,
                9 => 325 + 55 * Party.Count,
                _ => 440
            };
            Mobs.Add(new()
            {
                Pos = q,
                Home = q,
                Target = q,
                Kind = kind,
                Hp = hp,
                MaxHp = hp
            });
        }
        public int Price(Player p, Site s) => Math.Max(1, 7 - s.Food / 6 - (p.Rep + s.Rep) / 30 - p.Stat[6]);
        public int WoodCost(Player p, Recipe r) => Math.Max(r.Wood > 0 ? 1 : 0, r.Wood - p.Skill[3]);
        static float Footprint(int type) => type switch { 2 => 4.8f, 1 => 3.2f, 4 => 2.45f, 5 => 1.75f, _ => 1.45f };
        public void Action(Player p, string a, int n, string grid = "")
        {
            if (p.Down > 0)
            {
                if (a == "respawn" && p.Bite <= 0)
                    Respawn(p);
                return;
            }
            var b = p.Bag;
            var s = Town(p);
            V front = p.Pos + p.Face * (a == "build" && n == 2 ? 5.8f : 3.85f);
            switch (a)
            {
                case "jump":
                    if (p.Swim || p.Raft)
                        break;
                    if (!p.Flying && !p.Hauling && p.Mantle <= 0 && !LowClearance(p.Pos)
                        && p.Y <= Max(0, BoulderFloor(p.Pos) - Land(p.Pos)) + .02f && p.St >= 8)
                    {
                        if (p.St >= 12 && TryMantle(p))
                            break;
                        p.Vy = 5.8f;
                        p.St -= 8;
                    }
                    break;
                case "roll":
                    if (p.Swim || p.Raft)
                        break;
                    if (p.St >= 23 && p.Evade <= 0)
                    {
                        p.StrikeWind = 0;
                        p.Evade = .28f;
                        p.St -= 23;
                    }
                    break;
                case "lamp":
                    p.Lamp = !p.Lamp;
                    break;
                case "battery":
                    if (b[20] > 0 && b[1] > 0)
                    {
                        b[1]--;
                        p.Battery = 120;
                        p.Tell("Батарея заменена");
                    }
                    break;
                case "ride":
                    if (b[19] > 0)
                        p.Ride = !p.Ride;
                    else
                        p.Tell("Соберите самокат в меню C");
                    break;
                case "mark":
                    p.Mark = p.Pos + p.Face * 45;
                    break;
                case "pose":
                    p.Pose = Math.Clamp(n, 0, 7);
                    p.Anim = 3.5f;
                    break;
                case "hit":
                    Strike(p, false);
                    break;
                case "heavy":
                    Strike(p, true);
                    break;
                case "use":
                    if (n < 0 || n >= b.Length || b[n] < 1)
                    {
                        p.Tell("В рюкзаке нет этого предмета");
                        break;
                    }
                    switch (n)
                    {
                        case 21:
                        case 9:
                        case 10:
                        case 11:
                            p.Weapon = n;
                            return;
                        case 2:
                            p.Food = Min(100, p.Food + 17);
                            p.Water = Min(100, p.Water + 6);
                            break;
                        case 5:
                            p.Food = Min(100, p.Food + 50);
                            p.Hp = Min(p.MaxHp, p.Hp + 10);
                            break;
                        case 6:
                            p.Water = Min(100, p.Water + 55);
                            break;
                        case 7:
                            p.Hp = Min(p.MaxHp, p.Hp + 35 + 8 * p.Skill[5]);
                            p.Bleed = 0;
                            break;
                        case 18:
                            p.Buff = 60 + 30 * p.Skill[4];
                            break;
                        default:
                            return;
                    }
                    b[n]--;
                    break;
                case "give":
                    if (n >= 0 && n < b.Length && b[n] > 0 && Party.Where(o => o != p && D(o.Pos, p.Pos) < 4).MinBy(o => D(o.Pos, p.Pos)) is Player friend)
                    {
                        if (!HasRoom(friend, n, 1))
                        {
                            p.Tell("Рюкзак товарища заполнен • " + Items[n]);
                            break;
                        }
                        b[n]--;
                        friend.Store(n, 1);
                        friend.Tell(p.Name + " передаёт • " + Items[n]);
                        p.Tell("Передано • " + friend.Name);
                        if (p.Weapon == n && b[n] == 0)
                            p.Weapon = 0;
                    }
                    else
                        p.Tell("Подойдите к товарищу с предметом");
                    break;
                case "stat":
                    if (n >= 0 && n < 8 && p.Points > 0)
                    {
                        p.Stat[n]++;
                        p.Points--;
                    }
                    break;
                case "skill":
                    if (n >= 0 && n < 8 && p.Perks > 0 && p.Skill[n] < 3)
                    {
                        p.Skill[n]++;
                        p.Perks--;
                    }
                    break;
                case "reset":
                    if (b[16] > 0)
                    {
                        b[16]--;
                        p.Points += p.Stat.Sum();
                        p.Perks += p.Skill.Sum();
                        Array.Clear(p.Stat);
                        Array.Clear(p.Skill);
                    }
                    break;
                case "make":
                case "build":
                    if (a == "make")
                    {
                        n = Match(grid, p.Skill[3]);
                        if (n < 0)
                        {
                            p.Tell("Неизвестная раскладка");
                            break;
                        }
                    }
                    var list = a == "make" ? Craft : Build;
                    if (n < 0 || n >= list.Length)
                        break;
                    var r = list[n];
                    int wood = WoodCost(p, r);
                    if (b[0] < wood || b[1] < r.Stone || b[3] < r.Herb || b[4] < r.Meat)
                    {
                        p.Tell("Не хватает ресурсов");
                        break;
                    }
                    if (r.Fire && Close(p, 0)?.Timer is not > 0)
                    {
                        p.Tell("Нужен горящий костёр");
                        break;
                    }
                    if (a == "build" && (Land(front) < 0 || Vaults.Any(v => D(front, v.Pos) < 53) || Reserved(front) || Huts.Count >= 300 || Huts.Any(h => D(front, h.Pos) < Footprint(n) + Footprint(h.Type)) || Sites.Any(t => D(t.Pos, front) < 24 + Footprint(n)) || Party.Any(t => D(t.Pos, front) < 1.9f) || Solid(front)))
                    {
                        p.Tell("Выберите свободное место на суше");
                        break;
                    }
                    int output = r.Count;
                    if (a == "make")
                    {
                        if (!HasRoom(p, r.Product, output))
                            break;
                        if (r.Product == 12)
                            output = (int)Math.Min(p.Room(12), output + p.Stat[4] * 2L);
                    }
                    b[0] -= wood;
                    b[1] -= r.Stone;
                    b[3] -= r.Herb;
                    b[4] -= r.Meat;
                    if (a == "build")
                        Huts.Add(new()
                        {
                            Pos = front,
                            Type = n,
                            Side = Abs(p.Face.X) > .7f,
                            Timer = n == 0 ? 200 : 0
                        });
                    else
                        p.Store(r.Product, output);
                    p.Gain(12);
                    p.Sound(3);
                    if (a == "make" && r.Product is 9 or 10 or 11 or 13 or 21)
                        p.FindGear(0, r.Product == 13 ? 1 : 0);
                    p.Advance(a == "make" ? 1 : 6);
                    p.Tell("Готово • " + r.Name);
                    break;
                case "end":
                    if (Seals == 3 && D(Beach, p.Pos) < 12 && Ending == 0)
                    {
                        Ending = n == 1 ? 1 : 2;
                        Log(Ending == 1 ? "Маяк зажжён. Спасатели услышали вас." : "Вы остались хранителями острова.");
                    }
                    break;
                case "pact":
                    if (s == null || s.Clan is not (1 or 3) || Enemy(s) || s.Pact)
                        break;
                    int gift = s.Clan == 1 ? 3 : 2;
                    if (b[gift] < 3)
                    {
                        p.Tell(Items[gift] + " × 3");
                        break;
                    }
                    b[gift] -= 3;
                    p.Advance(8);
                    s.Pact = true;
                    s.Food += 3;
                    Log(p.Name + " • союз с лагерем " + s.Name);
                    break;
                case "trade":
                    if (s == null || !Open(s))
                        break;
                    if (n == 0 && b[8] >= Price(p, s) && s.Food > 0)
                    {
                        if (!HasRoom(p, 5, 1))
                            break;
                        b[8] -= Price(p, s);
                        s.Food--;
                        p.Store(5, 1);
                    }
                    else if (n == 1 && b[4] > 0)
                    {
                        b[4]--;
                        b[8] += Price(p, s) + 1;
                        s.Food++;
                    }
                    else if (n == 2 && b[8] >= 5 && p.Sharp < 5)
                    {
                        b[8] -= 5;
                        p.Sharp++;
                    }
                    else if (n == 3 && p.Quest < 0)
                    {
                        p.Quest = Code(s);
                        p.Need = s.Food < 10 ? 2 : 0;
                        p.Amount = s.Threat > 0 ? 3 : 5;
                        p.Tell("Задание принято • J");
                    }
                    else if (n == 4 && p.Quest == Code(s) && b[p.Need] >= p.Amount)
                    {
                        b[p.Need] -= p.Amount;
                        if (p.Need == 0)
                            s.Fort++;
                        else
                            s.Food += 12;
                        p.Quest = -1;
                        p.Rep += 10;
                        s.Rep += 5;
                        b[8] += 9;
                        p.Gain(85);
                        p.FindGear(1);
                        Log(p.Name + " снабжает поселение " + s.Name);
                    }
                    else if (n == 5 && b[8] >= 2)
                    {
                        if (!HasRoom(p, 6, 3))
                            break;
                        b[8] -= 2;
                        p.Store(6, 3);
                    }
                    else
                    {
                        p.Tell("Проверьте запасы и условия сделки");
                        break;
                    }
                    p.Advance(8);
                    p.Sound(10);
                    break;
                case "challenge":
                    Challenge(p);
                    break;
                case "equip":
                case "temper":
                case "salvage":
                    p.Manage(a, n);
                    break;
                case "pass":
                    if (n != 7 && p.GoalsNow.RemoveAll(g => g.Kind == n) > 0)
                        p.NextGoal = 2;
                    break;
                case "interact":
                    if (p.Hauling || LookProp(p) != null)
                    {
                        p.Tell("Удерживайте E • взять предмет");
                        return;
                    }
                    if (ChestNear(p.Pos) is { } chest)
                    {
                        if (chest.Cave.ChestOpened(chest.Index))
                        {
                            p.Tell("Сундук уже пуст");
                            return;
                        }
                        int stone = 6 + chest.Cave.Style * 2, herbs = 3 + chest.Index, crowns = 5 + chest.Index * 4;
                        if (!HasRoom(p, 1, stone) || !HasRoom(p, 3, herbs))
                            return;
                        chest.Cave.OpenedChests |= 1 << chest.Index;
                        p.Store(1, stone);
                        p.Store(3, herbs);
                        p.Bag[8] += crowns;
                        p.Sound(13);
                        p.Tell($"Сундук • камень +{stone}, травы +{herbs}, кроны +{crowns}");
                        return;
                    }
                    if (Shrine(p.Pos) is Vault found)
                    {
                        OpenVault(p, found);
                        return;
                    }
                    foreach (var other in Party)
                        if (other.Down > 0 && other.Bite <= 0 && D(other.Pos, p.Pos) < 3)
                        {
                            other.Down = 0;
                            other.Hp = 40 + 15 * p.Skill[5];
                            other.Bleed = 0;
                            other.Evade = .6f;
                            p.Gain(20);
                            return;
                        }
                    var drop = Drops.FirstOrDefault(t => D(t.Pos, p.Pos) < 3);
                    if (drop != null)
                    {
                        for (int i = 0; i < b.Length; i++)
                            drop.Bag[i] -= p.Store(i, drop.Bag[i]);
                        p.Gain(drop.Xp);
                        drop.Xp = 0;
                        if (drop.Bag.All(count => count == 0))
                        {
                            Drops.Remove(drop);
                            p.Tell("Рюкзак возвращён");
                        }
                        else
                            p.Tell("Часть припасов осталась • рюкзак заполнен");
                        return;
                    }
                    if (Nearby(p) is Node node)
                    {
                        int required = Tool(node);
                        if (required != 0)
                        {
                            if (b[required] == 0)
                                p.Tell("Нужен инструмент • " + Items[required] + "   /   C");
                            else
                                p.Tell("Смотрите на объект и удерживайте E");
                            return;
                        }
                        if (!HasRoom(p, node.Type, 1))
                            return;
                        Cut[node.Id] = Time + 360;
                        int amount = (node.Type == 0 ? 2 : 1) + (Random.Shared.Next(100) < 10 + p.Stat[7] * 3 ? 1 : 0);
                        if (Zone(node.Pos) == 6 && node.Type is 2 or 3)
                            amount++;
                        amount = p.Store(node.Type, amount);
                        p.Tell(Items[node.Type] + "  +" + amount);
                        p.Noise = 1;
                        p.Gain(6);
                        p.Advance(0);
                        p.Sound(9);
                        return;
                    }
                    if (Close(p, 5) != null)
                    {
                        if (!HasRoom(p, 6, 1))
                            return;
                        p.Store(6, 1);
                        p.Tell("Вода +1");
                        return;
                    }
                    if (Close(p, 4) is Hut farm && farm.Timer > 45)
                    {
                        if (!HasRoom(p, 2, 5))
                            return;
                        farm.Timer = 0;
                        p.Store(2, 5);
                        p.Tell("Урожай +5");
                        return;
                    }
                    if (Close(p, 2) is Hut bed)
                    {
                        p.Home = bed.Pos;
                        p.Tell("Место возрождения сохранено");
                        return;
                    }
                    if (Close(p, 0) is Hut fire && b[0] > 0)
                    {
                        b[0]--;
                        fire.Timer += 90;
                        p.Tell("Дрова в костре +90 с");
                        return;
                    }
                    if (Land(p.Pos) < .65f && b[14] > 0 && p.Wait <= 0)
                    {
                        if (!HasRoom(p, 4, 1))
                            return;
                        p.Store(4, 1);
                        p.Wait = 4;
                        p.Tell("Улов • мясо +1");
                        p.Gain(9);
                        return;
                    }
                    p.Tell("E • сбор   /   J • цели   /   F1 • помощь");
                    break;
            }
        }
        void Strike(Player p, bool heavy)
        {
            float cost = heavy ? 32 : 16;
            if (p.Wait > 0 || p.StrikeWind > 0 || p.Evade > 0 || p.Block || p.Flying || p.Swim || p.Raft || p.Hauling || p.Mantle > 0)
                return;
            if (p.St < cost)
            {
                p.Tell("Не хватает сил для удара");
                return;
            }
            bool bow = p.Weapon == 11;
            if (bow && p.Bag[12] == 0)
            {
                p.Tell("Нужны стрелы");
                return;
            }
            p.PendingHeavy = heavy;
            p.PendingCharge = Sat(p.Hold);
            p.PendingWeapon = p.Weapon;
            p.PendingBlade = p.Blade;
            p.StrikeWind = heavy ? .39f : bow ? .23f : .17f;
            p.Noise = .8f;
            p.St -= cost;
            p.Wait = p.StrikeWind + Max(.26f, (heavy ? .58f : bow ? .48f : .37f) - p.Stat[1] * .015f)
                / (1 + Min(.32f, p.Bonus(3) * .01f));
        }
        public void AdvanceStrike(Player p, float dt)
        {
            if (p.StrikeWind <= 0)
                return;
            bool cancelled = p.Down > 0 || p.Hp <= 0 || p.Flying || p.Swim || p.Raft || p.Flash > 0
                || p.Weapon != p.PendingWeapon || p.Blade != p.PendingBlade;
            p.StrikeWind = cancelled ? 0 : Max(0, p.StrikeWind - dt);
            if (!cancelled && p.StrikeWind == 0)
                ResolveStrike(p, p.PendingHeavy);
        }
        static float AttackPower(Player p, bool heavy)
        {
            float power = (p.Weapon switch
            {
                9 or 10 or 21 => 20,
                11 => 20 + p.Skill[1] * 4,
                _ => p.Blade > 0 ? 26 : 10
            }) + p.Stat[0] * 1.5f + p.Sharp * 2;
            return heavy ? power * (1.55f + Min(.35f, p.Skill[0] * .08f) + p.PendingCharge * .32f) : power;
        }
        void ResolveStrike(Player p, bool heavy)
        {
            bool bow = p.Weapon == 11;
            if (bow && p.Bag[12] <= 0)
                return;
            if (bow)
                p.Bag[12]--;
            p.Noise = 1;
            p.Swing = .32f;
            float reach = bow ? 36 + p.Stat[5] * 4 : p.Weapon == 9 ? 3.3f : p.Blade > 0 ? 2.8f : 2.35f;
            float nearest = reach + 2;
            if (Sites.Any(t => D(t.Pos, p.Pos) < reach + 180))
            {
                foreach (var mob in Mobs)
                {
                    float gap = D(mob.Pos, p.Pos);
                    if (mob.Hp > 0 && gap < nearest && V.Dot(Unit(mob.Pos - p.Pos), p.Face) >= (bow ? .986f : .55f) && ClearPath(p.Pos, mob.Pos))
                        nearest = gap;
                }
                if (HitResident(p, reach, bow, heavy, nearest))
                    return;
            }
            foreach (var m in Mobs.OrderBy(m => D(m.Pos, p.Pos)))
            {
                V diff = m.Pos - p.Pos;
                float d = diff.Length();
                if (m.Hp <= 0 || d > reach + (m.Kind >= 8 ? 1.5f : m.Boss ? 1 : 0) || V.Dot(Unit(diff), p.Face) < (bow ? .986f : .55f))
                    continue;
                if (bow && Abs(Land(p.Pos) + 1.55f + Tan(p.Pitch) * d - Land(m.Pos) - (m.Kind >= 8 ? 2.45f : m.Boss ? 2 : 1)) > (m.Kind >= 8 ? 2.8f : m.Boss ? 2.2f : 1.35f))
                    continue;
                if (!ClearPath(p.Pos, m.Pos))
                    continue;
                float power = AttackPower(p, heavy);
                if (m.Stun > 0 || p.Duck && m.Alert <= 0 && V.Dot(Dir(m.Yaw), Unit(diff)) > .7f)
                    power *= 1.3f;
                if (p.Buff > 0)
                    power *= 1.2f;
                bool hunt = m.Kind == 0 || m.Kind is >= 4 and <= 7;
                V location = m.Pos;
                power = p.Damage((int)power);
                if (m.Kind >= 8 && p.Blade == 1)
                    power *= 1.45f;
                m.Hp -= (int)power;
                m.Alert = 8;
                m.Target = p.Pos;
                if (!m.Boss && m.Kind < 8)
                {
                    V pushed = m.Pos + Unit(diff) * .45f;
                    if (!Solid(pushed) && !BodyBlocked(m.Pos, pushed, mob: m))
                        m.Pos = pushed;
                    if (heavy)
                        m.Stun = .6f;
                }
                p.Tell(Beasts[m.Kind] + "   −" + (int)power);
                if (hunt)
                    Offence(p, location, 3);
                if (m.Hp <= 0)
                {
                    Mobs.Remove(m);
                    Award(p, m);
                    Loot(p, 4, m.Kind == 7 ? 4 : m.Kind == 4 ? 1 : 2);
                    p.Bag[8] += 2;
                    p.Gain(m.Boss ? 240 : 35);
                    if (m.Boss)
                    {
                        Seals |= 1 << (m.Kind - 2);
                        foreach (var o in Party)
                        {
                            o.Bag[16]++;
                            o.Bag[17]++;
                        }
                        Log("Пал " + Beasts[m.Kind] + ". Получена часть маяка.");
                    }
                }
                return;
            }
            p.Tell(bow ? "Стрела прошла мимо" : "Промах");
        }
        void Respawn(Player p)
        {
            Drop t = new()
            {
                Pos = Land(p.Pos) < -.95f ? p.Shore : p.Pos,
                Xp = p.Xp / 2
            };
            p.Xp -= t.Xp;
            for (int i = 0; i < Items.Length; i++)
            {
                t.Bag[i] = Mode == 5 ? p.Bag[i] : p.Bag[i] / 2;
                p.Bag[i] -= t.Bag[i];
            }
            Drops.Add(t);
            p.Pos = p.Home;
            if (p.Bite > 0)
                p.Tell("Акула утащила вас. Рюкзак остался на берегу.");
            p.Hunt = p.Bite = p.Effort = 0;
            p.Job = 0;
            p.Swim = p.Raft = false;
            p.Drift = V.Zero;
            p.Down = p.Bleed = p.Cold = p.Y = p.Vy = p.StrikeWind = p.Mantle = p.CarryPress = 0;
            p.Hauling = false;
            p.St = p.MaxSt * .7f;
            p.Weapon = 0;
            p.Hp = p.MaxHp;
            p.Food = p.Water = 75;
            p.Evade = .45f;
        }
        public static void Restore(Player p)
        {
            p.Hp = p.MaxHp;
            p.St = p.MaxSt;
            p.Food = p.Water = 100;
            p.Hunt = p.Bleed = p.Cold = p.Flash = p.Wet = p.Down = p.Bite = 0;
        }
        public void LandPlayer(Player p)
        {
            bool Clear(V q) => !Solid(q) && Land(q) > .12f && !Nodes(q, 1).Any(n => Tool(n) > 0 && D(q, n.Pos) < 1.12f);
            V start = p.Pos;
            if (!Clear(start))
            {
                V candidate = p.Shore;
                for (int i = 1; i <= 180; i++)
                {
                    V t = start + Dir(i * 2.39996f) * (.92f * Sqrt(i));
                    if (Clear(t))
                    {
                        candidate = t;
                        break;
                    }
                }
                p.Pos = Clear(candidate) ? candidate : Beach;
            }
            p.Shore = p.Pos;
            p.Y = p.Vy = p.Hunt = p.Evade = p.StrikeWind = 0;
            p.Drift = V.Zero;
            p.Flying = p.Raft = p.Swim = p.Duck = p.Ride = false;
        }
        void Move(Player p, float dt)
        {
            Input c = p.Cmd;
            p.Yaw = c.Yaw;
            p.Pitch = c.Pitch;
            p.Show -= dt;
            p.Flash -= dt;
            p.Talk -= dt;
            p.Wait -= dt;
            p.Swing -= dt;
            p.Evade -= dt;
            p.Anim -= dt;
            p.Buff -= dt;
            p.Noise -= dt;
            if (p.Down > 0)
            {
                p.Job = 0;
                p.Effort = 0;
                p.Down -= dt;
                if (p.Down <= 0)
                    Respawn(p);
                return;
            }
            if (p.God)
                Restore(p);
            if (p.Flying)
            {
                float pace = c.Sprint ? 32 : 11;
                V motion = Unit(c.Z * p.Face + c.X * Dir(p.Yaw + PI / 2));
                float height = Land(p.Pos) + p.Y + dt * pace * ((c.Ascend ? 1 : 0) - (c.Crouch ? 1 : 0));
                V dest = p.Pos + motion * pace * dt;
                if (dest.LengthSquared() < 8140f * 8140)
                    p.Pos = dest;
                p.Y = Math.Clamp(height - Land(p.Pos), -35, 135);
                p.Moving = motion != V.Zero;
                p.Vy = 0;
                p.Job = 0;
                p.Effort = 0;
                return;
            }
            if (p.Mantle > 0)
            {
                p.Mantle = Max(0, p.Mantle - dt);
                float progress = 1 - p.Mantle / .34f;
                float smooth = progress * progress * (3 - 2 * progress);
                p.Pos = V.Lerp(p.MantleFrom, p.MantleTo, smooth);
                float start = Land(p.MantleFrom);
                float height = start + (p.MantleHeight - start) * smooth + .24f * Sin(progress * PI);
                p.Y = Max(0, height - Land(p.Pos));
                p.Moving = false;
                return;
            }
            bool squeezing = LowClearance(p.Pos);
            p.Duck = squeezing || c.Crouch && !p.Ride;
            if (squeezing)
                p.Ride = false;
            p.Block = c.Block && p.St >= 8 && p.StrikeWind <= 0 && p.Evade <= 0 && p.Wait <= .12f;
            p.Guard = p.Block ? p.Guard + dt : 0;
            p.Hold = c.Charge ? Min(1, p.Hold + dt) : 0;
            V dir = Unit(c.Z * p.Face + c.X * Dir(p.Yaw + PI / 2));
            p.Moving = dir != V.Zero;
            bool sprint = c.Sprint && !p.Hauling && !p.Block && p.StrikeWind <= 0 && !p.Duck && p.St > 1 && p.Moving;
            float speed = (p.Duck ? 2 : sprint ? 8 : p.Block ? 2.5f : 4.7f) + p.Skill[7] * .55f;
            if (p.StrikeWind > 0 || p.Hauling)
                speed *= .58f;
            if (squeezing)
                speed = Min(speed, 1.52f);
            int zone = Zone(p.Pos);
            bool sea = Land(p.Pos) < -.95f;
            if (sea)
                speed = p.Bag[15] > 0 ? 10 : sprint ? 4.6f : 2.7f;
            else if (p.Ride && p.Bag[19] > 0)
                speed = 17;
            p.Hobbled = Max(0, p.Hobbled - dt);
            if (p.Hobbled > 0 && !p.Immune && !sea)
                speed *= .63f;
            if (zone == 5 && p.Y == 0)
                speed *= .68f;
            if (p.Evade > 0)
            {
                speed = 12;
                if (!p.Moving)
                    dir = -p.Face;
            }
            if (p.Anim > 0 && p.Pose == 4)
                speed = 0;
            p.Drift = sea ? V.Lerp(p.Drift, dir * speed, Sat(4.7f * dt)) : dir * speed;
            V q = p.Pos + p.Drift * dt;
            bool Fits(V from, V to) => !Solid(to) && !CrawlPier(to)
                && (p.Duck && !p.Hauling && p.Y < .18f || !GapOnPath(from, to));
            float oldFloor = Land(p.Pos);
            if (q.Length() < 8140 && Fits(p.Pos, q))
            {
                if (!sea)
                {
                    foreach (var n in Nodes(q, 1))
                    {
                        int tool = Tool(n);
                        if (tool == 0)
                            continue;
                        float margin = tool == 10 ? .43f : .97f;
                        if (tool == 21 && oldFloor + p.Y >= Land(n.Pos) + BoulderStep - .17f)
                            continue;
                        if (D(n.Pos, q) < margin)
                        {
                            V normal = Unit(q - n.Pos);
                            if (normal == V.Zero)
                                normal = -p.Face;
                            q = n.Pos + normal * margin;
                        }
                    }
                }
                q = SlidePastBodies(p, q);
                if (q != p.Pos && Fits(p.Pos, q))
                {
                    float diff = Land(q) - oldFloor;
                    if (diff > 1.3f && At(q) is Trace bridge && bridge.Bridge && Abs(q.Y - bridge.Pos.Y) < 2.1f)
                        q = p.Pos;
                    if (diff > dt * speed * 1.1f && diff > .1f)
                        q = V.Lerp(p.Pos, q, Math.Clamp(dt * speed / diff, .16f, 1));
                    if (diff < -6 && !p.Immune && !p.Swim && Land(q) > -.95f)
                    {
                        p.Hp -= Min(80, (-diff - 6) * 3);
                        p.Flash = .2f;
                    }
                    p.Pos = q;
                    if (p.Y > 0)
                        p.Y = Max(0, p.Y + oldFloor - Land(q));
                }
            }
            if (p.Moving)
                p.Walk += speed * dt * 2;
            p.Vy -= 15 * dt;
            float support = Max(0, BoulderFloor(p.Pos) - Land(p.Pos));
            p.Y = Max(support, p.Y + p.Vy * dt);
            if (p.Y <= support)
                p.Vy = 0;
            Sea(p, dt);
            if (p.Bite > 0)
                return;
            Work(p, dt);
            p.St = Math.Clamp(p.St + dt * (p.Job != 0 ? 0 : sprint ? -17 : p.Block ? -5 : p.Wait > 0 ? 0 : 14), 0, p.MaxSt);
            bool fire = Close(p, 0, 5)?.Timer > 0, safe = Close(p, 2, 3) != null;
            float scale = Mode == 0 ? .25f : .6f + Mode * .2f;
            p.Food = Max(0, p.Food - dt * scale * (sprint ? .22f : .11f));
            p.Water = Max(0, p.Water - dt * scale * (sprint ? .36f : .17f));
            if (zone == 4 && !safe)
                p.Water = Max(0, p.Water - dt * scale * .20f);
            p.Wet = Math.Clamp(p.Wet + dt * (fire ? -10 : safe ? -2 : zone == 5 ? 2.8f : sea || Weather >= 2 && zone != 7 ? 2 : -1), 0, 100);
            p.Cold = Math.Clamp(p.Cold + dt * (fire || safe ? -6 : zone == 3 ? 1.15f : Night || p.Wet > 70 ? .6f : -2), 0, 100);
            p.Bleed = Max(0, p.Bleed - dt);
            if (p.God)
            {
                Restore(p);
                return;
            }
            if (p.Food <= 0 || p.Water <= 0 || p.Cold >= 99 || p.Bleed > 0)
                p.Hp -= dt * scale * 1.25f;
            else if (fire || safe)
                p.Hp = Min(p.MaxHp, p.Hp + dt * 2);
            if (p.Hp <= 0)
            {
                p.Hp = 0;
                p.Down = 90;
            }
        }
        void Think(Mob m, float dt)
        {
            if (Party.Count == 0)
                return;
            var p = Party.Where(t => !t.Flying && t.Down <= 0).MinBy(t => D(t.Pos, m.Pos));
            if (p == null)
                return;
            float d = D(p.Pos, m.Pos);
            if (d > 120)
                return;
            if (m.Boss && m.Hp == m.MaxHp)
            {
                m.Hp = m.MaxHp = (m.Kind == 2 ? 280 : 440) * (Party.Count + 1) / 2;
            }
            m.Cool -= dt;
            m.Stun -= dt;
            m.Alert -= dt;
            if (m.Stun > 0)
                return;
            if (m.Kind >= 8)
            {
                if (m.Wind > 0 || (p.Duck
                    ? Detect(p, m.Pos, m.Yaw, m.Kind == 9 ? 64 : 28)
                    : d < (m.Kind == 9 ? 64 : 28) && !TrunkBetween(m.Pos, p.Pos)))
                    Giant(m, p, dt, d);
                return;
            }
            if (m.Kind >= 4)
            {
                Forage(m, p, dt, d);
                return;
            }
            bool angry = m.Hp < m.MaxHp / 2;
            float range = m.Boss ? 32 : Night ? 28 : 16;
            if (m.Kind == 2)
            {
                var heard = Party.Where(t => !t.Flying && t.Down <= 0 && D(t.Pos, m.Pos) < range && (t.Noise > 0 || t.Moving && !t.Duck || Hear && t.Talk > 0)).MinBy(t => D(t.Pos, m.Pos));
                if (heard != null)
                {
                    m.Target = heard.Pos;
                    m.Alert = 4;
                }
            }
            else if (Detect(p, m.Pos, m.Yaw, range))
            {
                m.Target = m.Kind == 0 ? m.Pos + Unit(m.Pos - p.Pos) * 9 : p.Pos;
                m.Alert = 3;
            }
            if (Mode == 0 && m.Kind > 0)
                return;
            if (m.Alert <= 0)
                m.Target = m.Home + Dir(Time * .16f + m.Home.X) * 4;
            V dir = Unit(m.Target - m.Pos);
            m.Yaw = Atan2(dir.X, -dir.Y);
            float reach = m.Boss ? (angry ? 5 : 3.6f) : 2;
            if (m.Wind > 0)
            {
                m.Wind -= dt;
                if (m.Wind <= 0)
                {
                    foreach (var o in Party)
                        if (D(o.Pos, m.Pos) < reach && o.Down <= 0 && !o.Immune && o.Evade <= 0
                            && V.Dot(Dir(m.Yaw), Unit(o.Pos - m.Pos)) >= .25f && ClearPath(m.Pos, o.Pos))
                        {
                            bool covered = o.GuardAgainst(m.Pos);
                            if (covered && o.Guard < .16f)
                            {
                                o.St -= 8;
                                m.Stun = 1.3f;
                                o.Sound(12);
                                o.Tell("Парирование! Контратакуйте");
                                continue;
                            }
                            float damage = (m.Boss ? 25 : 12) * (.45f + .275f * Mode) * o.Mitigation;
                            if (covered)
                            {
                                damage *= .52f / (1 + o.Skill[2] * .10f);
                                o.St = Max(0, o.St - 17);
                            }
                            else if (Random.Shared.Next(6) == 0)
                                o.Bleed = 9;
                            o.Hp -= damage;
                            o.Flash = .28f;
                        }
                    if (m.Kind == 3)
                    {
                        foreach (var o in Party.Where(o => D(o.Pos, m.Pos) < reach + 1 && !o.Immune && o.Evade <= 0 && !o.GuardAgainst(m.Pos)))
                        {
                            V drift = Unit(o.Pos - m.Pos) * .35f;
                            for (int i = 0; i < 9 && !Solid(o.Pos + drift) && !BodyBlocked(o.Pos, o.Pos + drift, o); i++)
                                o.Pos += drift;
                        }
                    }
                    if (m.Kind == 2 && angry)
                        foreach (var o in Party.Where(o => o.Noise > 0 || Hear && o.Talk > 0))
                        {
                            if (D(o.Pos, m.Pos) < 13 && !o.Immune && o.Evade <= 0)
                            {
                                o.St = Max(0, o.St - 30);
                                o.Tell("Звонарь отнял силы. Соблюдайте тишину!");
                            }
                        }
                    m.Cool = angry ? .85f : 1.5f;
                }
                return;
            }
            if (m.Kind > 0 && m.Alert > 0 && d < reach - .3f && m.Cool <= 0)
            {
                m.Wind = m.Boss ? .95f : .55f;
                return;
            }
            if (D(m.Target, m.Pos) > .5f)
            {
                V q = m.Pos + dir * dt * (m.Alert <= 0 ? 1 : m.Kind == 0 ? 5.5f : angry ? 4.7f : 3.25f);
                if (!Solid(q) && Land(q) > -1)
                {
                    if (!BodyBlocked(m.Pos, q, mob: m))
                        m.Pos = q;
                }
                else if (m.Kind == 1 && m.Cool <= 0 && Huts.FirstOrDefault(h => h.Type == 1 && D(h.Pos, q) < 2) is Hut wall)
                {
                    wall.Hp -= 15;
                    m.Cool = 1;
                }
            }
            if (m.Kind == 1 && Huts.FirstOrDefault(h => h.Type == 3 && D(m.Pos, h.Pos) < 1.6f) is Hut trap)
            {
                m.Hp -= 38;
                trap.Hp = 0;
                m.Stun = 3;
            }
        }
        void Life()
        {
            foreach (var s in Sites)
            {
                bool near = Party.Any(p => D(p.Pos, s.Pos) < 195);
                for (int i = 0; i < s.People.Count; i++)
                {
                    var n = s.People[i];
                    if (n.Rest > 0 || near && n.Goal == Routine.Chase)
                        continue;
                    V aim = Destination(s, n, i);
                    if (!near)
                        n.Pos = aim;
                    if (D(aim, n.Pos) < 1)
                    {
                        if (n.Hunting)
                            n.Cargo = 1;
                        else if (n.Cargo > 0)
                        {
                            s.Food += n.Cargo;
                            n.Cargo = 0;
                        }
                    }
                }
                s.Food = Math.Max(0, s.Food - 1);
                if (s.Threat > 0 && --s.Threat == 0)
                {
                    if (s.Fort >= 3)
                    {
                        s.Fort--;
                        s.Food += 4;
                        Log(s.Name + " отбила налёт.");
                    }
                    else
                    {
                        s.Food /= 2;
                        s.Fort = Math.Max(0, s.Fort - 1);
                        Log("Разграблена " + s.Name + ". Еда дорожает.");
                    }
                    if (near && Mode > 0)
                        for (int j = 0; j < 3; j++)
                            Spawn(1, s.Pos + Dir(j * 2) * 10);
                }
            }
        }
        public void Tick(float dt)
        {
            Time += dt;
            Stream();
            SeedProps();
            VaultTick();
            TrialStep();
            foreach (var adventurer in Party)
                Adventures(adventurer, dt);
            FallingTrees.RemoveAll(f => Time - f.At > 1.3f);
            foreach (var p in Party)
            {
                Move(p, dt);
                AdvanceStrike(p, dt);
            }
            MoveProps(dt);
            if (Progress.Count > 0)
                foreach (int id in Progress.Keys.ToArray())
                    if (!Party.Any(o => o.Job == id))
                        Progress.Remove(id);
            Patrol(dt);
            foreach (var m in Mobs)
                if (m.Hp > 0)
                {
                    V last = m.Pos;
                    float wind = m.Wind;
                    Think(m, dt);
                    float step = D(last, m.Pos);
                    m.Motion += (Sat(step / Max(.001f, dt * .7f)) - m.Motion) * Sat(dt * 12);
                    m.Stride += step * (m.Boss ? 1.1f : m.Kind == 5 ? 7 : m.Kind == 4 ? 3.9f : 2.86f);
                    m.Pounce = wind > 0 && m.Wind <= 0 ? 1 : Max(0, m.Pounce - dt * 3.4f);
                }
            Mobs.RemoveAll(m => m.Hp <= 0 || !m.Boss && Party.All(p => D(p.Pos, m.Pos) > 175));
            foreach (var h in Huts)
                if (h.Type == 0)
                    h.Timer = Max(0, h.Timer - dt * (Weather >= 2 ? 5 : 1));
                else if (h.Type == 4)
                    h.Timer += dt;
            Huts.RemoveAll(h => h.Hp <= 0);
            if (Time >= NextLife)
            {
                NextLife = Time + 5;
                Life();
                foreach (var id in Cut.Where(e => e.Value < Time).Select(e => e.Key).ToArray())
                    Cut.Remove(id);
            }
            if (Time >= NextSpawn)
            {
                NextSpawn = Time + 7;
                foreach (var p in Party)
                    if (Mobs.Count < 90 && Mobs.Count(m => D(m.Pos, p.Pos) < 85) < (Night ? 16 : 13))
                    {
                        V q = p.Pos + Dir(Random.Shared.NextSingle() * Tau) * 34;
                        if (Land(q) > 0)
                        {
                            float roll = Random.Shared.NextSingle();
                            int kind = Mode > 0 && roll < (Night ? .47f : .15f) ? 1 : roll > .86f ? 0 : Wildlife(Zone(q), Random.Shared.NextSingle());
                            Spawn(kind, q);
                            if (kind is 4 or 5 && Land(q + new V(2, 1)) > .1f)
                                Spawn(kind, q + new V(2, 1));
                        }
                    }
            }
            if (Time >= NextEvent)
            {
                NextEvent = Time + Random.Shared.Next(65, 125);
                Weather = Random.Shared.Next(Day % 4 == 0 ? 5 : 4);
                if (Round == 0 && Mode > 0 && Party.Count > 0)
                {
                    var lead = Party[Random.Shared.Next(Party.Count)];
                    if (lead.Level >= 2 && !lead.Flying && Land(lead.Pos) > 0 && !Mobs.Any(m => m.Kind >= 8 && D(m.Pos, lead.Pos) < 88))
                    {
                        V lair = lead.Pos + lead.Face * 36;
                        if (!Solid(lair) && Land(lair) > 0 && Inside(lair) == null)
                        {
                            bool dragon = lead.Level >= 4 && Random.Shared.Next(2) == 0;
                            Spawn(dragon ? 9 : 8, lair);
                            if (dragon)
                                lead.Offer(5);
                            lead.Tell(dragon ? "В небе дракон!" : "Рядом бродит тролль");
                        }
                    }
                }
                var s = Sites[Random.Shared.Next(Sites.Count)];
                if (Mode != 0 && !Enemy(s) && Random.Shared.Next(2) == 0)
                {
                    s.Threat = 10;
                    Log("Налёт через 50 с • " + s.Name + " просит укреплений.");
                }
                else
                {
                    s.Food += 6;
                    Log("Караван привёз еду • " + s.Name);
                }
                if (Night && Mode > 0)
                    foreach (var p in Party)
                        Spawn(1, p.Pos - p.Face * 13);
            }
        }
    }
    record Region(World Map, List<Site> Far, List<Vault> Caves);
    record Archive(World Map, Dictionary<string, Player> Away, Dictionary<int, Region>? Routes = null, List<Site>? Far = null, List<Vault>? Caves = null, int? Origin = null);

    record Hello(string Name, int Hue, int Hat, string Version = "EDEN-10");
    record Voice(string Name, byte[] Pcm, bool Radio);
    record Frame(byte Type, byte[] Data);
    // Сообщения ограничены по размеру. Только основной поток меняет игровой мир.
    class Link : IDisposable
    {
        readonly TcpClient socket;
        readonly BlockingCollection<Frame> send = new(48);
        public ConcurrentQueue<Frame> In = new();
        public volatile bool Closed;
        public Player? Who;
        public long Born = Environment.TickCount64;
        public Link(TcpClient c, bool server)
        {
            socket = c;
            c.NoDelay = true;
            c.SendTimeout = 4000;
            c.ReceiveTimeout = 10000;
            var stream = c.GetStream();
            new Thread(() =>
            {
                try
                {
                    byte[] header = new byte[5];
                    while (!Closed)
                    {
                        stream.ReadExactly(header);
                        int n = BitConverter.ToInt32(header, 1);
                        if (n < 1 || n > (server ? 4096 : 2000000) || In.Count >= 100)
                            break;
                        byte[] bytes = new byte[n];
                        stream.ReadExactly(bytes);
                        In.Enqueue(new(header[0], bytes));
                    }
                }
                catch (Exception) { }
                finally { Dispose(); }
            })
            {
                IsBackground = true
            }.Start();
            new Thread(() =>
            {
                try
                {
                    foreach (var f in send.GetConsumingEnumerable())
                    {
                        byte[] bytes = new byte[5 + f.Data.Length];
                        bytes[0] = f.Type;
                        BitConverter.TryWriteBytes(bytes.AsSpan(1), f.Data.Length);
                        f.Data.CopyTo(bytes, 5);
                        stream.Write(bytes);
                    }
                }
                catch (Exception) { }
                finally { Dispose(); }
            })
            {
                IsBackground = true
            }.Start();
        }
        public void Send(byte type, byte[] data)
        {
            try
            {
                if (!Closed && !send.TryAdd(new(type, data)))
                    Dispose();
            }
            catch (InvalidOperationException) { Dispose(); }
        }
        public void Dispose()
        {
            Closed = true;
            send.CompleteAdding();
            socket.Dispose();
        }
    }
    class Lobby : IDisposable
    {
        public World W = new();
        public Dictionary<string, Player> Away = new();
        public Player Me = null!;
        public Link? Remote;
        readonly List<Link> peers = [];
        TcpListener? listener;
        UdpClient? beacon;
        public string FileName = "";
        float broadcast, autosave;
        public string Error = "";
        public Action<Voice>? Play;
        public void Start(string path, int seed, int mode, Hello h, bool lan)
        {
            FileName = path;
            origin = seed;
            if (File.Exists(path))
            {
                var data = Read<Archive>(File.ReadAllBytes(path));
                W = data.Map;
                routes = data.Routes ?? [];
                origin = data.Origin ?? seed;
                W.Hinterland = data.Far ?? [];
                W.Deep = data.Caves ?? [];
                W.UpdateCaverns();
                W.Camps();
                foreach (var drop in W.Drops)
                    Array.Resize(ref drop.Bag, Items.Length);
                Away = data.Away;
                foreach (var p in W.Party)
                    Away[p.Name] = p;
                foreach (var saved in Away.Values)
                    if (saved.Flying)
                        W.LandPlayer(saved);
                W.Party.Clear();
            }
            else
                W = World.Create(seed, mode);
            Me = Add(h);
            W.Stream(true);
            if (!lan)
                return;
            listener = new(IPAddress.Any, Port);
            listener.Start(6);
            try
            {
                beacon = new(Port + 1);
            }
            catch (SocketException) { Me.Tell("Поиск недоступен • вход по IP"); }
        }
        Player Add(Hello h)
        {
            Away.Remove(h.Name, out var old);
            return W.Enter(h.Name, h.Hue, h.Hat, old);
        }
        public void Connect(string ip, Hello h)
        {
            TcpClient client = new();
            try
            {
                client.ConnectAsync(IPAddress.Parse(ip), Port).WaitAsync(TimeSpan.FromSeconds(3)).GetAwaiter().GetResult();
            }
            catch { client.Dispose(); throw; }
            Remote = new(client, false);
            Remote.Send(1, Pack(h));
            Me = new()
            {
                Name = h.Name
            };
        }
        // Владелец управляет миром только через локальный экземпляр Lobby.
        // В сетевом протоколе нет сообщения, которое вызывает Admin.
        Dictionary<int, Region> routes = [];
        int origin;
        public bool Voyage(int delta)
        {
            if (!Owner || W.Round > 0 || delta is not (-1 or 1) || W.Island + delta < 0 || W.Party.Any(p => p.Down > 0 || p.Hunt > 0 || p.Flying || p.Swim || p.Flash > 0))
                return false;
            int dest = W.Island + delta;
            var crew = W.Party;
            W.Party = [];
            W.Progress.Clear();
            W.FallingTrees.Clear();
            routes[W.Island] = new Region(W, W.Hinterland, W.Deep);
            bool hear = W.Hear;
            if (routes.Remove(dest, out var stored))
            {
                W = stored.Map;
                W.Hinterland = stored.Far;
                W.Deep = stored.Caves;
                W.UpdateCaverns();
            }
            else
            {
                W = World.Create(unchecked(origin + dest * 104729), W.Mode);
                W.Island = dest;
            }
            W.Hear = hear;
            W.Party = crew;
            int i = 0;
            foreach (var p in crew.Concat(Away.Values))
            {
                p.Home = p.Pos = p.Shore = Beach + new V(i++ % 4 * 1.25f, 0);
                p.Mark = p.Drift = V.Zero;
                p.Y = p.Vy = p.Hunt = p.Bite = p.Effort = p.Evade = 0;
                p.Job = 0;
                p.Quest = -1;
                p.Cmd = new()
                {
                    Yaw = p.Yaw
                };
                p.Flying = p.Raft = p.Ride = p.Swim = false;
                p.GoalsNow.RemoveAll(t => t.Until > 0 || t.Kind == 5);
                p.NextGoal = 3;
                p.Sound(1);
            }
            W.Stream(true);
            W.Log("Высадка • остров " + (dest + 1));
            if (FileName != "")
                Save();
            return true;
        }

        public bool Owner => Remote == null && Me != null && W.Party.Contains(Me);
        public bool Admin(int code, int index = 0)
        {
            if (!Owner)
                return false;
            var w = W;
            switch (code)
            {
                case 0:
                case 1:
                case 2:
                case 3:
                case 4:
                    w.Weather = code;
                    w.NextEvent = Max(w.NextEvent, w.Time + 60);
                    break;
                case 5:
                case 6:
                    w.ClockShift = (w.ClockShift + (code == 5 ? 8 : 22) - w.Hour + 24) % 24;
                    break;
                case 7:
                    foreach (var o in w.Party.Where(o => o.Bite <= 0))
                    {
                        o.Hp = o.MaxHp;
                        o.St = o.MaxSt;
                        o.Down = o.Cold = o.Bleed = o.Wet = 0;
                        o.Food = o.Water = 100;
                    }
                    break;
                case 8:
                    foreach (int id in Materials)
                        Me.Bag[id] += 10;
                    break;
                case 9:
                    foreach (var s in w.Sites)
                        s.Alarm = 0;
                    break;
                case 10:
                    if (index < 0 || index >= w.Sites.Count || Me.Down > 0 || Me.Hunt > 0)
                        return false;
                    V q = w.Sites[index].Pos + new V(0, 12);
                    if (w.Solid(q) || w.Land(q) < 0)
                        return false;
                    Me.Pos = Me.Shore = q;
                    Me.Y = Me.Vy = 0;
                    Me.Swim = Me.Raft = Me.Ride = false;
                    Me.Drift = V.Zero;
                    Me.Evade = 0;
                    Me.Flying = false;
                    break;
                case 11:
                    if (index < 4 || index > 9 || w.Mobs.Count >= 96)
                        return false;
                    V at = Me.Pos + Me.Face * 7;
                    if (w.Land(at) <= 0 || w.Solid(at))
                        return false;
                    w.Spawn(index, at);
                    break;
                case 13:
                    Me.God = !Me.God;
                    if (Me.God)
                        World.Restore(Me);
                    break;
                case 14:
                    if (Me.Down > 0 || Me.Bite > 0)
                        return false;
                    if (Me.Flying)
                        w.LandPlayer(Me);
                    else
                    {
                        Me.Flying = true;
                        Me.Ride = Me.Swim = Me.Raft = Me.Duck = Me.Block = false;
                        Me.Y = Max(Me.Y + 1.5f, 1.5f - w.Land(Me.Pos));
                        Me.Hunt = Me.Vy = Me.Anim = Me.Evade = 0;
                        Me.Job = 0;
                        Me.Drift = V.Zero;
                    }
                    break;
                case 12:
                    Save();
                    return Error == "";
                default:
                    return false;
            }
            w.Log("Хост • " + (code < 5 ? Climate[code] : code switch
            {
                5 => "Утро",
                6 => "Ночь",
                7 => "Помощь группе",
                8 => "Запасы",
                9 => "Тревога снята",
                13 => Me.God ? "God ON" : "God OFF",
                14 => Me.Flying ? "Noclip ON" : "Noclip OFF",
                10 => w.Sites[index].Name,
                _ => Beasts[index]
            }));
            return true;
        }

        public void Save()
        {
            if (Remote != null || FileName == "")
                return;
            try
            {
                string tmp = FileName + ".tmp";
                File.WriteAllBytes(tmp, Pack(new Archive(W, Away, routes, W.Hinterland, W.Deep, origin)));
                File.Move(tmp, FileName, true);
                autosave = 0;
                Me.Tell("Мир сохранён");
            }
            catch (Exception ex) { Error = "Ошибка сохранения • " + ex.Message; }
        }
        public void VoiceOut(byte[] pcm, bool radio = false)
        {
            if (Remote != null)
                Remote.Send((byte)(radio ? 5 : 3), pcm);
            else
                Relay(Me, pcm, radio);
        }
        void Relay(Player p, byte[] pcm, bool radio = false)
        {
            if (pcm.Length != 1280)
                return;
            int peak = 0;
            for (int i = 0; i < pcm.Length; i += 2)
                peak = Math.Max(peak, Math.Abs((int)BitConverter.ToInt16(pcm, i)));
            if (peak < 380)
                return;
            radio = radio && p.Bag[20] > 0 && p.Battery >= .04f;
            if (radio)
                p.Battery -= .04f;
            p.Radio = radio;
            p.Talk = .23f;
            Voice v = new(p.Name, pcm, radio);
            if (p != Me && (D(Me.Pos, p.Pos) < 42 || radio && Me.Bag[20] > 0))
                Play?.Invoke(v);
            foreach (var l in peers)
                if (l.Who is Player t && t != p && (D(t.Pos, p.Pos) < 42 || radio && t.Bag[20] > 0))
                    l.Send(3, Pack(v));
        }
        void Apply(Player p, Input c)
        {
            if (!float.IsFinite(c.Yaw) || Abs(c.Yaw) > 100000 || !float.IsFinite(c.Pitch) || !float.IsFinite(c.X) || !float.IsFinite(c.Z))
                return;
            c.Pitch = Math.Clamp(c.Pitch, -1.44f, 1.44f);
            c.X = Math.Clamp(c.X, -1, 1);
            c.Z = Math.Clamp(c.Z, -1, 1);
            p.Cmd = c;
            p.LastInput = W.Time;
            p.Yaw = c.Yaw;
            p.Pitch = c.Pitch;
            if (!string.IsNullOrEmpty(c.Act))
                W.Action(p, c.Act, c.Arg, c.Grid);
        }
        public void Control(Input c)
        {
            if (Remote != null)
                Remote.Send(2, Pack(c));
            else
                Apply(Me, c);
        }
        public void Step(float dt)
        {
            if (Remote != null)
            {
                byte[]? last = null;
                while (Remote.In.TryDequeue(out var f))
                {
                    if (f.Type == 4)
                        last = f.Data;
                    if (f.Type == 3)
                        Play?.Invoke(Read<Voice>(f.Data));
                }
                if (last != null)
                {
                    W = Read<World>(last);
                    Me = W.Party.First(p => p.Name == Me.Name);
                }
                if (Remote.Closed)
                    Error = "Связь закрыта. Проверьте имя и наличие мест.";
                return;
            }
            if (listener != null && listener.Pending())
            {
                var c = listener.AcceptTcpClient();
                if (peers.Count >= 6)
                    c.Dispose();
                else
                    peers.Add(new(c, true));
            }
            if (beacon != null)
                try
                {
                    if (beacon.Available > 0)
                    {
                        IPEndPoint from = new(IPAddress.Any, 0);
                        if (Encoding.ASCII.GetString(beacon.Receive(ref from)) == "EDENA?")
                            beacon.Send("EDENA!"u8.ToArray(), 6, from);
                    }
                }
                catch (SocketException) { }
            foreach (var l in peers.ToArray())
            {
                if (l.Who == null && Environment.TickCount64 - l.Born > 6000)
                    l.Dispose();
                for (int i = 0; i < 16 && !l.Closed && l.In.TryDequeue(out var f); i++)
                    try
                    {
                        if (l.Who == null)
                        {
                            var h = Read<Hello>(f.Data);
                            if (f.Type != 1 || h.Version != "EDEN-10" || W.Party.Count >= 4 || string.IsNullOrWhiteSpace(h.Name) || h.Name.Length > 14 || h.Name.Any(char.IsControl) || W.Party.Any(o => o.Name == h.Name))
                            {
                                l.Dispose();
                                break;
                            }
                            l.Who = Add(h);
                            W.Log(h.Name + " на берегу");
                        }
                        else if (f.Type == 2)
                            Apply(l.Who, Read<Input>(f.Data));
                        else if (f.Type == 3 || f.Type == 5)
                            Relay(l.Who, f.Data, f.Type == 5);
                    }
                    catch (Exception) { l.Dispose(); }
                if (l.Closed)
                {
                    if (l.Who is Player t)
                    {
                        W.Party.Remove(t);
                        Away[t.Name] = t;
                        W.Log(t.Name + " покидает остров");
                    }
                    peers.Remove(l);
                }
            }
            W.Tick(dt);
            broadcast += dt;
            autosave += dt;
            if (autosave >= 300)
                Save();
            if (broadcast >= .05f && peers.Count > 0)
            {
                broadcast %= .05f;
                byte[] state = Pack(W);
                foreach (var l in peers)
                    if (l.Who != null)
                        l.Send(4, state);
            }
        }
        public void Dispose()
        {
            listener?.Stop();
            beacon?.Dispose();
            Remote?.Dispose();
            foreach (var l in peers)
                l.Dispose();
        }
    }
    // Windows PCM 16 кГц, 40 мс. Заголовки закреплены в неуправляемой памяти.
    class Mic : IDisposable
    {
        [StructLayout(LayoutKind.Sequential, Pack = 2)]
        struct Format
        {
            public ushort Tag, Channels; public uint Rate, Bytes; public ushort Align, Bits, Extra;
        }
        [StructLayout(LayoutKind.Sequential)]
        struct Header
        {
            public IntPtr Data; public uint Length, Recorded; public UIntPtr User; public uint Flags, Loops; public IntPtr Next, Reserved;
        }
        [DllImport("winmm.dll")] static extern uint waveInOpen(out IntPtr h, uint id, ref Format fmt, IntPtr cb, IntPtr instance, uint flags);
        [DllImport("winmm.dll")] static extern uint waveInPrepareHeader(IntPtr h, IntPtr p, int size);
        [DllImport("winmm.dll")] static extern uint waveInUnprepareHeader(IntPtr h, IntPtr p, int size);
        [DllImport("winmm.dll")] static extern uint waveInAddBuffer(IntPtr h, IntPtr p, int size);
        [DllImport("winmm.dll")] static extern uint waveInStart(IntPtr h);
        [DllImport("winmm.dll")] static extern uint waveInReset(IntPtr h);
        [DllImport("winmm.dll")] static extern uint waveInClose(IntPtr h);
        IntPtr handle;
        readonly List<IntPtr> buffers = [];
        int size = Marshal.SizeOf<Header>(), index;
        public bool Start()
        {
            Format fmt = new()
            {
                Tag = 1,
                Channels = 1,
                Rate = 16000,
                Bytes = 32000,
                Align = 2,
                Bits = 16
            };
            if (!OperatingSystem.IsWindows() || waveInOpen(out handle, uint.MaxValue, ref fmt, 0, 0, 0) != 0)
                return false;
            for (int i = 0; i < 6; i++)
            {
                var addr = Marshal.AllocHGlobal(size + 1280);
                buffers.Add(addr);
                Marshal.StructureToPtr(new Header { Data = addr + size, Length = 1280 }, addr, false);
                if (waveInPrepareHeader(handle, addr, size) != 0 || waveInAddBuffer(handle, addr, size) != 0)
                {
                    Dispose();
                    return false;
                }
            }
            if (waveInStart(handle) == 0)
                return true;
            Dispose();
            return false;
        }
        public void Poll(Action<byte[]> send)
        {
            for (int i = 0; i < buffers.Count; i++)
            {
                var addr = buffers[index];
                var h = Marshal.PtrToStructure<Header>(addr);
                if ((h.Flags & 1) == 0)
                    break;
                if (h.Recorded == 1280)
                {
                    byte[] pcm = new byte[1280];
                    Marshal.Copy(h.Data, pcm, 0, 1280);
                    send(pcm);
                }
                waveInAddBuffer(handle, addr, size);
                index = (index + 1) % buffers.Count;
            }
        }
        public void Dispose()
        {
            if (handle == 0)
                return;
            waveInReset(handle);
            foreach (var addr in buffers)
                if (waveInUnprepareHeader(handle, addr, size) == 0)
                    Marshal.FreeHGlobal(addr);
            buffers.Clear();
            waveInClose(handle);
            handle = 0;
        }
    }
    class Audio : IDisposable
    {
        Mic? mic;
        public bool Talking => mic != null;
        public bool Failed;
        public HashSet<string> Muted = [];
        Dictionary<string, (AudioStream stream, Queue<Voice> data)> voices = [];
        public void Receive(Voice v)
        {
            if (!IsAudioDeviceReady() || Muted.Contains(v.Name) || v.Pcm.Length != 1280)
                return;
            if (!voices.TryGetValue(v.Name, out var line))
            {
                if (voices.Count >= 12)
                    return;
                var stream = LoadAudioStream(16000, 16, 1);
                PlayAudioStream(stream);
                line = (stream, new());
                voices.Add(v.Name, line);
            }
            if (line.data.Count < 6)
                line.data.Enqueue(v);
        }
        public unsafe void Tick(Lobby l, bool talk, bool radio)
        {
            if (talk && mic == null && !Failed)
            {
                mic = new();
                if (!mic.Start())
                {
                    mic = null;
                    Failed = true;
                }
            }
            if (!talk)
            {
                mic?.Dispose();
                mic = null;
                Failed = false;
            }
            mic?.Poll(pcm => l.VoiceOut(pcm, radio));
            foreach (var (name, line) in voices)
            {
                var p = l.W.Party.FirstOrDefault(o => o.Name == name);
                if (p == null || Muted.Contains(name))
                {
                    line.data.Clear();
                    SetAudioStreamVolume(line.stream, 0);
                    continue;
                }
                V diff = p.Pos - l.Me.Pos;
                float gain = Sat(1 - diff.Length() / 42);
                for (float t = .5f; t < diff.Length(); t += .7f)
                    if (l.W.Solid(l.Me.Pos + Unit(diff) * t))
                    {
                        gain *= .35f;
                        break;
                    }
                SetAudioStreamVolume(line.stream, gain);
                SetAudioStreamPan(line.stream, .5f - .45f * V.Dot(Unit(diff), Dir(l.Me.Yaw + PI / 2)));
                if (line.data.Count > 0 && IsAudioStreamProcessed(line.stream))
                {
                    var voice = line.data.Dequeue();
                    if (voice.Radio && l.Me.Bag[20] > 0)
                    {
                        SetAudioStreamVolume(line.stream, .8f);
                        SetAudioStreamPan(line.stream, .5f);
                    }
                    var pcm = voice.Pcm;
                    fixed (byte* ptr = pcm)
                        UpdateAudioStream(line.stream, ptr, 640);
                }
            }
        }
        public void Dispose()
        {
            mic?.Dispose();
            foreach (var line in voices.Values)
                UnloadAudioStream(line.stream);
            voices.Clear();
        }
    }
    internal static void Test()
    {
        static void Check(bool ok, string name)
        {
            if (!ok)
                throw new Exception(name);
            Console.WriteLine("OK " + name);
        }
        static void TestStrike(World world, Player player, bool heavy = false)
        {
            world.Action(player, heavy ? "heavy" : "hit", 0);
            world.AdvanceStrike(player, 1);
        }

        var traversal = World.Create(714, 0);
        var explorer = traversal.Enter("Explorer", 0, 0);
        var terrainNodes = traversal.Nodes(Beach, 14).Where(n => D(n.Pos, Beach) > 10 && traversal.Land(n.Pos) > 2).ToList();
        var cover = terrainNodes.First(n => traversal.Tool(n) == 10);
        V sightFrom = cover.Pos + V.UnitY * 2.2f, sightTo = cover.Pos - V.UnitY * 2.2f;
        Check(traversal.TrunkBetween(sightFrom, sightTo) && !traversal.TrunkBetween(sightFrom + V.UnitX, sightTo + V.UnitX),
            "tree trunk blocks the direct sight line");
        var boulder = terrainNodes.First(n => traversal.Tool(n) == 21);
        explorer.Pos = boulder.Pos + V.UnitY * 1.55f;
        traversal.Action(explorer, "jump", 0);
        Check(explorer.Mantle > 0, "jump next to a boulder starts a mantle");
        for (int i = 0; i < 9; i++)
            traversal.Tick(.05f);
        Check(D(explorer.Pos, boulder.Pos) < .04f && explorer.Y > .85f, "mantle leaves the player standing on the rock");
        explorer.Pos = World.ShoreGap + V.UnitY * 1.7f;
        explorer.Y = 0;
        explorer.Cmd = new Input { Z = 1 };
        for (int i = 0; i < 22; i++)
            traversal.Tick(.05f);
        Check(explorer.Pos.Y > World.ShoreGap.Y + .7f, "standing player cannot pass below the low lintel");
        explorer.Cmd.Crouch = true;
        for (int i = 0; i < 32; i++)
            traversal.Tick(.05f);
        Check(explorer.Pos.Y < World.ShoreGap.Y - .74f, "crouching player clears the low passage");
        explorer.Pos = Beach + new V(0, -17);
        explorer.Cmd = new Input { Work = true };
        traversal.Props.Clear();
        var crate = new CarryProp { Pos = explorer.Pos - V.UnitY * 1.35f };
        traversal.Props.Add(crate);
        for (int i = 0; i < 6; i++)
        {
            explorer.LastInput = traversal.Time;
            traversal.Tick(.05f);
        }
        Check(crate.Holder == explorer.Name && explorer.Hauling && crate.Y > .3f, "holding interaction lifts a world prop");
        explorer.Cmd.Work = false;
        for (int i = 0; i < 20; i++)
            traversal.Tick(.05f);
        Check(crate.Holder == "" && crate.Y == 0 && !explorer.Hauling, "releasing interaction drops the object back onto the ground");

        var sparring = World.Create(714, 0);
        V stage = Beach + new V(0, -17);
        var fighter = new Player { Pos = stage, Block = true };
        Check(fighter.GuardAgainst(stage - V.UnitY) && !fighter.GuardAgainst(stage + V.UnitY), "guard covers the front only");
        fighter.Block = false;
        sparring.Party.Add(fighter);
        sparring.Spawn(4, stage - V.UnitY * 2);
        var target = sparring.Mobs.Last();
        sparring.Action(fighter, "hit", 0);
        Check(target.Hp == target.MaxHp && fighter.StrikeWind > 0, "damage waits for the windup");
        target.Pos += V.UnitY * -5;
        sparring.AdvanceStrike(fighter, .2f);
        Check(target.Hp == target.MaxHp, "stepping out of reach avoids the strike");
        fighter.Bag[0] = 15;
        Check(fighter.Store(0, 4) == 1 && fighter.Bag[0] == 16, "resource stacks respect backpack capacity");
        sparring.Drops.Add(new Drop { Pos = stage });
        sparring.Drops[0].Bag[0] = 3;
        sparring.Action(fighter, "interact", 0);
        Check(sparring.Drops[0].Bag[0] == 3 && fighter.Bag[0] == 16, "full backpacks leave loot on the ground");

        var bodies = World.Create(714, 0);
        V bodyPos = Beach + new V(0, -17);
        var walker = new Player { Pos = bodyPos + new V(0, 1.3f), Cmd = new Input { Z = 1 } };
        bodies.Party.Add(walker);
        bodies.Spawn(8, bodyPos);
        bodies.Tick(.05f);
        Check(walker.Pos == bodyPos + new V(0, 1.3f), "player movement stops at creature");
        var trollBody = bodies.Mobs.First(m => m.Kind == 8);
        Check(bodies.BodyBlocked(bodyPos + new V(-3, 0), bodyPos + new V(3, 0), walker), "fast movement cannot pass through a creature");
        Check(!bodies.BodyBlocked(bodyPos, bodyPos + V.UnitX, walker), "overlapping bodies can separate");
        walker.Y = 5;
        Check(!bodies.BodyBlocked(bodyPos + new V(-3, 0), bodyPos + new V(3, 0), walker), "airborne player can clear a creature");
        walker.Y = 0;
        bodies.Spawn(7, bodyPos + new V(3, 0));
        var boarBody = bodies.Mobs.Last();
        Check(bodies.BodyBlocked(boarBody.Pos, bodyPos, mob: boarBody), "creatures collide with one another");
        trollBody.Hp = 0;
        Check(!bodies.BodyBlocked(boarBody.Pos, bodyPos, mob: boarBody), "defeated creatures stop blocking movement");

        for (int rank = 0; rank < 4; rank++)
            for (int i = 0; i < Craft.Length; i++)
            {
                var rec = Craft[i];
                var arrangement = Layout(i, rank);
                Check(arrangement.Length == 9 && Match(arrangement, rank) == i && Used(arrangement, 0) == Math.Max(rec.Wood > 0 ? 1 : 0, rec.Wood - rank) && Used(arrangement, 1) == rec.Stone && Used(arrangement, 3) == rec.Herb && Used(arrangement, 4) == rec.Meat, $"recipe {i} rank {rank}");
            }
        Check(Match("..s..w..w", 0) == 0 && Match(".ss.w..w.", 0) == 1, "translated and mirrored recipes");
        Check(Match("s.w.w....", 0) == -1 && Match(".........", 0) == -1 && Match(null, 0) == -1 && Match("....m...!", 0) == -1, "reject invalid layouts");
        foreach (int seed in new[] { 714, 1, 77, 453, 20000000 })
        {
            World nature = World.Create(seed, 2);
            Check(Trail.Select(nature.Zone).SequenceEqual(Enumerable.Range(0, 9)), "nearby biome coverage seed " + seed);
            var copy = Read<World>(Pack(nature));
            var markers = nature.Sites.Select(s => s.Pos).Concat(nature.Atlas().Select(t => t.Pos)).Concat(nature.Remains().Select(t => t.Pos)).ToArray();
            float spacing = markers.SelectMany((a, i) => markers.Skip(i + 1).Select(b => D(a, b))).Min();
            Console.WriteLine($"seed {seed}: min {spacing:0.0} m, towns {nature.Atlas().Count + 19}, ruins {nature.Remains().Count(r => !r.Bridge)}, bridges {nature.Remains().Count(r => r.Bridge)}, caves {nature.Hollows.Count}");
            Check(spacing >= 500 && nature.Remains().Any(t => !t.Bridge), "settlements and remains separated");
            var crossing = nature.Remains().First(t => t.Bridge);
            Check(nature.Land(crossing.Pos, false) < -1 && nature.Land(crossing.Pos) > 25 && Enumerable.Range(-33, 66).All(i => Abs(nature.Land(crossing.Pos + new V(i, 0)) - nature.Land(crossing.Pos + new V(i + 1, 0))) < .5f), "river under continuous bridge");
            Check(copy.Remains().SequenceEqual(nature.Remains()) && copy.Hollows.SequenceEqual(nature.Hollows), "same ruins and galleries for LAN");
            Check(nature.Hollows.All(h =>
            {
                Vault v = new()
                {
                    Id = h.Id,
                    Noise = seed,
                    Pos = h.Pos,
                    Style = (int)((uint)(h.Id + seed) % 3)
                };
                return Enumerable.Range(-22, 62).All(i => !v.Wall(v.Spine(i))) && v.Contains(v.Altar)
                    && (h.Id == 2 || Enumerable.Range(0, 2).All(i => v.Contains(v.Chest(i)) && !v.Wall(v.Chest(i))));
            }), "walkable tunnels from mouth to altar");


            Check(Trail.Select(copy.Zone).SequenceEqual(Trail.Select(nature.Zone)) && copy.Nodes(Trail[5], 4).SequenceEqual(nature.Nodes(Trail[5], 4)), "map and resource consistency seed " + seed);
        }
        var climate = World.Create(714, 2);
        climate.Mobs.Clear();
        var explorers = new[] { 1, 3, 4, 5 }.Select(i => climate.Enter("Scout" + i, 1, 1)).ToArray();
        for (int i = 0; i < 4; i++)
        {
            explorers[i].Pos = Trail[new[] { 1, 3, 4, 5 }[i]];
        }
        for (int step = 0; step < 40; step++)
            climate.Tick(.05f);
        Check(explorers[1].Cold > explorers[0].Cold && explorers[2].Water < explorers[0].Water && explorers[3].Wet > explorers[0].Wet, "cold, heat and wetness");
        var cook = explorers[0];
        cook.Bag[4] = 1;
        climate.Action(cook, "make", -1, "....m....");
        Check(cook.Bag[4] == 1 && cook.Bag[5] == 0, "no cooking without fire");
        climate.Huts.Add(new()
        {
            Type = 0,
            Timer = 40,
            Pos = cook.Pos
        });
        climate.Action(cook, "make", -1, "....m....");
        Check(cook.Bag[4] == 0 && cook.Bag[5] == 1, "cooking at campfire");
        {
            var sim = World.Create(714, 2);
            var user = sim.Enter("Остров", 1, 1);
            sim.Mobs.Clear();
            sim.NextSpawn = sim.NextEvent = 500;
            sim.Sites.RemoveRange(10, 9);
            sim.Camps();
            sim.Camps();
            var grove = sim.Sites[10];
            var raiders = sim.Sites[11];
            var trackers = sim.Sites[12];
            Check(sim.Sites.Count == 19 && sim.Open(sim.Sites[0]) && sim.Enemy(raiders) && !sim.Enemy(grove) && !sim.Open(grove), "camp migration and dispositions");
            user.Pos = grove.Pos;
            user.Bag[3] = 2;
            sim.Action(user, "trade", 3);
            sim.Action(user, "pact", 0);
            Check(user.Quest < 0 && !sim.Open(grove) && user.Bag[3] == 2, "neutral refuses trade without gift");
            user.Bag[3] = 6;
            sim.Action(user, "pact", 0);
            sim.Action(user, "pact", 0);
            sim.Action(user, "trade", 3);
            Check(sim.Open(grove) && user.Quest == 10 && user.Bag[3] == 3, "gift unlocks quests once");
            var log = sim.Nodes(grove.Pos, 7).First(n => sim.Tool(n) == 10 && D(grove.Pos, n.Pos) < 30);
            user.Pos = log.Pos + new V(0, 1.4f);
            user.Cmd = new()
            {
                Work = true
            };
            user.Bag[10] = 1;
            for (int j = 0; j < 68; j++)
            {
                user.LastInput = sim.Time;
                sim.Tick(.05f);
            }
            Check(sim.Cut.ContainsKey(log.Id) && sim.Enemy(grove) && !grove.Pact, "logging triggers wardens");
            user.Cmd = new();
            user.Pos = trackers.Pos;
            sim.Spawn(4, user.Pos + user.Face * 1.6f);
            TestStrike(sim, user);
            Check(sim.Enemy(trackers) && sim.Mobs.Count == 0 && sim.Seals == 0, "protected hunt and no boss reward");
            user.Pos = raiders.Pos;
            sim.Action(user, "pact", 0);
            sim.Action(user, "trade", 5);
            for (int j = 0; j < 52; j++)
                sim.Tick(.05f);
            Check(user.Hp < 99 && !sim.Open(raiders), "hostile guards attack");
            var state = Read<World>(Pack(sim));
            Check(state.Sites[10].Alarm > 0 && state.Sites[12].Alarm > 0, "camp state roundtrip");
            user.Pos = Beach;
            grove.Alarm = .01f;
            sim.Tick(.05f);
            Check(!sim.Enemy(grove) && !sim.Open(grove), "alarm expires to neutral");
            var pursuit = World.Create(119, 2);
            var sentries = pursuit.Sites[11];
            var scout = pursuit.Enter("Беглец", 0, 0);
            scout.Pos = sentries.Pos + new V(0, 39);
            pursuit.Tick(.05f);
            scout.Pos = sentries.Pos + new V(0, 94);
            float gap = D(sentries.People[0].Pos, scout.Pos);
            pursuit.Tick(.05f);
            Check(sentries.Pursue > 20 && D(sentries.People[0].Pos, scout.Pos) < gap - .47f, "continued pursuit beyond border at faster than sprint");
            scout.Pos = sentries.Pos + new V(0, 177);
            pursuit.Tick(.05f);
            Check(!sentries.People.Any(g => g.Wind > 0), "patrol leash");
            Check(user.Down > 0 && raiders.People.Count(n => n.Trained) == 5, "lone starter overwhelmed by five guards");
            World.Restore(user);
            user.Down = 0;
            user.Hobbled = 0;
            user.Pos = sim.Sites[0].People[0].Pos + new V(0, 1.5f);
            user.Wait = 0;
            TestStrike(sim, user);
            Check(!sim.Open(sim.Sites[0]), "attacking a merchant closes trade");
            sim.Mode = 0;
            user.Pos = raiders.Pos;
            user.Hp = 100;
            for (int j = 0; j < 50; j++)
                sim.Tick(.05f);
            Check(user.Hp == 100, "peaceful mode guards");
            var fauna = World.Create(714, 2);
            fauna.Mobs.Clear();
            var observer = fauna.Enter("Тест", 0, 0);
            fauna.Spawn(6, Beach + new V(0, -15));
            fauna.Spawn(4, Beach + new V(1, -15));
            fauna.Tick(.05f);
            Check(fauna.Mobs.All(o => o.Running) && fauna.Mobs[0].Pos.X > 0 && fauna.Mobs[1].Pos.X > 1, "fox pursues rabbit");
            var flora = Trail.SelectMany(q => fauna.Nodes(q, 17)).ToList();
            Check(flora.Where(n => fauna.Tool(n) == 10).Select(fauna.Species).Distinct().Count() == 5 && flora.Where(n => n.Type == 2).Select(fauna.ShrubKind).Distinct().Count() == 3, "all new plant forms");
            using var owner = new Lobby { W = fauna, Me = observer };
            Check(owner.Admin(6) && fauna.Night && fauna.Time < 1 && owner.Admin(5) && !fauna.Night, "host clock preserves timers");
            observer.Hp = 3;
            Check(owner.Admin(7) && observer.Hp == 100 && owner.Admin(10, 10) && owner.Admin(11, 7) && !owner.Admin(11, 2) && !owner.Admin(10, -1), "admin tools and bounds");
        }

        {
            var island = World.Create(714, 2);
            island.Mobs.Clear();
            island.NextSpawn = 999;
            var pilot = island.Enter("Тест F2", 0, 0);
            using var control = new Lobby { Me = pilot, W = island };
            Check(island.Sites.All(t => t.People.Count == 8 && t.Lots.Length >= 8), "expanded camps");
            Check(island.Sites.Select(t => t.Lots.Length).Distinct().Count() >= 3, "district layouts");
            var house = island.Sites[0].Lots[0];
            Check(island.Solid(house.Center + new V(house.X, 0)) && !island.Solid(house.Center + new V(0, house.Door * house.Z)), "house wall and open door");
            pilot.Pos = house.Center;
            pilot.Bleed = 10;
            pilot.Hp = 2;
            Check(control.Admin(13) && pilot.God, "god toggle");
            island.Spawn(1, pilot.Pos + new V(1, 0));
            island.Mobs[0].Wind = .01f;
            island.Tick(.05f);
            Check(pilot.Hp == pilot.MaxHp && pilot.Bleed == 0 && pilot.Food == 100, "god protects against attacks and hunger");
            pilot.Pos = Beach + new V(0, 80);
            for (int j = 0; j < 135; j++)
                island.Tick(.05f);
            Check(pilot.Hunt == 0 && pilot.Bite == 0 && pilot.Hp == pilot.MaxHp, "god protects from sharks");
            Check(control.Admin(13) && !pilot.God, "disable god");
            island.Tick(.05f);
            Check(pilot.Hunt > 0, "normal shark restored");
            Check(control.Admin(14) && pilot.Flying && pilot.Hunt == 0, "escape via noclip");
            pilot.Pos = house.Center;
            pilot.Y = 2;
            pilot.Cmd = new Input { Ascend = true, X = 1 };
            for (int j = 0; j < 14; j++)
                island.Tick(.05f);
            Check(pilot.Y > 8 && pilot.Pos.X > house.Center.X + house.X, "fly through wall and climb");
            pilot.Cmd = new Input { Crouch = true };
            island.Tick(.05f);
            Check(pilot.Y < 9.5f, "descend");
            pilot.Cmd = new();
            pilot.Pos = house.Center + new V(house.X, 0);
            Check(control.Admin(14) && !pilot.Flying && pilot.Y == 0 && !island.Solid(pilot.Pos), "safe landing outside wall");
            pilot.Pos = Beach + new V(0, 65);
            control.Admin(14);
            control.Admin(14);
            Check(island.Land(pilot.Pos) > 0, "return from water");
            control.Admin(14);
            control.Admin(13);
            string archive = Path.Combine(Path.GetTempPath(), Guid.NewGuid() + ".json");
            control.FileName = archive;
            control.Save();
            using var reopened = new Lobby();
            reopened.Start(archive, 714, 2, new("Тест F2", 0, 0), false);
            Check(!reopened.Me.God && !reopened.Me.Flying && reopened.Me.Y == 0, "privileges expire on load");
            File.Delete(archive);
        }

        {
            var realm = World.Create(714, 2);
            var runner = realm.Enter("Кузнец", 2, 3);
            realm.NextEvent = realm.NextSpawn = 999;
            realm.Mobs.Clear();
            var places = realm.Atlas();
            Console.WriteLine("Island 714 settlements " + (places.Count + 19));
            Check(places.Count > 60 && places.Select(t => t.Id).Distinct().Count() == places.Count, "archipelago density and stable IDs");
            Check(places.SequenceEqual(World.Create(714, 2).Atlas()), "repeatable terrain");
            var remote = places.First(t => t.Clan == 0);
            runner.Pos = remote.Pos;
            realm.Stream(true);
            var post = realm.Sites.Single(s => s.Key == remote.Id);
            realm.Action(runner, "trade", 3);
            post.Rep = 58;
            Check(realm.Contract(runner) == post, "contract from procedural town");
            runner.Pos = Beach;
            realm.Stream(true);
            Check(realm.Contract(runner) == post, "contract remains across regions");
            runner.Quest = -1;
            realm.Stream(true);
            Check(!realm.Sites.Contains(post) && realm.Hinterland.Contains(post), "remote town sleeps");
            runner.Pos = remote.Pos;
            realm.Stream(true);
            Check(realm.Sites.Single(s => s.Key == remote.Id).Rep == 58, "dormant town persists");
            runner.Pos = Beach;
            realm.Stream(true);
            realm.Tick(.04f);
            Check(runner.GoalsNow.Count == 2, "parallel jobs at spawn");
            runner.Advance(0);
            runner.NextGoal = 0;
            realm.Tick(.05f);
            Check(runner.GoalsNow.Count == 3 && runner.GoalsNow.First(g => g.Kind == 0).Done == 1, "new job preserves earlier progress");
            runner.Advance(0);
            runner.Advance(0);
            Check(runner.Completed == 1 && runner.Shards == 1, "objective reward");
            runner.FindGear(4, 0);
            var blade = runner.Gear[^1];
            Check(blade.Roll.Count(v => v > 0) == 5 && runner.Bonus(0) > 0, "five affixes on legendary");
            runner.Shards = 2;
            int beforeBonus = runner.Bonus(0);
            realm.Action(runner, "temper", blade.Id);
            realm.Action(runner, "temper", blade.Id);
            Check(runner.Shards == 0 && runner.Bonus(0) == beforeBonus + 1, "temper validated by host");
            realm.Action(runner, "salvage", blade.Id);
            Check(runner.Gear.Contains(blade), "worn gear protected");
            runner.FindGear(1, 0);
            realm.Action(runner, "equip", runner.Serial);
            realm.Action(runner, "salvage", blade.Id);
            realm.Action(runner, "salvage", blade.Id);
            Check(!runner.Gear.Contains(blade) && runner.Shards == 5, "salvage once");
            for (int j = 0; j < 28; j++)
                runner.FindGear();
            Check(runner.Gear.Count == Player.GearLimit && runner.Equipped.All(id => runner.Gear.Any(g => g.Id == id)), "gear limit preserves equipped items");
            var cave = realm.Vaults.First(v => v.Id == 1);
            Check(Enumerable.Range(-23, 50).All(y => !realm.Solid(cave.Spine(y))) && Enumerable.Range(1, 23).Any(i => realm.Solid(cave.Spine(-12) + new V(i, 0))), "cavern entrance and collision");
            runner.Pos = cave.Chest(0);
            int stoneBefore = runner.Bag[1];
            realm.Action(runner, "interact", 0);
            realm.Action(runner, "interact", 0);
            Check(runner.Bag[1] == stoneBefore + 6 + cave.Style * 2 && cave.ChestOpened(0) && !cave.ChestOpened(1),
                "dungeon chest grants resources once");
            runner.Pos = cave.Chest(1);
            runner.Bag[1] = Player.StackLimit(1);
            realm.Action(runner, "interact", 0);
            Check(!cave.ChestOpened(1), "full backpacks do not consume dungeon loot");
            runner.Bag[1] = 0;
            runner.Bag[3] = 0;
            realm.Action(runner, "interact", 0);
            runner.Pos = Beach + new V(0, -17);
            runner.Pos += new V(650, 0);
            realm.Stream(true);
            Check(realm.Deep.Any(v => v.Id == cave.Id) && !realm.Vaults.Any(v => v.Id == cave.Id), "looted chest survives cavern unloading");
            runner.Pos = cave.Altar;
            realm.Stream(true);
            Check(realm.Vaults.Contains(cave) && Read<Vault>(Pack(cave)).OpenedChests == 3, "dungeon chests retain both flags on reload");
            runner.God = true;
            realm.Tick(.05f);
            realm.Action(runner, "interact", 0);
            Check(cave.Ready == 0 && realm.Mobs.Single().Kind == 8, "troll locks vault");
            var troll = realm.Mobs.Single();
            troll.Pos = runner.Pos + runner.Face * 2;
            troll.Hp = 1;
            TestStrike(realm, runner);
            Check(cave.Beaten && realm.Seals == 0, "troll defeated outside main quest");
            int gems = runner.Bag[16];
            realm.Action(runner, "interact", 0);
            realm.Action(runner, "interact", 0);
            Check(runner.Gear.Count(g => g.Unique > 0 && g.Grade == 4) == 1, "one dungeon exclusive despite full ordinary inventory");
            var owner = new Player();
            owner.FindGear(4, 0, 2);
            owner.FindGear(4, 1, 4);
            owner.St = 6;
            float armour = owner.Mitigation;
            owner.Hp = 1;
            owner.Damage(10);
            Check(owner.St == 14 && owner.Mitigation < armour && Read<Player>(Pack(owner)).Wears(4), "named sword and armour effects and persistence");
            Check(runner.Bag[16] == gems + 1 && realm.Mobs.Count(t => t.Kind == 9) == 1, "one vault reward and dragon");
            realm.Mobs.Clear();
            runner.Pos = Beach + new V(0, -17);
            runner.God = false;
            runner.Hp = 100;
            runner.Bag[13] = 0;
            realm.Spawn(9, runner.Pos + new V(0, -10));
            var wyrm = realm.Mobs[0];
            wyrm.Yaw = 0;
            wyrm.Wind = .01f;
            realm.Tick(.05f);
            Check(runner.Hp == 100, "safe behind dragon");
            wyrm.Yaw = PI;
            wyrm.Wind = .01f;
            realm.Tick(.05f);
            Check(runner.Hp < 100, "dragon cone damage");
            realm.Mobs.Clear();
            runner.God = true;
            realm.Action(runner, "challenge", 0);
            Check(realm.Round == 1, "challenge starts on demand");
            for (int j = 1; j <= 3; j++)
            {
                realm.RoundAt = realm.Time;
                realm.Tick(.05f);
                Check(realm.Remaining > 0 && realm.Mobs.Any(t => t.Trial && t.Kind == (j == 1 ? 1 : j == 2 ? 8 : 9)), "challenge wave " + j);
                realm.Mobs.Clear();
                realm.Tick(.05f);
            }
            Check(realm.Round == 0 && realm.RestUntil > realm.Time, "challenge reward and cooldown");
            var raider = realm.Sites[11].People[0];
            Check(raider.Elite && raider.Hp > 100, "elite chieftain");
            Check(Enumerable.Range(1, 11).All(id => Enumerable.Range(0, 100).Any(i => Abs(Soundscape.Tone(id, i * .004f, .17f)) > .001f)), "11 audible synthetic cues");
            string trip = Path.Combine(Path.GetTempPath(), Guid.NewGuid() + ".json");
            using var skipper = new Lobby();
            skipper.Start(trip, 714, 2, new("Море", 0, 0), false);
            skipper.Me.FindGear(3, 2);
            skipper.Me.Pos = remote.Pos;
            skipper.W.Stream(true);
            skipper.W.Sites.Single(s => s.Key == remote.Id).Rep = 67;
            skipper.Me.Pos = Beach;
            skipper.W.Stream(true);
            Check(skipper.Voyage(1) && skipper.W.Island == 1 && skipper.Me.Gear.Count == 1 && !skipper.W.Atlas().SequenceEqual(places), "sail to different island with gear");
            using var restored = new Lobby();
            restored.Start(trip, 714, 2, new("Море", 0, 0), false);
            Check(restored.W.Island == 1 && restored.Voyage(-1) && restored.W.Island == 0, "archipelago save and return");
            restored.Me.Pos = remote.Pos;
            restored.W.Stream(true);
            Check(restored.W.Sites.Single(s => s.Key == remote.Id).Rep == 67, "sleeping camp after voyage and reload");
            File.Delete(trip);
        }

        var harvest = World.Create(714, 0);
        var worker = harvest.Enter("А", 0, 0);
        var mate = harvest.Enter("Б", 0, 0);
        Array.Clear(worker.Bag);
        Array.Clear(mate.Bag);
        var targets = harvest.Nodes(Beach, 14).Where(n => D(n.Pos, Beach) > 10 && harvest.Land(n.Pos) > 2).ToList();
        var tree = targets.First(n => harvest.Tool(n) == 10);
        var ore = targets.First(n => harvest.Tool(n) == 21);
        void Aim(Player actor, Node target)
        {
            actor.Pos = target.Pos + new V(0, 1.4f);
            actor.Cmd = new()
            {
                Work = true
            };
            actor.Yaw = 0;
        }
        void Steps(int count)
        {
            for (int i = 0; i < count; i++)
            {
                worker.LastInput = mate.LastInput = harvest.Time;
                harvest.Tick(.05f);
            }
        }
        Aim(worker, tree);
        harvest.Action(worker, "interact", 0);
        Steps(90);
        Check(!harvest.Cut.ContainsKey(tree.Id) && worker.Bag[0] == 0 && worker.Job == 0, "no barehand tree harvest");
        worker.Bag[0] = 3;
        worker.Bag[1] = 4;
        harvest.Action(worker, "make", 1);
        harvest.Action(worker, "make", 1, "sw.w.s...");
        Check(worker.Bag[10] == 0 && worker.Bag[0] == 3 && worker.Bag[1] == 4, "no recipe shortcut");
        harvest.Action(worker, "make", -1, Layout(1, 0));
        harvest.Action(worker, "make", -1, Layout(Craft.Length - 1, 0));
        Check(worker.Bag[10] == 1 && worker.Bag[21] == 1, "tools from small resources");
        Steps(25);
        Check(worker.Effort > .3f && worker.Bag[0] == 0 && worker.Weapon == 10, "hold to chop");
        worker.Cmd.Work = false;
        Steps(1);
        Check(harvest.Progress.Count == 0 && worker.Job == 0, "release cancels");
        worker.Cmd.Work = true;
        Steps(15);
        worker.Pos = Beach;
        Steps(1);
        Check(harvest.Progress.Count == 0, "distance cancels");
        Aim(worker, tree);
        Aim(mate, tree);
        mate.Bag[10] = 1;
        Steps(35);
        Check(harvest.Cut.ContainsKey(tree.Id) && worker.Bag[0] + mate.Bag[0] == 6 && harvest.FallingTrees.Count == 1, "shared felling, one reward");
        mate.Cmd.Work = false;
        Aim(worker, ore);
        worker.Bag[21] = 0;
        Steps(90);
        Check(worker.Bag[1] == 0 && !harvest.Cut.ContainsKey(ore.Id), "axe cannot mine");
        worker.Bag[21] = 1;
        foreach (var item in worker.Gear)
            item.Roll[6] = 0;
        worker.Gear.Single(g => g.Id == worker.Equipped[0]).Roll[6] = 20;
        Check(worker.Bonus(6) == 20, "controlled mining speed bonus");
        Steps(67);
        Check(worker.Effort > .9f && worker.Bag[1] == 0, "mining duration");
        Steps(6);
        Check(worker.Bag[1] == 5 && harvest.Cut.ContainsKey(ore.Id), "pickaxe yield");
        var coast = World.Create(71, 0);
        var swimmer = coast.Enter("Sea", 1, 1);
        swimmer.Cmd = new()
        {
            Yaw = PI,
            Z = 1
        };
        for (int i = 0; i < 110; i++)
            coast.Tick(.05f);
        Check(swimmer.Swim && swimmer.Drift.Length() > 2 && swimmer.Stroke > 0 && swimmer.Hunt == 0, "swim from beach");
        coast.Action(swimmer, "jump", 0);
        Check(swimmer.Vy == 0, "no jump while swimming");
        for (int i = 0; i < 300 && swimmer.Hunt == 0; i++)
            coast.Tick(.05f);
        Check(swimmer.Hunt > 0 && swimmer.Down == 0, "shark warning");
        swimmer.Cmd = new()
        {
            Yaw = 0,
            Z = 1
        };
        for (int i = 0; i < 32; i++)
            coast.Tick(.05f);
        Check(swimmer.Hunt == 0 && swimmer.Swim, "escape into shallows");
        var bank = swimmer.Shore;
        swimmer.Pos = Beach + new V(0, 60);
        swimmer.Cmd = new();
        for (int i = 0; i < 125; i++)
            coast.Tick(.05f);
        Check(swimmer.Bite > 0 && swimmer.Hp == 0 && swimmer.Down > 0, "fatal bite");
        for (int i = 0; i < 30; i++)
            coast.Tick(.05f);
        Check(swimmer.Hp > 0 && !swimmer.Swim && coast.Drops.Single().Pos == bank && coast.Land(bank) > 0, "dry recovery point");
        swimmer.Pos = Beach + new V(0, 60);
        swimmer.Bag[15] = 1;
        coast.Tick(.05f);
        Check(swimmer.Raft && !swimmer.Swim && swimmer.Hunt > 0, "raft cannot bypass shark");
        var legacy = coast.Enter("Old", 0, 0, new Player { Name = "Old", Bag = new int[21] });
        Check(legacy.Bag.Length == 22, "legacy inventory upgrade");
        var w = World.Create(128, 2);
        var p = w.Enter("Лада", 1, 2);
        w.Action(p, "interact", 0);
        Check(w.Cut.Count == 1, "gather");
        p.Bag[0] = 10;
        p.Bag[1] = 7;
        w.Action(p, "make", -1, Layout(0, 0));
        w.Action(p, "use", 9);
        w.Action(p, "build", 0);
        Check(p.Weapon == 9 && w.Huts.Count == 1 && p.Bag[0] == 5, "craft + build");
        w.Mobs[0].Pos = p.Pos + p.Face * 2;
        TestStrike(w, p, true);
        Check(p.Bag[4] == 2, "combat");
        p.Pos = w.Sites[0].Pos;
        w.Action(p, "trade", 3);
        w.Action(p, "trade", 4);
        Check(p.Rep == 10, "quest");
        for (int i = 0; i < 2200; i++)
            w.Tick(.05f);
        Check(w.News.Count > 1 && w.Sites.Any(s => s.Food != 14), "simulation");
        var story = World.Create(128, 2);
        var hero = story.Enter("Яр", 0, 0);
        var pal = story.Enter("Эль", 0, 0);
        hero.Hp = -2;
        story.Tick(.05f);
        story.Action(pal, "interact", 0);
        Check(hero.Down == 0 && hero.Hp == 40, "revival");
        hero.Hp = -2;
        hero.Bag[0] = 6;
        story.Tick(.05f);
        story.Action(hero, "respawn", 0);
        Check(story.Drops.Count == 1 && hero.Bag[0] == 3, "respawn");
        story.Action(hero, "interact", 0);
        Check(hero.Bag[0] == 6 && story.Drops.Count == 0, "recover backpack");
        foreach (var boss in story.Mobs.Where(m => m.Boss).ToArray())
        {
            hero.Pos = boss.Pos + new V(0, 2);
            hero.Wait = hero.Evade = hero.Flash = 0;
            boss.Hp = 1;
            TestStrike(story, hero);
        }
        Check(story.Seals == 3, "boss seals");
        hero.Pos = Beach;
        World alt = Read<World>(Pack(story));
        story.Action(hero, "end", 1);
        alt.Action(alt.Party[0], "end", 2);
        Check(story.Ending == 1 && alt.Ending == 2, "both endings");
        string path = Path.Combine(Path.GetTempPath(), Guid.NewGuid() + ".json");
        using var host = new Lobby();
        host.Start(path, 770, 2, new("Host", 0, 1), true);
        using var probe = new UdpClient();
        probe.Send("EDENA?"u8.ToArray(), 6, new IPEndPoint(IPAddress.Loopback, Port + 1));
        for (int i = 0; i < 50 && probe.Available == 0; i++)
        {
            host.Step(.016f);
            Thread.Sleep(3);
        }
        Check(probe.Available == 6, "UDP discovery response");
        using var a = new Lobby();
        using var b = new Lobby();
        using var c = new Lobby();
        a.Connect("127.0.0.1", new("Ира", 1, 1));
        b.Connect("127.0.0.1", new("Bob", 2, 3));
        c.Connect("127.0.0.1", new("C", 3, 2));
        void Pump(int n)
        {
            for (int i = 0; i < n; i++)
            {
                host.Step(.016f);
                a.Step(.016f);
                b.Step(.016f);
                c.Step(.016f);
                Thread.Sleep(4);
            }
        }
        Pump(75);
        Check(a.W.Party.Count == 4 && b.W.Party.Count == 4 && c.W.Party.Count == 4, "host + 3 TCP clients");
        Check(!a.Admin(13) && !b.Admin(14), "guests denied god and noclip");
        a.Control(new Input { Act = "admin", Arg = 14, Ascend = true });
        host.Admin(14);
        host.Admin(13);
        Pump(16);
        Check(b.W.Party.First(o => o.Name == "Host").Flying && !a.Me.Flying && !a.Me.God && !host.W.Party.First(o => o.Name == "Ира").Flying, "flight replicated only for host");
        host.Admin(14);
        host.Admin(13);
        Check(host.Owner && !a.Owner && !a.Admin(4), "only host owns admin console");
        a.Control(new Input { Act = "admin", Arg = 4 });
        Pump(14);
        Check(host.W.Weather == 0, "client cannot change weather");
        host.Admin(1);
        host.W.Sites[10].Pact = true;
        Pump(20);
        Check(c.W.Weather == 1 && b.W.Open(b.W.Sites[10]), "host weather and camp sync");
        host.Admin(0);
        using var fifth = new Lobby();
        fifth.Connect("127.0.0.1", new("Extra", 1, 0));
        Pump(20);
        Check(host.W.Party.Count == 4 && fifth.Remote!.Closed, "reject fifth player");
        int voices = 0;
        b.Play = v => voices++;
        a.VoiceOut(Enumerable.Repeat((byte)30, 1280).ToArray());
        b.Control(new()
        {
            Act = "pose",
            Arg = 3,
            Z = 1
        });
        a.Control(new()
        {
            Act = "interact"
        });
        Pump(32);
        Check(voices == 1 && a.W.Cut.Count == 1 && c.W.Party.Any(o => o.Pose == 3 && o.Pos.Y < Beach.Y), "voice relay + movement + harvest + emote");
        var ap = host.W.Party.Single(o => o.Name == "Ира");
        var bp = host.W.Party.Single(o => o.Name == "Bob");
        bp.Pos = Beach + new V(0, -80);
        a.VoiceOut(Enumerable.Repeat((byte)30, 1280).ToArray());
        Pump(20);
        Check(voices == 1, "proximity cutoff");
        ap.Bag[20] = bp.Bag[20] = 1;
        a.VoiceOut(Enumerable.Repeat((byte)30, 1280).ToArray(), true);
        Pump(20);
        Check(voices == 2 && ap.Battery < 120, "radio");
        ap.Pos = Beach + new V(0, 57);
        Pump(16);
        Check(a.Me.Swim && c.W.Party.Single(o => o.Name == "Ира").Hunt > 0, "replicate swimming and shark");
        var netTree = host.W.Nodes(Beach, 10).First(o => host.W.Tool(o) == 10 && host.W.Land(o.Pos) > 2);
        ap.Pos = netTree.Pos + new V(0, 1.4f);
        ap.Bag[10] = 1;
        a.Control(new Input { Work = true });
        Pump(16);
        Check(a.Me.Job == netTree.Id && b.W.Progress.ContainsKey(netTree.Id), "replicate work progress");
        a.Control(new Input());
        Pump(10);
        Check(c.W.Progress.Count == 0, "replicate interruption");
        ap.Bag[0] = 2;
        ap.Bag[1] = 2;
        ap.Bag[10] = 0;
        a.Control(new Input { Act = "make", Arg = 1 });
        Pump(12);
        Check(ap.Bag[10] == 0 && ap.Bag[0] == 2, "LAN rejects index-only crafting");
        a.Control(new Input { Act = "make", Grid = ".ss.w..w." });
        a.Control(new Input { Act = "make", Grid = ".ss.w..w." });
        Pump(18);
        Check(a.Me.Bag[0] == 0 && a.Me.Bag[1] == 0 && a.Me.Bag[10] == 1, "LAN single spend");
        ap.Bag[0] = 6;
        a.Dispose();
        Pump(12);
        Check(host.W.Party.Count == 3, "disconnect");
        using var again = new Lobby();
        again.Connect("127.0.0.1", new("Ира", 1, 1));
        for (int i = 0; i < 45; i++)
        {
            host.Step(.016f);
            again.Step(.016f);
            Thread.Sleep(4);
        }
        Check(again.W.Party.Count == 4 && again.Me.Bag[0] + again.Me.Bag[1] + again.Me.Bag[2] + again.Me.Bag[3] > 3, "reconnect");
        Check(!b.Voyage(1), "guest cannot move group");
        host.Me.FindGear(3, 1);
        Pump(16);
        Check(c.W.Party.First(u => u.Name == "Host").Gear.Count > 0, "LAN unique gear sync");
        host.Save();
        using var loaded = new Lobby();
        loaded.Start(path, 770, 2, new("Host", 0, 1), false);
        Check(loaded.Away.Count == 3 && loaded.W.Cut.Count == 1, "save/load");
        File.Delete(path);
    }
    static Color C(int rgb, int alpha = 255) => new((rgb >> 16) & 255, (rgb >> 8) & 255, rgb & 255, alpha);
    static Color Mix(Color a, Color b, float t)
    {
        t = Sat(t);
        return new((int)(a.R + (b.R - a.R) * t), (int)(a.G + (b.G - a.G) * t), (int)(a.B + (b.B - a.B) * t), 255);
    }
    static P Up = P.UnitY;
    static P Flat(V q, float h = 0) => new(q.X, h, q.Y);
    static readonly int[] Palette = [0xe86942, 0x24bba1, 0xf5bd50, 0x868cff, 0xe68cba, 0xe3e6dc];
    static readonly int[] Earth = [0xbc9b68, 0x65754c, 0x3c5844, 0xc0c9ca, 0x705349, 0x4d6358, 0x89965a, 0x4c3a50, 0x3a696d];
    static readonly V[] Trail = [Beach, Beach + new V(0, -62), Beach + new V(-40, -202), Beach + new V(20, -390), Beach + new V(226, -289), Beach + new V(-186, -127), Beach + new V(152, -108), Beach + new V(-95, -145), Beach + new V(0, 35)];
    static readonly string[] Zones = ["Пляж", "Лиственный лес", "Хвойная чаща", "Снежный хребет", "Горелый лес", "Болото", "Цветущий луг", "Грибной грот", "Океан"];
    static readonly string[] Tips = ["Ветки и мелкие камни", "Смешанные ресурсы", "Больше древесины", "Холод • нужен костёр", "Жара • возьмите воду", "Сырость • вязкая почва", "Много ягод и трав", "Звонарь слышит шаги", "Акулы на глубине от 4 м"];
    static int detail = 1;
    static float fov = 71;
    class Scene
    {
        World w = null!; Player me = null!;
        public Camera3D Cam;
        public P Eye;
        public List<(V pos, float height, string label, int color)> Labels = [];
        float light, range, time;
        Color fog;
        V forward;
        public P Ground(V q) => Flat(q, w.Land(q));
        bool Visible(V q, float extra = 0)
        {
            V delta = q - me.Pos;
            return delta.LengthSquared() < range * range && V.Dot(delta, forward) > -.1f * delta.Length() - extra;
        }
        Color Shade(int rgb, V pos, float mult = 1)
        {
            float d = D(pos, me.Pos);
            float bright = light * (.34f + .66f * Sat((D(pos, w.Arena(2)) - 8) / 8));
            if (me.Lamp)
                bright = Max(bright, Sat(1 - d / 17));
            foreach (var h in w.Huts)
                if (h.Type == 0 && h.Timer > 0 && D(h.Pos, pos) < 8)
                    bright = Max(bright, 1 - D(h.Pos, pos) / 9);
            return Mix(Mix(C(0x0b162b), C(rgb), bright * mult), fog, (d / range - .38f) * 1.62f);
        }
        // Уровень детализации выбирается по расстоянию до камеры.
        int Seg(P a)
        {
            float d = P.DistanceSquared(Eye, a);
            return d < 16 ? 14 + 6 * detail : d < 110 ? 11 + 3 * detail : d < 620 ? 8 + detail : 6;
        }
        void Rod(P a, P b, float r, float top, Color color, int sides = 6) =>
            DrawCylinderEx(a, b, r, top, sides <= 4 ? sides : Math.Max(sides, Seg(a)), color);
        void Box(P a, float x, float y, float z, Color col) => DrawCube(a, x, y, z, col);
        void Rock(P a, float size, Color color)
        {
            int n = size < .06f && P.DistanceSquared(a, Eye) > 12 ? 6 : Seg(a);
            DrawSphereEx(a, size, n / 2, n, color);
        }
        void Oval(P a, P f, float x, float y, float z, Color color)
        {
            int n = Seg(a);
            Rlgl.PushMatrix();
            Rlgl.Translatef(a.X, a.Y, a.Z);
            Rlgl.Rotatef(Atan2(-f.X, -f.Z) * 180 / PI, 0, 1, 0);
            Rlgl.Scalef(x, y, z);
            DrawSphereEx(P.Zero, 1, n / 2, n, color);
            Rlgl.PopMatrix();
        }
        // Меши из art/LostEdenParts.blend. Они встроены для однофайлового запуска игры.
        readonly record struct CharacterMesh(P[] Points, ushort[] Indices)
        {
            public static CharacterMesh Read(string encoded)
            {
                byte[] data = Convert.FromBase64String(encoded);
                int count = data[0] | data[1] << 8;
                P[] points = new P[count];
                int offset = 2;
                for (int i = 0; i < count; i++, offset += 3)
                    points[i] = new P(unchecked((sbyte)data[offset]), unchecked((sbyte)data[offset + 1]), unchecked((sbyte)data[offset + 2])) / 110f;
                ushort[] indices = new ushort[(data.Length - offset) / 2];
                for (int i = 0; i < indices.Length; i++, offset += 2)
                    indices[i] = (ushort)(data[offset] | data[offset + 1] << 8);
                return new(points, indices);
            }
        }
        static readonly CharacterMesh HelmetMesh = CharacterMesh.Read("""
            mADpkh/n4nCj4h7pmEDpqlvSmB/Rn0DRrlbDtE/N4mq34ljoxGvOw2S9xFWrxB+8qh+o4j2ywz+/rj7lHmzibhycHh3kPGTjVlLJ
            HmbGPV3GUk+3TEnEaBysVhziaDnEYTqwUjmhHjuxHlWePB2lPTuyPFDpkuGj4uLn4pDSmOG8quHpmMDRn8C/rsLDtLGo4sO34qir
            xOGyw8G9xKvoxJXpqqXN4pbOw5zRrqribuTlHpScHuPiaMfjVq7EaOTEYcbGUrG3TLfJHpqxHqvkPJzGPaOyPLCePOOsVuShHsWl
            PcWwUscXkh9d4h4Z4nAumB9Eqh8XmEAvn0BBrj49tE9Y4j1J4lhVxB9Owz9DxFUYxGsXqlsz4moyw2QvrlYebhwbHmxkHh0eaDkd
            VlI8aBw8YTo6Uk9JTEk3HmZPHlUcPGQ6PV1OPFBiPB1UVhxfHjtbPTtQUjkXkuEZ4pBd4uIXmMAXqqUumOEvn8Avrqo9tLEz4pZJ
            4qgYxJUyw5xDxKtVxOFEquFY4sNOw8FBrsIebuRkHuMbHpQ8aORUVuQeaMc8YcZQUsdJTLdfHsVPHqtiPONbPcVOPLAcPJwdVq43
            Hpo6PaM6UrEDAAUAAAAEAAYAAwAGAA8ABQAGAAgAEgAJAAsAAQAJAA0ADAAMAAQACwAMAAgABwAOABAAAgAPABEADgARAAoAEAAR
            AAgADQAWABgAEwAXABkAFgAZACIAGAAZABsAJQAcAB4AFAAdAB8AHAAfABcAHgAfABsAGgAhACMAFQAhACUAJAAjACAAHQAkABsA
            IAApACsAJgAqACwAKQAsADUAKwAsAC4AOAAvADEAJwAwADIALwAyACoAMQAyAC4ALQA0ADYAKAA1ADcANAA2ADMAMAA3AC4AMwA8
            AD4AOQA9AD8APAA/AEgAPgA/AEEASwBCAEQAOgBDAEUAQgBFAD0ARABFAEEAQABHAEkAOwBHAEsASgBJAEYAQwBKAEEARgBPAFEA
            TABQAFIATwBSAFsAUQBSAFQAXgBVAFcATQBWAFgAVQBYAFAAVwBYAFQAUwBaAFwATgBbAF0AWgBcAFkAVgBdAFQAWQBiAGQAXwBj
            AGUAYgBlAG4AZABlAGcAcQBoAGoAYABpAGsAaABrAGMAagBrAGcAZgBtAG8AYQBtAHEAcABvAGwAaQBwAGcAbAB1AHcAcgB2AHgA
            dQB4AIEAdwB4AHoAhAB7AH0AcwB7AH8AfgB+AHYAfQB+AHoAeQCAAIIAdACBAIMAgACDAHwAggCDAHoAfwCIAIoAhQCJAIsAiACL
            AJQAigCLAI0AlwCOAJAAhgCOAJIAkQCQAIwAiQCRAI0AjACTAJUAhwCUAJYAkwCWAI8AlQCWAI0AkgAAACkAJgAFACoAKQAPADEA
            KgAOACcAMQATAAkAAQAYAAoACQAiABAACgAhAAIAEAA5ABwAFAA+AB0AHABIACMAHQBHABUAIwA6ADYAQgBCADAAQwBDAC8ASQBJ
            ACcAOwAmAHUAcgArAHYAdQA1AH0AdgA0AHMAfQCFADwAOQCKAD0APACUAEQAPQCTADoARAB0AI4AhgCCAI8AjgB8AJUAjwB7AIcA
            lQByAE8ATAB3AFAATwCBAFcAUACAAE0AVwBfAIgAhQBkAIkAiABuAJAAiQBtAIYAkABgAFwAaABoAFYAaQBpAFUAbwBvAE0AYQBM
            AAMAAABRAAQAAwBbAAsABABaAAEACwAUAGIAXwAeAGMAYgAXAGoAYwAWAGAAagByAAAAJgAVACcAAgBgAAEATgA5AF8AhQA6AHMA
            KACGAE0AdAADAAYABQAEAAcABgAGABIADwAGAAcACAAJAAwACwAJAAoADQAMAAcABAAMAA0ACAAOABEAEAAPABIAEQARAA0ACgAR
            ABIACAAWABkAGAAXABoAGQAZACUAIgAZABoAGwAcAB8AHgAdACAAHwAfABoAFwAfACAAGwAhACQAIwAhACIAJQAjACQAIAAkACUA
            GwApACwAKwAqAC0ALAAsADgANQAsAC0ALgAvADIAMQAwADMAMgAyAC0AKgAyADMALgA0ADcANgA1ADgANwA2ADcAMwA3ADgALgA8
            AD8APgA9AEAAPwA/AEsASAA/AEAAQQBCAEUARABDAEYARQBFAEAAPQBFAEYAQQBHAEoASQBHAEgASwBJAEoARgBKAEsAQQBPAFIA
            UQBQAFMAUgBSAF4AWwBSAFMAVABVAFgAVwBWAFkAWABYAFMAUABYAFkAVABaAF0AXABbAF4AXQBcAF0AWQBdAF4AVABiAGUAZABj
            AGYAZQBlAHEAbgBlAGYAZwBoAGsAagBpAGwAawBrAGYAYwBrAGwAZwBtAHAAbwBtAG4AcQBvAHAAbABwAHEAZwB1AHgAdwB2AHkA
            eAB4AIQAgQB4AHkAegB7AH4AfQB7AHwAfwB+AHkAdgB+AH8AegCAAIMAggCBAIQAgwCDAH8AfACDAIQAegCIAIsAigCJAIwAiwCL
            AJcAlACLAIwAjQCOAJEAkACOAI8AkgCQAJEAjACRAJIAjQCTAJYAlQCUAJcAlgCWAJIAjwCWAJcAjQAAAAUAKQAFAA8AKgAPAA4A
            MQAOAAIAJwATABgACQAYACIACgAiACEAEAAhABUAAgA5AD4AHAA+AEgAHQBIAEcAIwBHADsAFQA6ACgANgBCADYAMABDADAALwBJ
            AC8AJwAmACsAdQArADUAdgA1ADQAfQA0ACgAcwCFAIoAPACKAJQAPQCUAJMARACTAIcAOgB0AIIAjgCCAHwAjwB8AHsAlQB7AHMA
            hwByAHcATwB3AIEAUACBAIAAVwCAAHQATQBfAGQAiABkAG4AiQBuAG0AkABtAGEAhgBgAE4AXABoAFwAVgBpAFYAVQBvAFUATQBM
            AFEAAwBRAFsABABbAFoACwBaAE4AAQAUAB4AYgAeABcAYwAXABYAagAWABMAYAByAEwAAAAVADsAJwBgABMAAQA5ABQAXwA6AIcA
            cwCGAGEATQA=
            """);
        static readonly CharacterMesh ShellMesh = CharacterMesh.Read("""
            YADIkjHLz26LzzHImlCmmjKook6rzmbJsGaqsl6QsDKUzlCZsk7SMW7VbjGZMTHUUGa1Mma5Tl67ZjLVZlC7Xk6hMlCkUDKrTk7I
            ks+Lz8/Lz5Kmms/ImrCoorKUzrCQsM+ZsrLJsJqrzpqqsqLVbs/SMZKZMc/VZrC7Zs67XrK1MprUUJq5TqKkUM6hMrCrTrI4kjF1
            zzE1z25amjE4mlBYok5szlBwsDFnsk43sGZVzmZWsl4rbjEuMW5nMTErZlBFZjJFXk5LMmYsUGZHTl5cUDJfMlBVTk44ks81z5J1
            z884mrBams5YorJVzpo3sJpWsqJwsM5szrBnsrIrbs9nMc8uMZJFZs8rZrBFXrJfMrBcUM9VTrIsUJpLMppHTqIAAAUABAADAAgA
            BQAGAAcAAQAKAAgABgAJAAoAAgAEAAsACQAFAAgACwAMABEAEAAPABQAEQASABMADQAWABQAEgAVABYADgAQABcAFQARABQAFwAY
            AB0AHAAbACAAHQAeAB8AGQAeACMAIAAhACIAGgAcACMAIQAdACAAIwAnACgAJAArACkAJwAlACwAKwAqAC8ALAAtAC4AJgAtACkA
            LwApACwALwAwADUANAAzADgANQA2ADcAMQA2ADsAOAA5ADoAMgA0ADsAOQA1ADgAOwA/AEAAPABDAEEAPwA9AEQAQwBCAEcARABF
            AEYAPgBFAEEARwBBAEQARwBIAE0ATABLAFAATQBOAE8ASQBSAFAATgBRAFIASgBMAFMAUQBNAFAAUwBXAFgAVABbAFkAVwBaAFsA
            VQBeAFwAWgBWAF8AXgBdAFkAXwBZAFwAXwAAABsAGAAEAB8AGwAfAAIAGQABABAABgAGABUACgAKAA4AAgAkABIADQAoABYAEgAt
            AA4AFgAaACoAJQAiAC4AKgAeACYALgAYAEsASABLACEATwAhAEkATwBUACcAJABYACsAJwBdACUAKwBVAFIAWgBaAE4AXgBeAEkA
            VgBIADMAMABMADcAMwA3AEoAMQBUAEAAVwBAAFsAVwBFAFUAWwAyAEIAPQA6AEYAQgA2AD4ARgAwAAMAAAADADkABwA5AAEABwAN
            AD8APAATAEMAPwAPAD0AQwBIAAAAGAAOABkAAgA9AAEAMgAkADwAVAAlAEkAGgBVADEASgAAAAMABQADAAcACAAGAAgABwAKAAsA
            CAAJAAsACgAEAAUACwAMAA8AEQAPABMAFAASABQAEwAWABcAFAAVABcAFgAQABEAFwAYABsAHQAbAB8AIAAeACAAHwAeACIAIwAh
            ACMAIgAcAB0AIwAnACkAKAArACwAKQAlACoALAAqAC4ALwAtAC8ALgAtACgAKQAwADMANQAzADcAOAA2ADgANwA2ADoAOwA5ADsA
            OgA0ADUAOwA/AEEAQABDAEQAQQA9AEIARABCAEYARwBFAEcARgBFAEAAQQBIAEsATQBLAE8AUABOAFAATwBSAFMAUABRAFMAUgBM
            AE0AUwBXAFkAWABbAFwAWQBaAFwAWwBeAF8AXABWAF0AXwBdAFgAWQAAAAQAGwAEAAkAHwAfAAkAAgABAAwAEAAGABAAFQAKABUA
            DgAkACgAEgAoAC0AFgAtACYADgAaACIAKgAiAB4ALgAeABkAJgAYABwASwBLABwAIQAhABoASQBUAFgAJwBYAF0AKwBdAFYAJQBV
            AEoAUgBaAFIATgBeAE4ASQBIAEwAMwBMAFEANwA3AFEASgBUADwAQABAAEUAWwBFAD4AVQAyADoAQgA6ADYARgA2ADEAPgAwADQA
            AwADADQAOQA5ADIAAQANABMAPwATAA8AQwAPAAwAPQBIADAAAAAOACYAGQA9AAwAAQAkAA0APAAlAFYASQBVAD4AMQA=
            """);

        static readonly P[] IdleMotion = [
            new(0.0000f, 0.0000f, -0.0000f), new(0.0007f, 0.0005f, -0.0003f), new(0.0025f, 0.0020f, -0.0013f),
            new(0.0049f, 0.0042f, -0.0027f), new(0.0077f, 0.0070f, -0.0045f), new(0.0104f, 0.0101f, -0.0066f),
            new(0.0125f, 0.0133f, -0.0087f), new(0.0138f, 0.0165f, -0.0109f), new(0.0139f, 0.0194f, -0.0130f),
            new(0.0132f, 0.0219f, -0.0150f), new(0.0119f, 0.0241f, -0.0167f), new(0.0101f, 0.0258f, -0.0181f),
            new(0.0080f, 0.0272f, -0.0193f), new(0.0055f, 0.0282f, -0.0202f), new(0.0028f, 0.0288f, -0.0208f),
            new(0.0000f, 0.0290f, -0.0210f), new(-0.0028f, 0.0286f, -0.0207f), new(-0.0055f, 0.0275f, -0.0199f),
            new(-0.0080f, 0.0258f, -0.0186f), new(-0.0101f, 0.0236f, -0.0170f), new(-0.0119f, 0.0211f, -0.0152f),
            new(-0.0132f, 0.0183f, -0.0132f), new(-0.0139f, 0.0155f, -0.0111f), new(-0.0138f, 0.0126f, -0.0090f),
            new(-0.0125f, 0.0098f, -0.0069f), new(-0.0104f, 0.0071f, -0.0051f), new(-0.0077f, 0.0048f, -0.0034f),
            new(-0.0049f, 0.0028f, -0.0020f), new(-0.0025f, 0.0013f, -0.0009f), new(-0.0007f, 0.0003f, -0.0002f),
            new(0.0000f, 0.0000f, -0.0000f)
        ];
        static readonly P[] WalkMotion = [
            new(0.0000f, 0.0000f, -0.0150f), new(0.0030f, 0.0040f, -0.0128f), new(0.0107f, 0.0144f, -0.0071f),
            new(0.0215f, 0.0289f, 0.0008f), new(0.0335f, 0.0451f, 0.0097f), new(0.0452f, 0.0607f, 0.0183f),
            new(0.0547f, 0.0735f, 0.0253f), new(0.0602f, 0.0810f, 0.0294f), new(0.0606f, 0.0811f, 0.0294f),
            new(0.0576f, 0.0749f, 0.0253f), new(0.0520f, 0.0644f, 0.0183f), new(0.0442f, 0.0514f, 0.0097f),
            new(0.0346f, 0.0379f, 0.0008f), new(0.0238f, 0.0259f, -0.0071f), new(0.0121f, 0.0173f, -0.0128f),
            new(0.0000f, 0.0140f, -0.0150f), new(-0.0121f, 0.0173f, -0.0128f), new(-0.0238f, 0.0259f, -0.0071f),
            new(-0.0346f, 0.0379f, 0.0008f), new(-0.0442f, 0.0514f, 0.0097f), new(-0.0520f, 0.0644f, 0.0183f),
            new(-0.0576f, 0.0749f, 0.0253f), new(-0.0606f, 0.0811f, 0.0294f), new(-0.0602f, 0.0810f, 0.0294f),
            new(-0.0547f, 0.0735f, 0.0253f), new(-0.0452f, 0.0607f, 0.0183f), new(-0.0335f, 0.0451f, 0.0097f),
            new(-0.0215f, 0.0289f, 0.0008f), new(-0.0107f, 0.0144f, -0.0071f), new(-0.0030f, 0.0040f, -0.0128f),
            new(0.0000f, 0.0000f, -0.0150f)
        ];
        static readonly P[] SneakMotion = [
            new(0.0000f, 0.0080f, -0.0550f), new(0.0018f, 0.0118f, -0.0519f), new(0.0067f, 0.0162f, -0.0438f),
            new(0.0134f, 0.0208f, -0.0321f), new(0.0209f, 0.0253f, -0.0183f), new(0.0281f, 0.0292f, -0.0040f),
            new(0.0340f, 0.0321f, 0.0093f), new(0.0375f, 0.0338f, 0.0200f), new(0.0378f, 0.0336f, 0.0272f),
            new(0.0359f, 0.0309f, 0.0323f), new(0.0324f, 0.0262f, 0.0360f), new(0.0275f, 0.0205f, 0.0384f),
            new(0.0216f, 0.0146f, 0.0399f), new(0.0148f, 0.0093f, 0.0407f), new(0.0076f, 0.0055f, 0.0410f),
            new(0.0000f, 0.0040f, 0.0410f), new(-0.0076f, 0.0051f, 0.0409f), new(-0.0148f, 0.0079f, 0.0404f),
            new(-0.0216f, 0.0117f, 0.0391f), new(-0.0275f, 0.0161f, 0.0368f), new(-0.0324f, 0.0203f, 0.0331f),
            new(-0.0359f, 0.0237f, 0.0278f), new(-0.0378f, 0.0257f, 0.0205f), new(-0.0375f, 0.0258f, 0.0109f),
            new(-0.0340f, 0.0241f, -0.0006f), new(-0.0281f, 0.0213f, -0.0131f), new(-0.0209f, 0.0179f, -0.0255f),
            new(-0.0134f, 0.0143f, -0.0369f), new(-0.0067f, 0.0112f, -0.0463f), new(-0.0018f, 0.0089f, -0.0527f),
            new(0.0000f, 0.0080f, -0.0550f)
        ];
        static readonly P[] StrikeMotion = [
            new(0.0000f, 0.0000f, -0.0000f), new(-0.0074f, 0.0111f, -0.0148f), new(-0.0259f, 0.0389f, -0.0519f),
            new(-0.0500f, 0.0750f, -0.1000f), new(-0.0741f, 0.1111f, -0.1481f), new(-0.0926f, 0.1389f, -0.1852f),
            new(-0.1000f, 0.1500f, -0.2000f), new(-0.0947f, 0.1471f, -0.1861f), new(-0.0804f, 0.1381f, -0.1483f),
            new(-0.0591f, 0.1231f, -0.0922f), new(-0.0330f, 0.1019f, -0.0233f), new(-0.0042f, 0.0742f, 0.0526f),
            new(0.0250f, 0.0400f, 0.1300f), new(0.0527f, -0.0001f, 0.2037f), new(0.0778f, -0.0426f, 0.2704f),
            new(0.0991f, -0.0831f, 0.3272f), new(0.1156f, -0.1174f, 0.3713f), new(0.1262f, -0.1411f, 0.3998f),
            new(0.1300f, -0.1500f, 0.4100f), new(0.1252f, -0.1459f, 0.3986f), new(0.1126f, -0.1350f, 0.3680f),
            new(0.0947f, -0.1191f, 0.3234f), new(0.0741f, -0.1000f, 0.2704f), new(0.0533f, -0.0797f, 0.2141f),
            new(0.0350f, -0.0600f, 0.1600f), new(0.0211f, -0.0425f, 0.1126f), new(0.0115f, -0.0278f, 0.0730f),
            new(0.0053f, -0.0159f, 0.0416f), new(0.0019f, -0.0072f, 0.0187f), new(0.0003f, -0.0018f, 0.0047f),
            new(0.0000f, 0.0000f, -0.0000f)
        ];
        static readonly P[] SwimMotion = [
            new(0.0000f, 0.0000f, -0.0000f), new(0.0025f, 0.0035f, 0.0024f), new(0.0089f, 0.0125f, 0.0088f),
            new(0.0180f, 0.0250f, 0.0176f), new(0.0280f, 0.0390f, 0.0275f), new(0.0378f, 0.0526f, 0.0370f),
            new(0.0457f, 0.0636f, 0.0448f), new(0.0504f, 0.0701f, 0.0494f), new(0.0507f, 0.0696f, 0.0497f),
            new(0.0481f, 0.0600f, 0.0473f), new(0.0434f, 0.0435f, 0.0433f), new(0.0369f, 0.0233f, 0.0383f),
            new(0.0290f, 0.0023f, 0.0332f), new(0.0199f, -0.0164f, 0.0286f), new(0.0101f, -0.0298f, 0.0253f),
            new(0.0000f, -0.0350f, 0.0240f), new(-0.0101f, -0.0298f, 0.0253f), new(-0.0199f, -0.0164f, 0.0286f),
            new(-0.0290f, 0.0023f, 0.0332f), new(-0.0369f, 0.0233f, 0.0383f), new(-0.0434f, 0.0435f, 0.0433f),
            new(-0.0481f, 0.0600f, 0.0473f), new(-0.0507f, 0.0696f, 0.0497f), new(-0.0504f, 0.0701f, 0.0494f),
            new(-0.0457f, 0.0636f, 0.0448f), new(-0.0378f, 0.0526f, 0.0370f), new(-0.0280f, 0.0390f, 0.0275f),
            new(-0.0180f, 0.0250f, 0.0176f), new(-0.0089f, 0.0125f, 0.0088f), new(-0.0025f, 0.0035f, 0.0024f),
            new(0.0000f, 0.0000f, -0.0000f)
        ];

        static readonly CharacterMesh HarpoonMesh = CharacterMesh.Read("""
            EAAakgAAktbmkgAAkioxwwAAw7HPwwAAw09u7gAA7saS7gAA7joCbgAAbv7+bgAAbgICAAAAAwABAAQAAAABAAYABQADAAYAAgAD
            AAQABwAEAAkACAAGAAkABQAGAAsACgAEAAsABwAJAAwACAAJAA4ADQALAA4ACgALAAwADwAMAA4ADwACAAEAAAABAAUABAABAAIA
            BgADAAcABgADAAAABAAEAAUACQAGAAoACQAGAAcACwAEAAgACwAJAA0ADAAJAAoADgALAA8ADgALAAgADAAMAA0ADgA=
            """);
        static readonly CharacterMesh AxeMesh = CharacterMesh.Read("""
            FAASkgDfkvmskgDfkgdfyQAEydyqyQAEySRrCgAMCrmuCgAMCkdAPQD0PbyoPQD0PUQZbgDkbvWwbgDkbgsDAAEAAAAAAAUABAAB
            AAYABQADAAYAAgAAAAcAAwAEAAkACAAFAAoACQAHAAoABgAEAAsABwAJAAwACAAKAA0ACQAKAA8ADgALAAwADwANABAADAAOABEA
            DQAOABMAEgAPABAAEwARABMAEAADAAIAAQAAAAEABQABAAIABgADAAcABgAAAAQABwAEAAUACQAFAAYACgAHAAsACgAEAAgACwAJ
            AA0ADAAKAA4ADQAKAAsADwALAAgADAANABEAEAAOABIAEQAOAA8AEwAPAAwAEAARABIAEwA=
            """);
        static readonly CharacterMesh PickMesh = CharacterMesh.Read("""
            FAAckgAakv0ZkgAakgMuugAVuuL8ugAVuh415AAL5NDh5AAL5DBGQgD6QrWvQgD6QkstbgDzbtK5bgDzbi4CAAAAAwABAAQAAAAB
            AAYABQADAAYAAgADAAQABwAFAAgABAAGAAkABQAGAAsACgAHAAgACwAJAAwACAAKAA0ACQAKAA8ADgALAAwADwANABAADAAOABEA
            DQAOABMAEgAPABAAEwARABMAEAACAAEAAAABAAUABAABAAIABgADAAcABgADAAAABAAFAAkACAAGAAoACQAGAAcACwAHAAQACAAJ
            AA0ADAAKAA4ADQAKAAsADwALAAgADAANABEAEAAOABIAEQAOAA8AEwAPAAwAEAARABIAEwA=
            """);
        static readonly CharacterMesh BowMesh = CharacterMesh.Read("""
            FADdkgDPksHAkgDPkj8AxQDqxbHUxQDqxU8uAAASALz1AAASAERRPwA9P88oPwA9PzEzbgArbuIjbgArbh4CAAAAAwABAAQAAAAB
            AAYABQADAAYAAgADAAQABwAEAAkACAAFAAoACQAHAAoABgAEAAsABwAIAA0ADAAJAA4ADQALAA4ACgAIAA8ACwAMABEAEAAOABEA
            DQAOABMAEgAMABMADwAQABIAEwACAAEAAAABAAUABAABAAIABgADAAcABgADAAAABAAEAAUACQAFAAYACgAHAAsACgAEAAgACwAI
            AAkADQAJAAoADgALAA8ADgAIAAwADwAMAA0AEQAOABIAEQAOAA8AEwAMABAAEwAQABEAEgA=
            """);
        static readonly CharacterMesh RelicMesh = CharacterMesh.Read("""
            FAA6kgAAktPGkgAAki1RuwDxu7eQuwDxu0k08wDu86qp8wDu81ZVNgD2Ns2YNgD2NjMibgAgbv4ebgAgbgIDAAEAAAABAAQAAAAC
            AAUAAQACAAcABgADAAQABwAFAAgABAAFAAoACQAHAAoABgAHAAgACwAIAA0ADAAKAA0ACQAKAA8ADgAIAA8ACwAMABEAEAANABIA
            EQAPABIADgAMABMADwAQABIAEwADAAIAAQABAAUABAACAAYABQACAAMABwADAAAABAAFAAkACAAFAAYACgAHAAsACgAHAAQACAAI
            AAkADQAKAA4ADQAKAAsADwAIAAwADwAMAA0AEQANAA4AEgAPABMAEgAMABAAEwAQABEAEgA=
            """);
        static readonly CharacterMesh CrystalMesh = CharacterMesh.Read("""
            EAAdkgD2ktXQkgD2kitHvQD3vbenvQD3vUlZJQANJcLBJQANJT4gbgAebv0bbgAebgMCAAAAAwAAAAUABAACAAUAAQACAAcABgAA
            AAcAAwAEAAkACAAFAAoACQAHAAoABgAEAAsABwAIAA0ADAAJAA4ADQALAA4ACgAIAA8ACwAMAA4ADwACAAEAAAAAAAEABQACAAYA
            BQACAAMABwAAAAQABwAEAAUACQAFAAYACgAHAAsACgAEAAgACwAIAAkADQAJAAoADgALAA8ADgAIAAwADwAMAA0ADgA=
            """);

        static P Motion(P[] frames, float phase)
        {
            float frame = Sat(phase) * (frames.Length - 1);
            int i = Math.Min((int)frame, frames.Length - 2);
            return P.Lerp(frames[i], frames[i + 1], frame - i);
        }
        static P PoseOffset(P sample, P right, P vertical, P forward) =>
            right * sample.X + vertical * sample.Y + forward * sample.Z;
        static float Cycle(float phase) => phase / Tau - Floor(phase / Tau);
        static void CharacterPart(CharacterMesh mesh, P center, P forward, float x, float y, float z, Color tint) =>
            MeshPart(mesh, center, P.Cross(forward, Up), Up, -forward, new P(x, y, z), tint);
        static void MeshPart(CharacterMesh mesh, P center, P side, P vertical, P back, P scale, Color tint)
        {
            Rlgl.Begin((int)DrawMode.Triangles);
            Rlgl.Color4ub(tint.R, tint.G, tint.B, tint.A);
            foreach (ushort index in mesh.Indices)
            {
                P point = mesh.Points[index] * scale;
                P vertex = center + side * point.X + vertical * point.Y + back * point.Z;
                Rlgl.Vertex3f(vertex.X, vertex.Y, vertex.Z);
            }
            Rlgl.End();
        }
        void Lens(P at, P facing, float size, Color iris, float open = 1, float glance = 0)
        {
            P side = P.Cross(facing, Up);
            Oval(at, facing, size * 1.18f, size * (open + .16f), size * .5f, C(0x261d37));
            Oval(at + facing * size * .27f, facing, size, size * open, size * .46f, iris);
            if (open < .25f)
                return;
            P pupil = at + facing * size * .68f + side * (size * glance);
            Oval(pupil, facing, size * .48f, size * .61f * open, size * .24f, C(0x171629));
            Rock(pupil + (facing * .2f + Up * .27f - side * .15f) * size, size * .17f, C(White));
        }

        // Капюшон с затемнённым визором и независимыми подвижными зрачками.
        void Hood(Player p, P h, P f, P r, Color shell, bool npc)
        {
            Color seal = Shade(0x282036, p.Pos), glass = Shade(0x183043, p.Pos);
            float t = time + p.Pos.X * .41f;
            float blink = p.Down > 0 ? .06f : 1 - .93f * Sat((Sin(t * 1.72f) - .994f) * 180);
            CharacterPart(HelmetMesh, h, f, .50f, .43f, .40f, shell);
            CharacterPart(HelmetMesh, h + f * .275f, f, .429f, .27f, .16f, seal);
            CharacterPart(HelmetMesh, h + f * .321f, f, .389f, .229f, .127f, glass);
            for (int i = -1; i <= 1; i += 2)
            {
                P ear = h + r * i * .395f;
                Rod(ear - r * i * .05f, ear + r * i * .063f, .147f, .129f, seal);
                Rod(ear + r * i * .065f, ear + r * i * .082f, .094f, .09f, shell);
                Rock(ear + r * i * .084f, .036f, C(0xffda73));
                P eye = h + f * .44f + r * i * .166f + Up * .038f;
                Lens(eye, f, .14f, Shade(i < 0 ? 0xffe6a3 : 0xe9f9ee, p.Pos), blink, .25f * Sin(t * 2) - i * .14f);
                Oval(h + f * .381f + r * i * .235f - Up * .126f, f, .054f, .021f, .029f, C(0xff8367));
            }
            Oval(h + f * .427f - Up * .174f, f, .062f, p.Talk > 0 ? .05f + .025f * Sin(time * 28) : .016f, .026f, C(0xffb354));
            if (p.Hat == 0)
            {
                P tip = h + Up * .55f + r * (.16f + .042f * Sin(t * 5));
                Rod(h + Up * .32f, tip, .023f, .015f, seal);
                Rock(tip, .065f, C(p.Talk > 0 ? Mint : Gold));
            }
            else
            {
                Color hat = Shade(p.Hat == 1 ? 0x9daebd : p.Hat == 2 ? 0x54bd76 : 0xffae26, p.Pos);
                P basePt = h + Up * .298f;
                Rod(basePt, basePt + Up * .045f, .385f, .38f, seal);
                Rod(basePt + Up * .032f, h + Up * .52f, p.Hat == 2 ? .52f : .34f, p.Hat == 2 ? .046f : .30f, hat);
                if (p.Hat == 1)
                    Rod(basePt + r * .21f + Up * .06f, basePt + r * .61f + Up * .14f, .041f, .058f, seal);
                if (p.Hat == 2)
                    Rock(h + Up * .52f, .064f, C(npc ? Gold : Mint));
                if (p.Hat == 3)
                    for (int j = 0; j < 7; j++)
                    {
                        P b = h + Up * .49f + Flat(Dir(j * Tau / 7) * .247f);
                        Rod(b, b + Up * .155f, .11f, .018f, hat);
                        Rock(b + Up * .15f, .034f, C(0xff7071));
                    }
            }
        }
        public Player mannequin = new();

        readonly Shader facets = LoadShaderFromMemory("""
#version 330
in vec3 vertexPosition;
in vec4 vertexColor;
uniform mat4 mvp;
uniform vec3 origin;
uniform float depthOffset;
out vec3 worldPos;
out vec4 tint;
void main(){
    worldPos=vertexPosition-origin;
    gl_Position=mvp*vec4(worldPos,0.0);
    gl_Position.z+=depthOffset;
    tint=vertexColor;
}
""", """
#version 330
in vec3 worldPos;
in vec4 tint;
out vec4 finalColor;
void main(){
    vec3 n=cross(dFdx(worldPos),dFdy(worldPos));
    n=n/max(length(n),0.00000001);
    float diffuse=max(0.0,dot(n,normalize(vec3(-0.67,0.82,0.48))));
    float v=max(0.,dot(n,normalize(-worldPos)));
    float band=.61+.23*smoothstep(.04,.13,diffuse)+.27*smoothstep(.53,.63,diffuse);
    vec3 col=tint.rgb*(vec3(.94,.97,1.08)*band+vec3(.13,.08,.01)*diffuse);
    float rim=1.-smoothstep(.15,.36,v);
    col+=rim*vec3(.14,.20,.23)*(.38+.62*max(n.y,0.));
    col=mix(col,col*.36+vec3(.016,.01,.036),1.-smoothstep(.045,.15,v));
    col+=vec3(.16,.14,.10)*smoothstep(.95,.99,dot(n,normalize(normalize(-worldPos)+vec3(-.67,.82,.48))))*diffuse;

    finalColor=vec4(col,tint.a);
}
""");
        public void Close()
        {
            UnloadShader(facets);
        }
        float Wave(V v) => .061f * Sin(v.X * .9f + v.Y * .84f + time * 1.6f) + .037f * Sin(v.Y * 2.7f - v.X * .36f - time * 2.2f);
        void Water()
        {
            if (me.Pos.Length() < 7800 && (w.Generation == 0 || w.Channel(me.Pos) > 200))
                return;
            DrawPlane(Flat(me.Pos, -.14f), new V(700, 700), Shade(0x18667b, me.Pos));
            int step = detail == 0 ? 4 : 2;
            V start = new V(Floor(me.Pos.X / step) * step, Floor(me.Pos.Y / step) * step);
            P Point(V q) => Flat(q, Wave(q));
            for (int x = -62; x < 62; x += step)
                for (int z = -62; z < 62; z += step)
                {
                    V q = start + new V(x, z);
                    if (!Visible(q, 4))
                        continue;
                    float depth = -w.Land(q, false);
                    if (depth < -.8f)
                        continue;
                    V north = new(0, step), east = new(step, 0);
                    P a = Point(q), b = Point(q + north), c = Point(q + north + east), d = Point(q + east);
                    Color water = Mix(Shade(0x39c5b4, q), Shade(0x105978, q), depth / 5);
                    DrawTriangle3D(a, b, c, water);
                    DrawTriangle3D(a, c, d, Mix(water, C(0xb2eee8), Max(0, a.Y) * 1.3f * light));
                    if (depth < .32f || a.Y > .076f)
                    {
                        float y = Wave(q) + .025f;
                        Rod(Flat(q, y), Flat(q + new V(.8f, .1f), y + .016f), .027f, .009f, Shade(0xe4faf4, q), 4);
                    }
                }
        }
        void Shark(Player victim)
        {
            if (victim.Hunt <= 0 && victim.Bite <= 0)
                return;
            V loc = victim.Shark;
            P f = Flat(Unit(victim.Pos - loc));
            if (f.LengthSquared() < .1f)
                f = -Flat(victim.Face);
            P r = P.Cross(f, Up);
            float leap = Sat((victim.Hunt - 4.8f) * 1.2f);
            P a = Flat(loc, Wave(loc) - .24f + .46f * leap);
            Color back = C(0x405a70), belly = C(0xc3dce0);
            P tail = a - f * 1.67f + r * .367f * Sin(time * 10);
            P mid = a - f * .856f + r * .147f * Sin(time * 10 + .88f);
            Rod(tail, mid, .13f, .365f, back, 12);
            Rod(mid, a, .365f, .54f, back, 12);
            Rock(mid, .362f, back);
            Rod(a, a + f * 1.13f, .54f, .28f, back, 9);
            Rod(a + f * .42f - Up * .26f, a + f * 1.27f - Up * .17f, .3f, .13f, belly);
            Rod(a + Up * .18f, a + Up * 1.05f - f * .39f, .35f, .018f, back, 4);
            CharacterPart(HelmetMesh, a + f * .89f, f, .43f, .36f, .43f, back);
            Oval(a + f * 1.164f - Up * .096f, f, .317f, .109f + .135f * leap, .158f, C(0x3c1f37));
            for (int j = -3; j <= 3; j++)
            {
                P tooth = a + f * (1.319f - j * j * .0056f) + r * j * .075f - Up * .026f;
                Rod(tooth, tooth - Up * .104f, .036f, .002f, C(0xfff4ce));
            }

            foreach (int i in new[] { -1, 1 })
            {
                Rod(tail, tail - f * .34f + Up * .66f * i, .18f, .015f, back, 4);
                Rod(a + r * i * .35f, a + r * i * 1.22f - f * .51f + Up * .117f * Sin(time * 5), .21f, .01f, back, 4);
                P eye = a + f * .82f + Up * .172f + r * i * .299f;
                Lens(eye + r * i * .084f + Up * .046f, P.Normalize(f + r * i * .64f), .158f, C(0xf0fcd7), 1, -.17f * i);
                for (int j = 0; j < 7; j++)
                    Rock(a - f * (j * .38f) + r * i * (.46f + .11f * j) + Up * .24f, .06f + .028f * Sin(j + time * 6), C(0xd0ffff));
            }
        }
        void Debris()
        {
            foreach (var tree in w.FallingTrees)
            {
                if (!Visible(tree.Pos, 9))
                    continue;
                float t = Sat((w.Time - tree.At) / 1.22f);
                P a = Ground(tree.Pos), axis = Up * Cos(t * t * 1.54f) + Flat(tree.Direction) * Sin(t * t * 1.54f);
                Rod(a, a + axis * tree.Height, .23f, .12f, Shade(0x714327, tree.Pos));
                for (int i = 0; i < 3; i++)
                    Rod(a + axis * tree.Height * (.4f + i * .16f), a + axis * tree.Height * (.82f + i * .16f), 1.25f - i * .18f, .03f, Shade(0x397450, tree.Pos));
            }
            foreach (var o in w.Party)
            {
                Shark(o);
                if (o.Raft)
                {
                    for (int i = -3; i <= 3; i++)
                    {
                        P a = Flat(o.Pos + Dir(o.Yaw + PI / 2) * (.42f * i), Wave(o.Pos) + .022f * Sin(time * 2 + i * .5f));
                        Rod(a - Flat(o.Face) * 2.1f, a + Flat(o.Face) * 2.1f, .229f, .229f, C(0x935833));
                    }
                }
            }
        }
        void Grass(V q)
        {
            if (detail == 0 || D(q, me.Pos) > (detail == 1 ? 27 : 39) || w.Land(q) < .35f || w.Inside(q) != null || w.Solid(q) || D(q, w.Arena(2)) < 17)
                return;
            NativeGrass(q, w.Zone(q));
        }
        void NativeGrass(V q, int zone)
        {
            if (zone == 5)
            {
                P basePt = Ground(q);
                if (Sin(q.X * .57f + q.Y) > .15f)
                {
                    Rod(basePt + Up * .023f, basePt + Up * .035f, 1.42f, 1.42f, Shade(0x39878a, q), 10);
                    for (int i = 0; i < 3; i++)
                    {
                        P pad = basePt + Flat(Dir(i * 2.7f) * .64f, .05f);
                        Rod(pad, pad + Up * .016f, .26f, .26f, Shade(0x91b858, q));
                        if (i == 1)
                            Rock(pad + Up * .08f, .1f, Shade(0xffadc8, q));
                    }
                }
            }
            if (zone == 4)
            {
                for (int j = 0; j < 3; j++)
                {
                    V r = q + Dir(j * 2.3f) * 1.3f;
                    P a = Ground(r);
                    Rod(a, a + Up * (.32f + j * .14f), .22f, .04f, Shade(0x523c3d, r), 5);
                }
            }
            if (zone is 3 or 4)
                return;
            int blades = zone == 6 ? 10 : 4;
            for (int i = 0; i < blades; i++)
            {
                V b = q + Dir(i * 2.35f) * (.58f + .23f * i);
                P a = Ground(b) - Up * .025f;
                for (int j = -1; j <= 1; j++)
                {
                    P outward = Flat(Dir(i * 2.35f + j * 1.1f));
                    P across = P.Cross(outward, Up);
                    float height = .28f + .32f * Rand(i, j, (int)b.X + w.Seed) + (zone == 5 ? .43f : 0);
                    P bend = a + outward * .11f + Up * (height * .59f);
                    P tip = a + outward * (.24f + .07f * j) + Up * height + P.UnitX * (.09f * Sin(time * 2 + b.X));
                    Color blade = Shade(zone == 5 ? 0x81915d : j == 0 ? 0xa2a76b : 0x5d794a, b);
                    Cloth(a - across * .027f, a + across * .027f, bend + across * .019f, bend - across * .019f, blade);
                    Cloth(bend - across * .019f, bend + across * .019f, tip, tip, blade);
                    if (j == 0 && zone == 6)
                    {
                        Rock(tip, .092f, Shade(i % 3 == 0 ? 0xffdd59 : i % 3 == 1 ? 0xf8f8e9 : 0xec89a9, b));
                        Rock(tip + Up * .073f, .043f, Shade(0xffba39, b));
                    }
                    if (j == 0 && zone == 5)
                        Rod(tip - Up * .17f, tip + Up * .11f, .039f, .041f, Shade(0x794b36, b));
                }
            }
        }
        void Canopy(V q, P a, P crown, int zone, float r)
        {
            if (zone == 0)
            {
                for (int i = 0; i < 7; i++)
                {
                    P dir = Flat(Dir(i * Tau / 7 + r));
                    P mid = crown + dir * 1.45f + Up * .44f, tip = crown + dir * 3.1f - Up * (.35f + r);
                    Rod(crown, mid, .085f, .32f, Shade(0x63923d, q), 4);
                    Rod(mid, tip, .49f, .02f, Shade(i % 2 == 0 ? 0x43894f : 0x327552, q), 4);
                }
            }
            else if (zone is 2 or 3)
            {
                P axis = crown - a;
                for (int j = 0; j < 4; j++)
                {
                    P low = a + axis * (.27f + j * .164f), high = low + axis * .35f;
                    float radius = axis.Length() * (.208f - .027f * j);
                    Rod(low, high, radius, .015f, Shade(j == 0 ? 0x124636 : j < 3 ? 0x206249 : 0x39845c, q), 8);
                    if (zone == 3)
                        Rod(low + axis * .069f, high + Up * .08f, radius * .85f, .016f, Shade(0xe4f6ff, q), 8);
                }
            }
            else
            {
                int wood = zone == 4 ? 0x382a2d : zone == 5 ? 0x594637 : 0x786044;
                for (int i = 0; i < 5; i++)
                {
                    P dir = Flat(Dir(i * 2.4f + r));
                    P fork = P.Lerp(a, crown, .46f + i * .077f), tip = fork + dir * (1.3f + .44f * r) + Up * (1 + i * .16f);
                    Rod(fork, tip, .13f, .043f, Shade(wood, q), 5);
                    if (zone == 4)
                    {
                        Rod(tip, tip + dir * .52f + Up * .96f, .065f, 0, Shade(wood, q), 4);
                        if (i == 1)
                            Rod(fork, fork + Up * .21f, .134f, .14f, Shade(0xde5227, q));
                        continue;
                    }
                    int colour = zone switch
                    {
                        5 => i % 2 == 0 ? 0x476039 : 0x74843a,
                        6 => i % 2 == 0 ? 0xa9bf4c : 0x7ca545,
                        _ => i % 2 == 0 ? 0x477f37 : 0x609643
                    };
                    P branch = P.Normalize(dir);
                    Oval(tip, branch, 1.28f + r * .35f, .90f + .20f * r, 1.81f + .36f * r, Shade(colour, q, .81f + i * .05f));
                    if (detail > 0 && D(q, me.Pos) < 22)
                    {
                        Oval(tip + dir * 1.07f + Up * .70f, branch, .96f, .48f, 1.11f, Shade(colour, q, 1.03f));
                        Oval(tip + dir * 1.31f - Up * .29f, branch, .74f, .39f, .92f, Shade(colour, q, .74f));
                    }
                    if (zone == 5)
                        for (int j = 0; j < 3; j++)
                        {
                            P start = tip + Flat(Dir(j * 2 + i) * 1.13f);
                            Rod(start, start - Up * (1.8f + j * .46f) + P.UnitX * .08f * Sin(time + i), .19f, .032f, Shade(0x697f42, q), 4);
                        }
                }
                if (zone != 4)
                    Rock(crown + Up * .26f, 1.95f, Shade(zone == 5 ? 0x697740 : 0x78a745, q));
            }
        }
        // Дальний план использует те же высоты и русла, что и физика на ближнем плане.
        void Horizon()
        {
            if (w.Inside(me.Pos) != null)
                return;
            int step = detail == 0 ? 32 : 20;
            int span = detail == 0 ? 12 : 22;
            V start = new V(Floor(me.Pos.X / step), Floor(me.Pos.Y / step)) * step - new V(span * step);
            int size = 2 * span + 1;
            Span<P> row = stackalloc P[size];
            for (int j = 0; j < size; j++)
            {
                P left = default, prev = default;
                for (int i = 0; i < size; i++)
                {
                    V pt = start + new V(i, j) * step;
                    float dist = D(pt, me.Pos);
                    P top = row[i];
                    bool valid = dist > range * .66f - step && V.Dot(pt - me.Pos, forward) > -dist * .29f - step * 2;
                    float h = valid ? Max(-.42f, w.Land(pt, false)) - Max(0, range - dist) * .72f : -80;
                    P current = Flat(pt, h);
                    if (i > 0 && j > 0 && valid && dist > range * .78f)
                    {
                        float slope = Math.Clamp((current.Y - left.Y) / step, -1, 1);
                        Color baseCol = C(current.Y > 90 ? 0xbdd5da : current.Y <= 0 ? 0x4d8faa : 0x546a76);
                        Color color = Mix(fog, baseCol, light * (.34f + .12f * slope) * Sat((dist - range * .83f) / 90) * Sat((span * step - dist) / 145));
                        DrawTriangle3D(prev, left, current, color);
                        DrawTriangle3D(prev, current, top, color);
                    }
                    row[i] = current;
                    prev = top;
                    left = current;
                }
            }
        }


        void Terrain()
        {
            int step = detail == 0 ? 4 : detail == 1 ? 3 : 2;
            if (w.Vaults.Any(c => D(c.Pos, me.Pos) < 94) || w.Generation > 0 && w.Channel(me.Pos) < 80)
                step = 2;
            int cells = (int)range / step;
            V center = new V(Floor(me.Pos.X / step), Floor(me.Pos.Y / step)) * step;
            for (int x = -cells; x < cells; x++)
                for (int z = -cells; z < cells; z++)
                {
                    V q = center + new V(x, z) * step;
                    if (!Visible(q, 7))
                        continue;
                    P Soil(V v) => Flat(v, w.Land(v, false));
                    P a = Soil(q), b = Soil(q + new V(0, step)), c = Soil(q + new V(step, step)), d = Soil(q + new V(step, 0));
                    int biome = w.Biome(q, a.Y);
                    int col = Abs(c.Y - a.Y) > step * 1.35f || Abs(b.Y - d.Y) > step * 1.35f ? 0x645567 : Earth[biome];
                    float band = .5f + .5f * Sin(q.X * .037f + Sin(q.Y * .048f) * 2.8f);
                    float tone = .78f + .14f * band + .09f * Rand(x + (int)center.X / step, z + (int)center.Y / step, w.Seed);
                    DrawTriangle3D(a, b, c, Shade(col, q, tone + (c.Y - b.Y) * .08f));
                    DrawTriangle3D(a, c, d, Shade(col, q, tone + .03f + (d.Y - a.Y) * .08f));
                }
            Water();
            if (detail == 0 || w.Inside(me.Pos) != null)
                return;
            const int spacing = 3;
            int radius = detail == 1 ? 9 : 13;
            int gx = (int)Floor(me.Pos.X / spacing), gz = (int)Floor(me.Pos.Y / spacing);
            for (int x = gx - radius; x <= gx + radius; x++)
                for (int z = gz - radius; z <= gz + radius; z++)
                {
                    V q = new V(x + Rand(x, z, w.Seed), z + Rand(z, x, w.Seed + 1)) * spacing;
                    if (!Visible(q, 4))
                        continue;
                    Grass(q);
                    float seed = Rand(x, z, w.Seed + 29);
                    if (seed < .14f && D(q, me.Pos) < 30)
                        ShoreDetail(q, seed, x + z);
                }
        }
        void ShoreDetail(V q, float seed, int index)
        {
            float height = w.Land(q);
            if (height < .06f || w.Inside(q) != null || w.Solid(q) || w.Reserved(q))
                return;
            P a = Ground(q);
            P dir = Flat(Dir(index * 2.4f));
            int zone = w.Zone(q);
            if (zone == 0 || height < 1.2f)
            {
                P end = a + dir * (seed < .06f ? .86f : .48f) + Up * .09f;
                Rod(a + Up * .067f, end, .057f, .038f, Shade(0x9b8669, q), 5);
                Rod(end, end + dir * .18f + Up * .12f, .035f, .008f, Shade(0x74654f, q), 5);
                return;
            }
            if (zone is 1 or 2 or 5 && seed < .08f)
            {
                for (int i = 0; i < 6; i++)
                {
                    P outward = Flat(Dir(i * Tau / 6 + index));
                    P side = P.Cross(outward, Up);
                    P ridge = a + outward * .27f + Up * (.24f + .08f * Sin(i));
                    P tip = a + outward * .58f + Up * .15f;
                    Cloth(a, ridge + side * .11f, tip, ridge - side * .11f, Shade(i % 2 == 0 ? 0x769260 : 0x506f4c, q));
                }
                return;
            }
            for (int i = 0; i < 3; i++)
            {
                V stone = q + Dir(i * 2.4f + index) * (.18f + i * .12f);
                Oval(Ground(stone) + Up * .025f, dir, .095f + i * .038f, .061f, .14f, Shade(0x777e70, stone));
            }
        }
        void Boulder(P basePt, V q, int id, int biome)
        {
            const int faces = 7;
            P RingPoint(int face, int layer)
            {
                int i = face % faces;
                float variation = Rand(i, id, w.Seed);
                float radius = (.82f + .46f * variation) * (layer == 0 ? .85f : layer == 1 ? 1 : .53f);
                V offset = Dir(i * Tau / faces + id % 101 * .13f + variation * .38f) * radius;
                offset.Y *= .71f;
                float height = layer == 0 ? .14f : layer == 1 ? .51f + variation * .20f : .96f + variation * .21f;
                return basePt + Flat(offset, height);
            }
            P peak = basePt + new P(.17f, 1.13f, -.06f);
            for (int i = 0; i < faces; i++)
            {
                P lower = RingPoint(i, 0), lowerNext = RingPoint(i + 1, 0);
                P seam = RingPoint(i, 1), seamNext = RingPoint(i + 1, 1);
                P rim = RingPoint(i, 2), rimNext = RingPoint(i + 1, 2);
                float tint = .84f + .18f * Rand(i, id, w.Seed + 32);
                Cloth(lower, lowerNext, seamNext, seam, Shade(0x646b63, q, tint));
                Cloth(seam, seamNext, rimNext, rim, Shade(0x838981, q, tint));
                int top = (biome is 1 or 2 or 5) && i % 3 != 0 ? 0x788365 : biome == 3 ? 0xb5c4c5 : 0x969184;
                DrawTriangle3D(rimNext, rim, peak, Shade(top, q, tint));
                if (D(q, me.Pos) < 24 && i % 2 == 0)
                    Rod(seam, seamNext, .025f, .013f, Shade(0xa49b85, q), 4);
            }
        }
        void Tree(Node n)
        {
            V q = n.Pos;
            P a = Ground(q) - Up * .18f;
            float d = D(q, me.Pos);
            if (w.Progress.TryGetValue(n.Id, out float amount))
            {
                for (int i = 0; i < 8; i++)
                {
                    float t = (time * 2 + i * .127f) % 1;
                    Rock(a + Flat(Dir(i * 2) * (.36f + t), 1.2f + 1.4f * t - 2.2f * t * t), .048f, C(n.Type == 0 ? 0xe6b478 : 0xbac7cd));
                }
            }
            float r = Rand(n.Id, 3, w.Seed);
            int biome = w.Zone(q);
            Color Paint(int c, float k = 1) => Shade(c, q, k);
            if (d < 26)
                Shadow(a + Up * .2f, n.Type == 0 && n.Id > 0 ? 1 : .6f);
            if (n.Type == 0)
            {
                if (w.Tool(n) == 0)
                {
                    P log = a + Up * .36f;
                    Rod(log - P.UnitX * .45f, log + P.UnitX * .45f, .18f, .18f, Paint(0x965437));
                    for (int i = -1; i <= 1; i += 2)
                    {
                        P end = log + P.UnitX * i * .45f;
                        Rod(end, end + P.UnitX * i * .007f, .15f, .15f, Paint(0xffc877));
                        Rod(end, end + P.UnitX * i * .01f, .085f, .085f, Paint(0xd38f4e));
                    }
                    Rod(log, log + Up * .28f + P.UnitX * .15f, .084f, .05f, Paint(0x743c26));
                    return;
                }
                float h = w.TreeHeight(n);
                P crown = a + Up * h + P.UnitX * Sin(time * 1.6f + r * 30) * .09f;
                crown += P.UnitX * (amount * .16f * Sin(time * 17));
                int bark = biome == 4 ? 0x423738 : biome == 1 && r > .56f ? 0xb9ab8e : 0x725949;
                P bend = P.Lerp(a, crown, .54f) + Flat(Dir(r * Tau)) * (.11f + .3f * r);
                Rod(a, bend, biome == 2 ? .36f : .29f, .17f, Paint(bark));
                Rod(bend, crown, .173f, .075f, Paint(bark, 1.04f));
                if (d < 26)
                    for (int j = 0; j < 5; j++)
                    {
                        P side = Flat(Dir(r + j * Tau / 5));
                        Rod(a + side * .23f + Up * .22f, bend + side * .14f - Up * (.13f * j), .043f, .012f,
                            Paint(j % 2 == 0 ? bark : 0x554437, .91f), 4);
                    }
                if (d < 26)
                {
                    for (int k = 0; k < 5; k++)
                        Rod(a + Flat(Dir(k * 1.26f) * .67f, .12f), a + Up * 1.18f, .135f, .065f, Paint(0x70412b));
                    if (amount > 0)
                        Rod(a + Up * .96f, a + Up * (1 + amount * .25f), .253f, .246f, Paint(0xf6c776));
                    for (int k = 0; k < 7; k++)
                    {
                        V pt = q + new V(.24f, -.2f) * k;
                        Shadow(Ground(pt) + Up * .027f, .35f + .05f * k);
                    }
                }
                if (!SpecialTree(n, a, crown, biome, d))
                    Canopy(q, a, crown, biome, r);
            }
            else if (n.Type == 1)
            {
                if (w.Tool(n) == 0)
                {
                    Rock(a + Up * .30f, .23f, Paint(0x96a3a6));
                    return;
                }
                P seam = Flat(Dir(r * Tau));
                Boulder(a, q, n.Id, biome);
                if (d < 30)
                {
                    P side = P.Cross(seam, Up);
                    for (int i = 0; i < 3; i++)
                        Oval(a + side * (.74f + i * .16f) + seam * (.1f - .15f * i) + Up * .19f,
                            seam, .18f, .13f, .24f, Paint(0x756e61, .9f + i * .09f));
                }
            }
            else
            {
                Shrub(n, a, biome, d);
            }
        }
        // У яблони плоская крона, у кипариса вытянутая, у акации широкая.
        bool SpecialTree(Node n, P a, P crown, int biome, float d)
        {
            int species = w.Species(n);
            if (species == 0)
                return false;
            V q = n.Pos;
            if (species == 1)
            {
                P axis = crown - a;
                Oval(a + axis * .68f, P.UnitZ, .91f, axis.Length() * .47f, .91f, Shade(0x226051, q));
                Oval(a + axis * .914f, P.UnitZ, .63f, axis.Length() * .286f, .63f, Shade(0x398461, q));
                return true;
            }
            bool fruit = species == 2, bloom = species == 3;
            int leaf = bloom ? 0xe7779d : fruit ? 0x75b138 : 0x93aa42;
            for (int j = 0; j < 5; j++)
            {
                P dir = Flat(Dir(j * Tau / 5 + n.Id % 7));
                P end = crown + dir * (fruit ? 1.23f : bloom ? 1.55f : 2.24f) - Up * (.28f + .24f * Sin(j * 4));
                Rod(P.Lerp(a, crown, .57f), end, .147f, .067f, Shade(0x6f4533, q));
                Oval(end, dir, 1.56f, fruit ? 1.19f : bloom ? .98f : .48f, 1.41f, Shade(leaf, q, .8f + .046f * j));
                if (d < 26 && (fruit || bloom))
                    for (int l = 0; l < 3; l++)
                    {
                        P bud = end + Flat(Dir(j * 2 + l) * .99f) - Up * (bloom ? .61f : .86f);
                        Rock(bud, bloom ? .24f : .148f, Shade(bloom ? 0xffc7cf : 0xff512d, q));
                    }
            }
            Oval(crown + Up * .23f, P.UnitZ, 1.82f, bloom ? 1.19f : .78f, 1.8f, Shade(bloom ? 0xffaec3 : leaf, q));
            return true;
        }
        void Shrub(Node n, P a, int zone, float d)
        {
            int variety = w.ShrubKind(n);
            bool berry = n.Type == 2;
            V q = n.Pos;
            int leaf = variety switch
            {
                0 => 0x367a45,
                1 => 0x287562,
                _ => 0x709a38
            };
            int tint = berry ? (variety switch
            {
                0 => 0xff453a,
                1 => 0x6269f6,
                _ => 0xffa623
            }) : (variety switch
            {
                0 => 0xffeb75,
                1 => 0xca8af7,
                _ => 0xffefe1
            });
            if (berry)
                Rock(a + Up * .43f, .39f, Shade(leaf, q));
            int count = d < 20 ? 7 : 4;
            for (int j = 0; j < count; j++)
            {
                P dir = Flat(Dir(j * Tau / count));
                P tip = a + dir * (variety == 1 ? .3f : .46f) + Up * (.55f + .17f * Sin(j * 4) + .13f * variety);
                tip += P.UnitX * .036f * Sin(time * 2 + q.X + j);
                if (berry)
                    Oval(tip - Up * .17f, dir, .232f, .25f, .32f, Shade(leaf, q, .8f + j * .045f));
                else
                {
                    Rod(a, tip, .043f, .024f, Shade(leaf, q), 4);
                    Rod(P.Lerp(a, tip, .5f), tip + dir * .23f - Up * .16f, .097f, .004f, Shade(leaf, q), 5);
                }
                Rock(tip, .092f, Shade(tint, q));
                if (d < 17 && variety == 1)
                    for (int k = 1; k < 4; k++)
                        Rock(tip + Up * k * .079f, .088f - .012f * k, Shade(tint, q));
            }
        }

        void Forgotten(Trace site)
        {
            V q = site.Pos;
            if (D(me.Pos, q) > range + 38)
                return;
            Color timber = Shade(0x71463a, q), dark = Shade(0x382835, q), moss = Shade(0x57844a, q), stone = Shade(0x817278, q);
            if (site.Bridge)
            {
                P Pt(float x, float y, float z) => Flat(q + new V(x, z), World.Deck(x) + y);
                for (int side = -1; side <= 1; side += 2)
                {
                    for (int i = -32; i < 32; i++)
                    {
                        P a = Pt(i, -.26f, side * 1.63f), b = Pt(i + 1, -.26f, side * 1.63f);
                        Rod(a, b, .22f, .22f, dark, 6);
                        if (i % 4 == 0)
                        {
                            float h = Rand(i, side, site.Age) < .23f ? .45f : 1.55f;
                            Rod(a, a + Up * h, .15f, .12f, timber, 6);
                            if (h > 1 && i < 28 && Rand(i + 4, side, site.Age) > .23f)
                            {
                                P mid = Pt(i + 2, .88f, side * 1.63f);
                                Rod(a + Up * h, mid, .05f, .05f, dark, 6);
                                Rod(mid, Pt(i + 4, 1.3f, side * 1.63f), .05f, .05f, dark, 6);
                            }
                            Rod(a, a - Up * (2 + Sin(i)), .08f, .025f, moss);
                        }
                        float r = Rand(i, side, site.Age);
                        float width = r < .18f ? 1.18f : 2.09f;
                        Box(Pt(i + .5f, -.1f, side * width * .49f), .94f, .21f, width, Shade(r < .25f ? 0x66573c : r < .66f ? 0x94613c : 0xb38156, q));
                    }
                    for (int end = -1; end <= 1; end += 2)
                    {
                        P foot = Pt(end * 25, -10, side * 1.6f);
                        Rod(foot, Pt(end * 25, 4, side * 1.6f), .44f, .24f, timber);
                        Rod(foot, Pt(end * 14, -.27f, side * 1.6f), .32f, .22f, timber);
                        Rod(Pt(end * 25, 4, side * 1.6f), Pt(end * 12, 1.6f, side * 1.6f), .09f, .09f, dark);
                        Rod(Pt(end * 25, 4, side * 1.6f), Pt(end * 32, 0, side * 1.6f), .09f, .09f, dark);
                    }
                }
                Labels.Add((q, 3, "Старый тракт", Gold));
                return;
            }
            for (int j = 0; j < 7; j++)
            {
                V at = World.Remnant(q, j, site.Age);
                P a = Ground(at);
                Box(a, .96f, .55f, .89f, stone);
                for (int side = -1; side <= 1; side += 2)
                {
                    P rear = a + new P(3 * side, 0, -3), front = a + new P(3 * side, 0, 3);
                    float h = 1.6f + Rand(j, side, site.Age) * 3;
                    Rod(rear - Up * .4f, rear + Up * h, .28f, .22f, timber);
                    Rod(front - Up * .3f, front + Up * (h * .67f), .27f, .17f, dark);
                    Rod(front + Up * (h * .67f), rear + Up * h, .19f, .17f, timber);
                    for (int k = 0; k < 6; k++)
                    {
                        if (Rand(j + side * 7, k, site.Age) < .31f)
                            continue;
                        P edge = rear + P.UnitZ * k + Up * (h - .17f * k);
                        Rod(edge, edge + new P(-3.2f * side, 1.3f - k * .36f, 0), .46f, .4f, k % 3 == 0 ? moss : timber, 5);
                        Rod(edge, edge - Up * (.7f + Sin(k + j) * .5f), .14f, .02f, moss);
                    }
                    for (int k = 0; k < 5; k++)
                        if (k < 2 || Rand(j, k, site.Age) > .52f)
                            Box(rear + new P(-1.5f * side, .29f + .53f * k, 0), 3, .51f, .48f, k == 4 ? moss : stone);
                    Rock(front, .68f, moss);
                }
                Rod(a + new P(-2, 0, 3), a + new P(1.7f, .8f, 3.8f), .22f, .14f, dark);
                Box(a + new P(1.8f, 2, -2), 1, 4.7f, 1, stone);
            }
            Labels.Add((q, 4, "Пустошь • " + site.Age + " лет без жителей", Gold));
        }

        void Shadow(P foot, float radius)
        {
            if (radius <= 0)
                return;
            Rod(foot + Up * .018f, foot + Up * .026f, radius, radius, C(0x121723, 66), 9);
        }
        void Fire(V q, bool hot)
        {
            P a = Ground(q);
            for (int i = 0; i < 8; i++)
                Rock(a + Flat(Dir(i * PI / 4) * 1.09f, .146f), .35f, Shade(0x646166, q));
            for (int i = 0; i < 3; i++)
                Rod(a + Flat(Dir(i * 2) * .84f, .07f), a + Up * 1.21f, .18f, .11f, C(0x663425));
            if (!hot)
                return;
            for (int i = 0; i < 9; i++)
            {
                P t = a + Flat(Dir(i * 2) * .49f, .17f);
                Rod(t, t + Up * (1.29f + .59f * Sin(time * 8 + i)) + P.UnitX * .09f, .23f, .01f, C(i % 2 == 0 ? 0xff6327 : 0xffcb4e), 5);
                Rock(t + Up * ((time + i * .32f) % 2.4f), .026f, C(0xffcc66));
            }
        }
        void Cloth(P a, P b, P c, P d, Color col)
        {
            DrawTriangle3D(a, b, c, col);
            DrawTriangle3D(a, c, d, col);
            DrawTriangle3D(c, b, a, col);
            DrawTriangle3D(d, c, a, col);
        }
        void Pavilion(Lodge l, int clan)
        {
            V q = l.Center;
            P a = Ground(q), x = P.UnitX, z = P.UnitZ;
            bool hall = l.Form == 3, tower = l.Form == 2, stall = l.Form == 1;
            float w0 = l.X, d = l.Z, h = tower ? 7.8f : hall ? 5.4f : stall ? 3.1f : 3.72f;
            int accent = clan switch
            {
                0 => 0xdc8641,
                1 => 0x338c61,
                2 => 0xad392e,
                3 => 0x504989,
                _ => 0x65777e
            };
            Color wood = Shade(clan == 2 ? 0x462e33 : 0x68412f, q), wall = Shade(clan switch
            {
                1 => 0x9d7646,
                2 => 0x84503d,
                3 => 0x60546b,
                _ => 0xc58b51
            }, q);
            Color dye = Shade(accent, q), rope = Shade(0xe4b56f, q);
            bool close = D(q, me.Pos) < 36;
            Color stone = Shade(0x6a6e62, q);
            Box(a - Up * .43f, w0 * 2 + .48f, .90f, d * 2 + .48f, stone);
            if (close)
                for (int k = -3; k <= 3; k++)
                {
                    float offset = k * (w0 / 3.3f);
                    float tint = .79f + .25f * Rand(k, clan, (int)q.Y);
                    Box(a + x * offset + z * l.Door * (d + .27f) - Up * .27f,
                        w0 / 3.5f, .23f + .09f * Abs(Sin(k)), .23f, Shade(0x878376, q, tint));
                }
            for (int i = -1; i <= 1; i += 2)
            {
                for (int j = -1; j <= 1; j += 2)
                {
                    P post = a + x * i * w0 + z * j * d;
                    Rod(post - Up, post + Up * (h + .2f), .224f, .16f, wood, 7);
                    if (close)
                        Rod(post + Up * (h - .52f), post + Up * (h - .29f), .20f, .2f, rope);
                    if (tower)
                        Rod(post + Up * .2f, post - x * i * w0 * 2 + Up * (h - 1), .115f, .115f, wood);
                }
                if (!stall && !tower)
                {
                    Box(a + x * i * w0 + Up * h * .5f, .28f, h, d * 2, wall);
                    float piece = w0 - 1.42f;
                    Box(a + z * l.Door * d + x * i * (1.42f + piece / 2) + Up * h * .5f, piece, h, .29f, wall);
                    P jamb = a + z * l.Door * d + x * i * 1.41f;
                    Rod(jamb, jamb + Up * 2.9f, .13f, .13f, wood);
                    if (close)
                    {
                        for (int j = 0; j < 7; j++)
                        {
                            float row = .25f + j * (h - .43f) / 7;
                            Box(a + x * i * (w0 + .14f) + Up * row, .10f, .13f, d * 2,
                                Shade(clan == 2 ? 0x60493d : 0x81664c, q, .84f + .27f * Rand(j, clan, (int)q.X)));
                        }
                        float windowY = h * .53f;
                        P pane = a + x * i * (w0 + .205f) + Up * windowY + z * (d * .32f);
                        Box(pane, .11f, .84f, 1.05f, wood);
                        Box(pane + x * i * .06f, .03f, .62f, .83f, Shade(0xa58c5a, q, w.Night ? 1.08f : .52f));
                        Box(pane + x * i * .085f, .04f, .68f, .092f, wood);
                    }
                    Box(a + x * i * w0 + Up * (h - .45f), .39f, .48f, d * 2, dye);
                    if (clan == 2)
                        Rod(jamb + Up * 2.4f, jamb + Up * 4.3f + z * l.Door * 1.24f, .2f, .007f, rope);
                }
                if (tower)
                {
                    Box(a + Up * (h - 1.85f) + z * i * d, w0 * 2, .97f, .18f, dye);
                    Box(a + Up * (h - 1.85f) + x * i * w0, .18f, .97f, d * 2, wood);
                }
            }
            if (tower)
            {
                Box(a + Up * (h - 2.32f), w0 * 2 + .6f, .28f, d * 2 + .6f, wood);
                for (int j = 0; j < 13; j++)
                    Box(a + Up * (.33f + j * .43f) + z * d, 1.3f, .12f, .15f, rope);
                for (int j = -1; j <= 1; j += 2)
                    Box(a + Up * 2.8f + z * d + x * j * .64f, .14f, 5.6f, .18f, wood);
            }
            else if (!stall)
            {
                Box(a - z * l.Door * d + Up * h * .5f, w0 * 2, h, .28f, wall);
                Box(a + z * l.Door * d + Up * (h + 2.56f) * .5f, 2.88f, h - 2.56f, .29f, wall);
                Box(a + z * l.Door * d + Up * 2.64f, w0 * 2, .23f, .39f, wood);
                if (close)
                {
                    for (int i = -1; i <= 1; i += 2)
                    {
                        P lamp = a + z * l.Door * (d + .31f) + x * i * 1.91f + Up * 2.35f;
                        Box(lamp, .33f, .51f, .33f, C(0xffcd69));
                        Box(lamp + Up * .28f, .42f, .09f, .42f, wood);
                        Box(a - z * l.Door * (d - .94f) + x * i * (w0 - 1.21f) + Up * .39f, 1.85f, .71f, 1.29f, wood);
                    }
                }
            }
            else
            {
                Box(a + Up * .54f, 5.4f, 1.02f, 1.18f, wood);
                Box(a + Up * 1.06f, 5.7f, .13f, 1.45f, rope);
                for (int k = 0; k < 6; k++)
                {
                    P wares = a + x * (k - .5f * 5) * .81f + Up * 1.22f;
                    Rod(wares - Up * .09f, wares + Up * .14f, .22f, .33f, wall);
                    Rock(wares + Up * .18f, .25f, Shade(k % 2 == 0 ? 0xc94129 : 0x98b54b, q));
                }
            }
            P roof = a + Up * h;
            float rise = stall ? 1.26f : clan == 2 ? 4.71f : hall ? 4.18f : 2.86f;
            if (clan == 1 || clan == 3 && tower)
            {
                float radius = Sqrt(w0 * w0 + d * d) + .55f;
                Rod(roof, roof + Up * rise, radius, .14f, dye, 12);
                Rod(roof + Up * rise * .41f, roof + Up * (rise + 1), radius * .76f, .07f, Shade(clan == 1 ? 0x6da541 : 0x888ada, q), 12);
                if (close && clan == 1)
                    for (int k = 0; k < 16; k++)
                    {
                        P frond = roof + Flat(Dir(k * Tau / 16) * (radius - .25f));
                        Rod(frond, frond - Up * (1.18f + .53f * Sin(k)) + x * Sin(time + k) * .14f, .176f, .023f, dye);
                    }
            }
            else
            {
                float ridge = clan == 2 ? .4f : w0 * .87f;
                P peak = roof + Up * rise;
                for (int i = -1; i <= 1; i += 2)
                {
                    P side = roof + z * i * (d + .69f);
                    Cloth(side - x * (w0 + .65f), side + x * (w0 + .65f), peak + x * ridge, peak - x * ridge, dye);
                    Cloth(roof + x * i * (w0 + .65f) - z * (d + .69f), roof + x * i * (w0 + .65f) + z * (d + .69f), peak + x * i * ridge, peak + x * i * ridge, wall);
                    if (close)
                        for (int course = 0; course < 5; course++)
                        {
                            float t0 = course / 5f, t1 = (course + .93f) / 5f;
                            P low = P.Lerp(side, peak, t0) + Up * .035f, high = P.Lerp(side, peak, t1) + Up * .035f;
                            float lowW = (w0 + .65f) * (1 - t0) + ridge * t0;
                            float highW = (w0 + .65f) * (1 - t1) + ridge * t1;
                            Cloth(low - x * lowW, low + x * lowW, high + x * highW, high - x * highW,
                                Shade(stall ? 0xa69a6b : clan == 2 ? 0x725349 : 0x7d7763, q, .83f + .17f * Rand(course, clan, w.Seed)));
                        }
                    Box(side, w0 * 2 + 1.4f, .21f, .22f, wood);
                    for (int j = -4; j <= 4; j++)
                    {
                        P low = side + x * j * (w0 + .65f) / 4, high = peak + x * j * ridge / 4;
                        Rod(low, high, .092f, .086f, stall ? rope : wood);
                        if (clan == 2 && j % 2 == 0)
                            Rod(low, low + z * i * .64f + Up * 1.57f, .17f, .009f, rope);
                    }
                }
                Box(peak, 2 * ridge + .49f, .31f, .29f, wood);
            }
            if (tower || hall)
            {
                P mast = roof + Up * rise;
                Rod(mast, mast + Up * 3, .1f, .075f, wood);
                for (int i = 0; i < 8; i++)
                    Box(mast + Up * (2.18f - i * .043f) + x * i * .28f + z * .16f * Sin(time * 3 - i * .68f), .32f, 1.37f - .054f * i, .12f, i == 2 ? rope : dye);
            }
        }
        void VillageCraft(Site s, P a, Color wood, Color gold)
        {
            Color trail = Shade(s.Clan switch
            {
                1 => 0x938955,
                2 => 0xad704b,
                3 => 0x79675f,
                _ => 0xc99c6b
            }, s.Pos);
            Rod(a + Up * .023f, a + Up * .03f, 7.37f, 7.37f, trail, 28);
            for (int i = -1; i <= 1; i += 2)
            {
                P walk = a + P.UnitZ * i * 14.8f;
                Box(walk + Up * .009f, 4.2f, .021f, 16.9f, trail);
                for (int k = 0; k < 8; k++)
                {
                    P stone = walk + P.UnitZ * (k * 2 - 7) + P.UnitX * (k % 2 == 0 ? 2.16f : -2.16f);
                    Oval(stone, P.UnitZ, .316f, .192f, .35f, Shade(0x756b62, s.Pos));
                }
                if (s.Clan == 0)
                {
                    for (int j = -1; j <= 1; j += 2)
                    {
                        P e = a + P.UnitZ * j * 5.2f + P.UnitX * i * 7;
                        for (int k = 0; k < 3; k++)
                        {
                            P keg = e + P.UnitZ * (k - 1) * 1.21f;
                            Rod(keg, keg + Up * 1.35f, .48f, .5f, wood, 10);
                            Rod(keg + Up * .27f, keg + Up * .36f, .51f, .51f, gold, 10);
                            Rod(keg + Up * 1.09f, keg + Up * 1.18f, .54f, .54f, gold, 10);
                        }
                    }
                    P last = a + P.UnitX * i * 11 + P.UnitZ * i * 4.8f + Up * 4.6f;
                    for (int j = 1; j <= 18; j++)
                    {
                        float x = j / 18f;
                        P point = a + P.UnitX * i * (11 - 22 * x) + P.UnitZ * i * 4.8f + Up * (4.6f - Sin(x * PI) * 1.3f);
                        Rod(last, point, .033f, .033f, wood);
                        if (i == 1)
                        {
                            P tip = (point + last) / 2 - Up * .83f + P.UnitZ * Sin(time * 4 + j) * .21f;
                            Cloth(last, point, tip, tip, j % 3 == 0 ? C(Mint) : j % 3 == 1 ? C(Gold) : C(0xe85232));
                        }
                        last = point;
                    }
                }
                else if (s.Clan == 1)
                {
                    for (int j = -1; j <= 1; j += 2)
                    {
                        P bed = a + P.UnitX * i * 8.15f + P.UnitZ * j * 5.9f;
                        Box(bed, 3.8f, .42f, 5.5f, wood);
                        for (int k = 0; k < 15; k++)
                        {
                            P stem = bed + new P(k % 3 - 1, .37f, k / 3 - 2);
                            Rock(stem, .5f, Shade(k % 2 == 0 ? 0x5aab46 : 0x327143, s.Pos));
                            Rock(stem + Up * .459f, .157f, k % 2 == 0 ? C(0xf06353) : C(Gold));
                        }
                    }
                }
                else if (s.Clan == 2)
                {
                    for (int j = -1; j <= 1; j += 2)
                    {
                        P drum = a + P.UnitX * i * 8 + P.UnitZ * j * 6.6f;
                        Rod(drum, drum + Up * 1.52f, .68f, .96f, wood, 10);
                        Rod(drum + Up * 1.53f, drum + Up * 1.64f, 1, 1, gold, 10);
                        for (int k = 0; k < 7; k++)
                        {
                            P spear = drum + P.UnitX * i * 1.67f + P.UnitZ * (k - 3) * .51f;
                            float h = 3.73f - .38f * Abs(k - 3);
                            Rod(spear, spear + Up * h, .087f, .068f, wood);
                            Rod(spear + Up * h, spear + Up * (h + .67f), .196f, .003f, C(White), 5);
                        }
                    }
                }
                else
                {
                    for (int j = -1; j <= 1; j += 2)
                    {
                        P rack = a + P.UnitX * i * 8.5f + P.UnitZ * j * 5.6f;
                        for (int k = -1; k <= 1; k += 2)
                            Box(rack + Up * 1.49f + P.UnitZ * k * 2.15f, .235f, 3.4f, .235f, wood);
                        Box(rack + Up * 2.97f, .21f, .23f, 5, wood);
                        for (int k = -2; k <= 2; k++)
                        {
                            P hook = rack + Up * 2.96f + P.UnitZ * k * .78f;
                            P end = hook - Up * (1.15f + .26f * Sin(k)) + P.UnitX * .16f * Sin(time * 2 + k);
                            Rod(hook, end, .025f, .034f, gold);
                            Oval(end, P.UnitZ, .171f, .55f, .29f, Shade(0xbabde3, s.Pos));
                            Rod(end + Up * .36f, end + Up * .7f, .032f, .281f, Shade(0x585177, s.Pos), 4);
                        }
                    }
                }
            }
        }

        void DistrictView(Site s)
        {
            foreach (var l in s.Lots)
                if (Visible(l.Center, 10))
                    Pavilion(l, s.Clan);
            P a = Ground(s.Pos);
            Color wood = Shade(0x653d2f, s.Pos), gold = Shade(0xffbe66, s.Pos);
            VillageCraft(s, a, wood, gold);
            // Центральные проходы на юге и севере всегда свободны.
            for (int side = -1; side <= 1; side += 2)
            {
                P gate = a + P.UnitZ * side * 22;
                for (int j = -1; j <= 1; j += 2)
                {
                    P p = gate + P.UnitX * j * 4.4f;
                    Rod(p - Up, p + Up * 5.2f, .45f, .29f, wood);
                    Rock(p + Up * 5.42f, .39f, C(s.Clan == 3 ? Mint : Gold));
                    if (s.Clan == 2)
                        for (int k = 0; k < 16; k++)
                        {
                            P stake = p + P.UnitX * j * k * .94f;
                            Rod(stake - Up, stake + Up * 3.4f, .48f, .4f, wood, 5);
                            Rod(stake + Up * 3.4f, stake + Up * (4.4f + .39f * Sin(k)), .4f, .01f, gold, 5);
                        }
                    if (s.Clan == 1)
                        for (int k = 1; k < 5; k++)
                            Rock(p + Up * (4.7f + k * .29f) - P.UnitX * j * .77f * k, 1.44f, Shade(0x4d8739, s.Pos));
                }
                Box(gate + Up * 4.42f, 10.84f, .47f, .71f, wood);
                if (s.Clan == 3)
                    for (int k = -3; k <= 3; k++)
                        Rod(gate + Up * 4.6f + P.UnitX * k, gate + Up * (7.6f - Abs(k) * .71f) + P.UnitX * k, .29f, .062f, gold);
                if (s.Clan == 0)
                    for (int k = -5; k <= 5; k++)
                        Box(gate + Up * 4 + P.UnitX * .7f * k, .67f, 1.2f - .54f * Abs(Sin(k)), .17f, k % 2 == 0 ? gold : Shade(0xd15d2f, s.Pos));
            }
        }

        void Structure(Hut h)
        {
            V q = h.Pos;
            P a = Ground(q);
            switch (h.Type)
            {
                case 0:
                    Fire(q, h.Timer > 0);
                    break;
                case 1:
                    for (int i = -8; i <= 8; i++)
                    {
                        P t = a + (h.Side ? P.UnitZ : P.UnitX) * i * .36f;
                        Rod(t - Up * .76f, t + Up * 3.4f, .24f, .2f, Shade(i % 2 == 0 ? 0x73432a : 0x965537, q));
                        Rod(t + Up * 3.4f, t + Up * (4 + .12f * Sin(i)), .2f, .007f, Shade(0xffcc82, q));
                    }
                    break;
                case 2:
                    Pavilion(Shelter(q), -1);
                    break;
                case 3:
                    for (int i = 0; i < 8; i++)
                        Rod(a + Flat(Dir(i * PI / 4) * .74f), a + Flat(Dir(i * PI / 4) * 1.18f, 1.04f), .21f, 0, Shade(0xdcc494, q));
                    break;
                case 4:
                    Box(a, 4.24f, .44f, 3.8f, Shade(0x643823, q));
                    for (int i = 0; i < 20; i++)
                    {
                        P bed = a + new P((i % 5 - 2) * .79f, .27f, (i / 5 - 1.5f) * .82f);
                        Rock(bed, .15f + Sat(h.Timer / 45) * .26f, Shade(0x63ac42, q));
                        if (h.Timer > 45)
                            Rock(bed + Up * .35f, .142f, Shade(0xff753e, q));
                    }
                    break;
                case 5:
                    Rod(a - Up * .42f, a + Up * 1.27f, 1.58f, 1.53f, Shade(0x858580, q), 12);
                    Rod(a + Up * 1.27f, a + Up * 1.3f, 1.19f, 1.19f, C(0x3e95ab));
                    for (int i = -1; i <= 1; i += 2)
                        Box(a + P.UnitX * i * 1.4f + Up * 1.92f, .24f, 4, .28f, Shade(0x69402c, q));
                    Rod(a + Up * 3.76f, a + Up * 5.13f, 2.52f, .13f, Shade(0x328c92, q), 8);
                    Rod(a + Up * 2.08f, a + Up * 3.82f, .032f, .032f, C(Gold));
                    Rod(a + Up * 1.84f, a + Up * 2.26f, .26f, .34f, Shade(0xaf6b3f, q));
                    break;
            }
        }
        // Мелкая живность без коллизий. Траектории привязаны к миру и общим часам.
        void Flutter()
        {
            if (detail == 0 || w.Weather >= 2)
                return;
            int x = (int)Floor(me.Pos.X / 10), z = (int)Floor(me.Pos.Y / 10);
            for (int i = x - 3; i <= x + 3; i++)
                for (int j = z - 3; j <= z + 3; j++)
                {
                    float seed = Rand(i, j, w.Seed + 365);
                    V center = new V(i + .5f, j + .5f) * 10;
                    if (!Visible(center, 4) || D(center, me.Pos) > 27)
                        continue;
                    int zone = w.Zone(center);
                    if (zone is not (1 or 5 or 6 or 7))
                        continue;
                    float phase = seed * Tau + w.Time * .69f;
                    V q = center + Dir(phase) * 2 + Dir(phase * 2.7f);
                    P a = Ground(q) + Up * (1.16f + .33f * Sin(phase * 4));
                    if (w.Night || zone == 7)
                    {
                        if (Sin(phase * 3) > .12f)
                            Rock(a, .037f, zone == 7 ? C(Mint) : C(0xffed75));
                    }
                    else if (seed < .49f)
                    {
                        P right = Flat(Dir(phase)), f = P.Cross(Up, right);
                        Rod(a - f * .056f, a + f * .056f, .015f, .012f, C(Ink), 4);
                        for (int side = -1; side <= 1; side += 2)
                        {
                            P wing = a + right * side * .108f + Up * .089f * Sin(time * 17 + phase);
                            Rod(a, wing, .018f, .063f, C(seed < .22f ? 0xff822c : 0x61ceff), 4);
                        }
                    }
                }
        }

        void Critter(Mob m)
        {
            V q = m.Pos;
            P foot = Ground(q), f = Flat(Dir(m.Yaw)), r = P.Cross(f, Up);
            bool rabbit = m.Kind == 4, shell = m.Kind == 5, fox = m.Kind == 6;
            float k = rabbit ? .55f : shell ? .64f : fox ? .78f : 1.04f;
            float gait = m.Motion * Sin(m.Stride);
            float windUp = Sin(Sat(m.Wind / .52f) * PI);
            float lunge = Sin(m.Pounce * PI);
            float breath = Sin(time * 3 + q.X) * .013f;
            P motion = Motion(WalkMotion, Cycle(m.Stride)) * m.Motion;
            P b = foot + Up * k * ((shell ? .28f : .56f) + (rabbit ? .23f * Abs(gait) : 0) + breath - .087f * windUp)
                + f * (.226f * lunge - .128f * windUp) + PoseOffset(motion, r, Up, f) * k;
            Color paint = Shade(rabbit ? (w.Zone(q) == 3 ? 0xfffaf8 : 0xe1b99a) : shell ? 0x8cb049 : fox ? 0xe76328 : 0x754334, q);
            Color cream = Shade(shell ? 0xebd675 : rabbit ? 0xfff1de : fox ? 0xffe6bb : 0xe69d7c, q), dark = Shade(0x332139, q);
            Shadow(foot, k * .65f);
            CharacterPart(ShellMesh, b, f, (shell ? .55f : .40f) * k, (shell ? .30f : .37f) * k, .64f * k, shell ? Shade(0x2d6851, q) : paint);
            if (shell)
            {
                for (int j = 0; j < 6; j++)
                {
                    P scute = b + (Flat(Dir(j * PI / 3) * .295f) + Up * .156f) * k;
                    Oval(scute, f, .177f * k, .083f * k, .195f * k, Shade(0x62913b, q));
                }
                Oval(b + Up * .246f * k, f, .21f * k, .063f * k, .22f * k, Shade(0xb7bd42, q));
            }
            P h = b + (f * .608f + Up * ((shell ? .034f : .238f) + (-.111f * windUp + .176f * lunge + .032f * Sin(time * 4 + q.Y)))) * k;
            CharacterPart(HelmetMesh, h, f, (shell ? .28f : .40f) * k, (shell ? .25f : .39f) * k, (shell ? .26f : .39f) * k, paint);
            if (!shell)
            {
                Oval(h + (f * .258f - Up * .09f) * k, f, .191f * k, .147f * k, .19f * k, cream);
                Oval(h + (f * .425f - Up * .04f) * k, f, .092f * k, .058f * k, .053f * k, dark);
                P tail = b + (-f * .56f + Up * .1f) * k;
                if (fox)
                {
                    P tip = tail + (-f * .78f + Up * .34f + r * .18f * Sin(time * 5)) * k;
                    Rod(tail, tip, .11f * k, .206f * k, paint);
                    Rod(tip, tip - f * .325f * k + Up * .17f * k, .205f * k, .025f, cream);
                }
                else
                    Rock(tail, .14f * k, cream);
            }
            for (int i = -1; i <= 1; i += 2)
            {
                P eye = h + (f * (shell ? .253f : .365f) + r * i * (shell ? .14f : .212f) + Up * .08f) * k;
                Lens(eye, f, (shell ? .095f : .136f) * k, C(m.Kind == 7 ? 0xffc28e : 0xfff2d5), 1, -.16f * i);
                if (!shell)
                {
                    P ear = h + (r * i * .174f + Up * .203f) * k;
                    P end = ear + (r * i * .085f + Up * (rabbit ? .59f : .27f) - f * (.05f + .065f * gait)) * k;
                    Rod(ear, end, .118f * k, (rabbit ? .074f : .005f) * k, paint);
                    if (rabbit)
                    {
                        Rock(end, .074f * k, paint);
                        Rod(ear + f * .102f * k, end + f * .06f * k, .065f * k, .038f * k, Shade(0xff9a94, q));
                    }
                    if (m.Kind == 7)
                    {
                        P fang = h + (f * .31f + r * i * .18f - Up * .155f) * k;
                        Rod(fang, fang + (Up * .235f + f * .092f) * k, .064f * k, .001f, C(White));
                    }
                }
                for (int j = -1; j <= 1; j += 2)
                {
                    P hip = b + (r * i * (shell ? .385f : .212f) + f * j * .342f) * k;
                    P paw = hip + (r * i * (shell ? .158f : .033f) + f * .132f * gait * i * j - Up * (shell ? .19f : .46f)) * k;
                    paw += Up * k * (shell ? .044f : .15f) * Max(0, i * j * Cos(m.Stride)) * m.Motion;
                    Limb(hip, paw, j * f + Up * .3f, (shell ? .3f : .537f) * k, .113f * k, paint, paint);
                    Oval(paw, f, .111f * k, .098f * k, .147f * k, rabbit || shell ? cream : dark);
                }
            }
            if (m.Wind > 0)
                DrawCircle3D(foot + Up * .12f, 2.6f, P.UnitX, 90, C(0xff6639));
            if (D(q, me.Pos) < 10 && m.Hp < m.MaxHp)
                Labels.Add((q, k * 1.72f, m.Hp.ToString(), Gold));
        }
        // Два звена одинаковой длины с управляемой плоскостью сгиба.
        P Limb(P start, P end, P bend, float length, float width, Color upper, Color lower)
        {
            P axis = end - start;
            float d = Max(.001f, axis.Length());
            axis /= d;
            bend -= axis * P.Dot(bend, axis);
            if (bend.LengthSquared() < .0001f)
                bend = P.Cross(axis, Up);
            if (bend.LengthSquared() < .0001f)
                bend = P.UnitX;
            P joint = (start + end) * .5f + P.Normalize(bend) * Sqrt(Max(0, length * length - d * d)) * .5f;
            Rod(start, joint, width, width * .78f, upper);
            Rod(joint, end, width * .83f, width * .56f, lower);
            if (P.DistanceSquared(joint, Eye) < 240)
                Rock(joint, width * .81f, upper);
            return joint;
        }
        void Resident(Site s, Villager n, int id)
        {
            V q = n.Pos;
            float dist = D(me.Pos, q);
            if (!Visible(q, 3))
                return;
            int clan = s.Clan, style = (id + clan) % 4;
            bool guard = id < 5, alert = guard && w.Enemy(s) && w.Mode > 0, near = dist < 15;
            float t = time + id * 1.98f;
            float size = style switch
            {
                0 => 1.09f,
                1 => .94f,
                2 => 1.025f,
                _ => .98f
            };
            if (n.Elite)
                size *= 1.155f;
            float build = style switch
            {
                0 => 1.18f,
                1 => .88f,
                2 => .94f,
                _ => 1.06f
            };
            float stride = n.Motion * Sin(n.Phase), bounce = Abs(Cos(n.Phase)) * n.Motion;
            float charge = Sat(n.Wind / (n.Elite ? .28f : .39f)), thrust = n.Wind > 0 ? Pow(1 - charge, 4) : Sat((n.Cool - (n.Elite ? .58f : .95f)) / .24f);
            float flinch = Sat(n.Recoil / .36f), rest = Sin(t * 2.9f);
            float yaw = n.Yaw + .073f * Sin(t * 1.7f) * (1 - n.Motion);
            P a = Ground(q), f = Flat(Dir(yaw)), r = P.Cross(f, Up);
            P hip = a + Up * ((.94f + .055f * bounce - .095f * charge) * size) + r * .039f * stride;
            P chest = hip + Up * (.518f + .017f * rest) * size + f * (.084f * n.Motion + .24f * thrust - .18f * flinch) + r * .019f * rest;
            P movement = Motion(WalkMotion, Cycle(n.Phase)) * n.Motion;
            P h = chest + Up * (.319f * size) + f * (.024f + .041f * n.Motion) + PoseOffset(movement, r, Up, f) * .45f;
            Color dye = Shade(clan switch
            {
                0 => 0xff992f,
                1 => 0x299566,
                2 => 0xc63623,
                _ => 0x7266d9
            }, q);
            Color skin = Shade(style switch
            {
                0 => 0xb56545,
                1 => 0xd68958,
                2 => 0x995035,
                _ => 0xc07653
            }, q);
            Color fiber = Shade(style % 2 == 0 ? 0x50342e : 0x814530, q), pale = Shade(0xffdfac, q), hair = Shade(id == 6 ? 0xa9a5a1 : 0x201c24, q), ink = C(0x1d1521);
            Shadow(a + Up * .032f, .46f);
            if (n.Elite)
            {
                for (int j = -2; j <= 2; j++)
                {
                    P horn = h + Up * .135f + r * j * .074f;
                    Rod(horn, horn + Up * (.47f - .068f * Abs(j)) + r * j * .085f, .081f, .002f, C(Gold), 5);
                }
                Labels.Add((q, 2.96f, "Вожак", Gold));
            }
            Rod(hip, chest, .175f * build, .252f * build, style == 1 ? dye : fiber, 10);
            Rod(chest, h, .119f, .113f, skin);
            Rod(hip - Up * (style == 3 ? .39f : .225f), hip + Up * .04f, .296f * build, .196f * build, dye, 10);
            Rod(hip, hip + Up * .083f, .216f * build, .213f * build, hair);
            CharacterPart(ShellMesh, (hip + chest) * .5f, f, .28f * build, .33f, .223f, dye);
            CharacterPart(HelmetMesh, h, f, .292f, .286f, .235f, skin);
            CharacterPart(HelmetMesh, h + Up * .156f - f * .082f, f, .30f, .17f, .192f, hair);
            if (dist < 29)
            {
                Rod(chest + Up * .098f, chest + Up * .148f, .162f, .149f, dye);
                Rod(hip + f * .195f - r * .108f, chest + f * .204f + r * .139f, .037f, .053f, pale);
                if (style == 0)
                {
                    for (int j = -2; j <= 2; j++)
                        Oval(h + Up * .282f + f * .07f * j, f, .055f, .151f - .015f * Abs(j), .073f, dye);
                }
                else if (style == 1)
                {
                    Rock(h + Up * .311f - f * .089f, .122f, hair);
                    Rod(h + Up * .237f - f * .066f, h + Up * .27f - f * .066f, .108f, .102f, dye);
                }
                else if (style == 2)
                {
                    for (int j = -2; j <= 2; j++)
                    {
                        P braid = h - f * .14f + r * .067f * j;
                        Rod(braid, braid - Up * .44f - f * .13f + r * .048f * stride, .061f, .028f, hair);
                    }
                }
                else
                    Oval(h - Up * .159f + f * .094f, f, .157f, .154f, .137f, hair);
                if (clan == 2 || clan == 3 && guard)
                {
                    Oval(h + f * .126f, f, .208f, .217f, .102f, clan == 2 ? pale : dye);
                    Rod(h + f * .211f + Up * .166f, h + f * .242f - Up * .089f, .031f, .013f, clan == 2 ? dye : pale);
                }
                else
                    Rod(h + Up * .103f, h + Up * .148f, .226f, .217f, dye);
                for (int side = -1; side <= 1; side += 2)
                {
                    P ear = h + r * side * .199f;
                    Rock(ear, .047f, skin);
                    Rock(ear - Up * .064f, .028f, pale);
                    if (clan == 1 || clan == 3)
                    {
                        P plume = ear + Up * .09f;
                        Rod(plume, plume + r * side * .133f + Up * (.334f + .063f * Sin(t)) - f * .12f, .068f, .006f, clan == 1 ? dye : pale, 5);
                    }
                    P eye = h + f * .243f + r * side * .113f + Up * .035f;
                    float open = Sin(t * 1.81f) > .989f ? .13f : 1;
                    Lens(eye, f, .092f, Shade(clan == 2 ? 0xffc38d : 0xffefd7, q), open, .16f * Sin(t));
                    if (near)
                    {
                        Rod(eye + Up * .046f - r * side * .043f, eye + Up * .064f + r * side * .062f, .017f, .012f, ink);
                        for (int j = 0; j < 2; j++)
                            Rod(eye - Up * (.057f + j * .042f), eye + r * side * .073f - f * .039f - Up * (.04f + j * .043f), .019f, .014f, j == 0 ? dye : pale);
                        P pad = chest + r * side * .235f * build;
                        for (int j = 0; j < 4; j++)
                            Rod(pad + f * (j - 1.5f) * .059f, pad + r * side * .132f - Up * (.147f + .032f * Sin(j)) + f * (j - 1.5f) * .087f, .054f, .021f, clan == 1 ? dye : pale, 5);
                    }
                }
                if (near)
                {
                    Oval(h + f * .245f - Up * .043f, f, .041f, .06f, .046f, skin);
                    Oval(h + f * .238f - Up * .122f, f, .064f, .018f + .013f * thrust, .022f, ink);
                    for (int j = -3; j <= 3; j++)
                        Rock(chest + f * (.248f * build - .007f * j * j) + r * .058f * j - Up * (.164f - .035f * Abs(j)), .032f, j == 0 ? dye : pale);
                }
            }
            for (int i = -1; i <= 1; i += 2)
            {
                float phase = stride * i, lift = Max(0, i * Cos(n.Phase)) * n.Motion;
                P boot = a + r * i * .155f + f * phase * .324f + Up * (.108f + .167f * lift);
                P knee = Limb(hip + r * i * .131f, boot, f, .953f * size, .116f * build, fiber, skin);
                Rod(P.Lerp(knee, boot, .44f), boot, .094f, .079f, fiber);
                Oval(boot + f * .056f, f, .091f, .081f, .163f, fiber);
                P shoulder = chest + r * i * .252f * build + f * .072f * phase;
                P hand = shoulder + r * i * .118f + f * (.117f - .21f * phase) - Up * (.601f + .026f * rest);
                if (i == 1 && guard)
                    hand += Up * (.25f + charge * .32f + thrust * .14f) + f * (.116f - .39f * charge + .49f * thrust);
                else if (!guard && n.Cargo > 0)
                    hand = chest + f * .352f + r * i * .263f - Up * .216f;
                else if (!guard && i == 1 && dist < 5 && !n.Moving)
                    hand += Up * .91f + r * .16f * Sin(time * 7);
                Rock(shoulder, .118f * build, dye);
                P elbow = Limb(shoulder, hand, r * i * .5f - f - Up * .45f, .717f * size, .093f * build, skin, skin);
                Rod(P.Lerp(elbow, hand, .49f), P.Lerp(elbow, hand, .87f), .078f, .067f, dye);
                Rock(hand, .078f, skin);
                if (guard && i == 1)
                {
                    P shaft = P.Normalize(Up * (1 - thrust * .98f) + f * (.31f + thrust * .94f) - r * .095f * stride);
                    P end = hand + shaft * 1.26f;
                    Rod(hand - shaft * .76f, end, .031f, .024f, fiber);
                    Rod(end, end + shaft * .288f, .092f, .002f, pale, 5);
                    Rod(end - shaft * .17f, end, .042f, .037f, dye);
                }
            }
            if (n.Cargo > 0 && !guard)
                Rod(chest + f * .34f - Up * .39f, chest + f * .34f - Up * .095f, .182f, .279f, Shade(0xd08b41, q));
            if (n.Wind > 0)
                DrawCircle3D(a + Up * .1f, 3.35f, P.UnitX, 90, C(0xff502c));
            if (dist < 9)
            {
                string task = n.Goal switch
                {
                    Routine.Gather => "собирает припасы",
                    Routine.Deliver => "несёт припасы",
                    Routine.Patrol => "обходит лагерь",
                    Routine.Meet => "у костра",
                    Routine.Chase => "в погоне",
                    _ => "отдыхает"
                };
                Labels.Add((q, 2.35f * size, alert ? $"{n.Name} • {n.Hp} • {task}" : n.Name + " • " + task, w.Banner(s)));
            }
        }

        void Camp(Site s)
        {
            int hue = s.Clan switch
            {
                1 => 1,
                2 => 0,
                3 => 3,
                _ => 2
            };
            Color cloth = Shade(Palette[hue], s.Pos);
            P pole = Ground(s.Pos + new V(2, 0));
            Rod(pole, pole + Up * 4.25f, .095f, .052f, Shade(0x754926, s.Pos));
            Rock(pole + Up * 4.31f, .139f, C(w.Banner(s)));
            for (int j = 0; j < 7; j++)
            {
                P panel = pole + Up * (3.52f - j * .035f) + new P(.122f * j, 0, Sin(time * 3 - j * .7f) * .1f);
                Box(panel, .143f, .88f - j * .043f, .094f, j == 3 ? C(White) : cloth);
            }
            Labels.Add((s.Pos, 5, Clans[s.Clan], w.Banner(s)));
            for (int j = 0; j < s.People.Count; j++)
                if (s.People[j].Rest <= 0)
                    Resident(s, s.People[j], j);
        }

        void CrystalCave(Vault cave)
        {
            V q = cave.Pos;
            if (D(q, me.Pos) > range + 49)
                return;
            int color = cave.Style switch
            {
                0 => 0x58ffdc,
                1 => 0xff9b54,
                _ => 0xb891ff
            };
            Color shine = C(color), rock = Shade(cave.Style switch
            {
                0 => 0x304559,
                1 => 0x653a41,
                _ => 0x484267
            }, q);
            // Та же функция расстояния, что формирует ложе, задаёт контур и высоту свода.
            P Roof(V at, bool high)
            {
                float field = cave.Field(at);
                float ripple = Sin(at.X * 1.17f) * Cos(at.Y * .83f);
                float h = w.TunnelFloor(cave, at) + 5.2f + 1.9f * Sat(field / 9) + .82f * ripple;
                if (high)
                    h += 3.8f + 2.55f * Cos(at.X * .27f) * Sin(at.Y * .22f) + 5 * Sat((q.Y - at.Y + 20) / 42);
                return Flat(at, h);
            }
            for (int i = -34; i < 34; i += 2)
                for (int j = -38; j < 22; j += 2)
                {
                    V at = q + new V(i, j);
                    if (!Visible(at, 9) || cave.Field(at + V.One) < -5.3f)
                        continue;
                    V b = at + new V(0, 2), c = at + new V(2, 2), d = at + new V(2, 0);
                    float salt = Rand(i, j, cave.Noise);
                    Cloth(Roof(at, false), Roof(b, false), Roof(c, false), Roof(d, false), Shade(0x40344c, at, .74f + salt * .4f));
                    Cloth(Roof(at, true), Roof(b, true), Roof(c, true), Roof(d, true), Shade(0x63586a, at, .81f + salt * .34f));
                    if (j == 20)
                        Cloth(Roof(b, false), Roof(c, false), Roof(c, true), Roof(b, true), Shade(0x51465c, at, .75f + salt * .45f));
                    if (salt < .19f)
                    {
                        P point = Roof(at, false);
                        Rod(point + Up * .44f, point - Up * (.45f + salt * 9), .63f, .021f, rock, 6);
                    }
                    if (salt > .68f && cave.Field(at) is > 1.2f and < 3.9f)
                    {
                        P pt = Ground(at);
                        for (int k = -1; k <= 1; k++)
                        {
                            P tip = pt + new P(.49f * k, k == 0 ? 1.45f : .88f, .16f * k);
                            Rod(pt - Up * .34f, tip, .23f, .13f, shine, 5);
                            Rod(tip, tip + Up * .25f, .13f, .001f, C(White), 5);
                        }
                    }
                }

            if (cave.Id == 2)
                return;
            if (Visible(cave.Mouth, 6) && w.Inside(me.Pos) == null)
                Labels.Add((cave.Mouth, 3.2f, "Вход в пещеру", 0xbf96ff));
            for (int i = 0; i < 2; i++)
            {
                V qChest = cave.Chest(i);
                if (!Visible(qChest, 4))
                    continue;
                P chest = Ground(qChest);
                bool opened = cave.ChestOpened(i);
                Box(chest + Up * .25f, 1.05f, .5f, .73f, Shade(0x865331, qChest));
                Box(chest + Up * (opened ? .81f : .55f) + (opened ? new P(0, 0, -.33f) : P.Zero),
                    1.09f, opened ? .53f : .12f, opened ? .13f : .77f, Shade(0xc28849, qChest));
                if (!opened)
                    Box(chest + new P(0, .51f, .38f), .22f, .21f, .06f, C(Gold));
            }
            P altar = Ground(cave.Altar);
            Rod(altar - Up * .34f, altar + Up * .48f, 1.79f, 1.48f, rock, 9);
            Rod(altar + Up * .48f, altar + Up * .63f, 1.47f, 1.47f, cave.Ready > w.Time ? rock : shine, 9);
            if (cave.Ready <= w.Time)
            {
                P gem = altar + Up * (1.97f + .21f * Sin(time * 3));
                CharacterPart(CrystalMesh, gem, Flat(Dir(time * .62f)), .60f, .88f, .58f, shine);
                CharacterPart(CrystalMesh, gem - Up * .35f + Flat(Dir(time * .62f + PI / 2)) * .39f,
                    Flat(Dir(-time * .45f)), .28f, .53f, .27f, C(0xcdf9e7));
                for (int j = 0; j < 10; j++)
                    Rock(gem + Flat(Dir(j * 2.4f + time) * 1.47f, Sin(j + time)), .06f, shine);
            }
        }
        void Myth(Mob m)
        {
            V q = m.Pos;
            P a = Ground(q), f = Flat(Dir(m.Yaw)), r = P.Cross(f, Up);
            bool dragon = m.Kind == 9;
            float warn = Sat(m.Wind / (dragon ? 1.52f : 1.04f)), swing = Sin(m.Pounce * PI);
            float walk = m.Motion * Sin(m.Stride), breath = Sin(time * 2.6f + q.X);
            Color bone = Shade(0xffdfae, q), spark = C(m.Wind > 0 ? 0xff5423 : 0xffb52b);
            Shadow(a, dragon ? 2.5f : 1.48f);
            if (!dragon)
            {
                Color moss = Shade(0x617b48, q), stone = Shade(0x48515a, q), skin = Shade(0x7d9773, q);
                P b = a + Up * (2.12f + .073f * breath + .156f * Abs(walk) - .37f * swing) + f * .34f * swing;
                CharacterPart(ShellMesh, b, f, 1.12f, 1.32f, .94f, skin);
                Rod(b - Up * 1.13f, b - Up * .64f, 1.09f, 1.04f, Shade(0x5e3b2b, q));
                Rod(b - Up * .77f, b - Up * .56f, 1.12f, 1.12f, stone);
                P h = b + Up * .99f + f * .716f;
                CharacterPart(HelmetMesh, h, f, .83f, .75f, .66f, moss);
                Oval(h + f * .45f - Up * .23f, f, .57f, .34f, .364f, skin);
                Oval(h + f * .68f + Up * .056f, f, .259f, .187f, .214f, moss);
                for (int side = -1; side <= 1; side += 2)
                {
                    P eye = h + r * side * .32f + f * .637f + Up * .175f;
                    Lens(eye, f, .215f, side < 0 ? spark : Shade(0xffeab3, q), .82f, -.19f * side);
                    Rod(eye + Up * .078f - r * side * .153f, eye + Up * .213f + r * side * .293f, .098f, .14f, stone);
                    P tooth = h + f * .68f - Up * .317f + r * side * .37f;
                    Rod(tooth, tooth + Up * .37f + r * side * .081f, .127f, .007f, bone);
                    P hip = b + r * side * .584f - Up * .69f;
                    P foot = a + r * side * .678f + f * walk * side * .48f + Up * (.25f + .18f * Max(0, side * Cos(m.Stride)) * m.Motion);
                    Limb(hip, foot, f, 1.52f, .451f, moss, skin);
                    Oval(foot, f, .461f, .31f, .684f, stone);
                    P shoulder = b + r * side * 1.03f + Up * .69f;
                    Rock(shoulder, .69f, stone);
                    for (int i = 0; i < 4; i++)
                        Rock(shoulder + Up * .48f + f * (i * .27f - .4f), .32f, moss);
                    float lift = side == 1 && m.Wind > 0 ? Sin((1 - warn) * PI * .74f) : 0;
                    P hand = shoulder + r * side * .72f + f * (.67f - .42f * walk * side + swing) + Up * (-1.56f + lift * 3.1f);
                    Limb(shoulder, hand, r * side - f, 2.09f, .473f, skin, moss);
                    Rock(hand, .481f, stone);
                    if (side == 1)
                    {
                        P tip = hand + Up * (.82f + lift - .93f * swing) + f * 1.45f;
                        Rod(hand, tip, .174f, .154f, Shade(0x70442d, q));
                        Rock(tip, .726f, stone);
                        Rod(tip - Up * .53f, tip + Up * .53f, .571f, .561f, moss, 5);
                    }
                }
                if (m.Wind > 0 || swing > 0)
                    for (int j = 0; j < 36; j++)
                    {
                        V at = q + Dir(j * Tau / 36) * (m.Wind > 0 ? 5.4f : 5.4f * (1 - m.Pounce));
                        Rock(Ground(at) + Up * .15f, .127f + .16f * swing, spark);
                    }
            }
            else
            {
                Color hide = Shade(0x8c293a, q), scale = Shade(0x39263f, q), wing = Shade(0xdf583a, q);
                float flap = Sin(time * 4.8f);
                P stroke = Motion(SwimMotion, Cycle(time * 4.8f));
                float rise = 2.79f + .42f * flap + stroke.Y * 1.8f - .98f * swing;
                P b = a + Up * rise;
                CharacterPart(ShellMesh, b, f, 1.13f, .92f, 1.92f, hide);
                Oval(b - Up * .46f + f * .26f, f, .82f, .62f, 1.54f, Shade(0xe4a158, q));
                P neck = b + f * 1.36f, head = neck + f * 1.46f + Up * (.46f + warn * .7f);
                Rod(neck, head, .739f, .485f, hide);
                CharacterPart(HelmetMesh, head, f, .82f, .75f, .72f, hide);
                Oval(head + f * .65f - Up * .11f, f, .49f, .31f, .69f, hide);
                Oval(head + f * .63f - Up * (.39f + .32f * swing), f, .45f, .152f, .635f, scale);
                P tail = b - f * 1.32f;
                for (int i = 0; i < 9; i++)
                {
                    P end = tail - f * .614f + r * .22f * Sin(time * 3 - i * .41f) + Up * .14f * Sin(time * 2 - i * .31f);
                    Rod(tail, end, .591f - .06f * i, .531f - .06f * i, hide);
                    Rod(tail, tail + Up * (1.19f - .105f * i) - f * .37f, .256f - .02f * i, .002f, scale);
                    tail = end;
                }
                for (int side = -1; side <= 1; side += 2)
                {
                    P eye = head + r * side * .49f + f * .645f + Up * .215f;
                    Lens(eye, f, .245f, spark, .8f + .2f * warn, -.13f * side);
                    P horn = head + Up * .4f + r * side * .43f;
                    Rod(horn, horn + Up * .73f - f * .947f + r * side * .34f, .206f, .004f, bone);
                    for (int j = 0; j < 4; j++)
                    {
                        P fang = head + f * (.58f + .16f * j) + r * side * .354f - Up * .255f;
                        Rod(fang, fang - Up * .26f, .081f, .003f, bone);
                    }
                    P elbow = b + r * side * 2.78f + Up * (1.59f + flap) + f * .56f;
                    P tip = elbow + r * side * 3.74f + Up * (flap * 2.16f - .47f) - f * .55f;
                    Rod(b, elbow, .357f, .216f, scale);
                    Rod(elbow, tip, .22f, .054f, scale);
                    P last = tip;
                    for (int j = 1; j <= 4; j++)
                    {
                        P edge = P.Lerp(tip, b - f * 1.33f, j / 4f) - f * Sin(j * .78f) * 2.21f - Up * .49f;
                        Cloth(elbow, last, edge, elbow, wing);
                        Rod(elbow, edge, .09f, .035f, scale);
                        last = edge;
                    }
                    Cloth(elbow, last, b, elbow, hide);
                    for (int j = -1; j <= 1; j += 2)
                    {
                        P hip = b + f * j * .956f + r * side * .71f;
                        P claw = hip - Up * 1.19f + f * .32f;
                        Limb(hip, claw, -f, 1.43f, .262f, hide, scale);
                        Rod(claw, claw + f * .37f - Up * .12f, .134f, .006f, bone);
                    }
                }
                if (m.Wind > 0)
                    for (int j = -1; j <= 1; j += 2)
                        for (int i = 1; i <= 21; i++)
                            Rock(Ground(q + Dir(m.Yaw + j * .42f) * i) + Up * .21f, .141f, spark);
                if (m.Pounce > 0)
                    for (int i = 0; i < 32; i++)
                    {
                        float t = (i + time * 44) % 32 / 32;
                        P at = P.Lerp(head + f * 1.3f, a + f * 22, t) + r * Sin(i * 13) * t * 2.4f;
                        Rock(at, (.4f + 1.65f * t) * swing + .09f, C(i % 2 == 0 ? 0xff611d : 0xffda49));
                    }
            }
            Labels.Add((q, dragon ? 5.83f : 4.53f, Beasts[m.Kind] + "   " + m.Hp, m.Wind > 0 ? 0xff7855 : Gold));
        }

        void Animal(Mob m)
        {
            if (m.Kind >= 8)
            {
                Myth(m);
                return;
            }
            if (m.Kind >= 4)
            {
                Critter(m);
                return;
            }
            V q = m.Pos;
            P root = Ground(q);
            P f = Flat(Dir(m.Yaw)), right = P.Cross(f, Up);
            float k = m.Boss ? 2.45f : 1;
            Shadow(root, k * .79f);
            Color fur = Shade(m.Kind switch
            {
                0 => 0xb97342,
                1 => 0x493546,
                2 => 0x462e55,
                _ => 0x166775
            }, q);
            Color glow = C(m.Wind > 0 ? 0xffb12d : m.Kind == 2 ? 0xff5d92 : 0x62eee1);
            float leap = Sin(m.Pounce * PI);
            float wind = Sin(PI * Sat(m.Wind / (m.Boss ? (m.Hp < m.MaxHp / 2 ? .55f : .95f) : .55f)));
            float recoil = Sat(m.Stun * 3);
            P body = root + Up * k * (.88f + .035f * Sin(time * 4 + q.X) + .073f * m.Motion * Abs(Sin(m.Stride)) - .125f * wind - .25f * recoil)
                + f * k * (.28f * leap - .19f * wind) - right * .092f * Sin(m.Stride) * m.Motion;
            CharacterPart(ShellMesh, body, f, .486f * k, .505f * k, .76f * k, fur);
            Color muzzle = Shade(m.Kind == 0 ? 0xffcd86 : 0x211e36, q);
            Oval(body - f * .693f * k + Up * .166f * k, f, .124f * k, .173f * k, .156f * k, muzzle);
            P head = body + (f * (.61f + .17f * leap) + Up * (.3f + .37f * wind - .18f * leap + .052f * Sin(m.Stride) * m.Motion) + right * .067f * Sin(time * 2.7f)) * k;
            CharacterPart(HelmetMesh, head, f, .54f * k, .47f * k, .464f * k, fur);
            Oval(head + (f * .374f - Up * .131f) * k, f, .242f * k, .18f * k, .151f * k, muzzle);
            Oval(head + (f * .51f - Up * .066f) * k, f, .097f * k, .068f * k, .05f * k, C(0x231e35));
            for (int i = -1; i <= 1; i += 2)
            {
                P eye = head + (f * .447f + right * .219f * i + Up * .088f) * k;
                Lens(eye, f, (i == -1 && m.Kind == 2 ? .178f : .154f) * k,
                    m.Kind == 0 ? C(0xffefd8) : glow, .91f + .09f * leap, -.18f * i);
                P ear = head + (right * i * .442f + Up * .228f) * k;
                Oval(ear, f, .156f * k, .18f * k, .09f * k, fur);
                Oval(ear + f * .058f * k, f, .096f * k, .12f * k, .054f * k, m.Kind == 0 ? C(0xff9273) : glow);
                if (m.Kind != 0)
                {
                    P fang = head + (f * .451f - Up * .16f + right * i * .162f) * k;
                    Rod(fang, fang - Up * .216f * k, .064f * k, .003f, C(0xffedc1));
                }
                P horn = head + right * .23f * i * k;
                Rod(horn, horn + (right * i * .24f + Up * (m.Boss ? 1 : .6f)) * k, .15f * k, .01f, Shade(0xfde5b1, q));
                for (int j = -1; j <= 1; j += 2)
                {
                    P hip = body + (right * i * .22f + f * .39f * j) * k;
                    float footPhase = m.Stride + (i * j < 0 ? PI : 0);
                    P paw = root + (right * i * .24f + f * (.39f * j + .252f * m.Motion * Sin(footPhase)) + Up * (.12f + .217f * m.Motion * Max(0, Cos(footPhase)))) * k;
                    Limb(hip, paw, f * j, .88f * k, .168f * k, fur, fur);
                    Oval(paw, f, .128f * k, .118f * k, .175f * k, C(0x2d233a));
                }
            }
            if (m.Kind != 0)
                for (int i = 0; i < 5; i++)
                {
                    P spike = body + f * k * (i * .19f - .45f);
                    Rod(spike, spike + (Up * (.69f + .18f * Sin(i)) - f * .25f) * k, .16f * k, 0, glow);
                }
            if (m.Wind > 0)
                DrawCircle3D(root + Up * .1f, m.Boss ? (m.Hp < m.MaxHp / 2 ? 5 : 3.6f) : 2, P.UnitX, 90, C(0xff5634));
            if (D(q, me.Pos) < 24)
                Labels.Add((q, 2.05f * k, m.Hp.ToString() + (m.Wind > 0 || m.Wave || m.Trial ? "  !" : ""), m.Kind == 0 ? 0xffeda3 : 0xff9780));
        }
        public static P Gesture(int pose, float t, int side)
        {
            float s = Sin(t * 8), c = Cos(t * 8);
            return pose switch
            {
                0 => new(side * .34f, .25f * s, .1f),
                1 => new(side * c * .29f, .92f + s * .25f * side, 0),
                2 => new(-side * .2f, side == 1 ? .17f * s : .52f, .2f),
                3 => new(0, -.22f, .22f),
                4 => new(side * .5f, -.5f, 0),
                5 => new(-side * .11f, side == 1 ? .7f : -.15f, -.05f),
                6 => new(side * .49f, .4f + s * .1f, .1f),
                _ => new(0, .35f, .38f)
            };
        }
        void Human(Player p, bool npc = false)
        {
            V q = p.Pos;
            P f = Flat(p.Face), r = P.Cross(f, Up);
            int pose = p.Anim > 0 ? p.Pose : -1;
            P a = Ground(q) + Up * (p.Y + (p.Duck ? -.42f : pose == 7 ? -.29f + .3f * Sin(time * 7) : pose == 0 ? .12f * Abs(Sin(time * 6)) : 0));
            Shadow(Ground(q), .42f);
            Color shirt = Shade(Palette[p.Hue], q), pants = Shade(0x293848, q);
            if (p.Raft)
                a = Flat(q, Wave(q) + .225f);
            if (p.Swim)
            {
                P neck = Flat(q, Wave(q) + .08f) + PoseOffset(Motion(SwimMotion, Cycle(p.Stroke)), r, Up, f);
                Hood(p, neck + Up * (.23f + .05f * Cos(p.Stroke * 2)), f, r, shirt, npc);
                Rod(neck, neck - f * .79f - Up * .16f, .31f, .2f, shirt);
                for (int i = -1; i <= 1; i += 2)
                {
                    P wrist = neck + r * i * .48f + f * .56f * Sin(p.Stroke) * i + Up * .23f * Cos(p.Stroke) * i;
                    Limb(neck + r * i * .17f, wrist, r * i + Up, .77f, .114f, shirt, pants);
                    P knee = neck - f * .79f + r * i * .15f - Up * .19f;
                    Limb(knee, knee - f * .611f + Up * .138f * i * Sin(p.Stroke * 2), -Up, .73f, .12f, pants, pants);
                    Rock(wrist, .14f, pants);
                }
                return;
            }
            if (p.Down > 0 || pose == 4)
            {
                for (int side = -1; side <= 1; side += 2)
                {
                    P ankle = a + Up * .12f - f * 1.18f + r * side * .17f;
                    Limb(a + Up * .22f - f * .52f + r * side * .12f, ankle, Up, .71f, .12f, pants, pants);
                    Rock(ankle, .136f, pants);
                    P wrist = a + Up * .14f + r * side * .51f - f * .061f;
                    Limb(a + Up * .23f + f * .42f + r * side * .21f, wrist, r * side, .61f, .113f, shirt, pants);
                    Rock(wrist, .14f, pants);
                }
                Rod(a + Up * .2f - f * .68f, a + Up * .2f + f * .5f, .19f, .32f, shirt);
                Hood(p, a + Up * .34f + f * .72f, f, r, shirt, npc);
                return;
            }
            float motion = p.Moving ? 1 : 0;
            float attack = Sin(PI * Sat(p.Swing / .32f));
            P strike = Motion(StrikeMotion, 1 - Sat(p.Swing / .32f));
            P gait = Motion(p.Moving ? p.Duck ? SneakMotion : WalkMotion : IdleMotion,
                Cycle(p.Moving ? p.Walk : time * 2.6f + q.X));
            float prep = Max(Sat(p.Hold), Sat(p.StrikeWind * 5));
            int weapon = p.Job != 0 && w.Nearby(p) is Node active ? w.Tool(active) : p.Weapon;
            a += PoseOffset(gait + strike * .24f, r, Up, f) - Up * (.089f * prep);
            P shoulder = a + Up * (1.17f + .027f * Sin(time * 4 + q.X)) + f * (pose == 3 ? .45f : 0);
            P core = shoulder - Up * .276f;
            CharacterPart(ShellMesh, core - f * .275f, f, .326f, .371f, .205f, pants);
            CharacterPart(ShellMesh, core, f, .388f, .449f, .34f, p.Bag[13] > 0 ? Shade(0x91a7bc, q) : shirt);
            if (p.Wears(3) || p.Wears(4))
            {
                bool fire = p.Wears(3);
                Color metal = C(fire ? 0x863538 : 0x243b69), rim = C(fire ? 0xff9f30 : 0x4af2ed);
                CharacterPart(ShellMesh, core, f, .414f, .457f, .359f, metal);
                for (int side = -1; side <= 1; side += 2)
                {
                    P pad = shoulder + r * side * .357f;
                    Rod(pad - Up * .067f, pad + Up * .107f, .217f, .121f, metal, 7);
                    Rod(pad - Up * .068f, pad - Up * .036f, .221f, .216f, rim, 7);
                    if (fire)
                        Rod(pad + Up * .081f, pad + Up * .289f + r * (side * .09f), .09f, .003f, rim, 6);
                }
            }
            Rod(core - Up * .18f, core - Up * .09f, .35f, .37f, pants);
            Rod(shoulder - Up * .052f, shoulder + Up * .086f, .345f, .313f, pants);
            Rod(shoulder + Up * .025f, shoulder + Up * .066f, .349f, .34f, Shade(0xffba39, q));
            P badge = core + f * .322f;
            Rod(badge, badge + f * .031f, .113f, .102f, pants);
            Rock(badge + f * .036f, .059f, C(p.Lamp ? 0xfffcd3 : Mint));
            Hood(p, shoulder + Up * .386f, f, r, shirt, npc);
            for (int i = -1; i <= 1; i += 2)
            {
                float step = p.Moving ? .24f * Sin(p.Walk) * i : 0;
                P boot = a + r * i * .2f + f * step + Up * (.14f + Max(0, step * .42f));
                if (p.Duck)
                    boot += Up * .42f;
                else if (pose == 7)
                    boot += Up * (.29f - .3f * Sin(time * 7));
                boot += Up * (.102f * Max(0, i * Cos(p.Walk)) * motion + (p.Y > .16f ? .104f : 0));
                Limb(a + Up * .75f + r * i * .155f, boot, f, .71f, .143f, pants, pants);
                CharacterPart(ShellMesh, boot + f * .072f, f, .171f, .143f, .241f, pants);
                Rod(boot + Up * .114f, boot + Up * .196f, .152f, .136f, shirt);

                P g = pose < 0 ? new P(0, 0, -step) : Gesture(pose, time, i) * Sat(p.Anim * 4) * Sat((3.5f - p.Anim) * 5);
                P hand = shoulder + r * (i * .37f + g.X) + Up * (g.Y - .37f) + f * (.27f + g.Z + (p.Swing > 0 ? .48f : 0));
                hand -= f * (p.Swing > 0 ? .48f : 0);
                if (p.Hauling)
                    hand = shoulder + f * .62f + r * i * .36f - Up * .36f;
                else if (p.Block)
                    hand = shoulder + f * .42f + r * i * .178f + Up * .07f;
                else if (i == 1)
                    hand += PoseOffset(strike, r, Up, f) + (Up * .35f - f * .24f) * prep;
                P arm = shoulder + r * i * .326f - Up * .092f - f * .31f * step;
                Rock(arm, .158f, shirt);
                P elbow = Limb(arm, hand, r * i - f - Up, .557f, .12f, shirt, shirt);
                Rod(P.Lerp(elbow, hand, .32f), P.Lerp(elbow, hand, .76f), .103f, .094f, pants);
                Rock(hand, .15f, pants);
                Rock(hand - r * i * .108f + Up * .058f, .077f, Shade(0xffb14d, q));
                Bracer(p, elbow, hand);
                if (i == 1 && !p.Hauling && weapon == 0 && p.Blade > 0)
                    DungeonBlade(hand, Up * (.69f - attack * .92f) + f * (.46f + .58f * attack), r, p.Blade, 1.35f);
                if (i == 1 && !p.Hauling && weapon > 0)
                {
                    P tip = hand + Up * (.75f - attack * .83f) + f * (.28f + .47f * attack - .55f * prep);
                    HeldEquipment(weapon, hand, tip, r, 1.25f, prep);
                }
            }
        }
        void HeldEquipment(int item, P grip, P tip, P side, float scale, float charge)
        {
            P axis = P.Normalize(tip - grip);
            side = P.Normalize(side - axis * P.Dot(axis, side));
            Color gripColor = C(0x44332f), metal = C(0xa6c6bd), brace = C(0xc68a54);
            void Part(CharacterMesh mesh, P center, P edge, P up, P dimensions, Color tint) =>
                MeshPart(mesh, center, edge, up, P.Cross(edge, up), dimensions * scale, tint);
            if (item == 11)
            {
                for (int i = -1; i <= 1; i += 2)
                {
                    P limb = axis * i;
                    Part(BowMesh, grip + limb * (.235f * scale), side * i, limb, new P(.17f, .24f, .032f), brace);
                    P nock = grip + limb * (.468f * scale) + side * (i * .06f * scale);
                    DrawLine3D(nock, grip + P.Cross(side, axis) * ((.083f + .22f * charge) * scale), C(0xf2dfac));
                }
                Rod(grip - axis * (.077f * scale), grip + axis * (.077f * scale), .035f * scale, .035f * scale, gripColor, 8);
                return;
            }
            Rod(grip - axis * (.15f * scale), tip, .032f * scale, .023f * scale, gripColor, 8);
            for (int i = 0; i < 4; i++)
            {
                P ring = grip + axis * ((i * .036f - .064f) * scale);
                Rod(ring, ring + axis * (.016f * scale), .037f * scale, .036f * scale, C(i % 2 == 0 ? 0x876b56 : 0x73604b), 8);
            }
            Rod(tip - axis * (.07f * scale), tip + axis * (.036f * scale), .048f * scale, .041f * scale, brace, 8);
            switch (item)
            {
                case 9:
                    Part(HarpoonMesh, tip + axis * (.14f * scale), side, axis, new P(.079f, .17f, .043f), metal);
                    break;
                case 10:
                    Part(AxeMesh, tip - side * (.087f * scale), axis, -side, new P(.109f, .134f, .045f), metal);
                    break;
                case 21:
                    for (int i = -1; i <= 1; i += 2)
                        Part(PickMesh, tip + side * (i * .095f * scale), axis * i, -side * i, new P(.072f, .126f, .045f), metal);
                    break;
            }
        }
        void DungeonBlade(P hand, P aim, P side, int kind, float size)
        {
            P dir = P.Normalize(aim);
            P edge = P.Normalize(side - dir * P.Dot(dir, side));
            P normal = P.Cross(edge, dir);
            bool hook = kind == 2;
            Color vein = C(hook ? 0x43f4eb : 0xffb54a), metal = C(hook ? 0x6694af : 0x797599);
            P H(float t) => hand + size * dir * t;
            MeshPart(RelicMesh, H(.47f), edge, dir, normal, new P(hook ? .085f : .114f, .36f, .029f) * size, metal);
            Rod(H(.21f) + normal * (.03f * size), H(.72f) + normal * (.017f * size), .012f * size, .003f * size, vein, 6);
            Rod(H(-.16f), H(.115f), .034f * size, .027f * size, C(0x302337), 8);
            Rock(H(-.16f), .047f * size, vein);
            for (int i = -1; i <= 1; i += 2)
            {
                P guard = H(.115f) + edge * (i * .136f * size);
                Rod(H(.115f), guard, .051f * size, .029f * size, C(Gold), 6);
                Rod(guard, guard + dir * (.064f * size), .029f * size, .003f, vein, 6);
            }
        }
        void Bracer(Player hero, P elbow, P hand)
        {
            int kind = hero.Wears(3) ? 3 : hero.Wears(4) ? 4 : 0;
            if (kind == 0)
                return;
            for (int j = 0; j < 3; j++)
            {
                P a = P.Lerp(elbow, hand, .21f + j * .145f), b = P.Lerp(elbow, hand, .345f + j * .145f);
                Rod(a, b, .115f - j * .008f, .097f - j * .008f, C(kind == 3 ? 0x85352c : 0x26416d), kind == 3 ? 6 : 9);
                Rod(a, P.Lerp(a, b, .22f), .117f - j * .008f, .113f - j * .008f, C(kind == 3 ? 0xff9632 : 0x51f6db), 8);
            }
        }


        void Hands(P look)
        {
            P r = P.Normalize(P.Cross(look, Up)), u = P.Cross(r, look);
            float beat = Sat(me.Swing / .32f);
            float swing = Sin(PI * beat), wind = Max(Sat(me.Hold), Sat(me.StrikeWind * 5)) + .46f * Sin(PI * Sat((beat - .64f) / .36f));
            P gait = Motion(me.Swim ? SwimMotion : me.Moving ? me.Duck ? SneakMotion : WalkMotion : IdleMotion,
                Cycle(me.Swim ? me.Stroke : me.Moving ? me.Walk : time * 2.6f));
            P strike = Motion(StrikeMotion, 1 - beat);
            int weapon = me.Job != 0 && w.Nearby(me) is Node current ? w.Tool(current) : me.Weapon;
            foreach (int i in new[] { -1, 1 })
            {
                P g = me.Anim > 0 ? Gesture(me.Pose, time, i) * .24f : P.Zero;
                P hand = Eye + look * (.53f + g.Z + swing * .17f) + r * (i * .29f + g.X - i * (me.Block ? .2f : swing * .12f)) + u * (-.24f + g.Y + (me.Block ? .16f : 0) + .017f * Sin(me.Walk) + swing * .11f);
                hand += PoseOffset(gait * .38f + (i == 1 ? strike * .54f : P.Zero), r, u, look);
                if (i == 1)
                    hand += u * .081f * wind - look * .105f * wind + r * .061f * wind;
                if (me.Swim)
                {
                    float t = me.Stroke + i * PI * .5f;
                    hand = Eye + look * (.57f + .31f * Sin(t)) + r * i * (.34f + .12f * Cos(t)) - u * (.24f + .13f * Cos(t));
                }
                P sleeve = Eye + r * i * .24f - u * .34f + look * .12f;
                Color coat = Shade(Palette[me.Hue], me.Pos), glove = Shade(0x323048, me.Pos);
                Rod(sleeve, hand, .098f, .063f, coat);
                Rod(P.Lerp(sleeve, hand, .62f), P.Lerp(sleeve, hand, .8f), .083f, .076f, glove);
                Rod(P.Lerp(sleeve, hand, .68f), P.Lerp(sleeve, hand, .733f), .084f, .082f, C(Gold));
                P handFacing = Flat(Unit(new V(look.X, look.Z)));
                CharacterPart(ShellMesh, hand, handFacing, .081f, .075f, .097f, glove);
                CharacterPart(HelmetMesh, hand + u * .048f - r * i * .025f, handFacing, .058f, .033f, .074f, coat);
                Rock(hand - r * i * .065f + u * .012f, .039f, glove);
                if (i < 0)
                {
                    P watch = P.Lerp(sleeve, hand, .697f) + u * .074f;
                    Rod(watch, watch + u * .013f, .04f, .039f, glove);
                    Rod(watch + u * .014f, watch + u * .016f, .031f, .03f, C(Mint));
                }

                Bracer(me, sleeve, hand);
                if (i == 1 && weapon == 0 && me.Blade > 0 && !me.Swim)
                    DungeonBlade(hand, look * (.63f + swing * .44f) + u * (.65f - swing * .99f) - r * (.15f + swing * .65f), r, me.Blade, .86f);
                if (i < 0 || weapon == 0 || me.Swim)
                    continue;
                P tip = hand + look * (weapon == 9 ? .98f : .26f) + u * (.42f - swing * .43f) - r * swing * .26f - look * .135f * wind + u * .094f * wind;
                HeldEquipment(weapon, hand, tip, r, 1, wind);
            }
        }
        void CrawlArch(V point)
        {
            P a = Ground(point);
            Color stone = Shade(0x74756a, point), rubble = Shade(0x4b554b, point);
            for (int side = -1; side <= 1; side += 2)
            {
                P foot = a + P.UnitX * (side * 1.29f);
                CharacterPart(ShellMesh, foot + Up * .62f, -P.UnitZ, .35f, .72f, .72f, stone);
                Rock(foot + P.UnitX * side * .30f + Up * .20f, .29f, rubble);
            }
            CharacterPart(ShellMesh, a + Up * 1.48f, -P.UnitZ, 1.42f, .20f, .75f, stone);
            if (D(point, me.Pos) < 9)
                Labels.Add((point, 1.94f, "Низкий проход • Ctrl", 0x98d9bd));
        }
        void DrawProp(CarryProp prop)
        {
            P front = Flat(Dir(prop.Yaw));
            P side = P.Cross(front, Up);
            P a = Ground(prop.Pos) + Up * (prop.Y + .36f);
            Color wood = Shade(0xae8051, prop.Pos), brace = Shade(0x545848, prop.Pos);
            if (prop.Kind == 1)
            {
                Rod(a - Up * .33f, a + Up * .33f, .30f, .30f, wood, 12);
                foreach (float height in new[] { -.23f, .23f })
                    Rod(a + Up * height, a + Up * (height + .065f), .32f, .32f, brace, 12);
                return;
            }
            if (prop.Kind == 2)
            {
                Rod(a - front * .42f - Up * .18f, a + front * .42f - Up * .18f, .17f, .13f, wood, 9);
                Rod(a + front * .39f - Up * .18f, a + front * .43f - Up * .18f, .12f, .12f, C(0xd5a063), 9);
                return;
            }
            CharacterPart(ShellMesh, a, front, .40f, .34f, .34f, wood);
            for (int i = -1; i <= 1; i += 2)
            {
                P rail = a + side * (i * .27f) + front * .31f;
                Rod(rail - Up * .24f, rail + Up * .23f, .038f, .038f, brace, 4);
                Rod(rail - Up * .19f, rail - Up * .19f - front * .60f, .032f, .032f, brace, 4);
            }
        }
        void CarryHands(P look)
        {
            var prop = w.Props.FirstOrDefault(item => item.Holder == me.Name);
            if (prop == null)
                return;
            P side = P.Normalize(P.Cross(look, Up));
            P toward = Flat(me.Face);
            P center = Ground(prop.Pos) + Up * (prop.Y + .24f);
            Color fabric = Shade(Palette[me.Hue], me.Pos), grip = Shade(0x293848, me.Pos);
            for (int i = -1; i <= 1; i += 2)
            {
                P forearm = Eye + look * .37f + side * (.33f * i) - Up * .31f;
                P hand = center + side * (i * (prop.Kind == 1 ? .27f : .37f)) - toward * .23f;
                Rod(forearm, hand, .094f, .061f, fabric);
                CharacterPart(ShellMesh, hand, toward, .077f, .073f, .10f, grip);
            }
        }
        public void Draw(World map, Player player, float yaw, float pitch, bool title)
        {
            w = map;
            me = player;
            Labels.Clear();
            time = (float)GetTime();
            forward = Dir(yaw);
            range = (detail == 0 ? 74 : detail == 1 ? 112 : 148) * (w.Weather == 1 ? .56f : 1);
            float daylight = Sat(.48f + 1.15f * Sin((w.Hour - 6) * PI / 12));
            light = .21f + .79f * daylight;
            if (w.Weather >= 2)
                light *= .79f;
            fog = Mix(C(0x17293e), C(w.Weather == 0 ? 0xffebbc : 0xb6c4c6), daylight);
            Color sky = Mix(C(0x08112c), C(w.Weather == 0 ? 0x479cbd : 0x647e91), daylight);
            int local = w.Zone(me.Pos);
            if (w.Inside(me.Pos) != null)
            {
                fog = C(0x242039);
                sky = C(0x13182a);
                light = me.Lamp ? .93f : .56f;
                range = 50;
            }
            if (local == 5)
            {
                range *= .67f;
                fog = Mix(fog, C(0x9ebfb2), daylight * .75f);
                sky = Mix(sky, C(0x567776), daylight * .66f);
            }
            if (local == 2)
            {
                light *= .81f;
                fog = Mix(fog, C(0x84a8a2), daylight * .58f);
            }
            if (local == 4)
            {
                sky = Mix(sky, C(0xb7664c), daylight * .64f);
                fog = Mix(fog, C(0xffb875), daylight * .6f);
            }
            if (local == 3)
            {
                fog = Mix(fog, C(0xd9eeff), daylight * .88f);
                range *= .8f;
            }
            if (title)
            {
                sky = C(0x465180);
                fog = C(0xffbf89);
            }
#if GODOT_PORT
            Raylib.SetSky(sky, fog);
#else
            DrawRectangleGradientV(0, 0, 1280, 405, sky, fog);
            DrawRectangle(0, 405, 1280, 315, fog);
#endif
            P look = Flat(forward * Cos(pitch), Sin(pitch));
            Eye = Flat(me.Pos, Max(w.Land(me.Pos), -.35f) + me.Y + (me.Down > 0 || me.Anim > 0 && me.Pose == 4 ? .44f : me.Duck ? 1.06f : 1.62f));
            if (me.Flying)
                Eye = Flat(me.Pos, w.Land(me.Pos) + me.Y + 1.62f);
            else if (me.Swim)
                Eye = Flat(me.Pos, .41f + Wave(me.Pos) + .045f * Sin(me.Stroke));
            else if (me.Raft)
                Eye = Flat(me.Pos, 1.71f + Wave(me.Pos));
            else if (w.Land(me.Pos) < 0)
                Eye = Flat(me.Pos, Max(.46f, 1.62f + w.Land(me.Pos)) + me.Y);
            Cam = new()
            {
                Position = Eye,
                Target = Eye + look,
                Up = Up,
                FovY = fov,
                Projection = CameraProjection.Perspective
            };
            BeginMode3D(Cam);
            P sun = title ? Eye + Flat(new V(-.32f, 1) * 175, 42) : Eye + Flat(new V(.59f, -.85f) * 180, 50 + 60 * Sin((w.Hour - 8) * .22f));
            Rock(sun, 16, C(w.Night ? 0xe5edff : 0xffefb5));
            SetShaderValue(facets, GetShaderLocation(facets, "origin"), Eye, ShaderUniformDataType.Vec3);
            // Учитываем плоскости отсечения после переноса начала координат в камеру.
            double near = Rlgl.GetCullDistanceNear(), far = Rlgl.GetCullDistanceFar();
            SetShaderValue(facets, GetShaderLocation(facets, "depthOffset"), (float)(-2 * near * far / (far - near)), ShaderUniformDataType.Float);
            BeginShaderMode(facets);
            Horizon();
            Terrain();
            Debris();
            if (w.Round > 0 && D(w.Circle, me.Pos) < range + 26)
                for (int j = 0; j < 90; j++)
                {
                    P beacon = Ground(w.Circle + Dir(j * Tau / 90) * 26);
                    Rod(beacon, beacon + Up * (1 + .28f * Sin(time * 4 + j)), .094f, .024f, C(Mint));
                }
            foreach (var ruin in w.Remains())
                Forgotten(ruin);
            foreach (var v in w.Vaults)
                CrystalCave(v);
            Flutter();
            foreach (var n in w.Nodes(me.Pos, (int)range / 5 + 1))
                if (Visible(n.Pos, 4))
                    Tree(n);
            foreach (var s in w.Sites)
                if (D(s.Pos, me.Pos) < range + 180)
                {
                    DistrictView(s);
                    Fire(s.Pos, true);
                    Camp(s);
                }
            foreach (var h in w.Huts)
                if (!title && Visible(h.Pos, 4))
                    Structure(h);
            foreach (V gap in w.CrawlGaps())
                if (Visible(gap, 3))
                    CrawlArch(gap);
            foreach (var prop in w.Props)
                if (Visible(prop.Pos, 3))
                    DrawProp(prop);
            foreach (var t in w.Drops)
                if (Visible(t.Pos))
                {
                    P pack = Ground(t.Pos) + Up * .32f;
                    P front = Flat(Dir(t.Pos.X));
                    CharacterPart(ShellMesh, pack, front, .37f, .32f, .25f, Shade(0x976441, t.Pos));
                    CharacterPart(HelmetMesh, pack + front * .19f - Up * .10f, front, .29f, .19f, .10f, Shade(0xc38d56, t.Pos));
                    P across = P.Cross(front, Up);
                    for (int i = -1; i <= 1; i += 2)
                    {
                        P strap = pack + across * (i * .17f) + front * .28f;
                        Rod(strap - Up * .19f, strap + Up * .18f - front * .05f, .026f, .023f, C(0x423e31));
                        Rock(strap, .047f, C(Gold));
                    }
                    Labels.Add((t.Pos, 1, "Рюкзак", 0xffd388));
                }
            foreach (var m in w.Mobs)
                if (Visible(m.Pos, 4))
                    Animal(m);
            foreach (var o in w.Party)
                if (o != me && Visible(o.Pos, 2))
                {
                    Human(o);
                    Labels.Add((o.Pos, o.Swim || o.Raft ? (o.Swim ? .86f : 2.3f) - w.Land(o.Pos) : 2.3f + o.Y, o.Name + (o.Bite > 0 ? " • Акула!" : o.Down > 0 ? " • E • помощь" : o.Talk > 0 ? " • голос" : ""), 0x71ffd5));
                }
            if (D(me.Pos, Beach) < range)
            {
                P wreck = Ground(Beach + new V(12, 9));
                for (int i = 0; i < 5; i++)
                    Box(wreck + Up * (.35f * i), 15 + i * 1.24f, .45f, 4 + i * .92f, Shade(i == 4 ? 0xb54229 : 0x71412d, Beach));
                Rod(wreck, wreck + new P(1, 13, 0), .35f, .18f, C(0x583524));
                Box(wreck + new P(3, 10, 0), 4.65f, 4.25f, .08f, C(0xd65237));
            }
            if (title)
            {
                light = 1;
                var doll = mannequin;
                doll.Pos = me.Pos + forward * 2.35f + new V(-forward.Y, forward.X) * 1.23f;
                doll.Y = Eye.Y - 1.42f - w.Land(doll.Pos);
                doll.Yaw = yaw + PI + .27f + .22f * Sin(time * .84f);
                P basePt = Flat(doll.Pos, Eye.Y - 1.42f);
                Rod(basePt - Up * .15f, basePt, .67f, .71f, C(0x302a41), 40);
                Rod(basePt - Up * .089f, basePt - Up * .067f, .706f, .71f, C(Mint), 40);
                Rod(basePt, basePt + Up * .01f, .653f, .653f, C(0x536076), 40);
                Human(doll);
            }
            if (!title && me.Bite <= 0)
            {
                if (me.Hauling)
                    CarryHands(look);
                else
                    Hands(look);
            }
            EndShaderMode();
            EndMode3D();
            if ((w.Weather >= 2 || local == 3) && local != 7)
                for (int i = 0; i < 350; i++)
                {
                    int x = (int)((Rand(i, 1, 8) * 1280 + time * 73) % 1280), y = (int)((Rand(i, 2, 4) * 720 + time * (w.Weather == 4 || local == 3 ? 90 : 620)) % 720);
                    if (w.Weather == 4 || local == 3)
                        DrawCircle(x, y, 2, C(0xffffff, 180));
                    else
                        DrawLine(x, y, x - 2, y - 13, C(0xb9e8ff, 122));
                }
        }
    }
    static Font font, heavy;
    const int White = 0xf1eddd, Gold = 0xe9a960, Mint = 0x98d9bd, Gray = 0xb9c9bd, Ink = 0x152522;
    const int Seam = 0x405d51, PanelFill = 0x253a32;
    static void Plate(int x, int y, int width, int height, int color, int alpha)
    {
        if (width <= 0 || height <= 0)
            return;
        int cut = Math.Min(8, Math.Min(width, height) / 3);
        Color fill = C(color, alpha);
        DrawRectangle(x + cut, y, width - cut * 2, height, fill);
        DrawRectangle(x, y + cut, cut, height - cut, fill);
        DrawRectangle(x + width - cut, y, cut, height - cut, fill);
        DrawTriangle(new V(x + cut, y), new V(x, y + cut), new V(x + cut, y + cut), fill);
        DrawTriangle(new V(x + width - cut, y + height - cut), new V(x + width - cut, y + height), new V(x + width, y + height - cut), fill);
    }
    static bool Press(int key) => IsKeyPressed((K)key);
    static bool Held(int key) => IsKeyDown((K)key);
    static bool Click => IsMouseButtonPressed(MouseButton.Left);
    static void Rect(int x, int y, int w, int h, int col, int alpha = 255) => DrawRectangle(x, y, w, h, C(col, alpha));
    static void Txt(string s, int x, int y, int size = 19, int col = White, bool center = false, bool bold = false)
    {
        Font f = bold ? heavy : font;
        float dx = center ? MeasureTextEx(f, s, size, 0).X * .5f : 0;
        DrawTextEx(f, s, new V(x - dx, y), size, 0, C(col));
    }
    static bool Button(string s, int x, int y, int w, int h = 38, bool primary = false)
    {
        bool over = CheckCollisionPointRec(GetMousePosition(), new Rectangle(x, y, w, h));
        int bg = over ? Mint : primary ? Gold : PanelFill;
        Plate(x, y, w, h, bg, over || primary ? 255 : 238);
        if (!over && !primary)
            Rect(x + 10, y + h - 2, w - 20, 1, Seam);
        Txt(s, x + w / 2, y + (h - 20) / 2, 19, over || primary ? Ink : White, true, primary);
        return over && Click;
    }
    static readonly string folder = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "LostEden");
    // Процедурный прибой, ночной гул, дождь и короткие сигналы без аудиофайлов.
    class Soundscape : IDisposable
    {
        AudioStream output = default!;
        readonly Dictionary<string, Sound> clips = new(StringComparer.Ordinal);
        readonly Dictionary<string, (Music Music, float Gain)> beds = new(StringComparer.Ordinal);
        static readonly string[] effectNames = ["step-earth", "step-sand", "step-stone", "step-wet", "swing",
            "heavy-swing", "impact", "metal", "chest", "chop", "mine"];
        static readonly string[] bedNames = ["forest", "surf", "cave"];
        int tick, lastStep;
        bool heavySwing;
        Player? tracked;
        float noise, thud, hit, chime;
        float prevSwing, prevFlash;
        int level;
        bool ready;
        int heard;
        float cueAge = 10, roarAge = 10, crashAge = 10;
        int cue;
        bool prevWing, prevSmash, inCave;
        // Короткие огибающие и независимые голоса для событий, воды и атак.
        public static float Tone(int id, float t, float n)
        {
            if (t < 0 || t >= .82f)
                return 0;
            float S(float hz) => Sin(Tau * hz * t);
            float pluck = Min(1, t * 280) * Exp(-t * 7);
            return id switch
            {
                1 => .16f * pluck * (S(523) + S(t < .115f ? 659 : 784)),
                2 => .17f * pluck * (S(880) + S(1320) + S(1760)),
                3 => .19f * pluck * (S(765) + .4f * S(2050) + n),
                4 => .26f * pluck * (S(t < .082f ? 440 : t < .172f ? 554 : 659) + .6f * S(880)),
                5 => .25f * pluck * (S(94 - 41 * t) + n),
                6 => .23f * pluck * (S(205 - 89 * t) + S(1020) + n),
                7 => .36f * Exp(-t * 5) * (S(82 - 31 * t) + n),
                8 => .23f * Sin(PI * t / .82f) * (n * 2 + S(89 + 23 * t)),
                9 => .13f * pluck * S(240 + 930 * t),
                10 => .16f * pluck * (S(1030) + S(1537)),
                11 => .17f * pluck * (S(315) + S(470)),
                _ => 0
            };
        }

        static string? AudioFile(string key, [System.Runtime.CompilerServices.CallerFilePath] string source = "")
        {
            string relative = Path.Combine("audio", key + ".wav");
#if GODOT_PORT
            string? nativeAsset = Raylib.FindProjectAsset(relative);
            if (nativeAsset != null)
                return nativeAsset;
#endif
            foreach (string root in new[] { AppContext.BaseDirectory, Path.GetDirectoryName(source) ?? "", Directory.GetCurrentDirectory() })
            {
                string path = Path.Combine(root, relative);
                if (File.Exists(path))
                    return path;
            }
            return null;
        }
        public Soundscape()
        {
            if (!IsAudioDeviceReady())
                return;
            foreach (string key in effectNames)
                if (AudioFile(key) is string path)
                {
                    Sound clip = LoadSound(path);
                    if (IsSoundValid(clip))
                        clips.Add(key, clip);
                }
            foreach (string key in bedNames)
                if (AudioFile(key) is string path)
                {
                    Music music = LoadMusicStream(path);
                    if (!IsMusicValid(music))
                        continue;
                    music.Looping = true;
                    SetMusicVolume(music, 0);
                    PlayMusicStream(music);
                    beds.Add(key, (music, 0));
                }
            output = LoadAudioStream(16000, 16, 1);
            PlayAudioStream(output);
            ready = true;
        }
        bool PlayClip(string key, float volume, float pitch = 1)
        {
            if (!clips.TryGetValue(key, out Sound clip))
                return false;
            SetSoundPitch(clip, pitch);
            SetSoundVolume(clip, volume);
            if (volume > .001f)
                PlaySound(clip);
            return true;
        }
        bool PlayBed(string key, float gain, float volume, float blend)
        {
            if (!beds.TryGetValue(key, out var playing))
                return false;
            float next = playing.Gain + (gain - playing.Gain) * blend;
            SetMusicVolume(playing.Music, next * volume);
            UpdateMusicStream(playing.Music);
            beds[key] = (playing.Music, next);
            return true;
        }
        public unsafe void Render(World map, Player who, bool menu, float volume)
        {
            if (!ready)
                return;
            if (tracked != who)
            {
                tracked = who;
                heard = who.AudioId;
                lastStep = (int)(who.Walk / PI);
                prevSwing = who.Swing;
                prevFlash = who.Flash;
                level = who.Level;
                heavySwing = false;
            }
            if (who.StrikeWind > .27f)
                heavySwing = true;
            if (who.Swing > prevSwing)
            {
                string sample = who.Job != 0 ? who.Weapon == 21 ? "mine" : "chop" : heavySwing ? "heavy-swing" : "swing";
                if (!PlayClip(sample, volume * .60f))
                    hit = 1;
                heavySwing = false;
            }
            else if (who.StrikeWind <= 0)
                heavySwing = false;
            if (who.Flash > prevFlash && !PlayClip("impact", volume * .68f, .84f))
                thud = 1;
            if (who.Level > level && level > 0)
                chime = 1;
            int step = (int)(who.Walk / PI);
            if (!menu && step != lastStep && who.Moving && who.Y == 0 && !who.Swim && !who.Raft && !who.Flying)
            {
                string surface = map.Inside(who.Pos) != null ? "step-stone" : map.Zone(who.Pos) switch
                {
                    0 => "step-sand",
                    3 or 4 => "step-stone",
                    5 => "step-wet",
                    _ => map.Land(who.Pos) < .15f ? "step-wet" : "step-earth"
                };
                if (!PlayClip(surface, volume * (who.Duck ? .26f : .62f), Random.Shared.NextSingle() * .15f + .93f))
                    thud = Max(thud, who.Duck ? .08f : .34f);
            }
            lastStep = step;
            prevSwing = who.Swing;
            prevFlash = who.Flash;
            level = who.Level;
            float sea = Sat(1 - map.Land(who.Pos) / 5);
            bool fire = map.Close(who, 0, 6)?.Timer > 0;
            bool boss = map.Mobs.Any(m => m.Boss && D(m.Pos, who.Pos) < 24);
            bool rain = map.Weather >= 2;
            bool cave = !menu && map.Inside(who.Pos) != null;
            float crossfade = 1 - Exp(-2.2f * GetFrameTime());
            bool terrainBed = PlayBed("forest", cave ? 0 : (1 - sea) * (rain ? .29f : .78f), volume, crossfade);
            bool waterBed = PlayBed("surf", cave ? 0 : sea * .89f, volume, crossfade);
            bool caveBed = PlayBed("cave", cave ? .82f : 0, volume, crossfade);
            bool wing = map.Mobs.Any(m => m.Kind == 9 && m.Wind > 0 && D(m.Pos, who.Pos) < 40);
            bool smash = map.Mobs.Any(m => m.Kind == 8 && m.Pounce > 0 && D(m.Pos, who.Pos) < 20);
            if (wing && !prevWing)
                roarAge = 0;
            if (smash && !prevSmash)
                crashAge = 0;
            prevWing = wing;
            prevSmash = smash;
            if (heard != who.AudioId)
            {
                heard = who.AudioId;
                cue = who.Cue;
                bool played = cue switch
                {
                    5 => PlayClip("impact", volume * .63f),
                    6 => PlayClip("impact", volume * .83f, 1.16f),
                    12 => PlayClip("metal", volume * .64f),
                    13 => PlayClip("chest", volume * .73f),
                    _ => false
                };
                if (!played)
                {
                    cue = cue == 12 ? 3 : cue == 13 ? 10 : cue;
                    cueAge = 0;
                }
            }
            if (inCave != cave)
            {
                inCave = cave;
                cue = cave ? 11 : 1;
                cueAge = 0;
            }

            short* samples = stackalloc short[640];
            for (int pass = 0; pass < 2 && IsAudioStreamProcessed(output); pass++)
            {
                for (int i = 0; i < 640; i++)
                {
                    float t = tick++ / 16000f;
                    float rnd = Random.Shared.NextSingle() * 2 - 1;
                    noise = noise * .955f + .045f * rnd;
                    float sound = noise * ((terrainBed ? .022f : .1f) + sea * (waterBed ? .07f : .3f + .22f * Sin(t * 1.14f)))
                        + (rain ? .054f * rnd : 0);
                    if (fire && rnd > .996f)
                        sound += .16f;
                    if (map.Night || boss || menu)
                    {
                        float pulse = .55f + .45f * Sin(t * (boss ? 7 : 1.2f));
                        sound += .045f * pulse * (Sin(Tau * 55 * t) + .5f * Sin(Tau * (boss ? 58 : 82.5f) * t));
                        sound += .022f * Sin(Tau * 165 * t + Sin(t * 2)) * Max(0, Cos(.51f * t));
                    }
                    if (who.Swim)
                        sound += noise * .52f * Max(0, Sin(who.Stroke * 2));
                    if (who.Hunt > 0)
                        sound += .16f * Sin(Tau * 68 * t) * Max(0, Sin(Tau * 2.3f * t));
                    if (who.Job != 0)
                        sound += hit * (who.Weapon == 21 ? .15f * Sin(Tau * 1380 * t) : .24f * Sin(Tau * 157 * t));
                    sound += thud * (.47f * Sin(Tau * 92 * t) + .4f * noise) + hit * (.48f * noise + .08f * rnd) + chime * .17f * Sin(Tau * 660 * t);
                    thud *= .998f;
                    hit *= .9987f;
                    chime *= .99975f;
                    sound += Tone(cue, cueAge, rnd) + Tone(7, crashAge, noise * 3);
                    if (roarAge < 1.27f)
                        sound += .16f * Sin(roarAge * 2.47f) * (Sin(510 * roarAge + 8 * Sin(23 * roarAge)) + noise * 3);
                    if (cave)
                    {
                        float drip = t % 2.1f;
                        if (!caveBed)
                            sound += .045f * Sin(347 * t) + .088f * Exp(-drip * 14) * Sin((4650 + 10400 * drip) * drip);
                        sound += Tone(cue, cueAge - .19f, rnd) * .27f;
                    }
                    cueAge += 1 / 16000f;
                    crashAge += 1 / 16000f;
                    roarAge += 1 / 16000f;
                    samples[i] = (short)(Math.Clamp(sound, -1, 1) * volume * 30000);
                }
                UpdateAudioStream(output, samples, 640);
            }
        }
        public void Dispose()
        {
            foreach (Sound clip in clips.Values)
                UnloadSound(clip);
            foreach (var bed in beds.Values)
                UnloadMusicStream(bed.Music);
            if (ready)
                UnloadAudioStream(output);
        }
    }
    class Settings
    {
        public float Volume = .6f;
        public string Name = "Лис" + Random.Shared.Next(100, 999), Seed = "714", Ip = "127.0.0.1";
        public int Hue, Hat, Mode = 2, Quality = 1;
        public float Fov = 71, Mouse = 1;
        public bool Hear = true;
    }
    // Общая сетка 32 × 32 для значков на поясе и в карточках предметов.
    static void Icon(int id, int x, int y, float size)
    {
        float s = size / 32;
        V Pt(float a, float b) => new(x + (a - 16) * s, y + (b - 16) * s);
        void L(float a, float b, float c, float d, float width, int color) => DrawLineEx(Pt(a, b), Pt(c, d), s * width, C(color));
        void O(float a, float b, float r, int color) => DrawCircleV(Pt(a, b), s * r, C(color));
        void B(float a, float b, float w, float h, int color) => DrawRectangleV(Pt(a, b), new V(s * w, s * h), C(color));
        void T(float a, float b, float c, float d, float e, float f, int color)
        {
            if ((c - a) * (f - b) - (d - b) * (e - a) > 0)
                DrawTriangle(Pt(a, b), Pt(e, f), Pt(c, d), C(color));
            else
                DrawTriangle(Pt(a, b), Pt(c, d), Pt(e, f), C(color));
        }
        const int wood = 0xb97844, oak = 0xf6b66f, metal = 0xaac7d3, edge = 0xe6f4f4, red = 0xff695a, leaf = 0x63c47a, water = 0x62ccff, deep = 0x4384ac;
        switch (id)
        {
            case 0:
                L(7, 22, 23, 10, 12, wood);
                O(23, 10, 6, wood);
                L(7, 19, 23, 7, 3, oak);
                O(7, 22, 6, 0xffd898);
                O(7, 22, 3, wood);
                O(7, 22, 1, oak);
                break;
            case 1:
                T(2, 22, 11, 6, 29, 21, metal);
                T(11, 6, 23, 7, 29, 21, edge);
                T(2, 22, 29, 21, 19, 27, deep);
                T(2, 22, 10, 16, 19, 27, metal);
                T(10, 16, 23, 7, 29, 21, 0x809ba9);
                break;
            case 2:
                T(16, 12, 4, 3, 13, 4, leaf);
                T(13, 11, 26, 2, 23, 11, Mint);
                O(10, 17, 6, red);
                O(22, 16, 6, 0xe04755);
                O(16, 23, 6, 0xcc3550);
                O(8, 15, 2, White);
                O(20, 14, 1, White);
                break;
            case 3:
                L(12, 29, 19, 5, 2, Gold);
                T(14, 22, 3, 10, 12, 12, leaf);
                T(16, 16, 18, 3, 25, 2, Mint);
                T(15, 24, 28, 12, 26, 21, leaf);
                T(15, 13, 5, 3, 14, 6, 0xbbe57b);
                break;
            case 4:
            case 5:
                L(6, 26, 19, 13, 5, edge);
                O(4, 24, 3, edge);
                O(8, 28, 3, edge);
                O(19, 13, 11, id == 4 ? 0xf9b096 : oak);
                O(20, 13, 8, id == 4 ? red : 0x9f4f29);
                if (id == 4)
                    O(20, 12, 3, edge);
                else
                    for (int j = 0; j < 3; j++)
                        L(13 + j * 4, 11, 18 + j * 4, 17, 1.7f, Gold);
                break;
            case 6:
            case 18:
                B(12, 5, 8, 11, edge);
                B(11, 2, 10, 5, wood);
                O(16, 20, 11, metal);
                O(16, 21, 9, id == 6 ? water : 0xc486ff);
                O(12, 18, 2, edge);
                L(16, 5, 19, 5, 1, oak);
                break;
            case 7:
                B(3, 6, 26, 21, edge);
                B(7, 6, 3, 21, metal);
                B(23, 6, 2, 21, metal);
                B(14, 10, 5, 13, red);
                B(10, 14, 13, 5, red);
                break;
            case 8:
                O(16, 17, 13, wood);
                O(16, 15, 12, Gold);
                O(16, 15, 9, 0xdf8f36);
                T(16, 6, 10, 17, 22, 17, 0xffdf8c);
                T(16, 24, 10, 17, 22, 17, Gold);
                break;
            case 9:
            case 12:
                L(4, 29, 24, 8, 2.7f, oak);
                T(30, 2, 16, 7, 25, 16, edge);
                T(30, 2, 20, 11, 25, 16, metal);
                L(15, 9, 23, 17, 2, metal);
                if (id == 12)
                {
                    T(2, 30, 3, 21, 10, 22, red);
                    T(2, 30, 11, 29, 10, 22, Gold);
                }
                break;
            case 10:
            case 21:
                L(5, 29, 22, 5, 4, wood);
                L(5, 27, 20, 6, 1, Gold);
                if (id == 10)
                {
                    T(11, 2, 29, 12, 20, 21, metal);
                    T(11, 2, 20, 21, 15, 11, metal);
                    L(29, 12, 20, 21, 3, edge);
                }
                else
                {
                    T(6, 2, 20, 5, 16, 10, edge);
                    T(31, 23, 16, 10, 20, 5, metal);
                    L(16, 6, 23, 11, 6, metal);
                }
                break;
            case 11:
                L(3, 6, 26, 29, 1, edge);
                L(3, 6, 16, 5, 3, oak);
                L(16, 5, 26, 15, 3, wood);
                L(26, 15, 26, 29, 3, oak);
                L(5, 26, 26, 5, 1.6f, edge);
                T(28, 3, 20, 5, 26, 11, metal);
                break;
            case 13:
                B(7, 5, 18, 20, metal);
                B(12, 4, 8, 6, Ink);
                B(2, 6, 8, 9, edge);
                B(22, 6, 8, 9, edge);
                B(7, 23, 18, 5, wood);
                B(14, 22, 5, 6, Gold);
                T(8, 12, 24, 12, 16, 20, deep);
                break;
            case 14:
                L(4, 29, 18, 5, 3, oak);
                L(18, 5, 26, 4, 2, wood);
                L(26, 4, 26, 23, 1, edge);
                O(10, 23, 4, metal);
                O(26, 21, 3, red);
                B(24, 22, 4, 3, White);
                break;
            case 15:
                for (int i = 0; i < 3; i++)
                {
                    L(3, 20 + 4 * i, 28, 20 + 4 * i, 3, oak);
                }
                L(14, 2, 14, 21, 2, wood);
                T(16, 3, 28, 17, 16, 17, White);
                T(12, 7, 4, 17, 12, 17, red);
                break;
            case 16:
            case 17:
                T(16, 1, 4, 13, 16, 31, id == 16 ? Mint : Gold);
                T(16, 1, 28, 13, 16, 31, id == 16 ? deep : wood);
                T(16, 1, 4, 13, 28, 13, id == 16 ? 0xa9fff4 : 0xffe6af);
                if (id == 17)
                    O(16, 15, 4, Ink);
                break;
            case 19:
                O(5, 26, 4, metal);
                O(26, 26, 4, metal);
                L(5, 23, 23, 23, 3, red);
                L(26, 25, 20, 5, 3, edge);
                L(14, 5, 25, 5, 3, red);
                break;
            case 20:
                B(9, 1, 3, 13, metal);
                B(6, 8, 20, 22, 0x73949c);
                B(9, 11, 14, 8, Ink);
                B(11, 13, 10, 4, Mint);
                B(9, 22, 8, 2, Ink);
                B(9, 26, 8, 2, Ink);
                O(21, 24, 2, Gold);
                break;
            case -1:
                L(3, 29, 28, 23, 4, wood);
                L(3, 23, 28, 29, 4, oak);
                O(16, 17, 9, red);
                T(8, 17, 15, 1, 25, 18, red);
                T(11, 20, 19, 8, 22, 21, Gold);
                O(16, 20, 5, Gold);
                break;
            case -2:
                for (int i = 0; i < 3; i++)
                {
                    B(4 + i * 9, 8, 6, 20, wood);
                    T(4 + i * 9, 8, 7 + i * 9, 3, 10 + i * 9, 8, oak);
                }
                B(2, 13, 28, 4, oak);
                break;
            case -3:
                B(5, 14, 22, 14, oak);
                T(1, 16, 16, 2, 31, 16, red);
                B(12, 18, 8, 10, wood);
                break;
            case -4:
                B(2, 23, 28, 5, wood);
                for (int i = 0; i < 4; i++)
                    T(3 + i * 7, 23, 6 + i * 7, 5, 9 + i * 7, 23, metal);
                break;
            case -5:
                B(3, 20, 26, 8, wood);
                L(16, 23, 16, 10, 2, leaf);
                T(16, 15, 2, 5, 12, 6, leaf);
                T(16, 17, 19, 4, 29, 3, Mint);
                break;
            case -6:
                B(4, 17, 24, 12, metal);
                B(8, 18, 16, 5, water);
                B(6, 8, 3, 11, wood);
                B(23, 8, 3, 11, wood);
                T(2, 11, 16, 2, 30, 11, red);
                break;
            case 30:
                B(6, 3, 21, 26, 0xffd695);
                B(3, 2, 26, 4, wood);
                for (int i = 0; i < 3; i++)
                    B(10, 10 + i * 5, 12 - i * 2, 2, wood);
                break;
            case 31:
                O(16, 16, 14, Mint);
                L(7, 16, 14, 23, 4, Ink);
                L(12, 23, 25, 9, 4, Ink);
                break;
            case 32:
                T(4, 25, 17, 6, 25, 17, edge);
                L(3, 27, 19, 11, 4, metal);
                L(12, 6, 26, 20, 4, oak);
                L(18, 14, 28, 4, 4, wood);
                O(27, 5, 3, Gold);
                break;
            case 33:
                O(10, 11, 7, red);
                O(22, 11, 7, red);
                T(3, 13, 29, 13, 16, 29, red);
                break;
            case 34:
                T(20, 1, 5, 18, 17, 18, Gold);
                T(27, 13, 14, 13, 11, 31, Gold);
                break;
            case 36: // backpack
                O(16, 7, 6, oak);
                O(16, 7, 3, Ink);
                B(3, 14, 26, 13, wood);
                B(6, 7, 20, 23, 0xee7546);
                B(6, 8, 20, 8, oak);
                B(10, 20, 12, 7, wood);
                B(14, 13, 4, 6, edge);
                break;
            case 37:
                for (int j = 0; j < 9; j++)
                    B(3 + j % 3 * 9, 3 + j / 3 * 9, 7, 7, j is 0 or 1 or 4 or 7 ? Gold : metal);
                break;
            case 38:
                O(16, 16, 14, water);
                O(16, 16, 11, Ink);
                T(8, 24, 13, 13, 19, 19, edge);
                T(24, 8, 13, 13, 19, 19, red);
                break;
            case 39:
                L(16, 27, 16, 16, 3, metal);
                L(6, 7, 16, 17, 3, metal);
                L(26, 7, 16, 17, 3, metal);
                O(6, 7, 5, Mint);
                O(26, 7, 5, Gold);
                O(16, 17, 4, water);
                O(16, 27, 4, red);
                break;
            case 40:
                O(16, 16, 14, edge);
                O(16, 12, 7, Ink);
                O(16, 12, 3, edge);
                B(8, 12, 9, 7, edge);
                B(14, 16, 4, 5, Ink);
                O(16, 25, 2, Ink);
                break;
            case 41:
                O(16, 16, 14, Gold);
                O(11, 12, 2, Ink);
                O(21, 12, 2, Ink);
                O(16, 19, 7, Ink);
                B(8, 15, 16, 4, Gold);
                B(13, 22, 6, 3, red);
                break;
            case 42:
                O(16, 8, 6, edge);
                O(16, 14, 6, edge);
                B(10, 8, 12, 6, edge);
                B(14, 21, 4, 8, Mint);
                B(10, 27, 12, 3, Mint);
                L(6, 13, 10, 22, 3, Mint);
                L(26, 13, 22, 22, 3, Mint);
                B(9, 21, 14, 3, Mint);
                break;
            case 43:
                O(16, 16, 11, edge);
                T(0, 16, 10, 7, 10, 25, edge);
                T(32, 16, 22, 7, 22, 25, edge);
                O(16, 16, 8, deep);
                O(16, 16, 5, Ink);
                O(13, 13, 2, edge);
                break;
            case 44:
                B(6, 10, 20, 19, red);
                B(3, 6, 26, 3, edge);
                B(12, 2, 8, 4, edge);
                B(11, 13, 3, 12, Ink);
                B(18, 13, 3, 12, Ink);
                break;
            case 45:
                O(16, 16, 9, Gold);
                for (int j = 0; j < 8; j++)
                    O(16 + 13 * Cos(j * PI / 4), 16 + 13 * Sin(j * PI / 4), 2, Gold);
                break;
            case 46:
            case 47:
            case 48:
            case 49:
                O(16, 10, 8, edge);
                O(8, 14, 6, metal);
                O(24, 14, 6, metal);
                B(8, 12, 16, 8, metal);
                if (id == 48)
                    Icon(34, x, y + (int)(s * 7), size * .58f);
                else
                    for (int j = 0; j < 3; j++)
                    {
                        if (id == 49)
                            O(8 + 8 * j, 26, 2, edge);
                        else if (id == 46)
                            B(4 + j * 9, 23, 7, 3, metal);
                        else
                            L(9 + j * 8, 22, 6 + j * 8, 29, 3, water);
                    }
                break;
            case 50:
                T(16, 1, 1, 29, 31, 29, Gold);
                T(16, 29, 1, 10, 31, 10, Gold);
                O(16, 16, 6, oak);
                break;
            case 51:
                B(4, 14, 22, 4, Mint);
                T(30, 16, 18, 6, 18, 26, Mint);
                break;
            case 52:
            case 53:
                O(16, 12, 11, metal);
                O(16, 20, 11, metal);
                B(5, 11, 22, 9, metal);
                B(15, 1, 2, 15, Ink);
                B(5, 14, 22, 2, Ink);
                O(id == 52 ? 10 : 22, 9, 5, id == 52 ? Mint : red);
                break;
            case 54:
                B(4, 24, 24, 5, oak);
                B(13, 10, 4, 15, wood);
                O(14, 10, 7, leaf);
                O(23, 9, 5, Mint);
                O(6, 12, 5, Mint);
                break;
            case 55:
            case 56:
                B(14, 16, 4, 14, oak);
                if (id == 55)
                {
                    O(9, 16, 7, leaf);
                    O(23, 16, 7, leaf);
                    O(16, 9, 8, Mint);
                }
                else
                {
                    T(16, 1, 4, 18, 28, 18, Mint);
                    T(16, 8, 2, 25, 30, 25, leaf);
                }
                break;
            case 57:
                T(16, 2, 1, 28, 31, 28, deep);
                T(16, 2, 8, 16, 24, 16, edge);
                break;
            case 58:
                Icon(-1, x, y, size);
                break;
            case 59:
                B(2, 23, 28, 5, water);
                L(10, 23, 8, 5, 3, Mint);
                L(21, 23, 23, 11, 3, leaf);
                O(8, 6, 4, oak);
                O(23, 10, 4, wood);
                break;
            case 60:
                for (int j = 0; j < 6; j++)
                    O(16 + 9 * Cos(j * PI / 3), 16 + 9 * Sin(j * PI / 3), 5, edge);
                O(16, 16, 6, Gold);
                break;
            case 61:
                B(12, 13, 8, 16, edge);
                O(16, 12, 12, 0xb083fa);
                B(4, 15, 24, 10, Ink);
                B(12, 14, 8, 15, edge);
                O(11, 10, 3, edge);
                O(21, 8, 2, edge);
                break;
            case 62:
                T(6, 22, 11, 3, 25, 22, metal);
                for (int j = 0; j < 3; j++)
                    O(6 + j * 10, 24, 6, water);
                break;
            case 63:
                O(16, 16, 13, Gold);
                O(16, 16, 10, Ink);
                L(16, 6, 16, 16, 3, edge);
                L(15, 16, 22, 20, 3, edge);
                break;
            case 65:
                O(16, 14, 11, oak);
                B(3, 14, 26, 6, Gold);
                B(1, 19, 30, 4, wood);
                B(9, 14, 14, 3, red);
                break;
            case 66:
                T(6, 3, 6, 29, 29, 16, Mint);
                break;
            case 67:
                B(5, 4, 14, 25, oak);
                B(8, 7, 10, 19, Ink);
                L(13, 16, 27, 16, 4, red);
                T(31, 16, 22, 9, 22, 23, red);
                break;
            case 68:
                O(13, 13, 10, metal);
                O(13, 13, 7, Ink);
                L(20, 20, 29, 29, 5, oak);
                break;
            case 64:
                O(10, 10, 6, Gold);
                O(22, 10, 6, Mint);
                O(10, 23, 8, Gold);
                O(22, 23, 8, Mint);
                break;
            case 80:
                T(15, 21, 1, 4, 4, 23, red);
                T(17, 21, 31, 4, 28, 23, red);
                O(16, 17, 9, 0xc84844);
                T(10, 11, 7, 1, 16, 13, oak);
                T(22, 11, 25, 1, 16, 13, oak);
                O(13, 17, 2, Gold);
                O(19, 17, 2, Gold);
                break;
            case 81:
                T(16, 2, 1, 28, 31, 28, metal);
                O(16, 24, 7, Ink);
                B(9, 24, 14, 6, Ink);
                T(16, 14, 12, 23, 20, 23, Mint);
                break;
            case >= 70 and <= 77:
                int pose = id - 70;
                P poseArm(int side) => Scene.Gesture(pose, (float)GetTime(), side);
                O(16, 8, 6, oak);
                O(14, 7, 1, Ink);
                O(18, 7, 1, Ink);
                B(12, 14, 8, 9, red);
                for (int side = -1; side <= 1; side += 2)
                {
                    P arm = poseArm(side);
                    L(16 + side * 3, 15, 16 + side * 7 + arm.X * 9, 18 - arm.Y * 12, 3, edge);
                    L(16 + side * 2, 22, 16 + side * (pose == 7 ? 10 : 5), pose == 7 ? 24 : 29, 3, water);
                }
                break;
            case 35:
                T(16, 1, 5, 17, 27, 17, water);
                O(16, 19, 11, water);
                O(12, 18, 3, edge);
                break;
        }
    }
    class UI
    {
        int chosen;
        static readonly string[] Info = [
            "Соберите ветки на земле или срубите дерево топором.",
            "Возьмите кирку в горы или в горелый лес. Там валуны дают больше камня.",
            "Даёт 17 еды и 6 воды. Быстрый слот 4.",
            "Ищите травы на лугах и болотах. Нужны для бинтов, лука и зелий.",
            "Приготовьте у костра или продайте в деревне.",
            "Восстанавливает 50 еды и 10 здоровья.",
            "Восстанавливает 55 воды. Наберите ещё у колодца.",
            "Останавливает кровь и лечит 35 здоровья. Навык медика усиливает эффект.",
            "Валюта деревень. Выполняйте задания или продавайте мясо.",
            "Длинное оружие. Держите врага на расстоянии.",
            "Удерживайте E у ствола 3,2 с. Дерево даёт 6 древесины, в хвойной чаще — 8.",
            "Для выстрела нужны стрелы. Цельтесь в туловище.",
            "Боезапас для лука. Интеллект увеличивает выход стрел.",
            "Снижает входящий урон на 35%. Надевается автоматически.",
            "На мелководье нажмите E. Между уловами нужно 4 секунды.",
            "На глубине включается автоматически. Акула опасна и для плота.",
            "Можно вернуть очки развития в разделе навыков.",
            "Часть маяка. Победите обоих стражей и вернитесь к кораблю.",
            "На время повышает урон на 35%. Алхимия продлевает эффект.",
            "Клавиша 9 включает и выключает быструю езду по суше.",
            "Удерживайте Y для связи. R заменяет батарею за один камень.",
            "Удерживайте E у валуна 4,2 с. Выход от 5 до 7 камней. Клавиша 0 берёт кирку."
        ];
        static readonly string[] Plans = [
            "Согревает, лечит и позволяет готовить. Подбросьте дрова клавишей E.",
            "Деревянная стена преграждает путь хищникам.",
            "Подойдите и нажмите E, чтобы закрепить точку возрождения.",
            "Ранит и оглушает шипоспина. Срабатывает один раз.",
            "Каждые 45 секунд даёт 5 ягод. Соберите урожай клавишей E.",
            "Источник питьевой воды. Нажмите E, чтобы наполнить флягу."
        ];
        static void Wrap(string message, int x, int y, int width, int size = 18, int color = Gray)
        {
            string row = "";
            foreach (string word in message.Split(' '))
            {
                if (MeasureTextEx(font, row + word, size, 0).X > width)
                {
                    Txt(row, x, y, size, color);
                    row = "";
                    y += size + 5;
                }
                row += word + " ";
            }
            Txt(row, x, y, size, color);
        }
        static bool Over(int x, int y, int width, int height) => CheckCollisionPointRec(GetMousePosition(), new Rectangle(x, y, width, height));

        bool Ready(Recipe r) => p.Bag[0] >= w.WoodCost(p, r) && p.Bag[1] >= r.Stone && p.Bag[3] >= r.Herb && p.Bag[4] >= r.Meat && (!r.Fire || w.Close(p, 0)?.Timer > 0);
        const string EmptyGrid = ".........";
        string board = EmptyGrid;
        int brush, painted = -1;
        bool guide = true, drag, fromBag;
        void Place(int cell, bool remove)
        {
            char old = board[cell], mark = "wshm"[brush];
            if (remove)
                mark = Units(old) == 2 ? char.ToLowerInvariant(old) : '.';
            else
            {
                int mat = Materials[brush];
                if (Used(board, mat) >= p.Bag[mat] || Units(old) == 2 && Material(old) == mat)
                    return;
                if (old == mark)
                    mark = char.ToUpperInvariant(mark);
            }
            char[] cells = board.ToCharArray();
            cells[cell] = mark;
            board = new string(cells);
        }
        void Workbench()
        {
            Rect(107, 83, 1066, 568, Ink, 253);
            Icon(30, 157, 122, 42);
            Icon(51, 228, 122, 25);
            Icon(37, 298, 122, 44);
            Icon(52, 556, 122, 36);
            Txt("+", 585, 108, 26, Mint, true, true);
            Icon(53, 643, 122, 36);
            Txt("−", 672, 108, 26, Gold, true, true);
            Icon(36, 874, 122, 40);
            if (Over(132, 95, 206, 55))
                tip = "Выберите образец";
            if (Over(531, 95, 170, 54))
                tip = "ЛКМ положить • ПКМ убрать";
            if (Over(850, 95, 65, 56))
                tip = "Выберите материал";
            if (Button("×", 1102, 105, 42, 37))
            {
                Set("");
                return;
            }
            Rect(135, 156, 1008, 1, 0x405459);
            Icon(Craft[chosen].Product, 158, 181, 31);
            Txt(Craft[chosen].Name, 188, 171, 18, Gold, false, true);
            Txt("3 × 3", 678, 170, 19, Mint, true, true);
            Icon(Materials[brush], 875, 181, 32);
            Txt(Items[Materials[brush]], 909, 171, 18, Gold, false, true);
            for (int i = 0; i < Craft.Length; i++)
            {
                var recipe = Craft[i];
                int x = 136 + i % 4 * 94, y = 209 + i / 4 * 83;
                bool hover = Over(x, y, 88, 77);
                if (hover && Click)
                {
                    if (chosen != i)
                        board = EmptyGrid;
                    chosen = i;
                    guide = true;
                }
                Rect(x, y, 88, 77, i == chosen ? 0x36544e : hover ? 0x31464b : 0x1c3137);
                if (i == chosen || hover)
                    DrawRectangleLinesEx(new Rectangle(x, y, 88, 77), 2, C(i == chosen ? Mint : Gray));
                Icon(recipe.Product, x + 44, y + 38, 51);
                if (hover)
                    tip = recipe.Name;
                if (Ready(recipe))
                    DrawCircle(x + 77, y + 10, 3.8f, C(Mint));
            }
            if (Glyph(43, guide ? "Скрыть схему" : "Показать схему", 136, 579, 182, 50, guide))
                guide = !guide;
            if (Glyph(44, "Очистить", 327, 579, 179, 50))
                board = EmptyGrid;
            string pattern = Layout(chosen, p.Skill[3]);
            for (int i = 0; i < 4; i++)
            {
                int id = Materials[i], y = 209 + i * 62;
                bool hover = Over(856, y, 286, 56);
                if (hover && Click)
                {
                    brush = i;
                    drag = true;
                    fromBag = true;
                    painted = -1;
                }
                int left = p.Bag[id] - Used(board, id);
                Rect(856, y, 286, 56, i == brush ? 0x374b48 : hover ? 0x2d4348 : 0x1b3137);
                if (brush == i)
                    DrawRectangleLinesEx(new Rectangle(856, y, 286, 56), 2, C(Gold));
                Icon(id, 902, y + 28, 44);
                if (hover)
                    tip = Items[id];
                int used = Used(board, id);
                if (used > 0)
                {
                    Icon(37, 973, y + 28, 22);
                    Txt("× " + used, 995, y + 17, 18, Gold);
                }
                Txt("× " + left, 1098, y + 16, 19, left > 0 ? Mint : Gray, true);
            }
            bool held = IsMouseButtonDown(MouseButton.Left);
            for (int i = 0; i < 9; i++)
            {
                int x = 534 + i % 3 * 98, y = 209 + i / 3 * 98;
                bool hover = Over(x, y, 92, 92);
                if (hover)
                {
                    if (IsMouseButtonPressed(MouseButton.Right))
                        Place(i, true);
                    if (Click)
                    {
                        drag = true;
                        fromBag = false;
                        painted = -1;
                    }
                    if (drag && fromBag && IsMouseButtonReleased(MouseButton.Left))
                        Place(i, false);
                    else if (drag && !fromBag && held && painted != i)
                    {
                        Place(i, false);
                        painted = i;
                    }
                }
                char value = board[i];
                int mat = Material(value);
                bool hint = mat < 0 && guide && pattern[i] != '.';
                Rect(x, y, 92, 92, hover ? 0x345258 : mat < 0 ? 0x1c3137 : 0x30494e);
                if (hint)
                {
                    Icon(Material(pattern[i]), x + 46, y + 45, 44);
                    Rect(x, y, 92, 92, 0x172b32, 158);
                    if (Units(pattern[i]) == 2)
                        Txt("×2", x + 57, y + 65, 17, Gray);
                }
                if (mat >= 0)
                {
                    Icon(mat, x + 46, y + 43, 55);
                    if (Units(value) == 2)
                        Txt("×2", x + 56, y + 64, 18, Gold, false, true);
                    else if (guide && Units(pattern[i]) == 2 && Material(pattern[i]) == mat)
                        Txt("1/2", x + 54, y + 64, 17, Gold, false, true);
                }
                DrawRectangleLinesEx(new Rectangle(x, y, 92, 92), hover ? 2 : 1, C(hover ? Gold : mat >= 0 && value == pattern[i] ? Mint : 0x476267));
            }
            if (!held)
            {
                drag = false;
                fromBag = false;
            }
            int match = Match(board, p.Skill[3]);
            var rec = Craft[match < 0 ? chosen : match];
            Rect(534, 513, 288, 57, 0x1a3037);
            if (match < 0)
            {
                Icon(37, 635, 541, 35);
                Icon(51, 677, 541, 24);
                Txt("?", 718, 525, 28, Gray, true, true);
            }
            else
            {
                Icon(rec.Product, 645, 541, 45);
                int output = rec.Count + (rec.Product == 12 ? 2 * p.Stat[4] : 0);
                Txt("× " + output, 690, 530, 21, Mint, false, true);
                if (Over(534, 513, 288, 57))
                    tip = rec.Name;
            }
            bool warm = !rec.Fire || w.Close(p, 0)?.Timer > 0;
            bool can = match >= 0 && Ready(rec);
            if (Glyph(!warm ? -1 : 31, !warm ? "Нужен горящий костёр" : can ? "Создать • " + rec.Name : "Заполните схему", 534, 580, 288, 49, can, "", can))
            {

                game!.Control(new Input { Act = "make", Grid = board, Yaw = yaw, Pitch = pitch });
                board = EmptyGrid;
                chosen = match;
            }
            Rect(856, 469, 286, 159, 0x1b2b39);
            Icon(Craft[chosen].Product, 901, 511, 60);
            int k = 0;
            foreach (int id in Materials)
            {
                int count = Used(pattern, id);
                if (count == 0)
                    continue;
                int row = 487 + k++ * 35;
                Icon(id, 975, row, 31);
                Txt("× " + count, 1004, row - 10, 19, p.Bag[id] >= count ? Mint : 0xff8877);
            }
            if (Craft[chosen].Fire)
                Icon(-1, 1101, 498, 40);
            if (Over(856, 469, 286, 159))
                tip = Info[Craft[chosen].Product];
            if (pattern.Any(ch => Units(ch) == 2))
            {
                Icon(52, 900, 598, 30);
                Txt("× 2", 925, 587, 19, Gold);
            }

            if (p.Show > 0)
            {
                Rect(354, 657, 572, 38, Ink, 250);
                Txt(p.Msg, 640, 666, 18, Gold, true);
            }
            if (drag)
                Icon(Materials[brush], GetMouseX() + 12, GetMouseY() + 15, 28);
        }
        void Catalog()
        {
            bool bag = panel == "Рюкзак", build = panel == "Строительство", trade = panel == "Обмен";
            var recipes = build ? Build : Craft;
            var town = w.Town(p);
            int price = town == null ? 0 : w.Price(p, town);
            string[] services = ["Купить жаркое", "Продать мясо", "Заточить оружие", "Взять задание", "Сдать припасы", "Купить воду"];
            int[] signs = [5, 4, 32, 30, 31, 6];
            string[] terms = [$"−{price} кр.", $"+{price + 1} кр.", "−5 кр.", "Поручение", "+9 кр.", "−2 кр."];
            int count = trade ? 6 : bag ? Items.Length : recipes.Length;
            chosen = Math.Clamp(chosen, 0, count - 1);
            Rect(107, 83, 1066, 568, Ink, 253);
            Txt(panel, 140, 109, 32, White, false, true);
            Icon(50, 530, 130, 28);
            Txt($"{p.Level}    /    {p.Xp} / {p.Level * 60}", 554, 120, 18, Gray);
            Icon(8, 963, 130, 26);
            Txt(p.Bag[8] + " кр.", 986, 120, 19, Gold, false, true);
            if (Button("×", 1102, 112, 42, 36))
            {
                Set("");
                return;
            }
            Rect(139, 160, 1002, 1, 0x3e555a);
            string hint = trade ? (town == null ? "Найдите поселение на карте" : $"{town.Name}    /    Еда {town.Food}    /    Оборона {town.Fort}    /    Доверие {town.Rep}") :
                bag ? "Выберите предмет, чтобы узнать его свойства и доступные действия." : build ? "Убежище в 5,8 м, прочие постройки в 3,85 м. Стройте за деревней." : "Зелёная точка отмечает доступные рецепты.";
            if (!bag)
                Txt(hint, 141, 177, 17, Gray);
            if (trade && town != null && !w.Open(town))
            {
                Icon(w.Sign(town), 640, 265, 80);
                Txt(Clans[town.Clan], 640, 323, 29, w.Banner(town), true, true);
                Txt(w.Rule(town), 640, 370, 19, White, true);
                if (!w.Enemy(town))
                {
                    int gift = town.Clan == 1 ? 3 : 2;
                    Icon(gift, 562, 438, 43);
                    Txt(p.Bag[gift] + " / 3", 597, 426, 21, p.Bag[gift] >= 3 ? Mint : Gray);
                    Icon(51, 695, 438, 25);
                    Icon(8, 747, 438, 40);
                    if (Glyph(31, "Подарок • открыть торговлю для группы", 487, 490, 306, 54, true, "", p.Bag[gift] >= 3))
                        Send("pact");
                }
                else if (Button("Карта", 510, 469, 260, 46))
                    Set("Карта");
                return;
            }
            if (trade && town == null)
            {
                var near = w.Sites.MinBy(t => D(p.Pos, t.Pos))!;
                Icon(w.Sign(near), 640, 300, 88);
                Txt(near.Name + "   /   " + (int)D(near.Pos, p.Pos) + " м", 640, 379, 27, Gold, true, true);
                Txt(Clans[near.Clan] + " • " + w.Rule(near), 640, 429, 19, w.Banner(near), true);
                if (Button("Показать карту", 502, 487, 276, 46, true))
                    Set("Карта");
                return;
            }
            int columns = trade ? 2 : bag ? 5 : 4;
            int width = 600 / columns, height = trade ? 121 : bag ? 76 : 94;
            for (int i = 0; i < count; i++)
            {
                int x = 140 + i % columns * width, y = 213 + i / columns * height;
                int icon = trade ? signs[i] : bag ? i : recipes[i].Product;
                bool selected = chosen == i, over = Over(x, y, width - 7, height - 7);
                bool has = trade || bag && p.Bag[i] > 0 || !bag && Ready(recipes[i]);
                Rect(x, y, width - 7, height - 7, selected ? 0x345551 : over ? 0x344c52 : has ? 0x253a40 : 0x1b2c33);
                if (selected || over)
                    DrawRectangleLinesEx(new Rectangle(x, y, width - 7, height - 7), 2, C(selected ? Mint : Gray));
                if (over && Click)
                    chosen = i;
                if (trade)
                {
                    Icon(i is 0 or 2 or 5 ? 8 : icon, x + 44, y + 54, 51);
                    if (over)
                        tip = services[i];
                    Icon(51, x + 102, y + 54, 29);
                    Icon(i == 3 ? 31 : i is 0 or 2 or 5 ? icon : 8, x + 154, y + 54, 39);
                    if (i != 3)
                        Txt(terms[i].Split(' ')[0], x + 190, y + 44, 20, Gold);
                }
                else
                {
                    Icon(icon, x + (width - 7) / 2, y + (height - 7) / 2, bag ? 48 : 61);
                    if (!has)
                        Rect(x, y, width - 7, height - 7, Ink, 103);
                    if (over)
                        tip = bag ? Items[i] : recipes[i].Name;
                    if (bag)
                        Txt(p.Bag[i].ToString(), x + width - 24, y + 7, 15, has ? Gold : Gray, true, true);
                    else if (has)
                        DrawCircle(x + width - 22, y + 14, 4, C(Mint));
                    if (bag && p.Weapon == i && i != 0)
                        Rect(x + 4, y + 4, 4, height - 15, Gold);
                }
            }
            int id = trade ? signs[chosen] : bag ? chosen : recipes[chosen].Product;
            Rect(751, 213, 390, 394, 0x192f35);
            Icon(id, 800, 265, 59);
            Txt(trade ? services[chosen] : bag ? Items[id] : recipes[chosen].Name, 847, 239, 24, White, false, true);
            int limit = Player.StackLimit(id);
            Txt(trade ? terms[chosen] : build ? "Чертёж" : limit == int.MaxValue
                ? $"В рюкзаке   × {p.Bag[id]}" : $"В рюкзаке   {p.Bag[id]} / {limit}", 848, 272, 17, Gold);
            if (trade)
            {
                var t = town!;
                bool[] can = [p.Bag[8] >= price && t.Food > 0, p.Bag[4] > 0, p.Bag[8] >= 5 && p.Sharp < 5, p.Quest < 0, p.Quest == w.Code(t) && p.Bag[p.Need] >= p.Amount, p.Bag[8] >= 2];
                string quest = p.Quest < 0 ? $"Нужно принести • {Items[t.Food < 10 ? 2 : 0]} × {(t.Threat > 0 ? 3 : 5)}." : $"{(w.Contract(p)?.Name ?? "Лагерь")} ждёт • {Items[p.Need]} × {p.Amount}.";
                string[] info = [$"Одна порция. В поселении осталось {t.Food} порций.", $"Отдайте одно сырое мясо. В рюкзаке {p.Bag[4]}.", $"Урон вырастет на 4. Текущая заточка +{p.Sharp} из 5.", quest + " Награда за помощь • 9 крон и 85 опыта.", p.Quest < 0 ? "Сначала возьмите задание." : quest + " Сдайте припасы там, где взяли задание.", "Три фляги чистой воды. Восстанавливают по 55 единиц жажды."];
                Wrap(info[chosen], 776, 324, 335);
                if (Glyph(31, can[chosen] ? services[chosen] : "Сейчас недоступно", 776, 537, 340, 46, can[chosen], "", can[chosen]))
                    Send("trade", chosen);
            }
            else if (bag)
            {
                Wrap(Info[id], 776, 325, 338);
                bool usable = id is 9 or 10 or 11 or 21 or 2 or 5 or 6 or 7 or 18 or 19;
                if (usable && Glyph(31, id is 9 or 10 or 11 or 21 ? "Взять в руки" : "Использовать", 776, 478, 340, 46, p.Bag[id] > 0, "", p.Bag[id] > 0))
                    Send(id == 19 ? "ride" : "use", id);
                var friend = w.Party.Where(o => o != p && D(o.Pos, p.Pos) < 4).MinBy(o => D(o.Pos, p.Pos));
                if (Glyph(64, friend == null ? "Рядом нет товарища" : "Передать • " + friend.Name, 776, 537, 340, 46, false, "", friend != null && p.Bag[id] > 0))
                    Send("give", id);
            }
            else
            {
                var rec = recipes[chosen];
                Wrap(build ? Plans[chosen] : Info[id], 776, 311, 343, 17);
                int ix = 0;
                foreach (var (mat, num) in new[] { (0, w.WoodCost(p, rec)), (1, rec.Stone), (3, rec.Herb), (4, rec.Meat) })
                {
                    if (num == 0)
                        continue;
                    int y = 392 + ix++ * 33;
                    Icon(mat, 789, y + 10, 23);
                    if (Over(772, y - 6, 304, 32))
                        tip = Items[mat];
                    Txt($"{p.Bag[mat]} / {num}", 1056, y, 17, p.Bag[mat] >= num ? Mint : 0xff9080, true, true);
                }
                if (rec.Fire)
                {
                    Icon(-1, 789, 444, 26);
                    Txt("Горящий костёр", 814, 435, 17, w.Close(p, 0)?.Timer > 0 ? Mint : 0xff9080);
                }
                if (Glyph(31, Ready(rec) ? "Построить" : "Проверьте требования", 776, 537, 340, 46, Ready(rec), "", Ready(rec)))
                    Send("build", chosen);
            }
            Txt(p.Show > 0 ? p.Msg : "Esc", 141, 618, 17, p.Show > 0 ? Gold : Gray);
        }
        string tip = "";
        static readonly int[] tabSign = [36, 17, 37, -3, 8, 39, 38, 30, 40];
        static readonly string[] pages = ["Рюкзак", "Снаряжение", "Ремесло", "Строительство", "Обмен", "Развитие", "Карта", "Журнал", "Помощь"];
        static readonly string[] tabKeys = ["Tab", "I", "C", "B", "T", "K", "M", "J", "F1"];
        static void Tile(int x, int y, int width, int height, int color, int alpha = 245)
        {
            Plate(x, y, width, height, color, alpha);
        }
        bool Glyph(int symbol, string hint, int x, int y, int width, int height, bool on = false, string key = "", bool enabled = true)
        {
            bool over = Over(x, y, width, height);
            Tile(x, y, width, height, on ? Gold : over ? Mint : Seam);
            Tile(x + 1, y + 1, width - 2, height - 2, on ? 0x4a3728 : over ? 0x345348 : Ink, 255);
            if (on)
                Rect(x + 10, y + height - 3, width - 20, 2, Gold);
            if (over)
                tip = hint;
            Icon(symbol, x + width / 2 + (key == "" ? 0 : 15), y + height / 2, height - 10);
            if (key != "")
                Txt(key, x + width / 2 - 26, y + height / 2 - 9, 17, on ? Gold : White, true, true);
            if (!enabled)
                Tile(x, y, width, height, Ink, 140);
            return over && Click && enabled;
        }
        void Tabs()
        {
            for (int i = 0; i < pages.Length; i++)
                if (Glyph(tabSign[i], pages[i], 107 + i * 119, 24, 113, 46, panel == pages[i], tabKeys[i]))
                    Set(pages[i]);
        }
        void Tooltip()
        {
            if (tip == "")
                return;
            int width = (int)MeasureTextEx(heavy, tip, 17, 0).X + 28;
            int x = Math.Clamp(GetMouseX() - width / 2, 4, 1276 - width), y = game != null ? 667 : GetMouseY() > 630 ? GetMouseY() - 49 : GetMouseY() + 22;
            Tile(x, y, width, 35, Ink, 255);
            Txt(tip, x + width / 2, y + 8, 17, Gold, true, true);
        }

        Soundscape fx = new();
        Settings opt = new();
        string optsFile = Path.Combine(folder, "options.json");
        Lobby? game;
        World w => game!.W;
        Player p => game!.Me;
        Scene scene = new();
        World intro = World.Create(73, 0);
        Player spectator = new() { Pos = Beach + new V(0, -6) };
        Audio audio = new();
        UdpClient? search;
        string status = "", panel = "", focus = "";
        float yaw, pitch, netTimer, zoom = 1;
        bool quit, wheel, waiting;
        V pointer;
        int selected;
        public UI()
        {
            Directory.CreateDirectory(folder);
            try
            {
                if (File.Exists(optsFile))
                    opt = Read<Settings>(File.ReadAllBytes(optsFile));
            }
            catch (Exception) { status = "Настройки сброшены"; }
            detail = opt.Quality;
            fov = opt.Fov;
            intro.Time = 290;
            for (int i = 1; i <= 6; i++)
                intro.Cut[-i] = 999;
            intro.Mobs.Clear();
            intro.Huts.Add(new()
            {
                Type = 0,
                Timer = 99,
                Pos = spectator.Pos + new V(-.54f, 3.6f)
            });
        }
        void Store()
        {
            opt.Quality = detail;
            opt.Fov = fov;
            try
            {
                File.WriteAllBytes(optsFile, Pack(opt));
            }
            catch (IOException) { status = "Не удалось записать настройки"; }
        }
        void Edit(string id, string label, ref string value, int x, int y, int width, int max, bool numeric = false)
        {
            Txt(label, x, y, 15, Gray);
            y += 21;
            bool hover = CheckCollisionPointRec(GetMousePosition(), new Rectangle(x, y, width, 37));
            if (Click && hover)
                focus = id;
            bool active = focus == id;
            Rect(x, y, width, 37, 0x26373e);
            Rect(x, y + 35, width, 2, active ? Gold : 0x426064);
            if (active)
            {
                int ch;
                while ((ch = GetCharPressed()) != 0)
                    if (value.Length < max && (ch >= 48 && ch <= 57 || !numeric && (ch == 46 || ch == 45 || ch == 95 || ch < 1200 && char.IsLetter((char)ch))))
                        value += (char)ch;
                if ((Press(259) || IsKeyPressedRepeat((K)259)) && value.Length > 0)
                    value = value[..^1];
                if (Press(257))
                    focus = "";
            }
            Txt(value + (active && GetTime() % 1 < .5 ? "|" : ""), x + 10, y + 8, 19);
        }
        void Start(int kind)
        {
            if (string.IsNullOrWhiteSpace(opt.Name))
            {
                status = "Введите имя";
                return;
            }
            if (!int.TryParse(opt.Seed, out int seed) && kind != 2)
            {
                status = "Введите числовой seed";
                return;
            }
            Store();
            search?.Dispose();
            search = null;
            var l = new Lobby();
            var h = new Hello(opt.Name, opt.Hue, opt.Hat);
            try
            {
                if (kind == 2)
                {
                    l.Connect(opt.Ip, h);
                    waiting = true;
                }
                else
                {
                    string path = Path.Combine(folder, "island-" + seed + ".json");
                    l.Start(path, seed, opt.Mode, h, kind == 1);
                    l.W.Hear = opt.Hear;
                    l.Me.Tell("E • соберите обломки впереди     F1 • помощь");
                }
                game = l;
                audio = new();
                l.Play = audio.Receive;
                yaw = p.Yaw;
                pitch = p.Pitch;
                focus = status = panel = "";
                DisableCursor();
            }
            catch (Exception e) { l.Dispose(); game = null; status = "Не удалось войти • " + e.Message; }
        }
        void Stop()
        {
            if (game != null)
            {
                if (!waiting)
                    game.Save();
                status = game.Error;
                game.Dispose();
                audio.Dispose();
                game = null;
                waiting = wheel = false;
                panel = "";
                EnableCursor();
                Store();
            }
        }
        void Menu()
        {
            fx.Render(intro, spectator, true, opt.Volume);
            scene.mannequin.Hue = opt.Hue;
            scene.mannequin.Hat = opt.Hat;
            scene.Draw(intro, spectator, 2.88f + .09f * Sin((float)GetTime() * .18f), -.15f, true);
            DrawRectangleGradientH(0, 0, 790, 720, C(0x0c1a17, 253), C(0x142823, 0));
            Tile(24, 152, 434, 438, Ink, 219);
            Rect(46, 151, 386, 1, Seam);
            Rect(46, 585, 386, 1, Seam);
            DrawCircleLines(62, 50, 16, C(Gold));
            DrawLineEx(new V(55, 57), new V(69, 43), 2, C(Gold));
            Txt("БЕРЕГ ГОЛОСОВ", 89, 42, 17, Mint, false, true);
            Txt("Lost Eden", 41, 65, 72, White, false, true);
            Txt("ЭКСПЕДИЦИЯ", 46, 164, 15, Gold, false, true);
            Rect(46, 445, 384, 1, Seam);

            Edit("name", "Имя выжившего", ref opt.Name, 46, 200, 215, 14);
            Edit("seed", "Seed мира", ref opt.Seed, 274, 200, 156, 8, true);
            if (Glyph(13, "Цвет костюма", 46, 272, 169, 38))
                opt.Hue = (opt.Hue + 1) % 6;
            DrawCircle(76, 291, 10, C(Palette[opt.Hue]));
            if (Glyph(65, "Головной убор", 225, 272, 205, 38))
                opt.Hat = (opt.Hat + 1) % 4;
            for (int j = 0; j < 4; j++)
                DrawCircle(359 + j * 14, 291, 4, C(j == opt.Hat ? Gold : Gray));
            bool exists = File.Exists(Path.Combine(folder, "island-" + (int.TryParse(opt.Seed, out int seed) ? seed : -1) + ".json"));
            if (Button(exists ? "Сложность сохранена" : Modes[opt.Mode], 46, 320, 225) && !exists)
                opt.Mode = (opt.Mode + 1) % 6;
            if (Glyph(42, opt.Hear ? "Враги слышат микрофон" : "Враги не слышат микрофон", 281, 320, 149, 38, opt.Hear, "V"))
                opt.Hear = !opt.Hear;
            if (!opt.Hear)
                DrawLineEx(new V(358, 350), new V(381, 327), 3, C(0xff6759));
            if (Button(exists ? "Продолжить LAN" : "Создать LAN", 46, 380, 235, 48, true))
            {
                Start(1);
                return;
            }
            if (Button("Одиночная", 292, 380, 138, 48))
            {
                Start(0);
                return;
            }
            Edit("ip", "IPv4 хоста", ref opt.Ip, 46, 452, 230, 15);
            if (Glyph(68, "Найти хост", 286, 473, 144, 38))
            {
                try
                {
                    search?.Dispose();
                    search = new()
                    {
                        EnableBroadcast = true
                    };
                    search.Send("EDENA?"u8.ToArray(), 6, new IPEndPoint(IPAddress.Broadcast, Port + 1));
                    status = "Ищу хост… Можно ввести IP вручную.";
                }
                catch (Exception) { status = "Введите IP вручную"; }
            }
            if (search != null)
                try
                {
                    if (search.Available > 0)
                    {
                        IPEndPoint from = new(IPAddress.Any, 0);
                        if (Encoding.ASCII.GetString(search.Receive(ref from)) == "EDENA!")
                        {
                            opt.Ip = from.Address.ToString();
                            status = "Хост найден";
                            search.Dispose();
                            search = null;
                        }
                    }
                }
                catch (SocketException) { status = "Проверьте сеть"; }
            if (Button("Подключиться", 46, 523, 384, 44))
            {
                Start(2);
                return;
            }
            if (Over(274, 200, 156, 62))
                tip = "Другой seed создаёт отдельное сохранение";
            Txt(status.Length > 80 ? status[..80] : status, 46, 622, 16, Gold);
            if (Glyph(67, "Выход", 46, 660, 115, 38))
                quit = true;
            if (Over(46, 272, 169, 38))
                tip = "Цвет костюма";
            if (Over(225, 272, 205, 38))
                tip = "Головной убор";
            if (Over(46, 380, 235, 48))
                tip = "Открыть остров для друзей в локальной сети";
            if (Over(292, 380, 138, 48))
                tip = "Одиночная игра";
            if (Over(46, 523, 384, 44))
                tip = "Введите адрес хоста или найдите его в локальной сети";
        }
        void Set(string which)
        {
            turn = 0;
            sailing = "";
            board = EmptyGrid;
            drag = false;
            brush = 0;
            chosen = 0;
            panel = which;
            if (which == "Ремесло")
            {
                int preferred = p.Bag[10] == 0 ? 10 : 9;
                if (w.Nearby(p) is Node nearest && w.Tool(nearest) > 0)
                    preferred = w.Tool(nearest);
                chosen = Array.FindIndex(Craft, r => r.Product == preferred);
            }
            wheel = false;
            if (panel == "")
                DisableCursor();
            else
                EnableCursor();
        }
        void Send(string act, int n = 0) => game!.Control(new() { Yaw = yaw, Pitch = pitch, Act = act, Arg = n });
        static readonly (int key, string panel)[] keys = [('I', "Снаряжение"), (258, "Рюкзак"), ('C', "Ремесло"), ('B', "Строительство"), ('K', "Развитие"), ('J', "Журнал"), ('M', "Карта"), ('T', "Обмен"), (290, "Помощь")];
        static int[] slots = [9, 10, 11, 2, 6, 5, 7, 18, 19];
        void Controls(float dt)
        {
            if (p.Hunt > 0 && panel != "Хост" || p.Bite > 0)
            {
                if (panel != "")
                    Set("");

            }
            if (Press(291) && game!.Owner && p.Bite <= 0)
            {
                feedback = "";
                Set(panel == "Хост" ? "" : "Хост");
                return;
            }
            if (Press(256) && (p.Hunt == 0 || panel == "Хост"))
            {
                Set(panel == "" ? "Меню" : "");
                return;
            }
            foreach (var k in keys)
                if (Press(k.key) && p.Hunt == 0 && p.Down == 0)
                {
                    Set(panel == k.panel ? "" : k.panel);
                    return;
                }
            if (Press('R') && p.Down <= 0 && p.Bag[20] > 0)
                Send("battery");
            if (Press(294) && game!.Remote == null)
                game.Save();
            if (panel != "")
            {
                game!.Control(new()
                {
                    Yaw = yaw,
                    Pitch = pitch
                });
                return;
            }
            V mouse = GetMouseDelta();
            if (Held('G'))
            {
                if (!wheel)
                {
                    pointer = V.Zero;
                    wheel = true;
                }
                pointer += mouse;
                if (pointer.Length() > 114)
                    pointer = Unit(pointer) * 114;
                selected = (int)Round(Atan2(pointer.X, -pointer.Y) * 8 / Tau + 8) % 8;
            }
            else if (wheel)
            {
                wheel = false;
                if (pointer.Length() > 15)
                    Send("pose", selected);
            }
            else if (Abs(mouse.X) < 450 && Abs(mouse.Y) < 350)
            {
                yaw += mouse.X * .0025f * opt.Mouse;
                pitch = Math.Clamp(pitch - mouse.Y * .0025f * opt.Mouse, -1.44f, 1.44f);
            }
            var c = new Input
            {
                Yaw = yaw,
                Pitch = pitch,
                X = (Held('D') ? 1 : 0) - (Held('A') ? 1 : 0),
                Z = (Held('W') ? 1 : 0) - (Held('S') ? 1 : 0),
                Ascend = Held(32),
                Crouch = Held(341),
                Sprint = Held(340),
                Block = IsMouseButtonDown(MouseButton.Right),
                Work = Held('E') && IsWindowFocused(),
                Charge = Held('Q')
            };
            if (Press('0'))
            {
                c.Act = "use";
                c.Arg = 21;
            }
            else if (Press('E'))
                c.Act = "interact";
            else if (Press(32))
                c.Act = "jump";
            else if (Press(342))
                c.Act = "roll";
            else if (Press('F'))
                c.Act = "lamp";
            else if (Press('H'))
            {
                c.Act = "pose";
                c.Arg = 4;
            }
            else if (Press('R') && p.Down > 0)
                c.Act = "respawn";
            else if (IsMouseButtonPressed(MouseButton.Middle))
                c.Act = "mark";
            else if (IsKeyReleased((K)'Q'))
                c.Act = "heavy";
            else if (!wheel && Click)
                c.Act = "hit";
            for (int i = 0; i < 9; i++)
                if (Press('1' + i))
                {
                    c.Act = i == 8 ? "ride" : "use";
                    c.Arg = slots[i];
                }
            netTimer += dt;
            if (game!.Remote == null || netTimer >= .025f || c.Act != "")
            {
                game.Control(c);
                netTimer = 0;
            }
        }
        void Bar(int x, int y, string caption, float value, float max, int col)
        {
            Rect(x, y + 4, 3, 15, col);
            Txt(caption, x + 10, y + 1, 14, White, false, true);
            Txt(((int)Max(0, value)).ToString(), x + 163, y + 1, 15, White, true, true);
            Rect(x + 62, y + 9, 81, 3, Seam);
            int length = (int)(81 * Sat(value / max));
            if (length > 0)
                Rect(x + 62, y + 9, length, 3, col);
        }
        void Hud()
        {
            foreach (var (pos, h, label, col) in scene.Labels)
            {
                P pt = scene.Ground(pos) + Up * h;
                if (P.Dot(pt - scene.Eye, scene.Cam.Target - scene.Eye) <= 0)
                    continue;
                V a = GetWorldToScreen(pt, scene.Cam);
                int x = (int)a.X, y = (int)a.Y;
                if (label == "Рюкзак")
                {
                    Icon(36, x, y, 32);
                    continue;
                }
                Txt(label, x + 1, y + 1, 17, Ink, true, true);
                Txt(label, x, y, 17, col, true, true);
            }
            if (w.Sites.Any(s => s.Pursue > 0 && w.Enemy(s) && D(s.Pos, p.Pos) < 166) && w.Round == 0)
            {
                Tile(498, 81, 284, 34, Ink, 221);
                Icon(32, 521, 98, 22);
                Txt(p.Hobbled > 0 ? "Ранение • замедление" : "За вами погоня", 646, 87, 18, 0xff8167, true, true);
            }
            if (p.Flash > 0)
                Rect(0, 0, 1280, 720, 0xff351f, (int)(p.Flash * 260));
            if (p.God || p.Flying)
            {
                Tile(248, 20, 240, 65, Ink);
                if (p.God)
                {
                    Icon(13, 270, 39, 26);
                    Txt("GOD", 291, 29, 17, Gold);
                }
                if (p.Flying)
                {
                    Icon(38, 367, 39, 23);
                    Txt("NOCLIP", 387, 29, 17, Mint);
                    Txt("Space +    Ctrl −    Shift ×3", 263, 58, 15, White);
                }
            }
            Tile(22, 20, 214, 65, Ink, 223);
            Icon(45 + w.Weather, 44, 40, 28);
            Txt($"{w.Day}   /   {(int)w.Hour:00}:{(int)(w.Hour % 1 * 60):00}", 66, 30, 18, Gold, false, true);
            Icon(64, 178, 40, 23);
            Txt($"{w.Party.Count}/4", 195, 31, 16);
            Icon(50, 44, 68, 22);
            Txt($"{p.Level}", 71, 58, 18, White, true, true);
            Tile(94, 64, 126, 8, 0x46465a);
            int xp = (int)(126 * Sat(p.Xp / (60f * p.Level)));
            if (xp > 0)
                Tile(94, 64, xp, 8, Mint);

            Rect(507, 20, 266, 34, Ink, 190);
            for (int i = -2; i <= 2; i++)
            {
                int bearing = ((int)Round(yaw * 4 / PI) + i) % 8;
                if (bearing < 0)
                    bearing += 8;
                Txt(new[] { "С", "СВ", "В", "ЮВ", "Ю", "ЮЗ", "З", "СЗ" }[bearing], 640 + 51 * i, 28, 17, i == 0 ? Gold : Gray, true, true);
            }
            if (p.Duck && !p.Flying && !p.Swim)
                Txt("Скрытность • Ctrl", 22, 94, 17, Mint);
            if (w.Round == 0 && w.Inside(p.Pos) == null)
            {
                var nearest = w.Hollows.Where(h => h.Id != 2).MinBy(h => V.DistanceSquared(w.CaveMouth(h), p.Pos));
                if (nearest.Id != 0)
                {
                    V delta = w.CaveMouth(nearest) - p.Pos;
                    int direction = ((int)Round(Atan2(delta.X, -delta.Y) * 4 / PI) + 8) % 8;
                    Tile(678, 59, 219, 35, Ink, 216);
                    Txt($"Пещера  {new[] { "С", "СВ", "В", "ЮВ", "Ю", "ЮЗ", "З", "СЗ" }[direction]}  {(int)delta.Length()} м", 788, 68, 17, 0xbf96ff, true);
                }
            }
            int current = w.Zone(p.Pos);
            Tile(609, 59, 62, 43, Ink, 216);
            Icon(54 + current, 640, 80, 34);
            var town = w.Sites.MinBy(s => D(s.Pos, p.Pos))!;
            Tile(1042, 20, 216, 49, Ink, 220);
            Icon(w.Sign(town), 1066, 44, 32);
            Txt((int)D(town.Pos, p.Pos) + " м", 1090, 34, 18, w.Banner(town), false, true);
            Icon(38, 1171, 44, 26);
            Txt("M", 1190, 35, 17, White, false, true);
            Icon(40, 1223, 44, 22);
            Txt("F1", 1238, 36, 14);

            if (D(town.Pos, p.Pos) <= World.Border + 4)
            {
                Tile(907, 79, 351, 61, Ink);
                Icon(w.Sign(town), 935, 107, 35);
                Txt(Clans[town.Clan], 961, 87, 18, w.Banner(town), false, true);
                Txt(w.Rule(town), 961, 113, 15, White);
            }
            else
            if (p.Level == 1 && p.Bag[10] == 0 && p.Down <= 0 && !p.Swim && !p.Raft && p.Job == 0)
            {
                Tile(1042, 77, 216, 76, Ink);
                Icon(0, 1064, 97, 26);
                Txt($"{p.Bag[0]}/2", 1084, 88, 17, p.Bag[0] >= 2 ? Mint : White);
                Icon(1, 1157, 97, 26);
                Txt($"{p.Bag[1]}/2", 1177, 88, 17, p.Bag[1] >= 2 ? Mint : White);
                bool enough = p.Bag[0] >= 2 && p.Bag[1] >= 2;
                Txt(enough ? "C" : "E", 1060, 119, 20, Gold, false, true);
                Icon(enough ? 37 : 36, 1105, 130, 26);
                Icon(51, 1148, 130, 23);
                Icon(10, 1199, 130, 32);
            }

            if (w.Round > 0)
            {
                Tile(420, 151, 440, 40, Ink);
                Txt(w.TrialName, 640, 161, 19, D(w.Circle, p.Pos) > 21 ? 0xff8670 : Gold, true, true);
            }
            if (!wheel)
            {
                for (int j = 0; j < p.GoalsNow.Count; j++)
                {
                    var goal = p.GoalsNow[j];
                    int y = 162 + j * 40;
                    Tile(22, y, 142, 36, Ink, 212);
                    Icon(GoalIcon[goal.Kind], 43, y + 18, 26);
                    Txt(goal.Done + "/" + goal.Need, 65, y + 9, 16, White);
                    if (goal.Until > 0)
                        Txt((int)Max(0, goal.Until - w.Time) + "s", 116, y + 9, 16, Gold);
                    else
                        Txt("J", 140, y + 9, 16, Gray);
                    Rect(62, y + 29, 83 * goal.Done / goal.Need, 3, Mint);
                }
                if (p.Gear.Count > 0)
                {
                    Tile(22, 330, 111, 35, Ink);
                    Icon(17, 43, 347, 25);
                    Txt($"I    {p.Gear.Count}/{Player.GearLimit}", 62, 337, 16, Gold);
                }
                if (w.ChestNear(p.Pos) is { } chest)
                {
                    Tile(448, 451, 384, 39, Ink);
                    Txt(chest.Cave.ChestOpened(chest.Index) ? "Сундук пуст" : "E    Взять ресурсы из сундука", 640, 461, 18, Gold, true);
                }
                else if (w.Shrine(p.Pos) is Vault v)
                {
                    Tile(448, 451, 384, 39, Ink);
                    Icon(16, 475, 471, 26);
                    Txt(v.Ready > w.Time ? "Алтарь • " + (int)(v.Ready - w.Time) + " с" : w.Mode > 0 && !v.Beaten ? "Победите тролля" : "E    Кристалл и реликвия", 655, 461, 18, Gold, true);
                }
            }
            Tile(14, 574, 199, 110, Ink, 229);
            Bar(22, 582, "Жизнь", p.Hp, p.MaxHp, 0xf16a54);
            Bar(22, 607, "Силы", p.St, p.MaxSt, Mint);
            Bar(22, 632, "Еда", p.Food, 100, Gold);
            Bar(22, 657, "Вода", p.Water, 100, 0x63c7fa);
            if (p.Cold > 5 || p.Bleed > 0)
                Txt($"Холод {(int)p.Cold}%   " + (p.Bleed > 0 ? "Кровотечение • 7" : ""), 23, 553, 17, Gold);
            if (p.Show > 0 && p.Job == 0 && p.Bite <= 0)
            {
                Rect(381, 109, 518, 33, Ink, 214);
                Txt(p.Msg, 640, 116, 18, Gold, true);
            }
            if (p.Bag[20] > 0)
                Txt($"Y   Рация   {(int)p.Battery} с   /   R • заряд", 33, 118, 16, Gold);
            if (audio.Talking || audio.Failed)
                Txt(audio.Failed ? "Нет микрофона" : "V   В эфире", 34, 88, 18, Mint);
            const int rack = 309;
            Tile(rack, 634, 662, 63, Ink, 238);
            Rect(rack + 13, 635, 636, 1, Seam);
            for (int i = 0; i < 10; i++)
            {
                int n = i == 9 ? 21 : slots[i], x = rack + 6 + i * 65;
                bool active = n == p.Weapon && p.Bag[n] > 0;
                if (i > 0)
                    Rect(x, 646, 1, 36, Seam);
                if (active)
                {
                    Tile(x + 3, 639, 59, 51, 0x4a3728);
                    Rect(x + 10, 688, 45, 2, Gold);
                }
                Txt(((i + 1) % 10).ToString(), x + 8, 641, 13, active ? Gold : Gray, false, true);
                if (p.Bag[n] > 0)
                {
                    Icon(n, x + 32, 665, 34);
                    Txt(p.Bag[n].ToString(), x + 53, 677, 13, White, true, true);
                }
                else
                    Rect(x + 26, 665, 13, 1, Seam);
            }
            for (int i = 0; i < 6; i++)
            {
                int x = 442 + i * 66;
                Tile(x, 598, 61, 31, Ink, 205);
                Txt(i < 4 ? tabKeys[i == 0 ? 0 : i + 1] : i == 4 ? "G" : "V", x + 15, 606, 14, White, true, true);
                Icon(i < 4 ? tabSign[i == 0 ? 0 : i + 1] : i == 4 ? 41 : 42, x + 42, 613, 23);
            }

            DrawCircle(640, 360, 4, C(Ink, 150));
            DrawCircle(640, 360, 2, C(p.StrikeWind > 0 ? Gold : p.Block ? Mint : White));
            if (p.StrikeWind > 0 || p.Block)
                DrawCircleLines(640, 360, p.Block ? 10 : 8 + p.StrikeWind * 20, C(p.Block ? Mint : Gold, 210));
            string prompt = "";
            int symbol = 0;
            if (w.Party.Any(o => o.Down > 0 && o.Bite <= 0 && o != p && D(o.Pos, p.Pos) < 3))
            {
                prompt = "E    Поднять друга";
                symbol = 7;
            }
            else if (p.Hauling || w.LookProp(p) != null)
            {
                prompt = p.Hauling ? "Отпустите E • положить предмет" : "Удерживайте E • взять предмет";
                symbol = 36;
            }
            else if (w.Drops.Any(t => D(t.Pos, p.Pos) < 3))
            {
                prompt = "E    Забрать рюкзак";
                symbol = 36;
            }
            else if (w.Nearby(p) is Node n1)
            {
                int tool = w.Tool(n1);
                symbol = tool == 0 ? n1.Type : tool;
                prompt = tool == 0 ? "E    Подобрать • " + w.Description(n1) :
                    p.Bag[tool] == 0 ? w.Description(n1) + "    /    C   Создать • " + Items[tool] :
                    V.Dot(Unit(n1.Pos - p.Pos), p.Face) < .42f ? "Повернитесь к объекту" :
                    tool == 10 ? "Удерживайте E   •   Срубить дерево" : "E удерживать • добыть   /   Пробел • забраться";
            }
            else if (w.Town(p) is Site shop && !w.Enemy(shop))
            {
                prompt = "T    Торговля и задания";
                symbol = w.Open(shop) ? 8 : shop.Clan == 1 ? 3 : 2;
            }
            else if (w.Close(p, 5) != null)
            {
                prompt = "E    Набрать воду";
                symbol = 6;
            }
            else if (w.Close(p, 4) is Hut crop)
            {
                prompt = crop.Timer > 45 ? "E    Урожай" : "Рост • " + (int)crop.Timer + " / 45";
                symbol = -5;
            }
            else if (w.Close(p, 2) != null)
            {
                prompt = "E    Сделать домом";
                symbol = -3;
            }
            else if (w.Close(p, 0) is Hut fire)
            {
                prompt = $"E    Подбросить дрова • {(int)fire.Timer} с";
                symbol = -1;
            }
            else if (w.Land(p.Pos) < .65f && !p.Swim && !p.Raft)
            {
                prompt = "E    Рыбалка с удочкой";
                symbol = 14;
            }
            if (prompt != "" && !p.Flying && p.Hunt == 0)
            {
                bool need = prompt.Contains("Создать"), hold = prompt.Contains("Удерживайте");
                Tile(568, 402, 144, 46, Ink);
                if (prompt.StartsWith("Рост"))
                    Txt(prompt[7..], 640, 416, 17, White, true);
                else if (prompt.StartsWith("Повер"))
                {
                    Icon(43, 616, 425, 29);
                    Icon(symbol, 667, 425, 31);
                }
                else
                {
                    Txt(need ? "C" : prompt.StartsWith("T") ? "T" : "E", 587, 413, 21, Gold, false, true);
                    Icon(need ? 37 : hold ? 63 : 51, 632, 425, 25);
                    Icon(symbol, 677, 425, 34);
                }
                if (p.Job != 0)
                {
                    Tile(568, 451, 144, 8, Ink);
                    Tile(568, 451, Math.Max(1, (int)(144 * Sat(p.Effort))), 8, Mint);
                }
            }

            if ((p.Swim || p.Raft) && p.Bite <= 0)
            {
                Rect(464, 521, 352, 43, Ink, 235);
                Icon(p.Raft ? 15 : 35, 492, 542, 26);
                Txt($"{-w.Land(p.Pos):0.0} м", 640, 531, 20, White, true, true);
                Icon(62, 740, 542, 26);
                Txt("4 м", 762, 532, 18, Gold);
                if (p.Hunt > 0)
                {
                    Rect(397, 142, 486, 87, 0x561f22, 246);
                    Txt($"АКУЛА   •   {Max(0, World.Chase - p.Hunt):0.0} с", 640, 153, 25, Gold, true, true);
                    Txt("Вернитесь на мелководье! Глубина меньше 4 м", 640, 189, 18, White, true);
                    Rect(397, 225, (int)(486 * Sat(1 - p.Hunt / World.Chase)), 5, 0xff7965);
                }
                else if (!p.God && w.Land(p.Pos) < -2.5f)
                {
                    Rect(425, 148, 430, 39, Ink, 231);
                    Txt("Впереди опасная глубина   •   Акулы от 4 м", 640, 158, 18, Gold, true);
                }
            }
            if (p.Bite > 0)
            {
                float closing = Sat((1.35f - p.Down) * 2.1f);
                int h = (int)(360 * closing);
                Rect(0, 0, 1280, 720, 0x071820, (int)(closing * 245));
                for (int i = 0; i < 16; i++)
                {
                    int x = i * 80;
                    DrawTriangle(new V(x, h), new V(x + 40, h + 84), new V(x + 80, h), C(0xffe6c6));
                    DrawTriangle(new V(x, 720 - h), new V(x + 80, 720 - h), new V(x + 40, 642 - h), C(0xffe6c6));
                }
                Rect(0, 0, 1280, h, 0x291822);
                Rect(0, 720 - h, 1280, h, 0x291822);
                Rect(0, 306, 1280, 109, Ink, 234);
                Txt("Вас настигла акула", 640, 320, 31, Gold, true, true);
                Txt("Рюкзак останется на берегу", 640, 368, 21, White, true);
                return;
            }
            if (p.Down > 0)
            {
                Rect(0, 289, 1280, 125, Ink, 227);
                Txt($"Ранение • {(int)p.Down} с", 640, 308, 32, Gold, true, true);
                Txt("Друг может поднять вас клавишей E.  R • возродиться сейчас", 640, 359, 20, White, true);
            }
            if (wheel)
            {
                DrawCircle(640, 360, 197, C(Ink, 219));
                for (int i = 0; i < 8; i++)
                {
                    V pt = new V(640, 360) + Dir(i * PI / 4) * 137;
                    DrawCircleV(pt, 49, C(i == selected ? Gold : 0x31464b));
                    Icon(70 + i, (int)pt.X, (int)pt.Y, 60);
                    if (i == selected)
                        Txt(Emotes[i], 640, 392, 18, White, true, true);
                }
                DrawCircleV(new V(640, 360) + pointer * .5f, 6, C(Mint));
            }
        }
        void Map()
        {
            Icon(8, 455, 126, 28);
            Txt("Торг", 478, 116, 17, Mint);
            Icon(55, 553, 126, 28);
            Txt("Дар", 577, 116, 17, Gold);
            Icon(32, 648, 126, 28);
            Txt("Опасность", 670, 116, 17, 0xff8673);
            if (Button(zoom == 1 ? "Весь остров" : "Рядом", 815, 114, 155, 32))
                zoom = zoom == 1 ? 2 : 1;
            float scale = zoom == 1 ? .49f : .025f;
            V origin = zoom == 1 ? p.Pos : V.Zero;
            V Screen(V q) => new V(640, 376) + (q - origin) * scale;
            BeginScissorMode(258, 158, 764, 425);
            for (int x = 258; x < 1022; x += 6)
                for (int y = 158; y < 584; y += 6)
                {
                    V q = origin + new V(x - 640, y - 376) / scale;
                    float h = w.Land(q);
                    Rect(x, y, 6, 6, h <= 0 ? 0x286071 : Earth[w.Biome(q, h)]);
                }
            List<Rectangle> labels = [];
            void Dot(V q, string s, int color)
            {
                V v = Screen(q);
                DrawCircleV(v, 6, C(Ink));
                DrawCircleV(v, 4, C(color));
                if (v.X < 258 || v.X > 1022 || v.Y < 158 || v.Y > 582)
                    return;
                int width = (int)MeasureTextEx(heavy, s, 16, 0).X + 6;
                int x = Math.Min(1020 - width, (int)v.X + 9), y = Math.Clamp((int)v.Y - 8, 159, 562);
                for (int i = 0; i < 16 && labels.Any(box => CheckCollisionRecs(box, new Rectangle(x, y, width, 18))); i++)
                    y += v.Y > 370 ? -19 : 19;
                labels.Add(new Rectangle(x, y, width, 18));
                Txt(s, x + 1, y + 1, 16, Ink, false, true);
                Txt(s, x, y, 16, White, false, true);
            }
            if (w.Generation > 0)
            {
                for (int lane = -5; lane <= 5; lane++)
                {
                    for (int z = -7970; z < 7970; z += zoom == 1 ? 13 : 80)
                    {
                        V a = new(w.River(lane, z), z), b = new(w.River(lane, z + (zoom == 1 ? 13 : 80)), z + (zoom == 1 ? 13 : 80));
                        if (a.Length() < 7950)
                            DrawLineEx(Screen(a), Screen(b), zoom == 1 ? 5 : 1.4f, C(0x409db7));
                    }
                }
            }
            foreach (var ruin in w.Remains())
            {
                V pin = Screen(ruin.Pos);
                string name = ruin.Bridge ? "Старый мост" : "Руины • " + ruin.Age + " лет";
                if (zoom == 1)
                    Dot(ruin.Pos, name, 0xc1a89e);
                else
                    DrawCircleV(pin, 2, C(0xc1a89e));
                if (D(pin, GetMousePosition()) < 6)
                    tip = name;
            }
            foreach (var hole in w.Hollows)
            {
                V pin = Screen(w.CaveMouth(hole));
                DrawCircleV(pin, zoom == 1 ? 6 : 3, C(0xbf96ff));
                if (D(pin, GetMousePosition()) < 6)
                    tip = "Пещера • вход с юга";
            }
            foreach (var plot in w.Atlas())
            {
                V pin = Screen(plot.Pos);
                if (pin.X < 258 || pin.X > 1022 || pin.Y < 158 || pin.Y > 582)
                    continue;
                if (w.Sites.Any(t => t.Key == plot.Id))
                    continue;
                int tint = plot.Clan == 2 ? 0xff7962 : plot.Clan == 0 ? Mint : Gold;
                DrawCircleV(pin, zoom == 1 ? 5 : 1.75f, C(tint, 218));
                if (D(pin, GetMousePosition()) < (zoom == 1 ? 12 : 4))
                    tip = w.HamletName(plot) + " • " + Clans[plot.Clan];
            }
            foreach (var s in w.Sites)
            {
                V pt = Screen(s.Pos);
                if (zoom == 1)
                {
                    DrawCircleV(pt, World.Border * scale, C(w.Banner(s), 69));
                    DrawCircleLines((int)pt.X, (int)pt.Y, World.Border * scale, C(w.Banner(s)));
                }
                if (zoom == 1 || s.Key == 0 && D(Beach, s.Pos) > 500)
                    Dot(s.Pos, s.Name + (s.Threat > 0 ? " !" : ""), w.Banner(s));
                if (D(pt, GetMousePosition()) < (zoom == 1 ? 17 : 5) && Over(258, 158, 764, 425))
                    tip = Clans[s.Clan] + " • " + w.Rule(s);
            }
            for (int i = 2; zoom == 1 && i <= 3; i++)
                if ((w.Seals & (1 << (i - 2))) == 0)
                    Dot(w.Arena(i), Beasts[i], 0xff544e);
            if (zoom == 1)
            {
                if (w.Round > 0)
                    Dot(w.Circle, "Оборона", Mint);
                foreach (var vault in w.Vaults)
                {
                    V v = Screen(vault.Mouth);
                    DrawCircleV(v, 13, C(Ink));
                    Icon(81, (int)v.X, (int)v.Y, 23);
                    if (D(v, GetMousePosition()) < 16)
                        tip = "Пещера • вход с юга • " + (int)D(p.Pos, vault.Mouth) + " м";
                }
                foreach (var mob in w.Mobs.Where(m => m.Kind >= 8))
                {
                    V v = Screen(mob.Pos);
                    Icon(mob.Kind == 9 ? 80 : 32, (int)v.X, (int)v.Y, 22);
                }
            }
            foreach (var t in w.Drops)
                Dot(t.Pos, "Рюкзак", Gold);
            foreach (var h in w.Huts)
                if (h.Type == 2)
                    Dot(h.Pos, "Дом", Mint);
            if (zoom == 1)
                Dot(Beach, "Корабль", White);
            foreach (var o in w.Party)
            {
                if (o.Mark != V.Zero)
                    Dot(o.Mark, "+ " + o.Name, 0xff8584);
                Dot(o.Pos, o.Name, Mint);
            }
            DrawLineEx(Screen(p.Pos), Screen(p.Pos) + p.Face * 21, 3, C(Ink));
            EndScissorMode();
            Rect(1048, 82, 199, 560, Ink, 246);
            Txt("БИОМЫ", 1066, 107, 18, Mint, false, true);
            for (int j = 0; j < Zones.Length; j++)
            {
                int y = 150 + j * 44;
                Tile(1056, y - 5, 32, 31, Earth[j]);
                Icon(54 + j, 1072, y + 10, 25);
                Txt(Zones[j], 1095, y, 16, w.Zone(p.Pos) == j ? Gold : White);
            }
            Wrap(Tips[w.Zone(p.Pos)], 1066, 556, 160, 16, Gold);
            Txt("Остров " + (w.Island + 1), 264, 600, 18, Mint);
            if (game!.Owner)
            {
                if (turn == 0)
                {
                    if (w.Island > 0 && Button("Назад", 425, 593, 128, 35))
                        turn = -1;
                    if (Button("Дальше", 564, 593, 132, 35))
                        turn = 1;
                    Icon(81, 741, 610, 29);
                    Txt("Вход с юга", 767, 599, 16, Gray);
                    if (Over(425, 592, 272, 37))
                        tip = "Переход всей группы на соседний остров";
                }
                else
                {
                    Txt("Вся группа • местные поручения сбросятся", 386, 601, 15, Gold);
                    if (Button("Плыть", 755, 592, 130, 36, true))
                    {
                        if (game.Voyage(turn))
                        {
                            Set("");
                            return;
                        }
                        sailing = "Выйдите на сушу, отключите полёт и поднимите раненых";
                    }
                    if (Button("×", 896, 592, 91, 36))
                    {
                        turn = 0;
                        sailing = "";
                    }
                    if (sailing != "")
                        tip = sailing;
                }
            }
            else
                Txt("Сменить остров может хост", 560, 600, 17, Gray);
        }
        string feedback = "";
        void ConsolePanel()
        {
            if (game?.Owner != true)
            {
                Set("");
                return;
            }
            Tile(133, 75, 1014, 559, Ink, 253);
            Txt("Хост", 175, 108, 32, White, false, true);
            Icon(64, 355, 126, 31);
            Txt(w.Party.Count + " / 4", 381, 115, 19, Mint);
            Icon(63, 520, 126, 31);
            Txt($"{(int)w.Hour:00}:{(int)(w.Hour % 1 * 60):00}", 548, 115, 20, Gold);
            Txt("F2", 1021, 114, 19, Gray);
            if (Button("×", 1060, 103, 46, 40))
            {
                Set("");
                return;
            }
            Rect(172, 159, 928, 1, 0x44475a);
            void Run(int action, int id = 0)
            {
                bool ok = game.Admin(action, id);
                feedback = ok ? (action == 12 ? "Мир сохранён" : w.News[0]) : "Сейчас недоступно";
                if (ok && action == 10)
                {
                    yaw = 0;
                    pitch = -.12f;
                    Set("");
                }
            }
            if (Button(p.God ? "God  ON" : "God  OFF", 646, 105, 145, 41, p.God))
                Run(13);
            if (Button(p.Flying ? "Noclip  ON" : "Noclip  OFF", 803, 105, 184, 41, p.Flying))
                Run(14);
            if (Over(646, 105, 145, 41))
                tip = "Неуязвимость • только владелец";
            if (Over(803, 105, 184, 41))
                tip = "Полёт • Пробел вверх, Ctrl вниз, Shift ускорение";
            Txt("Погода", 177, 182, 18, Gray);
            for (int j = 0; j < 5; j++)
                if (Glyph(45 + j, Climate[j], 175 + j * 85, 214, 78, 58, w.Weather == j))
                    Run(j);
            if (Button("08:00", 175, 289, 202, 43))
                Run(5);
            if (Button("22:00", 386, 289, 207, 43))
                Run(6);
            int[] symbols = [33, 36, 31, 30];
            string[] hints = ["Вылечить группу и утолить голод и жажду", "Хосту по 10 единиц дерева, камня, трав и мяса", "Снять временную тревогу во всех лагерях", "Сохранить мир"];
            Txt("Группа и мир", 177, 362, 18, Gray);
            for (int i = 0; i < 4; i++)
                if (Glyph(symbols[i], hints[i], 175 + i * 106, 393, 99, 59))
                    Run(i == 3 ? 12 : i + 7);
            Txt("Переход к лагерю", 657, 182, 18, Gray);
            int row = 0;
            int[] order = Enumerable.Range(0, w.Sites.Count).OrderBy(i => D(w.Sites[i].Pos, p.Pos)).ToArray();
            int total = (order.Length + 3) / 4;
            if (Button("<", 878, 174, 49, 32))
                adminPage = (adminPage + total - 1) % total;
            if (Button(">", 1048, 174, 49, 32))
                adminPage = (adminPage + 1) % total;
            adminPage %= total;
            Txt($"{adminPage + 1}/{total}", 987, 182, 17, Gray, true);
            foreach (int i in order.Skip(adminPage * 4).Take(4))
            {
                Site camp = w.Sites[i];

                int y = 214 + row++ * 61;
                Icon(w.Sign(camp), 677, y + 22, 34);
                if (Button(camp.Name + "   " + (int)D(camp.Pos, p.Pos) + " м", 711, y, 385, 46))
                {
                    Run(10, i);
                    return;
                }
                if (Over(711, y, 385, 46))
                    tip = camp.Name + " • " + w.Rule(camp);
            }
            Txt("Животное в 7 м впереди", 177, 476, 18, Gray);
            for (int j = 0; j < 6; j++)
                if (Button(j == 4 ? "Тролль" : j == 5 ? "Дракон" : Beasts[4 + j], 175 + j * 155, 506, 149, 45))
                    Run(11, 4 + j);
            Txt(feedback, 640, 583, 18, Mint, true, true);
        }

        int selection, turn, adminPage;
        string sailing = "";
        void Forge()
        {
            Tile(107, 83, 1066, 568, Ink, 253);
            Txt("Снаряжение", 139, 105, 30, White, false, true);
            Icon(16, 863, 123, 33);
            Txt("Осколки  " + p.Shards, 890, 112, 19, Mint);
            if (Button("×", 1102, 105, 42, 37))
            {
                Set("");
                return;
            }
            var pick = p.Gear.Find(t => t.Id == selection) ?? p.Gear.LastOrDefault();
            for (int i = 0; i < Math.Max(Player.GearLimit, p.Gear.Count); i++)
            {
                int x = 138 + i % 6 * 86, y = 173 + i / 6 * 96;
                Relic? g = i < p.Gear.Count ? p.Gear[i] : null;
                bool over = Over(x, y, 79, 88);
                Tile(x, y, 79, 88, g == null ? 0x2a2a41 : RareColor[g.Grade]);
                Tile(x + 2, y + 2, 75, 84, g == pick && g != null ? 0x524365 : over ? 0x343959 : 0x202237, 255);
                if (g == null)
                    continue;
                Icon(GearIcon[g.Slot], x + 39, y + 40, 48);
                if (g.Unique > 0)
                    Icon(16, x + 14, y + 15, 19);
                if (g.Id == p.Equipped[g.Slot])
                    Icon(31, x + 64, y + 14, 21);
                Txt(g.Rank + (g.Tune == 0 ? "" : " +" + g.Tune), x + 39, y + 65, 15, RareColor[g.Grade], true, true);
                if (over)
                {
                    tip = g.Title;
                    if (Click)
                    {
                        selection = g.Id;
                        pick = g;
                    }
                }
            }
            Txt("Надето", 140, 476, 19, Gray);
            for (int j = 0; j < 3; j++)
            {
                var g = p.Gear.Find(r => r.Id == p.Equipped[j]);
                int x = 139 + 171 * j;
                if (Glyph(GearIcon[j], g?.Title ?? "Свободно", x, 508, 159, 61, false, "", g != null))
                    selection = g!.Id;
                if (g != null)
                    Rect(x + 12, 564, 135, 3, RareColor[g.Grade]);
            }
            Txt("При заполнении лишняя вещь разбирается в осколки.", 140, 595, 16, Gray);
            Tile(675, 166, 460, 465, 0x24263e);
            if (pick == null)
            {
                Icon(17, 904, 299, 111);
                Wrap("Создайте оружие, инструмент или латы. Другие находки дают задания, стражи и пещеры.", 729, 404, 351, 20);
                return;
            }
            var prev = p.Gear.Find(t => t.Id == p.Equipped[pick.Slot]);
            bool worn = prev == pick && (!(pick.Unique is 1 or 2) || p.Weapon == 0);
            Txt(pick.Title, 702, 195, 26, RareColor[pick.Grade], false, true);
            if (pick.Unique != 0)
                Txt(pick.Effect, 703, 478, 16, Mint, false, true);
            Txt((pick.Unique != 0 ? "Уникальное" : Grades[pick.Grade]) + "   /   Ур. " + pick.Rank + "   /   +" + pick.Tune, 703, 232, 18, Gray);
            for (int i = 0; i < 7; i++)
            {
                int value = pick.Value(i), delta = value - (prev?.Value(i) ?? 0);
                Txt(Affix[i], 704, 274 + i * 30, 17, value == 0 ? Gray : White);
                Txt("+" + value, 949, 274 + i * 30, 18, value == 0 ? Gray : White, true, true);
                if (delta != 0)
                    Txt((delta > 0 ? "+" : "") + delta, 1055, 274 + i * 30, 18, delta > 0 ? Mint : 0xff8167, true, true);
            }
            if (Glyph(31, worn ? "Уже надето" : "Надеть", 703, 499, 115, 53, worn, "", !worn))
                Send("equip", pick.Id);
            if (Glyph(32, "Улучшить все свойства на 1", 837, 499, 128, 53, false, "", pick.Tune < 5 && p.Shards >= pick.Tune + 2))
                Send("temper", pick.Id);
            if (Glyph(44, worn ? "Сначала наденьте замену" : "Разобрать на осколки", 983, 499, 122, 53, false, "", pick != prev))
                Send("salvage", pick.Id);
            Txt(worn ? "Надето" : "Надеть", 760, 569, 16, White, true);
            Txt(pick.Tune == 5 ? "Макс." : "−" + (2 + pick.Tune), 902, 569, 18, Gold, true);
            Txt("+" + (pick.Grade + 1), 1041, 569, 18, Mint, true);
        }
        void Missions()
        {
            Tile(107, 83, 1066, 568, Ink, 252);
            Txt("Экспедиция", 139, 106, 29, White, false, true);
            Txt("Остров " + (w.Island + 1) + "   /   Выполнено " + p.Completed, 703, 114, 18, Mint);
            if (Button("×", 1102, 105, 42, 37))
            {
                Set("");
                return;
            }
            string[] info = ["Подбирайте ветки, камни и растения • E", "Выложите рецепт по схеме в C", "Удерживайте E с топором или киркой", "Шипоспины, кабаны, стражи или вожак", "Вход с юга. Найдите кристалл и нажмите E", "Уходите в сторону от огненного конуса", "Поставьте любую постройку через B", "Враги засады помечены восклицательным знаком", "Торгуйте или подарите припасы • T"];
            for (int j = 0; j < 4; j++)
            {
                int y = 167 + j * 97;
                Tile(138, y, 593, 89, 0x282c46);
                if (j >= p.GoalsNow.Count)
                {
                    Txt("Следующая цель   " + (int)Max(0, p.NextGoal) + " с", 429, y + 33, 18, Gray, true);
                    continue;
                }
                var g = p.GoalsNow[j];
                Icon(GoalIcon[g.Kind], 177, y + 43, 47);
                Txt(Goals[g.Kind], 216, y + 12, 20, White, false, true);
                Txt(info[g.Kind], 216, y + 42, 15, Gray);
                Txt(g.Done + " / " + g.Need, 607, y + 13, 17, Mint, true);
                Rect(216, y + 69, 345, 5, 0x494965);
                Rect(216, y + 69, 345 * g.Done / g.Need, 5, Mint);
                if (g.Until > 0)
                    Txt((int)Max(0, g.Until - w.Time) + " с", 663, y + 43, 17, Gold, true);
                else if (Glyph(44, "Пропустить без награды", 665, y + 24, 44, 41))
                    Send("pass", g.Kind);
            }
            Txt("Награда за цель • опыт и осколки. За каждую вторую — предмет.", 139, 574, 16, Mint);
            Txt("Задания выполняются автоматически. Прогресс виден слева на экране.", 139, 605, 15, Gray);
            Tile(752, 167, 387, 380, 0x23243d);
            Icon(17, 790, 202, 36);
            Txt(w.Ending > 0 ? "Маяк зажжён" : "Соберите маяк", 824, 188, 23, Gold, false, true);
            if (w.Ending == 2)
                Txt("Хранители острова", 821, 222, 16, Gray);
            Txt((w.Seals & 1) > 0 ? "✓ Звонарь" : "Звонарь • крадитесь с Ctrl", 781, 252, 17);
            Txt((w.Seals & 2) > 0 ? "✓ Страж прилива" : "Страж прилива • уклоняйтесь", 781, 281, 17);
            Wrap(p.Quest < 0 ? "T • поручения в деревнях" : (w.Contract(p)?.Name ?? "Деревня") + " • " + Items[p.Need] + " × " + p.Amount, 780, 324, 326, 18, Mint);
            if (w.News.Count > 0)
                Wrap(w.News[0], 780, 379, 324, 15, Gray);
            if (w.Mode != 0)
            {
                if (Button(w.TrialName, 772, 429, 345, 42, w.Round > 0) && w.Round == 0 && w.RestUntil <= w.Time)
                {
                    Send("challenge");
                    Set("");
                    return;
                }
                if (Over(772, 429, 345, 42))
                    tip = "Оборона на суше • 180 секунд • не покидайте круг • награда от эпической";
            }

            if (w.Seals == 3 && w.Ending == 0)
            {
                if (D(Beach, p.Pos) > 12)
                    Txt("Вернитесь к кораблю", 781, 492, 17, Gold);
                else
                {
                    if (Button("Спастись", 772, 485, 163, 40))
                        Send("end", 1);
                    if (Button("Остаться", 947, 485, 170, 40))
                        Send("end", 2);
                }
            }
            if (Button("I   Снаряжение", 754, 569, 184, 47))
                Set("Снаряжение");
            if (Button("M   Карта", 951, 569, 186, 47))
                Set("Карта");
        }

        void Panel()
        {
            Rect(0, 0, 1280, 720, 0x05151c, 181);
            if (panel == "Хост")
            {
                ConsolePanel();
                return;
            }
            Tabs();
            if (panel == "Снаряжение")
            {
                Forge();
                return;
            }
            if (panel == "Журнал")
            {
                Missions();
                return;
            }
            if (panel == "Ремесло")
            {
                Workbench();
                return;
            }
            if (panel is "Рюкзак" or "Строительство" or "Обмен")
            {
                Catalog();
                return;
            }
            Rect(229, 78, 822, 564, Ink, 248);
            Rect(229, 78, 822, 3, Mint);
            Txt(panel, 260, 102, 31, White, false, true);
            if (Button("×", 988, 96, 39, 32))
            {
                Set("");
                return;
            }
            void Line(string text, int i, int col = White) => Txt(text, 265, 165 + i * 33, 18, col);
            switch (panel)
            {
                case "Помощь":
                    string[] lines = [
                      "WASD   Ходьба     Shift   Бег     Ctrl   Красться     Пробел   Прыжок     Alt   Рывок",
          "ЛКМ   Удар с замахом     Q   Сильный удар     ПКМ   Блок только спереди",
          "Парирование: поднимите блок перед попаданием. Огонь дракона обходите или уклоняйтесь.",
          "Красный круг предупреждает об атаке. Ствол дерева закрывает обзор, но не глушит шум.",
          "Ctrl   Пролезть под низкой аркой    Пробел у валуна   Забраться",
          "E   Собрать или использовать    Удерживать E   Нести ящик, бочку или полено",
          "C   Крафт 3 × 3. ЛКМ добавляет, ПКМ убирает. Схемы можно сдвигать и отражать.",
          "I   Снаряжение и кузница. B   Строительство. E у убежища сохраняет точку появления.",
          "Костёр согревает и лечит. В C можно жарить мясо. Колодец даёт воду.",
          "T   Обмен и задания в деревне. Tab   Передача предмета ближайшему другу.",
          "V   Удерживать для речи     G   Удерживать и выбрать мышью     H   Упасть",
          "F   Свет     СКМ   Метка     J   Журнал     M   Карта     K   Навыки     9   Самокат",
          "Плавание • WASD и Shift. На глубине 4 м акула атакует через 6 секунд.",
          "Esc   Настройки и выход     F5   Сохранить на хосте. Мир в меню продолжает жить.",
          "Y   Рация    R   Заряд за камень    F2   Хост    M   Наведите мышь на лагерь"];
                    for (int i = 0; i < lines.Length; i++)
                        Line(lines[i], i, i % 4 == 0 ? Gold : White);
                    break;
                case "Карта":
                    Map();
                    break;
                case "Развитие":
                    Line($"Характеристики   +{p.Points}                                    Специализации   +{p.Perks}", 0, Gold);
                    for (int i = 0; i < 8; i++)
                    {
                        if (Button(Stats[i] + "   " + p.Stat[i], 265, 204 + i * 44, 364))
                            Send("stat", i);
                        if (Button(Skills[i] + "   " + p.Skill[i] + "/3", 642, 204 + i * 44, 374))
                            Send("skill", i);
                    }
                    if (Button("Вернуть очки • 1 кристалл", 265, 573, 365))
                        Send("reset");
                    break;

                case "Меню":
                    Line($"Мир {w.Seed}   /   {Modes[w.Mode]}   /   {GetFPS()} FPS    •    Симуляция продолжается", 0, Gold);
                    if (Button("Детализация   " + new[] { "Низкая", "Средняя", "Высокая" }[detail], 265, 214, 348))
                        detail = (detail + 1) % 3;
                    if (Button("Угол обзора   " + fov, 265, 264, 348))
                        fov = fov >= 91 ? 61 : fov + 5;
                    if (Button("Мышь   × " + opt.Mouse, 265, 314, 348))
                        opt.Mouse = opt.Mouse >= 2 ? .5f : opt.Mouse + .25f;
                    int j = 0;
                    foreach (var o in w.Party)
                        if (o != p)
                        {
                            if (Button(o.Name + (audio.Muted.Contains(o.Name) ? " • включить" : " • заглушить"), 640, 214 + j++ * 50, 360))
                            {
                                if (!audio.Muted.Add(o.Name))
                                    audio.Muted.Remove(o.Name);
                            }
                        }
                    if (Button("Звук   " + (int)(100 * opt.Volume) + "%", 265, 438, 348))
                        opt.Volume = opt.Volume >= .99f ? 0 : opt.Volume + .2f;
                    if (Button("Управление", 265, 382, 348))
                        Set("Помощь");
                    if (game!.Remote == null && Button("Сохранить", 640, 382, 360))
                        game.Save();
                    if (game!.Owner && Button("F2   Панель хоста", 640, 438, 360))
                    {
                        feedback = "";
                        Set("Хост");
                    }
                    if (Button("Продолжить", 265, 545, 348, 54, true))
                        Set("");
                    if (Button("В главное меню", 640, 545, 360, 54))
                        Stop();
                    break;
            }
        }
        public IEnumerable<int> Run(bool demo)
        {
            int frames = 0;
            while (!WindowShouldClose() && !quit)
            {
                float dt = Min(GetFrameTime(), .075f);
                if (demo && frames == 5)
                {
                    game = new Lobby();
                    game.W = World.Create(714, 2);
                    game.Me = w.Enter("Тест", 0, 0);
                    pitch = -.22f;
                }
                tip = "";
                BeginDrawing();
                ClearBackground(C(Ink));
                if (game == null)
                    Menu();
                else
                {
                    try
                    {
                        if (!waiting && (!demo || frames < 107))
                            Controls(dt);
                        if (demo && frames == 65)
                        {
                            wheel = true;
                            selected = 1;
                        }
                        if (demo && frames is 52 or 53)
                        {
                            game.Control(new Input { Work = true });
                            var target = w.Nearby(p);
                            if (target != null)
                                w.Progress[target.Value.Id] = .63f;
                        }
                        game.Step(dt);
                        if (waiting && w.Party.Count > 0)
                        {
                            waiting = false;
                            yaw = p.Yaw;
                            pitch = p.Pitch;
                        }
                        if (game.Error != "")
                        {
                            Stop();
                        }
                        else if (waiting)
                        {
                            Txt("Вход в мир…    Esc • отмена", 640, 350, 28, Gold, true);
                            if (Press(256))
                                Stop();
                        }
                        else
                        {
                            fx.Render(w, p, false, opt.Volume);
                            bool radio = Held('Y') && p.Bag[20] > 0 && p.Battery > .04f;
                            audio.Tick(game, (Held('V') || radio) && panel == "" && IsWindowFocused(), radio);
                            scene.Draw(w, p, yaw, pitch, false);
                            if (panel == "" || p.Bite > 0)
                                Hud();
                            if (panel != "" && p.Bite <= 0)
                                Panel();
                        }
                    }
                    catch (Exception e) { Console.Error.WriteLine(e); Stop(); status = e.Message; if (demo) throw; }
                }
                Tooltip();
                EndDrawing();
                if (demo)
                {
                    if (frames is >= 74 and <= 110 or 66 or 67 or 68 or 69 or 70 or 71 or 72 or 73 or 3 or 9 or 13 or 17 or 21 or 25 or 29 or 33 or 37 or 41 or 45 or 49 or 53 or >= 54 and <= 65)
                        TakeScreenshot("screen" + frames + ".png");
                    if (frames == 10)
                        panel = "Помощь";
                    if (frames == 14)
                        panel = "Карта";
                    if (frames == 18)
                    {
                        panel = "";
                        p.Pos = w.Arena(2) + new V(0, 10);
                        pitch = .06f;
                        yaw = 0;
                    }
                    if (frames == 22)
                    {
                        Set("Ремесло");
                        chosen = 1;
                        p.Bag[0] = 4;
                        p.Bag[1] = 3;
                    }
                    if (frames == 26)
                    {
                        panel = "Рюкзак";
                        chosen = 10;
                    }
                    if (frames == 30)
                    {
                        panel = "Строительство";
                        chosen = 2;
                    }
                    if (frames == 34)
                    {
                        panel = "Обмен";
                        p.Pos = w.Sites[0].Pos;
                        chosen = 2;
                    }
                    if (frames == 38)
                    {
                        panel = "";
                        p.Pos = Beach + new V(0, 31);
                        yaw = PI;
                        pitch = -.06f;
                    }
                    if (frames == 42)
                    {
                        p.Pos = Beach + new V(0, 52);
                        p.Hunt = 3;
                        p.Shark = p.Pos + p.Face * 5;
                        pitch = -.08f;
                    }
                    if (frames == 46)
                    {
                        p.Hunt = 5.99f;
                    }
                    if (frames == 50)
                    {
                        p.Bite = p.Down = 0;
                        p.Hp = 100;
                        p.Swim = false;
                        p.Pos = Beach;
                        p.Hunt = 0;
                    }
                    if (frames == 51)
                    {
                        var n = w.Nodes(Beach, 10).First(o => w.Tool(o) == 10 && w.Land(o.Pos) > 2);
                        p.Pos = n.Pos + new V(0, 1.4f);
                        p.Bag[10] = 1;
                        pitch = -.19f;
                        yaw = 0;
                    }
                    if (frames >= 53 && frames <= 61)
                    {
                        panel = "";
                        pitch = -.19f;
                        yaw = .35f;
                        p.Pos = Trail[frames - 53];
                        p.Show = 0;
                        p.Job = 0;
                        p.Weapon = 0;
                        p.Cmd = new();
                        p.St = 100;
                    }
                    if (frames == 62)
                    {
                        p.Pos = Beach;
                        Set("Ремесло");
                        chosen = 1;
                        p.Bag[0] = 4;
                        p.Bag[1] = 3;
                        brush = 1;
                        Place(0, false);
                        Place(1, false);
                        brush = 0;
                        Place(4, false);
                        Place(7, false);
                        if (board != "ss..w..w.")
                            throw new Exception("grid placement");
                    }
                    if (frames == 63)
                    {
                        Place(7, true);
                        if (board != "ss..w....")
                            throw new Exception("grid removal");
                    }
                    if (frames == 64)
                        Set("");
                    if (frames == 65)
                        Set("Хост");
                    if (frames == 66)
                    {
                        p.Pos = w.Sites[10].Pos;
                        p.Bag[3] = 3;
                        Set("Обмен");
                    }
                    if (frames == 67)
                    {
                        Set("");
                        p.Pos = w.Sites[11].Pos + new V(0, 10);
                        yaw = 0;
                        pitch = -.15f;
                    }
                    if (frames == 68)
                        Set("Карта");
                    if (frames >= 69 && frames <= 72)
                    {
                        Set("");
                        p.Pos = Beach + new V(0, -7);
                        yaw = 0;
                        pitch = -.35f;
                        w.Mobs.Clear();
                        w.Spawn(frames - 65, p.Pos + new V(0, -3));
                        w.Mobs[0].Yaw = PI;
                        w.Mobs[0].Stun = 2;
                    }
                    if (frames >= 73 && frames < 81)
                    {
                        Set("");
                        int j = (frames - 73) % 4;
                        Site camp = w.Sites[j == 0 ? 0 : 9 + j];
                        yaw = 0;
                        pitch = frames < 77 ? -.16f : -.64f;
                        p.Pos = camp.Pos + new V(0, frames < 77 ? 9 : 35);
                        p.Y = frames < 77 ? 0 : 25;
                        p.Flying = frames >= 77;
                        p.God = true;
                        w.Mode = 0;
                        w.Weather = 0;
                        p.Show = 0;
                        for (int k = 0; k < 4; k++)
                        {
                            var actor = camp.People[k];
                            actor.Pos = camp.Pos + new V((k - 1.5f) * 1.25f, 5.4f);
                            actor.Yaw = PI;
                            actor.Hunting = false;
                        }
                    }
                    if (frames == 81)
                    {
                        p.Flying = true;
                        Set("Хост");
                    }
                    if (frames == 82)
                    {
                        Set("");
                        p.Flying = false;
                        p.Pos = Beach;
                        yaw = 0;
                        pitch = -.19f;
                        p.Weapon = 10;
                        p.Swing = .23f;
                    }
                    if (frames >= 83 && frames <= 88)
                    {
                        Set("");
                        w.Huts.Clear();
                        w.Huts.Add(new Hut { Type = frames - 83, Pos = Beach + new V(0, -8), Timer = 100 });
                        p.Pos = Beach;
                        p.Y = 0;
                        pitch = -.05f;
                        yaw = 0;
                        p.Weapon = 0;
                    }
                    if (frames == 89)
                    {
                        p.God = true;
                        p.Flying = false;
                        w.Huts.Clear();
                        w.Mode = 2;
                        w.Mobs.Clear();
                        p.Pos = new Vault { Pos = w.Hollows.First(v => v.Id == 1).Pos, Noise = w.Seed, Id = 1 }.Spine(8);
                        w.Stream(true);
                        yaw = 0;
                        pitch = .025f;
                        p.Lamp = true;
                    }
                    if (frames == 90)
                    {
                        p.Pos = Beach + new V(0, -19);
                        w.Mobs.Clear();
                        w.Spawn(9, p.Pos + new V(0, -14));
                        w.Mobs[0].Yaw = PI;
                        w.Mobs[0].Wind = 1.3f;
                        pitch = .12f;
                    }
                    if (frames == 91)
                    {
                        for (int j = 0; j < 9; j++)
                            p.FindGear(j % 5, j % 3);
                        p.Shards = 12;
                        Set("Снаряжение");
                        selection = 5;
                    }
                    if (frames == 92)
                    {
                        Set("Журнал");
                        p.Offer(3);
                        p.Offer(4);
                    }
                    if (frames == 93)
                        Set("Карта");
                    if (frames == 94)
                        zoom = 2;
                    if (frames == 95)
                    {
                        Set("Хост");
                        zoom = 1;
                    }
                    if (frames == 96)
                    {
                        Set("");
                        p.Pos = w.Vaults.First(v => v.Id == 1).Mouth + new V(0, 18);
                        pitch = .02f;
                        w.Mobs.Clear();
                        p.Show = 0;
                    }
                    if (frames == 97)
                    {
                        p.Pos = w.Vaults.First(v => v.Id == 1).Spine(-18);
                        yaw = 0;
                        pitch = -.11f;
                    }
                    if (frames == 98)
                    {
                        p.Pos = Beach + new V(0, -19);
                        p.Show = 0;
                        pitch = 0;
                        w.Challenge(p);
                    }
                    if (frames == 99)
                    {
                        w.Round = 0;
                        var span = w.Remains().First(v => v.Bridge);
                        p.Pos = span.Pos + new V(-30, 0);
                        yaw = PI / 2;
                        pitch = -.07f;
                    }
                    if (frames == 100)
                    {
                        var span = w.Remains().First(v => v.Bridge);
                        p.Pos = span.Pos + new V(-17, 32);
                        p.Flying = true;
                        p.Y = Max(0, 43 - w.Land(p.Pos));
                        yaw = .43f;
                        pitch = -.59f;
                    }
                    if (frames == 101)
                    {
                        p.Pos = w.Remains().First(v => !v.Bridge).Pos + new V(0, 23);
                        p.Y = 6;
                        yaw = 0;
                        pitch = -.32f;
                    }
                    if (frames == 102)
                    {
                        p.FindGear(4, 1, 4);
                        selection = p.Serial;
                        Set("Снаряжение");
                    }
                    if (frames == 103)
                    {
                        Set("");
                        p.Flying = false;
                        p.Y = 0;
                        p.Pos = Beach;
                        yaw = 0;
                        pitch = -.13f;
                        p.Manage("equip", p.Serial);
                        p.FindGear(4, 0, 1);
                        p.Manage("equip", p.Serial);
                    }
                    if (frames == 104)
                    {
                        p.FindGear(4, 0, 2);
                        p.Manage("equip", p.Serial);
                        p.FindGear(4, 1, 3);
                        p.Manage("equip", p.Serial);
                    }
                    if (frames == 105)
                    {
                        p.Flying = true;
                        p.Pos = Beach + new V(202, -558);
                        p.Y = 93;
                        yaw = .35f;
                        pitch = -.42f;
                    }
                    if (frames == 106)
                    {
                        p.Flying = false;
                        p.Pos = World.ShoreGap + V.UnitY * 4;
                        p.Y = 0;
                        w.Round = 0;
                        yaw = 0;
                        pitch = -.09f;
                    }
                    if (frames == 107)
                    {
                        p.Pos = World.ShoreGap + V.UnitY * .48f;
                        p.Cmd = new Input { Crouch = true };
                    }
                    if (frames == 108)
                    {
                        p.Pos = Beach + new V(0, -17);
                        p.Cmd = new Input { Work = true, Pitch = -.18f };
                        p.LastInput = w.Time;
                        w.Props.Add(new CarryProp { Pos = p.Pos - V.UnitY * 1.38f, Y = .85f, Holder = p.Name });
                        pitch = -.18f;
                    }
                    if (frames == 109)
                        p.Cmd = new Input();
                    if (++frames > 110)
                        break;
                }
                yield return frames;
            }
            Stop();
            fx.Dispose();
            search?.Dispose();
            scene.Close();
            if (!demo)
                Store();
        }
    }
    static void Main(string[] args)
    {
        if (args.Contains("--test"))
        {
            Test();
            return;
        }
        foreach (int _ in Play(args.Contains("--demo")))
        {
        }
    }
    internal static IEnumerable<int> Play(bool demo)
    {
        SetConfigFlags(ConfigFlags.Msaa4xHint);
        InitWindow(1280, 720, "LOST EDEN  /  Bereg golosov");
        if (!IsWindowReady())
            yield break;
        SetExitKey(K.Null);
        SetTargetFPS(60);
        InitAudioDevice();
        if (IsAudioDeviceReady())
            SetAudioStreamBufferSizeDefault(640);
        string dir = OperatingSystem.IsWindows() ? Environment.GetFolderPath(Environment.SpecialFolder.Fonts) : "/usr/share/fonts/truetype/dejavu";
        int[] glyphs = Enumerable.Range(32, 95).Concat(Enumerable.Range(1040, 64)).Concat("×—–…−•ёЁ«»°".Select(c => (int)c)).Distinct().ToArray();
        Font Load(string win, string other)
        {
            Font f = LoadFontEx(Path.Combine(dir, OperatingSystem.IsWindows() ? win : other), 52, glyphs, glyphs.Length);
            SetTextureFilter(f.Texture, TextureFilter.Bilinear);
            return f;
        }
        font = Load("arial.ttf", "DejaVuSans.ttf");
        heavy = Load("arialbd.ttf", "DejaVuSans-Bold.ttf");
        foreach (int frame in new UI().Run(demo))
            yield return frame;
        UnloadFont(font);
        UnloadFont(heavy);
        if (IsAudioDeviceReady())
            CloseAudioDevice();
        CloseWindow();
    }
}
