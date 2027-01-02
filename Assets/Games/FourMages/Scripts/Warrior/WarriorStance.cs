using UnityEngine;

namespace ConceptGames.FourMages
{
    /// <summary>What a warrior is doing: the swing that is about to land, the shield and the magic in the weapon.</summary>
    public sealed class WarriorStance
    {
        private readonly WarriorSettings settings;
        private float guardAngle;
        private float chargeSeconds;
        private float toughSeconds;
        private readonly int lightPerBlock;
        private int moreHits;

        /// <param name="moreHits">Magic stays in the weapon so many hits longer.</param>
        /// <param name="lightPerBlock">A hit on the shield gives light for so many hits.</param>
        public WarriorStance(in WarriorSettings settings, int moreHits = 0, int lightPerBlock = 0)
        {
            this.moreHits = moreHits;
            this.lightPerBlock = lightPerBlock;
            this.settings = settings;
        }

        public bool IsGuarding => GuardSeconds > 0f;
        public float GuardSeconds { get; private set; }
        public bool IsGuardingAround => IsGuarding && guardAngle >= 360f;
        public float GuardAngle => guardAngle;
        public GuardSettings Guard => settings.Guard;

        /// <summary>Above 0 while the weapon of a move is on its way.</summary>
        public float StrikeWaitSeconds { get; private set; }
        public bool IsStriking { get; private set; }

        /// <summary>The move that is under way, or the last one.</summary>
        public WeaponMove Move { get; private set; }

        /// <summary>A friend's magic is in the weapon.</summary>
        public bool IsCharged => HitsLeft > 0;
        public int HitsLeft { get; private set; }

        /// <summary>Not an element: it makes no combos, but it heals a friend through their mark. Magic of a friend goes first.</summary>
        public int LightHitsLeft { get; private set; }
        public bool HasLight => LightHitsLeft > 0 && !IsCharged;

        /// <summary>The spell the magic came from. Means nothing without a charge.</summary>
        public SpellKind ChargeSpell { get; private set; }
        public Element? Charge => IsCharged ? RecipeRules.ElementsOf(ChargeSpell)[0] : (Element?)null;

        public void Begin(in WeaponMove move)
        {
            Move = move;
            IsStriking = move.Settings.damage > 0f;
            StrikeWaitSeconds = move.Settings.strikeSeconds;
        }

        public void RaiseShield(float seconds, float angle)
        {
            GuardSeconds = seconds;
            guardAngle = angle;
        }

        public void LowerShield() => GuardSeconds = 0f;

        /// <param name="tier">How often the element was typed, 1 to 3.</param>
        public void Fill(SpellKind spell, int tier)
        {
            ChargeSpell = spell;
            HitsLeft = settings.Charge.hits * tier + moreHits;
            chargeSeconds = settings.Charge.seconds;
        }

        public void UseHit() => HitsLeft = Mathf.Max(0, HitsLeft - 1);

        public void UseLight() => LightHitsLeft--;

        /// <summary>For the rest of the run.</summary>
        public void AddHits(int more) => moreHits += more;

        /// <summary>Something hit the shield.</summary>
        public void OnBlocked() => LightHitsLeft = Mathf.Max(LightHitsLeft, lightPerBlock);

        public void Toughen() => toughSeconds = settings.Charge.earthSeconds;

        /// <summary>True when the swing lands in this step.</summary>
        public bool Tick(float deltaSeconds)
        {
            GuardSeconds -= deltaSeconds;
            toughSeconds -= deltaSeconds;
            chargeSeconds -= deltaSeconds;
            if (chargeSeconds <= 0f)
            {
                HitsLeft = 0;
            }
            if (!IsStriking)
            {
                return false;
            }
            StrikeWaitSeconds -= deltaSeconds;
            IsStriking = StrikeWaitSeconds > 0f;
            return !IsStriking;
        }

        /// <summary>Whoever falls drops everything.</summary>
        public void Stop()
        {
            GuardSeconds = 0f;
            IsStriking = false;
            HitsLeft = 0;
            LightHitsLeft = 0;
        }

        /// <param name="toSource">From the warrior to where it comes from.</param>
        public bool Covers(Vector2 toSource, Vector2 facing)
        {
            return IsGuarding &&
                (guardAngle >= 360f || (toSource.sqrMagnitude > 0.0001f && Vector2.Angle(toSource, facing) <= guardAngle * 0.5f));
        }

        /// <summary>What is left of a hit when the shield is not in the way.</summary>
        public float ToughShare => toughSeconds > 0f ? settings.Charge.earthDamageShare : 1f;
    }
}
