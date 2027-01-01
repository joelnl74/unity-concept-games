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
        private const float ChainWidth = 0.18f;
        private const float ComboWidth = 0.14f;
        private const float EdgeStrength = 0.5f;
        private const float SmallestFriendStrength = 0.75f;

        [SerializeField] private FlightView flightPrefab;
        [SerializeField] private ImpactView impactPrefab;
        [SerializeField] private FadingShape ringPrefab;
        [SerializeField] private FadingShape linePrefab;
        [SerializeField] private SpriteRenderer zonePrefab;

        private LookConfig look;
        private Battle battle;
        private int ownSlot;
        private FlightView[] flights;
        private SpriteRenderer[] zones;
        private ImpactView[] impacts;
        private int nextImpact;
        private ShapePool rings;
        private ShapePool lines;

        public void Init(Battle shownBattle, LookConfig lookConfig, int slot)
        {
            battle = shownBattle;
            look = lookConfig;
            ownSlot = slot;
            flights = Fill(flightPrefab, battle.Flights.Length);
            zones = Fill(zonePrefab, battle.Zones.Length);
            impacts = Fill(impactPrefab, ShapeCount);
            foreach (ImpactView impact in impacts)
            {
                impact.gameObject.SetActive(false);
            }
            rings = new ShapePool(ringPrefab, transform, ShapeCount);
            lines = new ShapePool(linePrefab, transform, ShapeCount);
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
                ShowZone(zones[i], battle.Zones[i]);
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
        }

        private void Play(in BattleEvent happened)
        {
            switch (happened.Kind)
            {
                case BattleEventKind.Burst:
                    PlayBurst(happened);
                    break;
                case BattleEventKind.ChainJump:
                    Color storm = Faded(look.OfElement(Element.Storm), StrengthOf(happened.Slot));
                    lines.Take().ShowLine(happened.From, happened.To, ChainWidth, storm, look.BurstSeconds);
                    break;
                case BattleEventKind.Combo when happened.IsPartyCombo:
                    PlayPartyCombo(happened);
                    break;
                case BattleEventKind.EnemyDied:
                    rings.Take().ShowDisc(happened.To, 0.5f, look.Skeleton, look.BurstSeconds);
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
            rings.Take().ShowDisc(combo.To, combo.Radius, setter, look.ComboSeconds);
            rings.Take().ShowDisc(combo.To, combo.Radius * 0.85f, finisher, look.ComboSeconds);
        }

        private void ShowZone(SpriteRenderer picture, in SpellZone zone)
        {
            picture.enabled = zone.IsActive;
            if (!zone.IsActive)
            {
                return;
            }
            picture.sprite = look.PictureOf(zone.Kind);
            picture.transform.localPosition = zone.Position;
            picture.transform.localScale = Vector3.one * (zone.Radius * 2f / picture.sprite.bounds.size.x);
            picture.color = Faded(look.OfZone(zone.Kind), Mathf.Clamp01(zone.RemainingSeconds * 2f));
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
