using System;
using System.Collections.Generic;
using UnityEngine;

namespace ConceptGames.FourMages
{
    /// <summary>Decides which sound belongs to what happens in the fight. Your own mage and the dangers come first.</summary>
    public sealed class BattleSounds
    {
        private readonly Battle battle;
        private readonly SoundConfig config;
        private readonly ISoundStage stage;
        private readonly int ownSlot;

        /// <summary>How far every threat was in the last step. 1 for a free place, so that a new one starts lower.</summary>
        private readonly float[] threatShares;
        private int typed;
        private bool wasDodging;
        private bool wasCalling;

        public BattleSounds(Battle battle, SoundConfig config, ISoundStage stage, int ownSlot)
        {
            this.battle = battle;
            this.config = config;
            this.stage = stage;
            this.ownSlot = ownSlot;
            threatShares = new float[battle.Threats.Length];
            Array.Fill(threatShares, 1f);
        }

        /// <summary>Call after every step of the fight.</summary>
        public void Listen()
        {
            IReadOnlyList<BattleEvent> events = battle.Events;
            for (int i = 0; i < events.Count; i++)
            {
                Play(events[i]);
            }
            ListenToOwnMage();
            ListenToThreats();
            ListenToBoss();
        }

        private void Play(in BattleEvent happened)
        {
            switch (happened.Kind)
            {
                case BattleEventKind.Cast:
                    PlayElements(SoundKind.CastFire, happened, battle.Mages[happened.Slot].Position);
                    break;
                case BattleEventKind.Burst:
                    PlayElements(SoundKind.HitFire, happened, happened.To);
                    if (happened.Radius >= config.BoomRadius)
                    {
                        stage.Play(SoundKind.Boom, happened.To, ShareOf(happened.Slot));
                    }
                    break;
                case BattleEventKind.LineShot:
                    PlayElements(SoundKind.HitFire, happened, happened.To);
                    break;
                case BattleEventKind.Reaction:
                    stage.Play(SoundKind.Boom, happened.To, ShareOf(happened.Slot));
                    break;
                case BattleEventKind.Combo when happened.IsPartyCombo && (happened.Slot == ownSlot || happened.SetterSlot == ownSlot):
                    stage.Play(happened.Marks >= config.BigComboMarks ? SoundKind.ComboBig : SoundKind.Combo, happened.To);
                    break;
                case BattleEventKind.TeamUpReady:
                case BattleEventKind.TeamUpOpened:
                    PlayForMage(SoundKind.ComboBig, ownSlot);
                    break;
                case BattleEventKind.TeamUpJoined:
                    stage.Play(SoundKind.Combo, happened.To);
                    break;
                case BattleEventKind.TeamUpCast:
                    stage.Play(SoundKind.Boom, happened.To);
                    break;
                case BattleEventKind.Miscast when happened.Slot == ownSlot:
                    PlayForMage(SoundKind.Miscast, ownSlot);
                    break;
                case BattleEventKind.ThreatLanded:
                    stage.Play(happened.Enemy == EnemyKind.Bomber ? SoundKind.Boom : SoundKind.Slam, happened.To);
                    break;
                case BattleEventKind.WeaponSwung when happened.Weapon != WeaponKind.Shield:
                    PlayForMage(SoundKind.Dodge, happened.Slot);
                    break;
                case BattleEventKind.WeaponLanded:
                    PlayWeapon(happened);
                    break;
                case BattleEventKind.WeaponCharged when happened.Charge.HasValue:
                    PlayForMage(SoundKind.CastFire + (int)happened.Charge.Value, happened.Slot);
                    break;
                case BattleEventKind.Blocked:
                case BattleEventKind.SpellRedirected:
                    PlayForMage(SoundKind.HitEarth, happened.Slot);
                    break;
                case BattleEventKind.MageHurt:
                    PlayForMage(SoundKind.MageHurt, happened.Slot);
                    break;
                case BattleEventKind.MageFell:
                    PlayForMage(SoundKind.MageFell, happened.Slot);
                    break;
                case BattleEventKind.MageRevived:
                    PlayForMage(SoundKind.MageRevived, happened.Slot);
                    break;
                case BattleEventKind.BoonTaken when happened.Slot != ownSlot:
                    // The friends choose all at once
                    break;
                case BattleEventKind.BoonTaken:
                    PlayForMage(SoundKind.MageRevived, ownSlot);
                    break;
                case BattleEventKind.DoorsShut:
                    PlayForMage(SoundKind.Slam, ownSlot);
                    break;
                case BattleEventKind.ChestOpened:
                case BattleEventKind.RoomCleared:
                    PlayForMage(SoundKind.DoorOpen, ownSlot);
                    break;
                case BattleEventKind.EnemyDied:
                    stage.Play(SoundKind.Bones, happened.To);
                    break;
                case BattleEventKind.ArrowShot:
                    stage.Play(SoundKind.Bow, happened.From);
                    break;
                case BattleEventKind.WaveStarted:
                    PlayForMage(SoundKind.Horn, ownSlot);
                    break;
                case BattleEventKind.Won:
                    PlayForMage(SoundKind.Won, ownSlot);
                    break;
                case BattleEventKind.Lost:
                    PlayForMage(SoundKind.Lost, ownSlot);
                    break;
            }
        }

        private void PlayWeapon(in BattleEvent landed)
        {
            if (landed.Charge.HasValue)
            {
                stage.Play(SoundKind.HitFire + (int)landed.Charge.Value, landed.To, ShareOf(landed.Slot));
            }
            if (landed.Weapon == WeaponKind.Hammer)
            {
                stage.Play(SoundKind.Slam, landed.To, ShareOf(landed.Slot));
            }
        }

        /// <param name="first">The sound of fire. Those of the other elements follow it in SoundKind.</param>
        private void PlayElements(SoundKind first, in BattleEvent happened, Vector2 place)
        {
            foreach (Element element in RecipeRules.ElementsOf(happened.Spell))
            {
                stage.Play(first + (int)element, place, ShareOf(happened.Slot));
            }
        }

        private void PlayForMage(SoundKind sound, int slot) => stage.Play(sound, battle.Mages[slot].Position, ShareOf(slot));

        private float ShareOf(int slot) => slot == ownSlot ? 1f : config.FriendsVolume;

        private void ListenToOwnMage()
        {
            Mage own = battle.Mages[ownSlot];
            if (own.RuneCount > typed)
            {
                stage.Play(SoundKind.RuneFire + (int)own.RuneAt(own.RuneCount - 1), own.Position);
            }
            typed = own.RuneCount;
            if (own.IsDodging && !wasDodging)
            {
                stage.Play(SoundKind.Dodge, own.Position);
            }
            wasDodging = own.IsDodging;
        }

        /// <summary>A bomb that burns and a hammer that goes up can be heard before they land.</summary>
        private void ListenToThreats()
        {
            for (int i = 0; i < threatShares.Length; i++)
            {
                ref readonly Threat threat = ref battle.Threats[i];
                float share = threat.IsActive ? threat.Share : 1f;
                bool hasBegun = threat.IsActive && !threat.IsHarmless && share < threatShares[i];
                threatShares[i] = share;
                if (hasBegun && threat.Kind == EnemyKind.Bomber)
                {
                    stage.Play(SoundKind.Fuse, threat.Place);
                }
                else if (hasBegun && threat.Kind == EnemyKind.Boss)
                {
                    stage.Play(SoundKind.BossWindup, threat.Place);
                }
            }
        }

        private void ListenToBoss()
        {
            int boss = battle.Crowd.FindBoss();
            bool isCalling = boss >= 0 && battle.Crowd.Enemies[boss].WarningSeconds > 0f && battle.Crowd.Enemies[boss].Act == EnemyAct.Call;
            if (isCalling && !wasCalling)
            {
                stage.Play(SoundKind.BossCall, battle.Crowd.Enemies[boss].Position);
            }
            wasCalling = isCalling;
        }
    }
}
