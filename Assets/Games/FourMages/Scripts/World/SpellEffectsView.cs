using System.Collections.Generic;
using UnityEngine;

namespace ConceptGames.FourMages
{
    /// <summary>
    /// Shows every spell: in the air, as a burst and on the floor. A party combo also gets a line from both
    /// mages, in their own colours, so that everybody sees who set it up and who finished it.
    /// </summary>
    public sealed class SpellEffectsView : MonoBehaviour
    {
        // One at a time: two circles of runes together become a web of lines
        private const int SealCount = 1;
        private const int RingCount = 12;
        private const int LineCount = 256;
        private const int ImpactCount = 48;
        private const float ChainWidth = 0.1875f;
        private const float CoreWidth = 0.0625f;
        /// <summary>A picture is a little larger than what it hits, and a figure stands up into it, metres.</summary>
        private const float CoverMargin = 1f;

        /// <summary>Dust and sparks stay longer than the picture.</summary>
        private const float DustSeconds = 0.8f;
        private const float UnderWarning = 0.5f;

        /// <summary>What an older spell keeps when a newer one lands on it.</summary>
        private const float UnderNewer = 0.3f;
        private const float SunkUnderNewer = 0.5f;

        /// <summary>Smaller hits leave the others alone, metres.</summary>
        private const float SmallestReaction = 1.5f;
        /// <summary>A picture that is at least this wide, as a share of the radius, needs no copies around it.</summary>
        private const float FilledShare = 0.75f;
        private const float CopyStrength = 0.5f;
        /// <summary>A flat picture of which less than this lies on the floor is drawn smaller, down to the smallest scale.</summary>
        private const float EnoughOnFloor = 0.8f;
        private const float SmallestScale = 0.55f;
        private const float ScaleStep = 0.15f;
        private const int FloorSamples = 16;
        /// <summary>A warning is new this long, seconds.</summary>
        private const float NewWarningSeconds = 0.1f;
        private const int GroundCount = 24;
        private const float ComboWidth = 0.125f;
        private const float TrailPiece = 0.3f;
        private const float TrailStart = 0.8f;
        private const float BoltStep = 0.55f;
        private const float BoltBend = 0.3f;
        private const int LongestBolt = 12;
        /// <summary>Every so many pieces a twig leaves the bolt, metres long.</summary>
        private const int TwigEvery = 4;
        private const float TwigLength = 0.8f;
        private const float ShotSeconds = 0.35f;
        private const float ShotGlowWidth = 0.5f;
        private const float ShotCoreWidth = 0.1875f;
        private const float ShotGap = 0.6f;
        private const int ShotPieces = 8;
        /// <summary>The order of pictures that lie on the floor.</summary>
        private const int UnderFigures = -11;
        private const int BeamCount = ShotPieces * 2 * 6;
        private const float PixelsPerMetre = 16f;
        private const float GuardRingRadius = 1.2f;
        private const int FallCount = 96;
        private const int PartsOfHuge = 6;
        /// <summary>Metres.</summary>
        private const float HugeRadius = 6f;
        private const float SmallestFriendStrength = 0.75f;

        [SerializeField] private FlightView flightPrefab;
        [SerializeField] private ImpactView impactPrefab;
        [SerializeField, Tooltip("Mist, whirlpools and every spell of a whole party. They lie on the floor, under everybody.")]
        private ImpactView groundPrefab;
        [SerializeField, Tooltip("The same for spells of water. They also cover the rim of a pool.")]
        private ImpactView waterPrefab;
        [SerializeField, Tooltip("A skeleton that falls apart. Lies under everybody's feet.")]
        private ImpactView fallPrefab;
        [SerializeField] private FadingShape linePrefab;
        [SerializeField, Tooltip("The white heart of a lightning bolt.")]
        private FadingShape corePrefab;
        [SerializeField, Tooltip("The circle of runes under a party combo.")]
        private ImpactView sealPrefab;
        [SerializeField, Tooltip("Shows exactly how large a party combo was.")]
        private FadingRing ringPrefab;
        [SerializeField] private ZoneView zonePrefab;
        [SerializeField] private EffectsConfig effects;
        [SerializeField] private FloorMask floorMask;
        [SerializeField, Tooltip("For water: everything but the walls.")]
        private FloorMask waterMask;

        private struct Cover
        {
            public Vector2 Place;
            public float Radius;
            public float Until;
        }

        private readonly Cover[] covers = new Cover[16];
        private int nextCover;
        private LookConfig look;
        private Battle battle;
        private int ownSlot;
        private FlightView[] flights;
        private ZoneView[] zones;
        private StripPlayer impacts;
        private StripPlayer grounds;
        private StripPlayer waters;
        private StripPlayer falls;
        private StripPlayer seals;
        private FadingRing[] rings;
        private int nextRing;
        private ShapePool lines;
        private ShapePool cores;
        private ShapePool beams;

        public void Init(Battle shownBattle, LookConfig lookConfig, int slot)
        {
            battle = shownBattle;
            look = lookConfig;
            ownSlot = slot;
            flights = Fill(flightPrefab, battle.Flights.Length);
            zones = Fill(zonePrefab, battle.Zones.Length);
            rings = Fill(ringPrefab, RingCount);
            foreach (FadingRing ring in rings)
            {
                ring.gameObject.SetActive(false);
            }
            impacts = new StripPlayer(impactPrefab, transform, ImpactCount);
            grounds = new StripPlayer(groundPrefab, transform, GroundCount);
            waters = new StripPlayer(waterPrefab, transform, GroundCount);
            falls = new StripPlayer(fallPrefab, transform, FallCount);
            seals = new StripPlayer(sealPrefab, transform, SealCount);
            lines = new ShapePool(linePrefab, transform, LineCount);
            cores = new ShapePool(corePrefab, transform, LineCount);
            beams = new ShapePool(corePrefab, transform, BeamCount, UnderFigures);
        }

        /// <summary>Called after every step of the fight, because the events of a step are gone after the next one.</summary>
        public void Play(IReadOnlyList<BattleEvent> events)
        {
            for (int i = 0; i < events.Count; i++)
            {
                Play(events[i]);
            }
        }

        public void Show(float blend, float deltaSeconds)
        {
            floorMask.Show(battle.Arena.Grid);
            waterMask.Show(battle.Arena.Grid);
            StepBackForWarnings();
            for (int i = 0; i < flights.Length; i++)
            {
                SpellFlight flight = battle.Flights[i];
                bool isShown = flight.IsActive && flight.DelaySeconds <= 0f;
                flights[i].gameObject.SetActive(isShown);
                if (isShown)
                {
                    flights[i].Show(flight, look, StrengthOf(flight.OwnerSlot), blend);
                }
            }
            for (int i = 0; i < zones.Length; i++)
            {
                zones[i].Show(battle.Zones[i], look, effects, StrengthOf(battle.Zones[i]), LightShareOf(battle.Zones[i]), blend);
            }
            impacts.Tick(deltaSeconds);
            grounds.Tick(deltaSeconds);
            waters.Tick(deltaSeconds);
            falls.Tick(deltaSeconds);
            lines.Tick(deltaSeconds);
            cores.Tick(deltaSeconds);
            beams.Tick(deltaSeconds);
            seals.Tick(deltaSeconds);
            foreach (FadingRing ring in rings)
            {
                ring.Tick(deltaSeconds);
            }
        }

        private void Play(in BattleEvent happened)
        {
            switch (happened.Kind)
            {
                case BattleEventKind.Burst:
                    PlayBurst(happened);
                    break;
                case BattleEventKind.WeaponLanded:
                    PlayWeapon(happened);
                    break;
                case BattleEventKind.SpellRedirected:
                    ShowRing(happened.From, GuardRingRadius, look.OfPlayer(happened.Slot), look.BurstSeconds);
                    break;
                case BattleEventKind.ChainJump:
                    PlayBolt(happened.From, happened.To, StrengthOf(happened.Slot));
                    break;
                case BattleEventKind.LineShot:
                    PlayShot(happened);
                    break;
                case BattleEventKind.ThreatLanded:
                    PlayThreat(happened);
                    break;
                case BattleEventKind.EnemyDied when happened.Enemy != EnemyKind.Dummy:
                    falls.Play(look.OfEnemy(happened.Enemy).Fall, happened.To, look.Skeleton, look.FallSeconds);
                    break;
                case BattleEventKind.Combo when happened.IsPartyCombo:
                    PlayPartyCombo(happened);
                    break;
                case BattleEventKind.TeamUpJoined:
                    ShowTrail(happened.From, happened.To, look.OfPlayer(happened.Slot), look.ComboSeconds);
                    break;
                case BattleEventKind.TeamUpCast:
                    PlayTeamUp(happened);
                    break;
            }
        }

        /// <summary>A bomb looks like fire, and what the boss does like breaking stone.</summary>
        public static Element ElementLike(EnemyKind kind) => kind == EnemyKind.Bomber ? Element.Fire : Element.Earth;

        private void PlayBurst(in BattleEvent burst)
        {
            float strength = Mathf.Max(StrengthOf(burst.Slot), SmallestFriendStrength);
            // A large picture goes behind the boss, a small one stays in front of it and gets fainter
            bool isSunk = CoversBoss(battle, burst) && burst.Radius >= SmallestReaction;
            strength *= CoversBoss(battle, burst) && !isSunk ? look.OverBossStrength : 1f;
            SpriteStrip picture = look.ImpactOf(burst.Spell, burst.Radius, burst.Hit);
            // What rains down around a volcano must not hide the volcano itself
            if (burst.Radius >= SmallestReaction && burst.Hit == 0)
            {
                impacts.Weaken(burst.To, burst.Radius, SunkUnderNewer);
                grounds.Weaken(burst.To, burst.Radius, UnderNewer);
                waters.Weaken(burst.To, burst.Radius, UnderNewer);
            }
            Remember(burst.To, burst.Radius);
            StripPlayer player = PlayerOf(burst);
            Color shown = Faded(Color.white, strength);
            float seconds = SecondsOf(burst);
            player.Play(picture, burst.To, shown, seconds, isSunk, player == impacts ? 1f : ScaleOnFloor(picture, burst));
            if (burst.Radius > HugeRadius && picture.Width < burst.Radius * FilledShare)
            {
                PlayAround(player, burst, look.ImpactOf(burst.Spell, burst.Radius * 0.5f, burst.Hit), Faded(shown, CopyStrength));
            }
        }

        private float SecondsOf(in BattleEvent burst)
        {
            float own = burst.Hit == 0 && HiddenRecipes.IsSecret(burst.Spell) ? look.Secrets.Of(burst.Spell).LandingSeconds : 0f;
            if (own > 0f)
            {
                return own;
            }
            return burst.Radius > HugeRadius ? look.HugeImpactSeconds : look.ImpactSeconds;
        }

        /// <summary>What already plays gets fainter as soon as a red area appears in it.</summary>
        private void StepBackForWarnings()
        {
            foreach (Threat threat in battle.Threats)
            {
                if (threat.IsActive && !threat.IsHarmless && threat.TotalSeconds - threat.RemainingSeconds < NewWarningSeconds)
                {
                    bool isCircle = threat.Shape == ThreatShape.Circle;
                    float radius = isCircle ? threat.Reach : threat.Reach * 0.5f;
                    Vector2 middle = isCircle ? threat.Place : threat.Place + threat.Direction * radius;
                    impacts.Weaken(middle, radius, UnderWarning);
                    grounds.Weaken(middle, radius, UnderWarning);
                    waters.Weaken(middle, radius, UnderWarning);
                }
            }
        }

        /// <summary>A whirlpool that ends in a straight line at a wall looks like a fault.</summary>
        private float ScaleOnFloor(SpriteStrip picture, in BattleEvent burst)
        {
            if (battle.Arena.Grid == null || burst.Radius > HugeRadius)
            {
                return 1f;
            }
            float scale = 1f;
            while (scale > SmallestScale && ShareOnFloor(burst.To, picture.Width * 0.5f * scale) < EnoughOnFloor)
            {
                scale -= ScaleStep;
            }
            return scale;
        }

        /// <summary>How much of the edge of a flat picture lies on the floor. They are drawn about two thirds as high as wide.</summary>
        private float ShareOnFloor(Vector2 place, float halfWidth)
        {
            int count = 0;
            for (int i = 0; i < FloorSamples; i++)
            {
                float angle = i * Mathf.PI * 2f / FloorSamples;
                var away = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle) * 0.67f) * (halfWidth * 0.9f);
                count += battle.Arena.Grid.StopsShots(place + away) ? 0 : 1;
            }
            return (float)count / FloorSamples;
        }

        private void PlayThreat(in BattleEvent landed)
        {
            SpellKind like = RecipeRules.Single(ElementLike(landed.Enemy));
            Remember(landed.To, landed.Radius);
            impacts.Play(look.ImpactOf(like, landed.Radius), landed.To, Color.white, look.ImpactSeconds, CoversBoss(battle, landed));
        }

        private StripPlayer PlayerOf(in BattleEvent burst)
        {
            if (burst.Radius <= HugeRadius && !IsGround(burst.Spell))
            {
                return impacts;
            }
            return IsWater(burst.Spell) ? waters : grounds;
        }

        /// <summary>Pictures that are drawn flat on the floor.</summary>
        private bool IsGround(SpellKind spell)
        {
            return HiddenRecipes.IsSecret(spell) ? look.Secrets.Of(spell).IsFlat :
                spell == SpellKind.Steam || spell == SpellKind.Maelstrom || spell == SpellKind.Meteor;
        }

        private static bool IsWater(SpellKind spell)
        {
            return spell == SpellKind.Maelstrom || spell == SpellKind.TidalWave || spell == SpellKind.Geyser;
        }

        private float StrengthOf(in SpellZone zone)
        {
            float strength = IsWarnedOf(zone) ? UnderWarning : 1f;
            return IsUnderBurst(zone) ? Mathf.Min(strength, UnderNewer) : strength;
        }

        private bool IsUnderBurst(in SpellZone zone)
        {
            foreach (Cover cover in covers)
            {
                if (cover.Until - DustSeconds > Time.time && cover.Radius >= SmallestReaction &&
                    (cover.Place - zone.Position).magnitude < cover.Radius + zone.Radius)
                {
                    return true;
                }
            }
            return false;
        }

        /// <summary>The iron of the boss turns pink in the light of magma.</summary>
        private float LightShareOf(in SpellZone zone)
        {
            int boss = battle.Crowd.FindBoss();
            bool isNear = boss >= 0 && Vector2.Distance(zone.Position, battle.Crowd.Enemies[boss].Position) < zone.Radius * 2f;
            return isNear ? look.OverBossStrength : 1f;
        }

        /// <summary>A red area lies over it. The spell of a friend must not hide that.</summary>
        private bool IsWarnedOf(in SpellZone zone)
        {
            foreach (Threat threat in battle.Threats)
            {
                if (zone.IsActive && threat.IsActive && !threat.IsHarmless && threat.Covers(zone.Position, zone.Radius))
                {
                    return true;
                }
            }
            return false;
        }

        /// <summary>A large picture or its dust lies over this place.</summary>
        public bool Covers(Vector2 place)
        {
            foreach (SpellZone zone in battle.Zones)
            {
                if (zone.IsActive && (zone.Position - place).magnitude < zone.Radius + CoverMargin)
                {
                    return true;
                }
            }
            foreach (Cover cover in covers)
            {
                if (cover.Until > Time.time && (cover.Place - place).magnitude < cover.Radius + CoverMargin)
                {
                    return true;
                }
            }
            return false;
        }

        private void Remember(Vector2 place, float radius)
        {
            covers[nextCover] = new Cover { Place = place, Radius = radius, Until = Time.time + look.ImpactSeconds + DustSeconds };
            nextCover = (nextCover + 1) % covers.Length;
        }

        /// <summary>
        /// The cut of the sword belongs to the warrior itself. Here is what the heavy weapons do to the floor. All
        /// around there is only a ring, or the picture would hide the warrior.
        /// </summary>
        private void PlayWeapon(in BattleEvent landed)
        {
            bool isHammer = landed.Weapon == WeaponKind.Hammer;
            if (isHammer && !landed.IsAround)
            {
                Remember(landed.To, landed.Radius);
                SpellKind like = RecipeRules.Single(landed.Charge ?? Element.Earth);
                impacts.Play(
                    look.ImpactOf(like, landed.Radius), landed.To, Faded(Color.white, StrengthOf(landed.Slot)), look.ImpactSeconds,
                    CoversBoss(battle, landed));
            }
            if (isHammer || (landed.IsAround && landed.Weapon != WeaponKind.Sword))
            {
                Color colour = landed.Charge.HasValue ? look.OfElement(landed.Charge.Value) : Color.white;
                ShowRing(landed.To, landed.Radius, Faded(colour, StrengthOf(landed.Slot)), look.BurstSeconds);
            }
        }

        private void ShowRing(Vector2 place, float radius, Color colour, float seconds)
        {
            rings[nextRing].Play(place, radius, colour, seconds);
            nextRing = (nextRing + 1) % rings.Length;
        }

        /// <summary>Effects stay weaker over the boss, so that you see what it is about to do.</summary>
        public static bool CoversBoss(Battle battle, in BattleEvent burst)
        {
            int boss = battle.Crowd.FindBoss();
            return boss >= 0 && Vector2.Distance(burst.To, battle.Crowd.Enemies[boss].Position) < burst.Radius + battle.Crowd.Enemies[boss].Radius;
        }

        private void PlayTeamUp(in BattleEvent cast)
        {
            ShowRing(cast.To, cast.Radius, look.OfPlayer(cast.Slot), look.ComboSeconds * 2f);
            for (int i = 0; i < battle.Mages.Length; i++)
            {
                if (battle.TeamUp.HasJoined(i))
                {
                    ShowTrail(battle.Mages[i].Position, cast.To, look.OfPlayer(i), look.ComboSeconds);
                }
            }
        }

        /// <summary>No picture is as large as the spell of a whole party, so smaller ones fill it up.</summary>
        private void PlayAround(StripPlayer player, in BattleEvent burst, SpriteStrip picture, Color tint)
        {
            for (int i = 0; i < PartsOfHuge; i++)
            {
                Vector2 away = Quaternion.Euler(0f, 0f, 360f * i / PartsOfHuge) * Vector2.right;
                player.Play(picture, burst.To + away * (burst.Radius * 0.6f), tint, look.HugeImpactSeconds);
            }
        }

        private void PlayPartyCombo(in BattleEvent combo)
        {
            Color setter = look.OfPlayer(combo.SetterSlot);
            Color finisher = look.OfPlayer(combo.Slot);
            Vector2 setterPlace = battle.Mages[combo.SetterSlot].Position;
            ShowTrail(setterPlace, combo.To, setter, look.ComboSeconds);
            ShowTrail(combo.From, combo.To, finisher, look.ComboSeconds);
            if (combo.Slot == ownSlot || combo.SetterSlot == ownSlot)
            {
                seals.Play(look.SealOf(combo.Radius), combo.To, finisher, look.SealSeconds);
                return;
            }
            ShowRing(combo.To, combo.Radius, setter, look.ComboSeconds);
        }

        /// <summary>Who helped: short pieces that get weaker away from the spell, so that it never looks like a ruler.</summary>
        private void ShowTrail(Vector2 from, Vector2 to, Color colour, float seconds)
        {
            float length = Vector2.Distance(from, to);
            Vector2 along = length > 0f ? (to - from) / length : Vector2.zero;
            for (float at = TrailStart; at + TrailPiece < length; at += TrailPiece * 2f)
            {
                lines.Take().ShowLine(
                    from + along * at, from + along * (at + TrailPiece), ComboWidth, Faded(colour, Mathf.Lerp(0.25f, 1f, at / length)), seconds);
            }
        }

        /// <summary>A stone that lightning shoots through everybody: a straight line, lightning around it, and where it ends.</summary>
        private void PlayShot(in BattleEvent shot)
        {
            float strength = StrengthOf(shot.Slot);
            Color glow = Faded(look.OfElement(Element.Storm), strength);
            Color heart = Faded(Color.white, strength);
            Vector2 start = Vector2.MoveTowards(shot.From, shot.To, ShotGap);
            for (int i = 0; i < ShotPieces; i++)
            {
                // From one pixel beside the mage to its full width at the stone
                float share = (i + 1f) / ShotPieces;
                Vector2 from = Vector2.Lerp(start, shot.To, (float)i / ShotPieces);
                Vector2 to = Vector2.Lerp(start, shot.To, share);
                beams.Take().ShowLine(from, to, WholePixels(ShotGlowWidth * share), glow, ShotSeconds);
                beams.Take().ShowLine(from, to, WholePixels(ShotCoreWidth * share), heart, ShotSeconds);
            }
            PlayBolt(start, shot.To, strength);
            impacts.Play(look.ImpactOf(shot.Spell, 1f), shot.To, Faded(Color.white, strength), look.ImpactSeconds);
        }

        private static float WholePixels(float metres) => Mathf.Max(1f, Mathf.Round(metres * PixelsPerMetre)) / PixelsPerMetre;

        /// <summary>A bolt is a row of short lines that bend left and right, with a white heart and a few twigs.</summary>
        private void PlayBolt(Vector2 from, Vector2 to, float strength)
        {
            Color storm = Faded(look.BoltEdge, strength);
            Color heart = Faded(Color.white, strength);
            Vector2 ahead = (to - from).normalized;
            Vector2 side = Vector2.Perpendicular(ahead);
            int steps = Mathf.Clamp(Mathf.CeilToInt(Vector2.Distance(from, to) / BoltStep), 1, LongestBolt);
            Vector2 start = from;
            for (int i = 1; i <= steps; i++)
            {
                float bend = i < steps ? Random.Range(-BoltBend, BoltBend) : 0f;
                Vector2 end = Vector2.Lerp(from, to, (float)i / steps) + side * bend;
                // A long bolt comes out of the dark as a thread, so that its top never looks cut off
                bool isThread = i == 1 && steps > TwigEvery;
                lines.Take().ShowLine(start, end, isThread ? CoreWidth : ChainWidth, storm, look.BurstSeconds);
                if (!isThread)
                {
                    cores.Take().ShowLine(start, end, CoreWidth, heart, look.BurstSeconds);
                }
                if (i % TwigEvery == TwigEvery - 1 && i < steps)
                {
                    Vector2 tip = end + (ahead + side * Mathf.Sign(bend)).normalized * TwigLength;
                    lines.Take().ShowLine(end, tip, CoreWidth, storm, look.BurstSeconds);
                }
                start = end;
            }
        }

        private float StrengthOf(int slot) => slot == ownSlot ? 1f : look.FriendsStrength;

        private T[] Fill<T>(T prefab, int count) where T : Component
        {
            var made = new T[count];
            for (int i = 0; i < count; i++)
            {
                made[i] = Instantiate(prefab, transform);
            }
            return made;
        }

        private static Color Faded(Color colour, float strength)
        {
            colour.a *= strength;
            return colour;
        }
    }
}
