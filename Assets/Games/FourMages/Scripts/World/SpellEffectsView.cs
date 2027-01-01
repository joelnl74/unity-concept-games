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
        private const int ShapeCount = 96;
        private const int LineCount = 256;
        private const int ImpactCount = 48;
        private const float ChainWidth = 0.1875f;
        private const float CoreWidth = 0.0625f;
        private const float ComboWidth = 0.0625f;
        private const float BoltStep = 0.9f;
        private const float BoltBend = 0.35f;
        private const int LongestBolt = 9;
        private const float EdgeStrength = 0.5f;
        private const float SmallestFriendStrength = 0.75f;

        [SerializeField] private FlightView flightPrefab;
        [SerializeField] private ImpactView impactPrefab;
        [SerializeField] private FadingShape ringPrefab;
        [SerializeField] private FadingShape linePrefab;
        [SerializeField, Tooltip("The white heart of a lightning bolt.")]
        private FadingShape corePrefab;
        [SerializeField, Tooltip("The circle of runes under a party combo.")]
        private FadingShape sealPrefab;
        [SerializeField] private ZoneView zonePrefab;
        [SerializeField] private EffectsConfig effects;

        private LookConfig look;
        private Battle battle;
        private int ownSlot;
        private FlightView[] flights;
        private ZoneView[] zones;
        private ImpactView[] impacts;
        private int nextImpact;
        private ShapePool rings;
        private ShapePool lines;
        private ShapePool cores;
        private ShapePool seals;

        public void Init(Battle shownBattle, LookConfig lookConfig, int slot)
        {
            battle = shownBattle;
            look = lookConfig;
            ownSlot = slot;
            flights = Fill(flightPrefab, battle.Flights.Length);
            zones = Fill(zonePrefab, battle.Zones.Length);
            impacts = Fill(impactPrefab, ImpactCount);
            foreach (ImpactView impact in impacts)
            {
                impact.gameObject.SetActive(false);
            }
            rings = new ShapePool(ringPrefab, transform, ShapeCount);
            lines = new ShapePool(linePrefab, transform, LineCount);
            cores = new ShapePool(corePrefab, transform, LineCount);
            seals = new ShapePool(sealPrefab, transform, ShapeCount);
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
            for (int i = 0; i < flights.Length; i++)
            {
                SpellFlight flight = battle.Flights[i];
                flights[i].gameObject.SetActive(flight.IsActive);
                if (flight.IsActive)
                {
                    flights[i].Show(flight, look, StrengthOf(flight.OwnerSlot), blend);
                }
            }
            for (int i = 0; i < zones.Length; i++)
            {
                zones[i].Show(battle.Zones[i], look, effects, deltaSeconds);
            }
            foreach (ImpactView impact in impacts)
            {
                if (impact.IsShown)
                {
                    impact.Tick(deltaSeconds);
                }
            }
            rings.Tick(deltaSeconds);
            lines.Tick(deltaSeconds);
            cores.Tick(deltaSeconds);
            seals.Tick(deltaSeconds);
        }

        private void Play(in BattleEvent happened)
        {
            switch (happened.Kind)
            {
                case BattleEventKind.Burst:
                    PlayBurst(happened);
                    break;
                case BattleEventKind.ChainJump:
                    PlayBolt(happened.From, happened.To, StrengthOf(happened.Slot));
                    break;
                case BattleEventKind.Combo when happened.IsPartyCombo:
                    PlayPartyCombo(happened);
                    break;
            }
        }

        private void PlayBurst(in BattleEvent burst)
        {
            float strength = StrengthOf(burst.Slot);
            Color edge = Faded(look.OfElement(RecipeRules.Parts(burst.Spell).Item1), strength * EdgeStrength);
            float visible = Mathf.Max(strength, SmallestFriendStrength);
            impacts[nextImpact].Play(look.ImpactOf(burst.Spell), burst.To, burst.Radius, visible, look.BurstSeconds * 1.5f);
            nextImpact = (nextImpact + 1) % impacts.Length;
            rings.Take().ShowDisc(burst.To, burst.Radius, edge, look.BurstSeconds);
        }

        private void PlayPartyCombo(in BattleEvent combo)
        {
            Color setter = look.OfPlayer(combo.SetterSlot);
            Color finisher = look.OfPlayer(combo.Slot);
            Vector2 setterPlace = battle.Mages[combo.SetterSlot].Position;
            lines.Take().ShowLine(setterPlace, combo.To, ComboWidth, setter, look.ComboSeconds);
            lines.Take().ShowLine(combo.From, combo.To, ComboWidth, finisher, look.ComboSeconds);
            seals.Take().ShowDisc(combo.To, combo.Radius, finisher, look.ComboSeconds);
            rings.Take().ShowDisc(combo.To, combo.Radius * 1.12f, setter, look.ComboSeconds);
        }

        /// <summary>A bolt is a row of short lines that bend left and right, with a white heart.</summary>
        private void PlayBolt(Vector2 from, Vector2 to, float strength)
        {
            Color storm = Faded(look.OfElement(Element.Storm), strength);
            Color heart = Faded(Color.white, strength);
            Vector2 side = Vector2.Perpendicular(to - from).normalized;
            int steps = Mathf.Clamp(Mathf.CeilToInt(Vector2.Distance(from, to) / BoltStep), 1, LongestBolt);
            Vector2 start = from;
            for (int i = 1; i <= steps; i++)
            {
                float bend = i < steps ? Random.Range(-BoltBend, BoltBend) : 0f;
                Vector2 end = Vector2.Lerp(from, to, (float)i / steps) + side * bend;
                lines.Take().ShowLine(start, end, ChainWidth, storm, look.BurstSeconds);
                cores.Take().ShowLine(start, end, CoreWidth, heart, look.BurstSeconds);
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
