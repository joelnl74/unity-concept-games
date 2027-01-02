using System; using System.Linq; using System.Text; using System.Threading.Tasks; using UnityEngine; using UnityEditor;
using ConceptGames.FourMages; using ConceptGames.FourMages.Online;
/// Whole dungeons with a stand-in for the player and three friends of the computer. Many runs at once.
public static class Runs
{
    const string Folder = "Assets/Games/FourMages/Config/";
    const float Step = 0.02f;
    static readonly string[] Floors = { "NorthWalk", "Ossuary", "DrownedWorks" };
    static T L<T>(string n) where T : ScriptableObject => AssetDatabase.LoadAssetAtPath<T>(Folder + n + ".asset");
    class Run { public string Name; public int Seed; public BattleRunner Runner; public PlainPilot[] Pilots; public int People; public HeroClass[] Party; public float Time, PlayerDown, Near, NearCount, Lead, LeadCount, Lowest; public int Mine, Theirs, Falls, PlayerFalls, Swings, Guards, WarriorFalls, Lost; public bool HasDoors = true; public float BossFrom = -1, BossTo, BossOutside, ShutAfter = -1, AllDown; public int BossFalls, BossPlayerFalls; public string End; public int[] FloorFalls = new int[3]; }

    /// Every fight goes this way, or -1: as dealt. Only changed before the runs begin.
    static int way = -1;
    static FloorSettings Floor(string name) => Floor(name, true);
    static FloorSettings Floor(string name, bool hasDoors)
    {
        FloorSettings floor = L<FloorConfig>(name).ToSettings();
        if (!hasDoors) floor.ClosedRooms = new ClosedRoom[0];
        for (int i = 0; i < floor.Encounters.Length && way >= 0; i++) { floor.Encounters[i].groups = floor.Encounters[i].GroupsOf(way); floor.Encounters[i].others = null; }
        return floor;
    }

    /// The player never finished a run before. Only changed before the runs begin.
    static bool isNew;

    static Run Make(string name, HeroClass[] party, int seed, int people, bool hasDoors = true)
    {
        ProgressConfig levels = L<ProgressConfig>("ProgressConfig");
        var s = new BattleSettings(L<MageConfig>("MageConfig").ToSettings(), L<EnemyConfig>("EnemyConfig").ToSettings(), L<ComboConfig>("ComboConfig").ToSettings(),
            L<SwarmConfig>("NorthWalkSwarm").ToSettings(), L<SpellBook>("SpellBook").ToSettings(), Array.ConvertAll(Floors, f => Floor(f, hasDoors)),
            L<PartyConfig>("PartyConfig").ToSettings(party, levels, new[] { new HeroProgress(1, 0, isNew), default, default, default }), L<WarriorConfig>("WarriorConfig").ToSettings(), levels.Talents);
        var r = new Run { HasDoors = hasDoors, Name = name, Seed = seed, Party = party, People = (1 << people) - 1, Runner = new BattleRunner(s, L<AiMageConfig>("AiMageConfig"), seed, Step) };
        r.Pilots = Enumerable.Range(0, people).Select(i => new PlainPilot(i, seed * 7 + i, L<AiMageConfig>("AiMageConfig").ToSettings(), Array.ConvertAll(Floors, f => L<FloorConfig>(f).ToSettings()))).ToArray();
        return r;
    }

    static void Play(Run r)
    {
        var c = new MageCommand[4]; Battle b = r.Runner.Battle; int i = 0;
        for (; i < 45000 && !b.IsOver; i++)
        {
            for (int p = 0; p < r.Pilots.Length; p++) c[p] = r.Pilots[p].Think(b, Step);
            r.Runner.Step(c, r.People);
            foreach (BattleEvent e in b.Events)
            {
                if (e.Kind == BattleEventKind.MageFell) { r.Falls++; r.FloorFalls[b.RoomNumber]++; if (e.Slot < r.Pilots.Length) r.PlayerFalls++; else if (r.Party[e.Slot] == HeroClass.Warrior) r.WarriorFalls++; }
                if (e.Kind == BattleEventKind.Combo) { if (e.Slot < r.Pilots.Length) r.Mine++; else r.Theirs++; }
                if (e.Kind == BattleEventKind.WeaponSwung && e.Slot >= r.Pilots.Length) { r.Swings++; if (e.Weapon == WeaponKind.Shield) r.Guards++; }
            }
            r.PlayerDown += b.Mages[0].IsDown ? Step : 0f;
            int boss = b.Crowd.FindBoss();
            if (boss >= 0)
            {
                if (r.BossFrom < 0) r.BossFrom = i * Step;
                r.BossTo = i * Step; r.BossOutside += Court.Contains(b.Crowd.Enemies[boss].Position) ? 0f : Step;
                foreach (BattleEvent e in b.Events) { if (e.Kind == BattleEventKind.MageFell) { r.BossFalls++; if (e.Slot < r.Pilots.Length) r.BossPlayerFalls++; } if (e.Kind == BattleEventKind.DoorsShut) r.ShutAfter = i * Step - r.BossFrom; }
            }
            if (b.Phase == BattlePhase.Fighting && i % 10 == 0)
                for (int m = 1; m < 4; m++) { if (b.Mages[m].IsDown) continue;
                    float near = 99f; for (int o = 0; o < 4; o++) if (o != m) near = Mathf.Min(near, (b.Mages[o].Position - b.Mages[m].Position).magnitude);
                    r.Near += near < 1.5f ? 1 : 0; r.NearCount++;
                    if (r.Party[m] == HeroClass.Warrior && !b.Mages[m].IsHuman) { r.Lead += (b.Mages[m].Position - b.Mages[0].Position).magnitude; r.LeadCount++; } }
        }
        r.Time = i * Step; r.End = b.Phase + " " + r.Seed + (b.Phase == BattlePhase.Won ? "" : " floor " + (b.RoomNumber + 1) + Detail(b));
    }

    static string Detail(Battle b)
    {
        if (b.IsOver) return "";
        return "\n   boons " + b.Floor.Boons.IsOpen + " stair " + b.Floor.IsStairOpen + " " + b.Floor.FightTitle + ", heroes: " + string.Join("; ", b.Mages.Select(m => $"{m.Class} {m.Position} hp {m.HealthShare:0.0} down {m.IsDown} runes {m.RuneCount} aim {m.AimPoint}")) +
            "\n   enemies: " + string.Join("; ", b.Crowd.Enemies.Select((e, n) => (e, n)).Where(x => x.e.IsAlive).Take(8).Select(x => $"{x.e.Kind} {x.e.Position} hp {x.e.Health:0} mark {x.e.Mark.IsActive}")) + "\n";
    }

    static string Go(string file, int seeds, params (string name, HeroClass[] party, int people)[] kinds)
    {
        var watch = System.Diagnostics.Stopwatch.StartNew();
        var runs = kinds.SelectMany(k => Enumerable.Range(1, seeds).Select(s => Make(k.name, k.party, s, k.people))).ToArray();
        string path = Application.dataPath + "/../../" + file + ".txt"; System.IO.File.Delete(path);
        Task.Run(() => { try { Parallel.ForEach(runs, new ParallelOptions { MaxDegreeOfParallelism = Mathf.Clamp(Environment.ProcessorCount / 2, 4, 16) }, r => { try { Play(r); } catch (Exception e) { r.End = e.ToString(); } }); System.IO.File.WriteAllText(path, Report(runs, watch)); } catch (Exception e) { System.IO.File.WriteAllText(path, e.ToString()); } });
        return runs.Length + " runs started";
    }
    static string Report(Run[] runs, System.Diagnostics.Stopwatch watch)
    {
        var o = new StringBuilder();
        foreach (var g in runs.GroupBy(r => r.Name))
        {
            var won = g.Where(r => r.End.StartsWith("Won")).ToArray();
            o.AppendLine($"{g.Key,-12} won {won.Length}/{g.Count()} time {(won.Length > 0 ? won.Average(r => r.Time) : 0):0} s, falls {g.Average(r => r.Falls):0.0} (player {g.Average(r => r.PlayerFalls):0.0}, warrior friend {g.Average(r => r.WarriorFalls):0.0}; floors {string.Join("/", Enumerable.Range(0, 3).Select(f => g.Average(r => r.FloorFalls[f]).ToString("0.0")))}), player down {g.Average(r => r.PlayerDown):0} s, friends' swings {g.Average(r => r.Swings):0} guards {g.Average(r => r.Guards):0}, combos player {g.Average(r => r.Mine):0} friends {g.Average(r => r.Theirs):0}, crowded {100f * g.Sum(r => r.Near) / g.Sum(r => r.NearCount):0}%, warrior to player {g.Sum(r => r.Lead) / Mathf.Max(1f, g.Sum(r => r.LeadCount)):0.0} m; {string.Join(", ", g.Where(r => !r.End.StartsWith("Won")).Select(r => r.End.Length > 900 ? r.End.Substring(0, 900) : r.End))}");
        }
        return o + $"{watch.ElapsedMilliseconds} ms";
    }

    static readonly Rect Court = new Rect(21.5f, 5f, 28f, 20f);
    /// The boss with and without the doors of its room, for the parties that people play. The result is in runs_doors.txt.
    public static string Doors()
    {
        const int Seeds = 60; var kinds = new[] { K("M+WMM", M, W, M, M, 1), K("W+MMM", W, M, M, M, 1), K("MM+WM", M, M, W, M, 2), K("MW+MM", M, W, M, M, 2) };
        var runs = kinds.SelectMany(k => new[] { false, true }.SelectMany(d => Enumerable.Range(1, Seeds).Select(s => Make(k.Item1 + (d ? " doors" : " open"), k.Item2, s, k.Item3, d)))).ToArray();
        string path = Application.dataPath + "/../../runs_doors.txt"; System.IO.File.Delete(path); var watch = System.Diagnostics.Stopwatch.StartNew();
        Task.Run(() => { try { Parallel.ForEach(runs, new ParallelOptions { MaxDegreeOfParallelism = Mathf.Clamp(Environment.ProcessorCount / 2, 4, 12) }, r => { try { Play(r); } catch (Exception e) { r.End = e.ToString(); } }); System.IO.File.WriteAllText(path, DoorReport(runs) + watch.ElapsedMilliseconds + " ms\n\n" + Report(runs, watch)); } catch (Exception e) { System.IO.File.WriteAllText(path, e.ToString()); } });
        return runs.Length + " runs started";
    }
    static string DoorReport(Run[] runs)
    {
        var o = new StringBuilder();
        foreach (var g in runs.GroupBy(r => r.Name))
        {
            var met = g.Where(r => r.BossFrom >= 0).ToArray(); var won = met.Where(r => r.End.StartsWith("Won")).ToArray(); double mean = met.Average(r => r.BossFalls);
            float[] t = won.Select(r => r.BossTo - r.BossFrom).OrderBy(x => x).ToArray();
            o.AppendLine($"{g.Key,-12} met the boss {met.Length}/{g.Count()}, won {won.Length}, lost {met.Count(r => r.End.StartsWith("Lost"))}, stuck {met.Count(r => !r.End.StartsWith("Won") && !r.End.StartsWith("Lost"))}; boss fight {t.Average():0.0} s (middle {t[t.Length / 2]:0.0}, longest {t.Last():0.0}); falls {mean:0.00} +- {Math.Sqrt(met.Sum(r => (r.BossFalls - mean) * (r.BossFalls - mean)) / (met.Length - 1) / met.Length):0.00}, of players {met.Average(r => r.BossPlayerFalls):0.00}; runs without a fall {met.Count(r => r.BossFalls == 0)}; boss outside its room {met.Average(r => r.BossOutside):0.0} s, in {met.Count(r => r.BossOutside > 1f)} runs; doors shut after {(met.Any(r => r.ShutAfter >= 0) ? met.Where(r => r.ShutAfter >= 0).Average(r => r.ShutAfter) : -1):0.0} s in {met.Count(r => r.ShutAfter >= 0)}");
        }
        return o.ToString();
    }

    const HeroClass M = HeroClass.Mage, W = HeroClass.Warrior;
    static (string, HeroClass[], int) K(string n, HeroClass a, HeroClass b, HeroClass c, HeroClass d, int people) => (n, new[] { a, b, c, d }, people);
    public static string Mages() => Go("runs_mages", 12, K("M+MMM", M, M, M, M, 1), K("W+MMM", W, M, M, M, 1), K("MM+MM", M, M, M, M, 2), K("MW+MM", M, W, M, M, 2));
    public static string OnlyMages() => Go("runs_only", 12, K("M+MMM", M, M, M, M, 1), K("MM+MM", M, M, M, M, 2));
    public static string Compare() => Go("runs_cmp", 12, K("M+MMM", M, M, M, M, 1), K("W+MMM", W, M, M, M, 1));
    public static string Mixed() => Go("runs_mixed", 12, K("M+WMM", M, W, M, M, 1), K("MM+WM", M, M, W, M, 2), K("W+MMM", W, M, M, M, 1), K("MW+MM", M, W, M, M, 2));
    /// The two parties most people play: one mage or one warrior. 24 runs each in about a minute.
    public static string Alone() => Go("runs_alone", 24, K("M+WMM", M, W, M, M, 1), K("W+MMM", W, M, M, M, 1));
    /// One way of fighting in every room: 16 runs each for a mage and a warrior.
    static string Way(int which) { way = which; return Go("runs_way" + which, 16, K("M+WMM", M, W, M, M, 1), K("W+MMM", W, M, M, M, 1)); }
    public static string March() => Way(0);
    public static string Hunt() => Way(1);
    public static string Ambush() => Way(2);
    /// The same mage, but in the first run ever: the elements open one by one.
    public static string First() { isNew = true; return Go("runs_first", 24, K("M+WMM", M, W, M, M, 1)); }
    public static string One() => Go("runs_one", 16, K("M+WMM", M, W, M, M, 1), K("MM+WM", M, M, W, M, 2));
    public static string Trace() { return TraceRun(14, 180f); }
    static string TraceRun(int seed, float upTo)
    {
        var r = Make("t", new[] { M, W, M, M }, seed, 1); var c = new MageCommand[4]; Battle b = r.Runner.Battle; var o = new StringBuilder(); Vector2 was = default; float still = 0; string path = "";
        for (int i = 0; i < upTo / Step && !b.IsOver; i++)
        {
            c[0] = r.Pilots[0].Think(b, Step); r.Runner.Step(c, r.People);
            if (still == 0 && i * Step > 30 && i * Step < 60 && b.Mages[1].Position.x > 17 && b.Mages[1].Position.y > 18.5f) path += $"{i * Step:0.0}{b.Mages[1].Position}{(b.Mages[1].IsDodging ? "D" : "")}{(b.Mages[1].IsGuarding ? "G" : "")} "; if (path.Length > 2200) path = path.Substring(path.Length - 2200);
            if (Mathf.Abs(i * Step - 59.88f) < .05f) path += "\n" + i * Step + " " + string.Join(" ", b.Mages.Select(m => m.Position.ToString("F3") + (m.IsDown ? "down" : "") + (m.IsDodging ? "D" : ""))) + " | " + string.Join(" ", b.Events.Select(e => e.Kind + "" + e.Slot)) + " | " + string.Join(" ", b.Crowd.Enemies.Where(e => e.IsAlive).Select(e => e.Position));
            if (i % 50 == 0) { bool same = (b.Mages[1].Position - was).magnitude < .3f; still = same ? still + 1 : 0; was = b.Mages[1].Position; }
            if (b.EnemiesLeft < 4 && i % 250 == 0 && b.Phase == BattlePhase.Fighting || still > 10 && i % 100 == 0 && b.Phase == BattlePhase.Fighting)
                o.AppendLine($"{i * Step:0} me {b.Mages[0].Position} w {b.Mages[1].Position} hp {b.Mages[1].HealthShare:0.00} move {c[1].Move} aim {c[1].AimPoint} dodge {c[1].Dodge} guard {b.Mages[1].IsGuarding} runes {b.Mages[1].RuneCount} sees {string.Join(" ", b.Crowd.Enemies.Where(e => e.IsAlive).Take(4).Select(e => e.Kind + "" + e.Position + b.Arena.CanSee(b.Mages[1].Position, e.Position)))}");
        }
        var g = b.Arena.Grid; for (float y = 24; y > 17; y -= g.CellSize) { o.Append(y.ToString("00.0 ")); for (float x = 13; x < 25; x += g.CellSize) { int cell = g.CellAt(new Vector2(x, y)); float room = g.RoomAt(cell, true); bool stops = g.StopsShots(new Vector2(x, y)); o.Append(stops ? '#' : room >= .5f ? '.' : room >= .4f ? ',' : room > 0 ? '-' : 'o'); } o.AppendLine(); }
        System.IO.File.WriteAllText(Application.dataPath + "/../../path.txt", path); return o.ToString().Substring(Mathf.Max(0, o.Length - 2500));
    }
}
    public sealed class PlainPilot
    {
        private const float BodyRadius = 0.4f;

        private readonly int slot;
        private readonly int seed;
        private readonly AiMageSettings settings;
        private readonly FloorSettings[] floors;
        private AiFriend brain;
        private PathField way;
        private int floor = -1;

        public PlainPilot(int slot, int seed, AiMageSettings settings, FloorSettings[] floors)
        {
            this.slot = slot;
            this.seed = seed;
            this.settings = settings;
            this.floors = floors;
        }

        public MageCommand Think(Battle battle, float stepSeconds)
        {
            Mage self = battle.Mages[slot];
            brain ??= new AiFriend(settings, self, Element.Storm, new WarriorHelp(settings), seed);
            MageCommand command = brain.Think(battle, stepSeconds);
            command.Attuned = null;
            command.TeamUp = battle.Phase == BattlePhase.Fighting && battle.TeamUp.IsFull && !battle.TeamUp.IsOpen;
            if (floor != battle.RoomNumber)
            {
                floor = battle.RoomNumber;
                way = new PathField(floors[floor].Grid, BodyRadius);
                way.Aim(floors[floor].Stair);
            }
            if (battle.Phase == BattlePhase.Exploring)
            {
                command.Move = way.DirectionFrom(self.Position, true);
            }
            if (battle.Floor.Boons.IsOpen)
            {
                command.Rune = Element.Fire;
            }
            return command;
        }
    }
