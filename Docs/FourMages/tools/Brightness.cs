using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Threading.Tasks;
using ConceptGames.FourMages;
using UnityEngine;
using UnityEngine.UIElements;

/// <summary>
/// How bright floor, enemies, heroes and boss are in the running game, 0 to 255. Every scene is drawn again without
/// the enemies, without the heroes and without the boss: the pixels that change are theirs.
/// Start Play mode in NorthWalk, then: game.sh run Brightness.cs Brightness.Go. It takes about 50 seconds and writes the
/// pictures Q_*.png and the table brightness.txt to "shots".
/// </summary>
public static class Brightness
{
    private const int Width = 1920;
    private const int Height = 1080;
    private const int Step = 3;
    private const float FigureRoom = 1.6f;

    private static readonly (string Name, int Floor, Vector2 Place, bool HasBoss)[] Places =
    {
        ("n_landing", 0, new Vector2(-33.5f, -17f), false),
        ("n_corridor", 0, new Vector2(-20f, -18f), false),
        ("n_library", 0, new Vector2(-7.5f, 9f), false),
        ("n_bellhall", 0, new Vector2(16.5f, 10f), false),
        ("o_nave", 1, new Vector2(-10f, 13f), false),
        ("o_corridor", 1, new Vector2(-19f, 11f), false),
        ("o_sun", 1, new Vector2(-31.5f, -12f), false),
        ("o_cistern", 1, new Vector2(3f, -12f), false),
        ("d_anchor", 2, new Vector2(-39f, -7f), false),
        ("d_corridor", 2, new Vector2(-29f, -6f), false),
        ("d_sluice", 2, new Vector2(-10f, 2.5f), false),
        ("d_valves", 2, new Vector2(21f, -4f), false),
        ("d_boss", 2, new Vector2(33.5f, 19f), true)
    };

    private static RenderTexture picture;
    private static RenderTexture screen;
    private static Texture2D reader;

    private static Battle Fight => UnityEngine.Object.FindAnyObjectByType<FourMagesGame>().Battle;

    public static async Task<string> Go()
    {
        Prepare();
        var table = new StringBuilder("scene        floor(median mean) enemies heroes boss | enemy/floor hero/floor | whole\n");
        foreach ((string name, int floor, Vector2 place, bool hasBoss) in Places)
        {
            await Arrange(floor, place, hasBoss);
            table.AppendLine(Measure(name, hasBoss));
        }
        File.WriteAllText(Folder + "/brightness.txt", table.ToString());
        return table.ToString();
    }

    private static string Folder => Application.dataPath + "/../../shots";

    private static void Prepare()
    {
        picture = new RenderTexture(Width, Height, 24);
        screen = new RenderTexture(Width, Height, 24, RenderTextureFormat.ARGB32);
        reader = new Texture2D(Width, Height, TextureFormat.RGBA32, false);
        Camera.main.targetTexture = picture;
        var document = UnityEngine.Object.FindAnyObjectByType<UIDocument>();
        PanelSettings own = UnityEngine.Object.Instantiate(document.panelSettings);
        own.clearColor = true;
        own.colorClearValue = Color.clear;
        own.targetTexture = screen;
        document.panelSettings = own;
    }

    private static async Task Arrange(int floor, Vector2 place, bool hasBoss)
    {
        Battle fight = Fight;
        if (fight.RoomNumber != floor)
        {
            typeof(Battle).GetMethod("Travel", BindingFlags.NonPublic | BindingFlags.Instance).Invoke(fight, new object[] { floor });
            float latest = Time.time + 6f;
            while ((fight.RoomNumber != floor || fight.Phase != BattlePhase.Exploring) && Time.time < latest)
            {
                await Awaitable.NextFrameAsync();
            }
        }
        fight.Crowd.BeatAll();
        foreach (Mage mage in fight.Mages)
        {
            mage.Place(place + new Vector2((mage.Slot - 1.5f) * 1.7f, -2f));
        }
        await Awaitable.WaitForSecondsAsync(1.6f);
        EnemyKind[] kinds = { EnemyKind.Skeleton, EnemyKind.Archer, EnemyKind.Skeleton, EnemyKind.Brute, EnemyKind.Runner, EnemyKind.Bomber };
        for (int i = 0; i < 12; i++)
        {
            float angle = i * Mathf.PI / 6f;
            fight.Crowd.TrySpawn(place + new Vector2(Mathf.Cos(angle) * 5f, Mathf.Sin(angle) * 2f + 1f), kinds[i % kinds.Length]);
        }
        if (hasBoss && fight.Crowd.FindBoss() < 0)
        {
            fight.Crowd.TrySpawn(place + Vector2.up * 2.5f, EnemyKind.Boss);
        }
        await Awaitable.WaitForSecondsAsync(0.35f);
    }

    private static string Measure(string name, bool hasBoss)
    {
        Color32[] whole = Draw();
        Color32[] hud = Read(screen);
        Save(name, whole, hud);
        Transform boss = null;
        if (hasBoss && Fight.Crowd.FindBoss() is int index && index >= 0)
        {
            Vector2 at = Fight.Crowd.Enemies[index].Position;
            boss = UnityEngine.Object.FindObjectsByType<EnemyView>().OrderBy(view => ((Vector2)view.transform.position - at).sqrMagnitude).First().transform;
        }
        SpriteRenderer[] enemies = UnityEngine.Object.FindObjectsByType<EnemyView>()
            .Where(view => view.transform != boss).Select(view => view.Body).ToArray();
        SpriteRenderer[] heroes = UnityEngine.Object.FindObjectsByType<MageView>().Select(view => view.Body).ToArray();
        float enemy = MeanOf(whole, DrawWithout(enemies));
        float hero = MeanOf(whole, DrawWithout(heroes));
        float warden = boss == null ? 0f : MeanOf(whole, DrawWithout(new[] { boss.GetComponent<EnemyView>().Body }));
        List<float> open = OpenFloor(whole);
        open.Sort();
        float median = open.Count == 0 ? 0f : open[open.Count / 2];
        float mean = open.Count == 0 ? 0f : open.Average();
        float all = (float)whole.Average(colour => (double)Light(colour));
        return $"{name,-12} {median,5:0} {mean,5:0}   {enemy,5:0} {hero,5:0} {warden,5:0} | {enemy / median,5:0.00} {hero / median,5:0.00} | {all,4:0}";
    }

    /// <summary>Floor on which nobody stands, and where no keys or panels lie over it.</summary>
    private static List<float> OpenFloor(Color32[] whole)
    {
        Battle fight = Fight;
        var open = new List<float>();
        for (int y = 0; y < Height; y += Step)
        {
            for (int x = 0; x < Width; x += Step)
            {
                Vector2 place = Camera.main.ScreenToWorldPoint(new Vector3(x, y, 10f));
                int cell = fight.Arena.Grid.CellAt(place);
                bool isFree = cell >= 0 && fight.Arena.Grid.RoomAt(cell, true) > 0.5f && !fight.Arena.Grid.IsKerb(cell) &&
                    fight.Mages.All(mage => (mage.Position - place).magnitude > FigureRoom) &&
                    fight.Crowd.Enemies.All(enemy => !enemy.IsAlive || (enemy.Position + Vector2.up * 0.7f - place).magnitude > FigureRoom);
                if (isFree)
                {
                    open.Add(Light(whole[y * Width + x]));
                }
            }
        }
        return open;
    }

    private static float MeanOf(Color32[] whole, Color32[] without)
    {
        double sum = 0;
        int count = 0;
        for (int i = 0; i < whole.Length; i++)
        {
            int change = Mathf.Abs(whole[i].r - without[i].r) + Mathf.Abs(whole[i].g - without[i].g) + Mathf.Abs(whole[i].b - without[i].b);
            if (change > 6)
            {
                sum += Light(whole[i]);
                count++;
            }
        }
        return count == 0 ? 0f : (float)(sum / count);
    }

    private static float Light(Color32 colour) => colour.r * 0.2126f + colour.g * 0.7152f + colour.b * 0.0722f;

    private static Color32[] DrawWithout(SpriteRenderer[] figures)
    {
        bool[] were = figures.Select(figure => figure.enabled).ToArray();
        foreach (SpriteRenderer figure in figures)
        {
            figure.enabled = false;
        }
        Color32[] drawn = Draw();
        for (int i = 0; i < figures.Length; i++)
        {
            figures[i].enabled = were[i];
        }
        return drawn;
    }

    private static Color32[] Draw()
    {
        Camera.main.Render();
        return Read(picture);
    }

    private static Color32[] Read(RenderTexture from)
    {
        RenderTexture old = RenderTexture.active;
        RenderTexture.active = from;
        reader.ReadPixels(new Rect(0, 0, Width, Height), 0, 0);
        RenderTexture.active = old;
        return reader.GetPixels32();
    }

    private static void Save(string name, Color32[] whole, Color32[] hud)
    {
        var mixed = new Color32[whole.Length];
        for (int i = 0; i < mixed.Length; i++)
        {
            float left = 1f - hud[i].a / 255f;
            mixed[i] = new Color32(
                (byte)Mathf.Min(255f, whole[i].r * left + hud[i].r), (byte)Mathf.Min(255f, whole[i].g * left + hud[i].g),
                (byte)Mathf.Min(255f, whole[i].b * left + hud[i].b), 255);
        }
        reader.SetPixels32(mixed);
        File.WriteAllBytes($"{Folder}/Q_{name}.png", reader.EncodeToPNG());
    }
}
