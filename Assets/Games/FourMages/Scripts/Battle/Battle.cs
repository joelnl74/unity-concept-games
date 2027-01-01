using System;
using System.Collections.Generic;
using UnityEngine;

namespace ConceptGames.FourMages
{
    /// <summary>
    /// The whole fight as plain C#: no scene, no keys, no pictures. The same commands and the same seed give
    /// the same fight, which keeps it testable and leaves the door open for online play.
    /// </summary>
    public sealed class Battle
    {
        public const int PartySize = 4;

        private const float PointOutReach = 2.5f;
        private const float PartySpacing = 2.5f;

        private readonly BattleSettings settings;
        private readonly List<BattleEvent> events = new List<BattleEvent>(512);
        private readonly SpellField spells;
        private readonly WaveDirector waves;
        private float restSeconds;

        /// <param name="humanSlots">Which of the four mages are players. The computer plays the others.</param>
        public Battle(BattleSettings settings, IReadOnlyList<int> humanSlots, int seed)
        {
            this.settings = settings;
            var random = new System.Random(seed);
            Score = new BattleScore();
            Mages = new Mage[PartySize];
            for (int i = 0; i < PartySize; i++)
            {
                var place = new Vector2((i - 1.5f) * PartySpacing, -3f);
                Mages[i] = new Mage(i, Contains(humanSlots, i), settings.Mage, place);
            }
            Crowd = new EnemyCrowd(settings.Enemy, settings.Swarm.ArenaHalfSize, Score, random);
            Crowd.MageHit += OnMageHit;
            spells = new SpellField(settings, Crowd, Mages, Score, events, random);
            waves = new WaveDirector(settings.Swarm, Crowd, random);
            foreach (Vector2 dummy in settings.Swarm.Dummies)
            {
                Crowd.TrySpawn(dummy, EnemyKind.Dummy);
            }
        }

        /// <summary>After every step.</summary>
        public event Action Changed;

        public BattlePhase Phase { get; private set; } = BattlePhase.Practice;
        public Mage[] Mages { get; }
        public EnemyCrowd Crowd { get; }
        public BattleScore Score { get; }
        public IReadOnlyList<BattleEvent> Events => events;
        public SpellFlight[] Flights => spells.Flights;
        public SpellZone[] Zones => spells.Zones;
        public Vector2 ArenaHalfSize => settings.Swarm.ArenaHalfSize;

        /// <summary>From 1. 0 before the first wave.</summary>
        public int WaveNumber => waves.Current + 1;
        public int WaveCount => waves.Count;
        public int EnemiesLeft => waves.Remaining;
        public bool IsOver => Phase == BattlePhase.Won || Phase == BattlePhase.Lost;

        /// <summary>The last spell that two mages finished together. Look at <see cref="PartyComboCount"/> to see that it is a new one.</summary>
        public BattleEvent LatestPartyCombo { get; private set; }
        public int PartyComboCount => Score.PartyCombos;

        /// <summary>The enemy a player pointed out. The AI mages go for it first.</summary>
        public EnemyId PointedOut { get; private set; }

        /// <summary>How long a new mark stays, seconds.</summary>
        public float MarkSeconds => settings.Combo.MarkSeconds;

        public SpellSettings SettingsOf(SpellKind spell) => settings.Spells[(int)spell];

        /// <summary>Before a wave: whether enemies will come through this door. The order is that of the config.</summary>
        public bool IsNextDoor(int door) => Phase == BattlePhase.Resting && waves.WillUse(door);

        /// <summary>Ends the practice: the dummies go and the first wave gets ready.</summary>
        public void StartSwarm()
        {
            if (Phase != BattlePhase.Practice)
            {
                return;
            }
            Crowd.Clear();
            Rest();
        }

        /// <param name="commands">One per mage, at the index of its slot.</param>
        public void Tick(MageCommand[] commands, float deltaSeconds)
        {
            events.Clear();
            if (IsOver)
            {
                StandStill();
                return;
            }
            for (int i = 0; i < PartySize; i++)
            {
                TickMage(Mages[i], commands[i], deltaSeconds);
            }
            spells.Tick(deltaSeconds);
            Crowd.Tick(Mages, deltaSeconds);
            TickRevives(deltaSeconds);
            TickPhase(deltaSeconds);
            RememberPartyCombo();
            Changed?.Invoke();
        }

        /// <summary>How large the hit of this spell is when one mage casts it, metres.</summary>
        public float RadiusOf(in SpellRecipe recipe) => spells.RadiusOf(recipe);

        /// <summary>The friend's mark that this mage would finish by casting now, and what comes of it.</summary>
        public bool TryForesee(Mage mage, out int enemyIndex, out SpellRecipe made)
        {
            return spells.TryForesee(mage, out enemyIndex, out made);
        }

        /// <summary>Where this spell would land if the mage cast it now.</summary>
        public Vector2 FindLanding(Mage mage, in SpellRecipe recipe) => spells.FindLanding(mage, recipe);

        /// <summary>After the fight nobody is between two steps any more, or the view would keep moving them.</summary>
        private void StandStill()
        {
            foreach (Mage mage in Mages)
            {
                mage.StandStill();
            }
            Crowd.StandStill();
        }

        private static bool Contains(IReadOnlyList<int> slots, int slot)
        {
            for (int i = 0; i < slots.Count; i++)
            {
                if (slots[i] == slot)
                {
                    return true;
                }
            }
            return false;
        }

        private void TickMage(Mage mage, in MageCommand command, float deltaSeconds)
        {
            mage.Move(command, ArenaHalfSize, deltaSeconds);
            if (mage.IsDown)
            {
                return;
            }
            if (command.Rune.HasValue)
            {
                mage.Type(command.Rune.Value);
            }
            if (command.PointOut)
            {
                int index = Crowd.FindNearest(command.AimPoint, PointOutReach);
                PointedOut = index >= 0 ? Crowd.IdOf(index) : default;
            }
            if ((command.CastForward || command.CastAround) && mage.CanCast)
            {
                Cast(mage, command.CastAround);
            }
        }

        private void Cast(Mage mage, bool isAround)
        {
            bool hasSpell = mage.TryGetSpell(out SpellRecipe recipe);
            if (mage.IsHuman)
            {
                Score.CountCast(!hasSpell);
            }
            AddMageEvent(hasSpell ? BattleEventKind.Cast : BattleEventKind.Miscast, mage, recipe.Spell);
            if (!hasSpell)
            {
                return;
            }
            mage.BeginCast();
            if (isAround)
            {
                spells.CastAround(mage, recipe);
            }
            else
            {
                spells.CastForward(mage, recipe);
            }
        }

        private void TickRevives(float deltaSeconds)
        {
            foreach (Mage mage in Mages)
            {
                if (mage.IsDown && mage.TickRevive(HasFriendNear(mage), deltaSeconds))
                {
                    AddMageEvent(BattleEventKind.MageRevived, mage, default);
                }
            }
        }

        private bool HasFriendNear(Mage fallen)
        {
            float reach = settings.Mage.ReviveRange * settings.Mage.ReviveRange;
            foreach (Mage mage in Mages)
            {
                if (!mage.IsDown && (mage.Position - fallen.Position).sqrMagnitude <= reach)
                {
                    return true;
                }
            }
            return false;
        }

        private void TickPhase(float deltaSeconds)
        {
            if (Phase == BattlePhase.Practice)
            {
                return;
            }
            Score.AddFightTime(deltaSeconds);
            if (IsEveryoneDown())
            {
                End(BattlePhase.Lost, BattleEventKind.Lost);
                return;
            }
            if (Phase == BattlePhase.Resting)
            {
                restSeconds -= deltaSeconds;
                if (restSeconds <= 0f)
                {
                    waves.BeginNext();
                    Phase = BattlePhase.Fighting;
                    events.Add(new BattleEvent { Kind = BattleEventKind.WaveStarted });
                }
                return;
            }
            waves.Tick(deltaSeconds);
            if (waves.Remaining > 0)
            {
                return;
            }
            if (waves.HasMore)
            {
                Rest();
                return;
            }
            End(BattlePhase.Won, BattleEventKind.Won);
        }

        /// <summary>Between two waves everybody gets up and catches their breath.</summary>
        private void Rest()
        {
            Phase = BattlePhase.Resting;
            restSeconds = settings.Swarm.RestSeconds;
            foreach (Mage mage in Mages)
            {
                if (mage.IsDown)
                {
                    mage.StandUp(settings.Mage.RevivedHealthShare);
                }
                mage.Heal(settings.Mage.WaveHealShare);
            }
        }

        private void End(BattlePhase phase, BattleEventKind kind)
        {
            Phase = phase;
            events.Add(new BattleEvent { Kind = kind });
        }

        private bool IsEveryoneDown()
        {
            foreach (Mage mage in Mages)
            {
                if (!mage.IsDown)
                {
                    return false;
                }
            }
            return true;
        }

        private void RememberPartyCombo()
        {
            foreach (BattleEvent happened in events)
            {
                if (happened.IsPartyCombo)
                {
                    LatestPartyCombo = happened;
                }
            }
        }

        private void OnMageHit(Mage mage)
        {
            AddMageEvent(mage.IsDown ? BattleEventKind.MageFell : BattleEventKind.MageHurt, mage, default);
        }

        private void AddMageEvent(BattleEventKind kind, Mage mage, SpellKind spell)
        {
            events.Add(new BattleEvent
            {
                Kind = kind,
                Spell = spell,
                Slot = mage.Slot,
                From = mage.Position,
                To = mage.Position
            });
        }
    }
}
