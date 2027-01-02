using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace ConceptGames.FourMages
{
    /// <summary>
    /// Lets the whole room answer to the fight: big spells push the moon away and throw shadows, gates light up
    /// when enemies come. It carries no information of its own.
    /// </summary>
    public sealed class LightingView : MonoBehaviour
    {
        [SerializeField] private LightingConfig config;
        [SerializeField] private Moonlight moon;
        [SerializeField] private ThrownShadows shadows;
        [SerializeField, Tooltip("Wide, weak lights. The oldest stops when a new one is needed.")]
        private FlashView[] washes;
        [SerializeField, Tooltip("One per mage: the light at its feet when it appears.")]
        private FlashView[] mageFlashes;
        [SerializeField, Tooltip("One per mage: the light from above at the same moment.")]
        private FadingShape[] pillars;

        [SerializeField, Tooltip("Goes along with the boss, so that its armour never sinks into the floor.")]
        private Light2D bossLight;
        [SerializeField, Tooltip("From the feet of the boss to that light, metres.")]
        private Vector2 bossLightOffset = new Vector2(-1.5f, 4f);

        private Battle battle;
        private LookConfig look;
        private IReadOnlyList<FlashView> flashes;
        private LevelView level;
        private int ownSlot;
        private int nextWash;
        private int nextMage;
        private float openingSeconds;

        public void Init(Battle shownBattle, LookConfig lookConfig, int slot, IReadOnlyList<FlashView> spellFlashes, LevelView levelView)
        {
            level = levelView;
            battle = shownBattle;
            look = lookConfig;
            ownSlot = slot;
            flashes = spellFlashes;
            moon.Init(config);
            shadows.Init(config);
        }

        /// <summary>Called after every step of the fight.</summary>
        public void Play(IReadOnlyList<BattleEvent> events)
        {
            for (int i = 0; i < events.Count; i++)
            {
                BattleEvent happened = events[i];
                if (happened.Kind == BattleEventKind.Burst && happened.Radius >= config.SmallestRadius)
                {
                    LightUp(happened);
                }
                else if (happened.Kind == BattleEventKind.MageRevived)
                {
                    Appear(happened.Slot);
                }
                else if (happened.Kind == BattleEventKind.RoomEntered)
                {
                    nextMage = 0;
                    openingSeconds = 0f;
                }
            }
        }

        /// <summary>An enemy came in here.</summary>
        public void ShowEntrance(Vector2 place)
        {
            foreach (GateLight gate in level.Current.Gates)
            {
                if (Vector2.Distance(gate.Place, place) < config.GateReach)
                {
                    gate.Open();
                }
            }
        }

        /// <summary>Called before the figures are added with <see cref="AddFigure"/>.</summary>
        public void Show(float deltaSeconds)
        {
            ShowOpening(deltaSeconds);
            ShowBossLight();
            moon.Tick(deltaSeconds);
            TickAll(washes, deltaSeconds);
            TickAll(mageFlashes, deltaSeconds);
            for (int i = 0; i < pillars.Length; i++)
            {
                pillars[i].transform.localPosition = battle.Mages[i].Position;
                pillars[i].Tick(deltaSeconds);
            }
            IReadOnlyList<GateLight> gates = level.Current.Gates;
            for (int i = 0; i < gates.Count; i++)
            {
                gates[i].Tick(config, battle.IsNextDoor(i), deltaSeconds);
            }
            shadows.Begin();
            AddLights();
        }

        public void AddFigure(SpriteRenderer figure) => shadows.AddFigure(figure);

        /// <summary>Called after the last figure.</summary>
        public void EndFigures() => shadows.End();

        private void LightUp(in BattleEvent burst)
        {
            Element[] elements = RecipeRules.ElementsOf(burst.Spell);
            float share = burst.Slot == ownSlot ? 1f : config.FriendsShare;
            share *= SpellEffectsView.CoversBoss(battle, burst) ? look.OverBossStrength : 1f;
            share *= HiddenRecipes.IsSecret(burst.Spell) ? config.SecretShare : 1f;
            if (!moon.TryStepBack(share))
            {
                share *= config.RepeatShare;
            }
            washes[nextWash].Play(config.Wash, look.OfElement(elements[0]), burst.To, 1f, share);
            nextWash = (nextWash + 1) % washes.Length;
        }

        private void ShowBossLight()
        {
            int index = battle.Crowd.FindBoss();
            bossLight.enabled = index >= 0;
            if (index >= 0)
            {
                bossLight.transform.position = battle.Crowd.Enemies[index].Position + bossLightOffset;
            }
        }

        private void ShowOpening(float deltaSeconds)
        {
            if (nextMage == battle.Mages.Length)
            {
                return;
            }
            openingSeconds += deltaSeconds;
            if (openingSeconds >= (nextMage + 1) * config.MageSeconds)
            {
                Appear(nextMage++);
            }
        }

        private void Appear(int slot)
        {
            Color colour = look.OfPlayer(slot);
            Vector2 place = battle.Mages[slot].Position;
            mageFlashes[slot].Play(config.MageFlash, colour, place, 1f, 1f);
            pillars[slot].ShowPicture(place, colour, config.PillarSeconds);
        }

        private void AddLights()
        {
            AddAll(flashes);
            AddAll(mageFlashes);
            AddAll(washes);
            foreach (GateLight gate in level.Current.Gates)
            {
                shadows.AddLight(new ShadowLight(gate.Place, config.GateReach * 2f, gate.Share));
            }
            foreach (FlameView flame in level.Current.Flames)
            {
                shadows.AddLight(flame.Shadow);
            }
            foreach (SpellFlight flight in battle.Flights)
            {
                if (flight.IsActive && !flight.IsFalling)
                {
                    shadows.AddLight(new ShadowLight(flight.Position, config.FlightReach, 1f));
                }
            }
        }

        private void AddAll(IReadOnlyList<FlashView> all)
        {
            for (int i = 0; i < all.Count; i++)
            {
                if (all[i].Share > 0f)
                {
                    shadows.AddLight(new ShadowLight(all[i].Place, all[i].Reach, all[i].Share));
                }
            }
        }

        private static void TickAll(FlashView[] all, float deltaSeconds)
        {
            foreach (FlashView flash in all)
            {
                flash.Tick(deltaSeconds);
            }
        }
    }
}
