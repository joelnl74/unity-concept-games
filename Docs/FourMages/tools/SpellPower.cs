// Casts every spell of SpellGuide into a walking group of 30 skeletons and 3 brutes, and writes how many fell and how much they lost in eight seconds.
// Editor script, nothing has to play: game.sh run SpellPower.cs SpellPower.Go (all) or SpellPower.Around (cast around the mage).
using System.Linq; using ConceptGames.FourMages; using UnityEditor; using UnityEngine;
public static class SpellPower
{
    const float Step = .02f; static readonly Vector2 Home = new(-6, -2);
    static T L<T>(string n) where T : ScriptableObject => AssetDatabase.LoadAssetAtPath<T>("Assets/Games/FourMages/Config/" + n + ".asset");
    public static string Go() => Table(false);
    public static string Around() => Table(true);
    static string Table(bool isAround) => "\n" + string.Join("\n", SpellGuide.All.Select(e => { float fell = 0, lost = 0; for (int seed = 1; seed < 4; seed++) { var r = Try(e, seed, isAround); fell += r.fell / 3f; lost += r.lost / 3f; } return $"{e.Spell,-15} {string.Join(" ", e.Casts.Select(c => string.Concat(c.Select(x => "QERF"[(int)x])))),-9} fell {fell,4:0.0} of 33, damage {lost,5:0}"; }));
    static Vector2? Middle(Battle b) { var s = b.Crowd.Enemies.ToArray().Where(e => e.IsAlive && e.Kind != EnemyKind.Dummy).ToArray(); return s.Length == 0 ? null : s.Aggregate(Vector2.zero, (sum, e) => sum + e.Position) / s.Length; }
    static (float fell, float lost) Try(SpellGuideEntry entry, int seed, bool isAround)
    {
        var b = new Battle(new BattleSettings(L<MageConfig>("MageConfig").ToSettings(), L<EnemyConfig>("EnemyConfig").ToSettings(), L<ComboConfig>("ComboConfig").ToSettings(), L<SwarmConfig>("SwarmConfig").ToSettings(), L<SpellBook>("SpellBook").ToSettings()), new[] { 0 }, seed);
        b.Crowd.BeatAll(); var commands = new MageCommand[4]; Vector2 place = Home + new Vector2(isAround ? 0 : 5, 0); float start = 0;
        void Tick(MageCommand c, float seconds) { for (float t = 0; t < seconds; t += Step) { for (int i = 0; i < 4; i++) { b.Mages[i].Heal(1); if (i > 0) b.Mages[i].Place(new Vector2(-22 + i, 12.5f)); } commands[0] = c; c.Rune = null; c.CastForward = c.CastAround = false; b.Tick(commands, Step); } }
        void Cast(int i) { foreach (Element x in entry.Casts[i]) Tick(new MageCommand { AimPoint = place, Rune = x }, .15f); Tick(new MageCommand { AimPoint = place, CastForward = !isAround, CastAround = isAround }, Step); }
        for (int i = 0; i < entry.Casts.Count - 1; i++) { Cast(i); Tick(new MageCommand { AimPoint = place }, 1); }
        var random = new System.Random(seed); for (int i = 0; i < 33; i++) { float a = (float)random.NextDouble() * 6.28f, r = isAround ? 5 + (float)random.NextDouble() * 2 : 3 * Mathf.Sqrt((float)random.NextDouble()); b.Crowd.TrySpawn(Home + new Vector2(isAround ? 0 : 9, 0) + r * new Vector2(Mathf.Cos(a), Mathf.Sin(a)), i % 11 == 5 ? EnemyKind.Brute : EnemyKind.Skeleton); }
        float Health() { float sum = 0; foreach (var e in b.Crowd.Enemies) sum += e.IsAlive && e.Kind != EnemyKind.Dummy ? e.Health : 0; return sum; } start = Health();
        while (!isAround && Middle(b) is Vector2 m && (m - Home).magnitude > 6.5f) Tick(new MageCommand { AimPoint = place }, Step);
        if (isAround) Tick(default, 1); else if (entry.Casts.Count == 1) place = Middle(b) ?? place; Cast(entry.Casts.Count - 1); Tick(new MageCommand { AimPoint = place }, 8); return (33 - b.Crowd.SkeletonCount, start - Health());
    }
}
