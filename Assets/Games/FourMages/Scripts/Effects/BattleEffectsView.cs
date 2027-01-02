using System.Collections.Generic;
using UnityEngine;

namespace ConceptGames.FourMages
{
    /// <summary>
    /// Everything that flies, glows and shakes around the fight. It only adds atmosphere: what a player has to know
    /// is in the pictures of SpellEffectsView and the marks.
    /// </summary>
    public sealed class BattleEffectsView : MonoBehaviour
    {
        private const float FeetHeight = -0.35f;
        private const float LargestCountSize = 3f;
        /// <summary>A shot shakes the camera like a burst of this size.</summary>
        private const float ShotShakeMetres = 3f;
        private const float BlinkRadius = 0.4f;
        private const float BlinkHeight = 0.6f;

        [SerializeField] private EffectsConfig effects;
        [SerializeField] private ParticleStage particles;
        [SerializeField] private CameraFollow follow;
        [SerializeField, Tooltip("The oldest flash stops when a new one needs its light.")]
        private FlashView[] flashes;

        private Battle battle;
        private LookConfig look;
        private int ownSlot;
        private int nextFlash;
        private readonly bool[] wasBlinking = new bool[Battle.PartySize];

        public IReadOnlyList<FlashView> Flashes => flashes;

        public void Init(Battle shownBattle, LookConfig lookConfig, int slot)
        {
            battle = shownBattle;
            look = lookConfig;
            ownSlot = slot;
        }

        /// <summary>Called after every step of the fight.</summary>
        public void Play(IReadOnlyList<BattleEvent> events)
        {
            for (int i = 0; i < events.Count; i++)
            {
                Play(events[i]);
            }
        }

        public void Show(float deltaSeconds)
        {
            foreach (FlashView flash in flashes)
            {
                flash.Tick(deltaSeconds);
            }
            ShowTrails(deltaSeconds);
            ShowZones(deltaSeconds);
            ShowSteps(deltaSeconds);
        }

        private void Play(in BattleEvent happened)
        {
            switch (happened.Kind)
            {
                case BattleEventKind.Cast:
                    PlayCast(happened);
                    break;
                case BattleEventKind.Burst:
                    PlayBurst(happened);
                    break;
                case BattleEventKind.WeaponLanded when happened.Charge.HasValue || happened.Weapon == WeaponKind.Hammer:
                    PlayWeapon(happened);
                    break;
                case BattleEventKind.WeaponCharged:
                    particles.Emit(effects.Of(happened.Charge ?? Element.Fire).Casting, happened.From + Vector2.up * 0.5f, 0.5f, 1f);
                    break;
                case BattleEventKind.Blocked:
                case BattleEventKind.SpellRedirected:
                    particles.Emit(effects.Of(Element.Storm).Casting, happened.From + battle.Mages[happened.Slot].Facing * 0.7f, 0.3f, ShareOf(happened.Slot));
                    break;
                case BattleEventKind.ThreatLanded:
                    PlayThreat(happened);
                    break;
                case BattleEventKind.ChainJump:
                    particles.Emit(effects.Of(Element.Storm).Casting, happened.To, 0.3f, ShareOf(happened.Slot));
                    break;
                case BattleEventKind.Combo when happened.IsPartyCombo:
                    PlayPartyCombo(happened);
                    break;
                case BattleEventKind.Reaction:
                    Flash(effects.ComboFlash, happened.To, happened.Radius, BossShareOf(happened));
                    follow.Shake(happened.Slot == ownSlot ? happened.Radius * effects.ShakePerMetre : 0f);
                    break;
                case BattleEventKind.LineShot:
                    PlayShot(happened);
                    break;
                case BattleEventKind.DoorsShut:
                    follow.Shake(effects.GateShake);
                    break;
                case BattleEventKind.TeamUpCast:
                    particles.Emit(effects.ComboBurst, happened.To, happened.Radius * 0.6f, look.OfPlayer(happened.Slot), 2f);
                    Flash(effects.ComboFlash, happened.To, happened.Radius, BossShareOf(happened));
                    follow.Shake(happened.Radius * effects.ShakePerMetre);
                    break;
                case BattleEventKind.EnemyDied:
                    foreach (ParticlePuff puff in effects.Death)
                    {
                        particles.Emit(puff, happened.To, 0.3f);
                    }
                    break;
                case BattleEventKind.MageHurt:
                    PlayHurt(happened.Slot, effects.Hurt);
                    break;
                case BattleEventKind.MageFell:
                    PlayHurt(happened.Slot, effects.Fallen);
                    break;
                case BattleEventKind.MageRevived:
                    Vector2 standing = battle.Mages[happened.Slot].Position;
                    particles.Emit(effects.Revived, standing, 0.6f, effects.Gold);
                    Flash(effects.RevivedFlash, standing, 1f, 1f);
                    break;
                case BattleEventKind.Won:
                    foreach (Mage mage in battle.Mages)
                    {
                        particles.Emit(effects.Won, mage.Position, 1.5f, effects.Gold);
                        Flash(effects.RevivedFlash, mage.Position, 1f, 1f);
                    }
                    break;
            }
        }

        private void PlayCast(in BattleEvent cast)
        {
            Mage mage = battle.Mages[cast.Slot];
            Vector2 tip = WandTip.CastingTipOf(mage);
            foreach (Element element in RecipeRules.ElementsOf(cast.Spell))
            {
                particles.Emit(effects.Of(element).Casting, tip, 0.15f, ShareOf(cast.Slot));
            }
        }

        private void PlayBurst(in BattleEvent burst)
        {
            foreach (Element element in RecipeRules.ElementsOf(burst.Spell))
            {
                PlayLanding(effects.Of(element), burst);
            }
            if (burst.Slot == ownSlot)
            {
                follow.Shake(burst.Radius * effects.ShakePerMetre);
            }
        }

        private void PlayShot(in BattleEvent shot)
        {
            ElementEffects storm = effects.Of(Element.Storm);
            SprinkleLine(shot.From, shot.To, Color.white, storm.Casting);
            Flash(storm.Flash, shot.To, 1f, ShareOf(shot.Slot));
            if (shot.Slot == ownSlot)
            {
                follow.Shake(ShotShakeMetres * effects.ShakePerMetre);
            }
        }

        private void PlayWeapon(in BattleEvent landed)
        {
            PlayLanding(effects.Of(landed.Charge ?? Element.Earth), landed);
            if (landed.Slot == ownSlot)
            {
                follow.Shake(landed.Radius * effects.ShakePerMetre);
            }
        }

        private void PlayThreat(in BattleEvent landed)
        {
            ElementEffects element = effects.Of(SpellEffectsView.ElementLike(landed.Enemy));
            foreach (ParticlePuff puff in element.Landing)
            {
                particles.Emit(puff, landed.To, landed.Radius * 0.5f, Mathf.Clamp(landed.Radius, 1f, LargestCountSize));
            }
            Flash(element.Flash, landed.To, landed.Radius, 1f);
            follow.Shake(landed.Radius * effects.ShakePerMetre);
        }

        private void PlayLanding(ElementEffects element, in BattleEvent burst)
        {
            float share = ShareOf(burst.Slot);
            float bossShare = BossShareOf(burst);
            float countShare = share * effects.LandingShare * Mathf.Clamp(burst.Radius, 1f, LargestCountSize) * bossShare;
            foreach (ParticlePuff puff in element.Landing)
            {
                particles.Emit(puff, burst.To, burst.Radius * 0.35f, countShare);
            }
            Flash(element.Flash, burst.To, burst.Radius, share * bossShare);
        }

        /// <summary>Light and dust stay weaker over the boss, or his armour burns out to white.</summary>
        private float BossShareOf(in BattleEvent landed) => SpellEffectsView.CoversBoss(battle, landed) ? effects.OverBossShare : 1f;

        private void PlayPartyCombo(in BattleEvent combo)
        {
            Color setter = look.OfPlayer(combo.SetterSlot);
            Color finisher = look.OfPlayer(combo.Slot);
            particles.Emit(effects.ComboBurst, combo.To, combo.Radius * 0.6f, setter);
            particles.Emit(effects.ComboBurst, combo.To, combo.Radius * 0.6f, finisher);
            SprinkleLine(battle.Mages[combo.SetterSlot].Position, combo.To, setter, effects.ComboBurst);
            SprinkleLine(combo.From, combo.To, finisher, effects.ComboBurst);
            Flash(effects.ComboFlash, combo.To, combo.Radius, BossShareOf(combo));
        }

        private void SprinkleLine(Vector2 from, Vector2 to, Color tint, in ParticlePuff puff)
        {
            int count = Mathf.CeilToInt(Vector2.Distance(from, to) * effects.ComboSparklesPerMetre);
            float share = 1f / Mathf.Max(1, puff.Count);
            for (int i = 0; i < count; i++)
            {
                particles.Emit(puff, Vector2.Lerp(from, to, (i + 0.5f) / count), 0.05f, tint, share);
            }
        }

        private void PlayHurt(int slot, in ParticlePuff puff)
        {
            particles.Emit(puff, battle.Mages[slot].Position, 0.3f, look.OfPlayer(slot));
            if (slot == ownSlot)
            {
                follow.Shake(effects.HurtShake);
            }
        }

        private void ShowTrails(float deltaSeconds)
        {
            foreach (SpellFlight flight in battle.Flights)
            {
                if (!flight.IsActive || flight.IsFalling || flight.DelaySeconds > 0f)
                {
                    continue;
                }
                foreach (Element element in RecipeRules.ElementsOf(flight.Spell))
                {
                    DropTrail(effects.Of(element), flight, deltaSeconds);
                }
            }
        }

        private void DropTrail(ElementEffects element, in SpellFlight flight, float deltaSeconds)
        {
            float count = element.TrailsPerSecond * deltaSeconds * ShareOf(flight.OwnerSlot);
            particles.Emit(element.Trail, flight.Position, 0.15f, count);
        }

        private void ShowZones(float deltaSeconds)
        {
            foreach (SpellZone zone in battle.Zones)
            {
                if (zone.IsActive && !zone.IsCircle)
                {
                    ZoneEffects rising = effects.Of(zone.Kind);
                    float squareMetres = Mathf.PI * zone.Radius * zone.Radius;
                    particles.Emit(
                        rising.Rising, zone.Position, zone.Radius * 0.9f, rising.PerSecond * squareMetres * deltaSeconds);
                }
            }
        }

        private void ShowSteps(float deltaSeconds)
        {
            foreach (Mage mage in battle.Mages)
            {
                ShowBlink(mage, deltaSeconds);
                if (mage.IsDown || IsBlinking(mage) || mage.Position == mage.PreviousPosition)
                {
                    continue;
                }
                float perSecond = mage.IsDodging ? effects.DodgePuffsPerSecond : effects.StepsPerSecond;
                particles.Emit(effects.Step, mage.Position + Vector2.up * FeetHeight, 0.15f, perSecond * deltaSeconds);
            }
        }

        private static bool IsBlinking(Mage mage) => mage.IsDodging && mage.Warrior == null;

        private void ShowBlink(Mage mage, float deltaSeconds)
        {
            bool isBlinking = IsBlinking(mage);
            Vector2 chest = mage.Position + Vector2.up * BlinkHeight;
            Color colour = look.OfPlayer(mage.Slot);
            if (isBlinking != wasBlinking[mage.Slot])
            {
                wasBlinking[mage.Slot] = isBlinking;
                particles.Emit(effects.Blink, chest, BlinkRadius, colour, ShareOf(mage.Slot));
                Flash(effects.BlinkFlash, colour, chest, 1f, ShareOf(mage.Slot));
            }
            if (isBlinking)
            {
                particles.Emit(effects.BlinkTrail, chest, BlinkRadius, colour, effects.BlinkTrailsPerSecond * deltaSeconds * ShareOf(mage.Slot));
            }
        }

        private void Flash(in LightFlash flash, Color colour, Vector2 place, float size, float share)
        {
            flashes[nextFlash].Play(flash, colour, place, size, share);
            nextFlash = (nextFlash + 1) % flashes.Length;
        }

        private void Flash(in LightFlash flash, Vector2 place, float size, float share)
        {
            flashes[nextFlash].Play(flash, place, size, share);
            nextFlash = (nextFlash + 1) % flashes.Length;
        }

        private float ShareOf(int slot) => slot == ownSlot ? 1f : effects.FriendsShare;
    }
}
