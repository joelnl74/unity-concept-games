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
        private readonly WarriorField warriors;
        private readonly ThreatField threats;
        private readonly Arena arena;
        private readonly WaveDirector waves;
        private readonly System.Random random;
        private bool wasTeamUpFull;
        private float restSeconds;
        private float travelSeconds;
        private int nextRoom;

        /// <param name="humanSlots">Which of the four mages are players. The computer plays the others.</param>
        public Battle(BattleSettings settings, IReadOnlyList<int> humanSlots, int seed)
        {
            this.settings = settings;
            var random = new System.Random(seed);
            Score = new BattleScore(PartySize);
            bool hasFloors = settings.Floors.Length > 0;
            arena = new Arena(Room, hasFloors ? settings.Floors[0].Grid : null);
            Mages = new Mage[PartySize];
            for (int i = 0; i < PartySize; i++)
            {
                Mages[i] = new Mage(i, Contains(humanSlots, i), settings.Party[i],
                    hasFloors ? settings.Floors[0].StartPlaces[i] : EntranceOf(Room, i),
                    settings.Party[i].Class == HeroClass.Warrior ? StanceOf(settings, settings.Party[i].Progress) : null);
            }
            Crowd = new EnemyCrowd(settings.Enemy, arena, Score, random);
            Crowd.MageHit += OnMageHit;
            Crowd.Died += OnEnemyDied;
            threats = new ThreatField(settings.Enemy, arena, Crowd, events);
            threats.MageHit += OnMageHit;
            spells = new SpellField(settings, arena, Crowd, Mages, Score, events, random);
            warriors = new WarriorField(settings.Warrior, arena, Crowd, spells, Mages, events, settings.Talents);
            threats.Use(spells);
            spells.Use(warriors);
            Doors = new RoomDoors(arena, Crowd, Mages);
            TeamUp = new TeamUp(settings.Combo.TeamUp, Mages);
            waves = new WaveDirector(Room, settings.Swarm.DoorSpread, Crowd, random);
            Crowd.Use(new EnemyMinds(settings.Enemy, arena, Crowd, threats, CallSkeletons, random));
            this.random = random;
            if (hasFloors)
            {
                BeginFloor();
                return;
            }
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
        public Threat[] Threats => threats.Threats;
        public ArrowFlight[] Arrows => threats.Arrows;
        public Arena Arena => arena;
        public TeamUp TeamUp { get; }
        public Vector2 ArenaHalfSize => arena.HalfSize;

        /// <summary>Null when the fight goes from room to room, as are the two below.</summary>
        public FloorRun Floor { get; private set; }
        public HangingWeight Weight { get; private set; }
        public PartyPaths Paths { get; private set; }

        /// <summary>Who is at the stair of this floor while it is open.</summary>
        public StairGathering Stair { get; } = new StairGathering();

        /// <summary>The doors of the room with the fight, when it has any.</summary>
        public RoomDoors Doors { get; }

        /// <summary>Somebody waits at the stair, and this player is not there yet.</summary>
        public bool IsAwaitedAtStair(Mage mage, out Vector2 stair)
        {
            stair = Floor != null ? FloorNumbers.Stair : default;
            return Floor != null && Stair.IsWaiting && !mage.IsDown && !StairGathering.IsAt(mage, FloorNumbers);
        }

        /// <summary>The doors of this fight are about to shut, and this player is still outside.</summary>
        public bool IsAwaitedInside(Mage mage, out Vector2 entrance)
        {
            bool isAwaited = Doors.IsWaiting && mage.IsHuman && !mage.IsDown && !Doors.Room.IsInside(mage.Position);
            entrance = isAwaited ? Doors.Room.PlaceBehindDoor(mage.Position, mage.Slot, mage.Radius, true) : default;
            return isAwaited;
        }

        /// <summary>The room or the dungeon floor the fight is in, counted from 0.</summary>
        public int RoomNumber { get; private set; }
        public RoomSettings Room => settings.Swarm.Rooms[RoomNumber];

        /// <summary>Waves that have begun in all rooms together.</summary>
        public int WavesBegun { get; private set; }

        /// <summary>In this room, from 1. 0 before the first wave.</summary>
        public int WaveNumber => waves.Current + 1;
        public int WaveCount => waves.Count;
        public int EnemiesLeft => Floor?.Remaining ?? waves.Remaining;
        public bool IsOver => Phase == BattlePhase.Won || Phase == BattlePhase.Lost;

        /// <summary>Floors the party has left by the stair.</summary>
        public int FloorsFinished => Phase == BattlePhase.Won ? settings.Floors.Length : RoomNumber;

        /// <summary>False when there is no boss.</summary>
        public bool TryGetBossHealth(out float share)
        {
            int index = Crowd.FindBoss();
            share = index >= 0 ? Crowd.Enemies[index].Health / settings.Enemy.Boss.health : 0f;
            return index >= 0;
        }

        /// <summary>The last spell that two mages finished together. Look at <see cref="PartyComboCount"/> to see that it is a new one.</summary>
        public BattleEvent LatestPartyCombo { get; private set; }
        public int PartyComboCount => Score.PartyCombos;

        /// <summary>The last big spell of the whole party. Look at the count in the score to see that it is a new one.</summary>
        public SpellKind LatestTeamUp { get; private set; }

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

        /// <summary>Who is played by a person from now on. Bit 0 is slot 0, and the computer plays the others.</summary>
        public void SetPeople(int people)
        {
            foreach (Mage mage in Mages)
            {
                mage.IsHuman = (people & (1 << mage.Slot)) != 0;
            }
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
            float realSeconds = deltaSeconds;
            deltaSeconds *= TeamUp.Speed;
            for (int i = 0; i < PartySize; i++)
            {
                TickMage(Mages[i], commands[i], deltaSeconds);
            }
            SpreadFriends();
            MeasureCloseness();
            TickTeamUp(realSeconds);
            Paths?.Tick(Mages);
            spells.Tick(deltaSeconds);
            warriors.Tick(deltaSeconds);
            Weight?.Tick(events, deltaSeconds);
            threats.Tick(Mages, deltaSeconds);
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

        /// <summary>A player has made this spell on the floor before in this run.</summary>
        public bool HasShown(SpellKind reaction) => spells.HasShown(reaction);

        /// <summary>The same for all of them, one bit each.</summary>
        public int ShownReactions => spells.ShownReactions;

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

        private static WarriorStance StanceOf(BattleSettings settings, in HeroProgress progress)
        {
            return new WarriorStance(
                settings.Warrior, progress.Has(Talent.WeaponMaster) ? settings.Talents.masterHits : 0,
                progress.Has(Talent.Paladin) ? settings.Talents.lightHits : 0);
        }

        /// <summary>An upgrade makes a hero stronger beside a friend and weaker alone.</summary>
        private void MeasureCloseness()
        {
            foreach (Mage mage in Mages)
            {
                BoonSettings close = mage.Boons.Close;
                if (close.share <= 0f)
                {
                    continue;
                }
                bool isClose = false;
                foreach (Mage other in Mages)
                {
                    isClose |= other != mage && !other.IsDown && (other.Position - mage.Position).sqrMagnitude <= close.reach * close.reach;
                }
                mage.CloseShare = isClose ? 1f + close.share : 1f - close.amount;
            }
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

        private void SpreadFriends()
        {
            foreach (Mage mage in Mages)
            {
                foreach (Mage other in Mages)
                {
                    if (other != mage)
                    {
                        mage.GiveRoomTo(other, arena);
                    }
                }
            }
        }

        private void TickMage(Mage mage, in MageCommand command, float deltaSeconds)
        {
            bool wasDodging = mage.IsDodging;
            mage.Move(command, arena, deltaSeconds);
            if (mage.IsDodging && !wasDodging)
            {
                spells.LeaveSteps(mage);
            }
            // Also for who is down: the others would have to wait
            bool isChoosing = mage.IsHuman && Floor != null && Floor.Boons[mage.Slot].IsOpen;
            if (command.Rune.HasValue && isChoosing)
            {
                Choose(mage, (int)command.Rune.Value);
            }
            if (mage.IsDown)
            {
                return;
            }
            if (command.Rune.HasValue && !isChoosing && (int)command.Rune.Value < OpenElementsOf(mage))
            {
                mage.Type(command.Rune.Value);
            }
            if (command.PointOut)
            {
                int index = Crowd.FindNearest(command.AimPoint, PointOutReach);
                PointedOut = index >= 0 ? Crowd.IdOf(index) : default;
            }
            if (command.TeamUp && !isChoosing && TeamUp.TryOpen(mage, PlaceFor(mage)))
            {
                AddTeamUpEvent(BattleEventKind.TeamUpOpened, mage.Slot, TeamUp.Radius);
            }
            if ((command.CastForward || command.CastAround) && mage.CanCast)
            {
                Cast(mage, command.CastAround);
            }
        }

        /// <summary>The first so many. Only somebody who is new to the mage begins with fewer than all of them.</summary>
        public int OpenElementsOf(Mage mage)
        {
            bool isLearning = Floor != null && mage.IsNew && mage.IsHuman && mage.Warrior == null;
            return isLearning ? Floor.OpenElements : FloorRun.ElementCount;
        }

        /// <summary>While there are upgrades to choose from, the first three elements choose and the last one swaps them.</summary>
        private void Choose(Mage mage, int choice)
        {
            BoonOffer offer = Floor.Boons[mage.Slot];
            if (choice >= BoonOffer.Choices)
            {
                offer.Swap();
                return;
            }
            if (offer.TryTake(choice, out BoonSettings boon))
            {
                Improve(mage, boon);
            }
        }

        private void Improve(Mage mage, in BoonSettings boon)
        {
            mage.Improve(boon);
            AddMageEvent(BattleEventKind.BoonTaken, mage, default);
        }

        private void TickBoons(float deltaSeconds)
        {
            Floor.Boons.Tick(Mages, deltaSeconds);
            foreach (Mage mage in Mages)
            {
                if (Floor.Boons.TryTakeForAbsent(mage, out BoonSettings boon))
                {
                    Improve(mage, boon);
                }
            }
        }

        private Vector2 PlaceFor(Mage caller)
        {
            float distance = Mathf.Min(settings.Combo.TeamUp.Range, (caller.AimPoint - caller.Position).magnitude);
            return caller.Position + caller.Facing * arena.SpellReachOf(caller.Position, caller.Facing, distance);
        }

        private void TickTeamUp(float deltaSeconds)
        {
            if (!TeamUp.Tick(deltaSeconds, out SpellRecipe recipe))
            {
                return;
            }
            wasTeamUpFull = false;
            float radius = spells.CastTogether(Mages[TeamUp.CallerSlot], recipe, TeamUp.Place, TeamUp.SizeShare());
            AddTeamUpEvent(BattleEventKind.TeamUpCast, TeamUp.CallerSlot, radius, recipe.Spell);
            LatestTeamUp = recipe.Spell;
            Score.CountTeamUp();
        }

        private void AddTeamUpEvent(BattleEventKind kind, int slot, float radius, SpellKind spell = default)
        {
            events.Add(new BattleEvent
            {
                Kind = kind, Spell = spell, Slot = slot, From = Mages[slot].Position, To = TeamUp.Place, Radius = radius
            });
        }

        private void JoinTeamUp(Mage mage)
        {
            TeamUp.Join(mage);
            mage.BeginCast();
            AddTeamUpEvent(BattleEventKind.TeamUpJoined, mage.Slot, TeamUp.Radius);
        }

        private void Cast(Mage mage, bool isAround)
        {
            if (TeamUp.IsAimedAt(mage) && (mage.Warrior != null || mage.RuneCount > 0))
            {
                JoinTeamUp(mage);
                return;
            }
            if (mage.Warrior != null)
            {
                if (mage.IsHuman)
                {
                    Score.CountCast(mage.Slot, mage.RuneCount == 0);
                }
                warriors.Begin(mage, isAround);
                return;
            }
            bool hasSpell = mage.TryGetSpell(out SpellRecipe recipe);
            if (mage.IsHuman)
            {
                Score.CountCast(mage.Slot, !hasSpell);
            }
            AddMageEvent(hasSpell ? BattleEventKind.Cast : BattleEventKind.Miscast, mage, recipe.Spell);
            if (!hasSpell)
            {
                return;
            }
            mage.BeginCast(spells.ExtraSecondsOf(mage, recipe));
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
                if (mage.IsDown && mage.TickRevive(HelpSpeedFor(mage), deltaSeconds))
                {
                    AddMageEvent(BattleEventKind.MageRevived, mage, default);
                }
            }
        }

        /// <summary>That of the best helper who is near. 0 when nobody is.</summary>
        private float HelpSpeedFor(Mage fallen)
        {
            float reach = settings.Mage.ReviveRange * settings.Mage.ReviveRange;
            float best = 0f;
            foreach (Mage mage in Mages)
            {
                if (!mage.IsDown && (mage.Position - fallen.Position).sqrMagnitude <= reach)
                {
                    best = Mathf.Max(best, mage.Boons.HelpSpeed);
                }
            }
            return best;
        }

        private void TickPhase(float deltaSeconds)
        {
            if (Floor != null)
            {
                TickFloor(deltaSeconds);
                return;
            }
            if (Phase == BattlePhase.Practice)
            {
                return;
            }
            if (Phase == BattlePhase.Leaving)
            {
                TryLeave();
                return;
            }
            if (Phase == BattlePhase.Travelling)
            {
                TickTravel(deltaSeconds);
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
                    WavesBegun++;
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
            threats.Clear();
            if (Room.exits == null || Room.exits.Length == 0)
            {
                End(BattlePhase.Won, BattleEventKind.Won);
                return;
            }
            GetEveryoneUp(1f);
            Phase = BattlePhase.Leaving;
            events.Add(new BattleEvent { Kind = BattleEventKind.RoomCleared });
        }

        private FloorSettings FloorNumbers => settings.Floors[RoomNumber];
        private bool IsLastFloor => RoomNumber == settings.Floors.Length - 1;

        /// <summary>Upgrades and what is left to choose from go along to the next floor.</summary>
        private void BeginFloor()
        {
            Stair.Clear();
            Doors.Clear();
            Floor = new FloorRun(FloorNumbers, Crowd, random, Floor?.Boons);
            Weight = new HangingWeight(FloorNumbers.Weight, threats);
            Paths = new PartyPaths(FloorNumbers.Grid, Mages);
            Crowd.Use(Paths);
            Phase = BattlePhase.Exploring;
        }

        private void CallSkeletons(int count)
        {
            if (Floor != null)
            {
                Floor.Call(count);
                return;
            }
            waves.Call(count);
        }

        private void TickFloor(float deltaSeconds)
        {
            if (Phase == BattlePhase.Travelling)
            {
                TickTravel(deltaSeconds);
                return;
            }
            Score.AddFightTime(deltaSeconds);
            if (IsEveryoneDown())
            {
                End(BattlePhase.Lost, BattleEventKind.Lost);
                return;
            }
            TickBoons(deltaSeconds);
            if (Floor.Boons.IsOpen)
            {
                // Nobody attacks and nobody leaves before everybody has chosen
                Floor.NoticeFight(Mages);
                return;
            }
            if (Phase == BattlePhase.Exploring && Floor.TryOpenChest(Mages))
            {
                events.Add(new BattleEvent { Kind = BattleEventKind.ChestOpened, To = FloorNumbers.Chest });
                return;
            }
            if (Floor.TryBegin(Mages))
            {
                WavesBegun++;
                Phase = BattlePhase.Fighting;
                events.Add(new BattleEvent { Kind = BattleEventKind.WaveStarted });
                ClosedRoom room = FloorNumbers.ClosedRoomOf(Floor.Current);
                if (room != null)
                {
                    Doors.Begin(room);
                }
            }
            if (Doors.Tick(settings.Swarm.GatherSeconds, settings.Swarm.FriendGatherSeconds, settings.Swarm.SetDownSafeSeconds, deltaSeconds))
            {
                Paths.Use(arena.Grid);
                events.Add(new BattleEvent { Kind = BattleEventKind.DoorsShut });
            }
            Floor.Tick(deltaSeconds, Doors);
            if (Phase == BattlePhase.Fighting && Floor.Remaining == 0)
            {
                threats.Clear();
                GetEveryoneUp(settings.Mage.WaveHealShare);
                Phase = BattlePhase.Exploring;
                Floor.Reward(Mages);
                if (Doors.Open())
                {
                    Paths.Use(arena.Grid);
                    events.Add(new BattleEvent { Kind = BattleEventKind.DoorsOpened });
                }
                events.Add(new BattleEvent { Kind = BattleEventKind.RoomCleared });
            }
            else if (Phase != BattlePhase.Exploring || !Floor.IsStairOpen)
            {
                Stair.Clear();
            }
            else if (Stair.Tick(Mages, FloorNumbers, settings.Swarm.GatherSeconds, deltaSeconds))
            {
                if (IsLastFloor)
                {
                    End(BattlePhase.Won, BattleEventKind.Won);
                    return;
                }
                Travel(RoomNumber + 1);
            }
        }

        /// <summary>The first player at an exit decides for everybody.</summary>
        private void TryLeave()
        {
            foreach (Mage mage in Mages)
            {
                foreach (RoomExit exit in Room.exits)
                {
                    if (mage.IsHuman && (mage.Position - exit.place).sqrMagnitude <= settings.Swarm.ExitReach * settings.Swarm.ExitReach)
                    {
                        Travel(exit.room);
                        return;
                    }
                }
            }
        }

        private void Travel(int room)
        {
            nextRoom = room;
            travelSeconds = settings.Swarm.TravelSeconds;
            Phase = BattlePhase.Travelling;
        }

        private void TickTravel(float deltaSeconds)
        {
            travelSeconds -= deltaSeconds;
            if (travelSeconds <= 0f)
            {
                EnterRoom(nextRoom);
            }
        }

        private void EnterRoom(int room)
        {
            RoomNumber = room;
            bool isFloor = Floor != null;
            arena.Enter(Room, isFloor ? FloorNumbers.Grid : null);
            if (!isFloor)
            {
                waves.Enter(Room);
            }
            Crowd.Clear();
            spells.Clear();
            threats.Clear();
            TeamUp.Close();
            PointedOut = default;
            foreach (Mage mage in Mages)
            {
                mage.Place(isFloor ? FloorNumbers.StartPlaces[mage.Slot] : EntranceOf(Room, mage.Slot));
            }
            events.Add(new BattleEvent { Kind = BattleEventKind.RoomEntered });
            if (isFloor)
            {
                GetEveryoneUp(1f);
                BeginFloor();
                return;
            }
            Rest();
        }

        private static Vector2 EntranceOf(in RoomSettings room, int slot)
        {
            return room.entrance + Vector2.right * ((slot - (PartySize - 1) * 0.5f) * PartySpacing);
        }

        /// <summary>Between two waves everybody gets up and catches their breath.</summary>
        private void Rest()
        {
            Phase = BattlePhase.Resting;
            restSeconds = settings.Swarm.RestSeconds;
            GetEveryoneUp(settings.Mage.WaveHealShare);
        }

        private void GetEveryoneUp(float healShare)
        {
            foreach (Mage mage in Mages)
            {
                if (mage.IsDown)
                {
                    mage.StandUp(settings.Mage.RevivedHealthShare);
                }
                mage.Heal(healShare);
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
                    TeamUp.Fill(Mages[happened.Slot].Has(Talent.StrongBond) ? 1f + settings.Talents.bondShare : 1f);
                }
            }
            if (TeamUp.IsFull && !wasTeamUpFull)
            {
                wasTeamUpFull = true;
                events.Add(new BattleEvent { Kind = BattleEventKind.TeamUpReady });
            }
        }

        private void OnEnemyDied(int index)
        {
            Enemy enemy = Crowd.Enemies[index];
            events.Add(new BattleEvent { Kind = BattleEventKind.EnemyDied, Enemy = enemy.Kind, To = enemy.Position });
            spells.OnEnemyDied(enemy);
            if (enemy.Kind == EnemyKind.Bomber)
            {
                threats.BlowUp(enemy.Position);
            }
            else if (enemy.Kind == EnemyKind.Boss)
            {
                // Without it the others fall apart
                waves.StopWave();
                Floor?.StopFight();
                threats.Clear();
                Crowd.BeatAll();
            }
        }

        private void OnMageHit(Mage mage)
        {
            AddMageEvent(
                mage.IsDown ? BattleEventKind.MageFell : mage.HasBlocked ? BattleEventKind.Blocked : BattleEventKind.MageHurt, mage, default);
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
