using UnityEngine;

namespace ConceptGames.FourMages
{
    /// <summary>The four weapons of the warrior, the shield, and what the spells of friends add to them.</summary>
    [CreateAssetMenu(menuName = "Concept Games/Four Mages/Warrior", fileName = "WarriorConfig")]
    public sealed class WarriorConfig : ScriptableObject
    {
        [SerializeField, Tooltip("Sword, shield, hammer, chain.")]
        private WeaponMoveSettings[] forward =
        {
            new WeaponMoveSettings { shape = WeaponShape.Arc, damage = 24f, reach = 2.6f, width = 120f, seconds = 0.45f, strikeSeconds = 0.08f, push = 2f },
            new WeaponMoveSettings { seconds = 0.3f },
            new WeaponMoveSettings { shape = WeaponShape.Circle, damage = 28f, reach = 1.9f, ahead = 1.6f, seconds = 0.8f, strikeSeconds = 0.28f, push = 8f },
            new WeaponMoveSettings { shape = WeaponShape.Line, damage = 10f, reach = 6f, width = 0.4f, seconds = 0.5f, strikeSeconds = 0.12f, pullTo = 1.2f }
        };
        [SerializeField, Tooltip("Sword, shield, hammer, chain.")]
        private WeaponMoveSettings[] around =
        {
            new WeaponMoveSettings { shape = WeaponShape.Circle, damage = 16f, reach = 2.6f, seconds = 0.45f, strikeSeconds = 0.08f, push = 2f },
            new WeaponMoveSettings { shape = WeaponShape.Circle, damage = 6f, reach = 1.8f, seconds = 0.3f, push = 5f },
            new WeaponMoveSettings { shape = WeaponShape.Circle, damage = 20f, reach = 2.8f, seconds = 0.8f, strikeSeconds = 0.28f, push = 8f },
            new WeaponMoveSettings { shape = WeaponShape.Circle, damage = 6f, reach = 4f, seconds = 0.5f, strikeSeconds = 0.12f, pullTo = 1.5f }
        };
        [SerializeField]
        private GuardSettings guard = new GuardSettings
        {
            angle = 150f, seconds = 1.2f, heavySeconds = 2f, aroundSeconds = 0.6f, damageShare = 0.2f, speedShare = 0.6f,
            tauntReach = 5f, attackers = 6, arrowDamage = 30f, spellPower = 1.5f, stormParts = 5, stormAngle = 20f, stormPower = 0.5f
        };
        [SerializeField]
        private ChargeSettings charge = new ChargeSettings
        {
            reach = 0.6f, hits = 2, seconds = 8f, power = 1.5f, fireRadius = 1.3f, fireSeconds = 2f, fireDamagePerSecond = 10f,
            waterPush = 5f, stormJumps = 2, stormRange = 4f, stormShare = 0.5f, earthPush = 6f, earthSeconds = 2f, earthDamageShare = 0.7f
        };
        [SerializeField]
        private MixSettings mix = new MixSettings
        {
            heavyPower = 1.5f, heavySize = 1.2f, heavySeconds = 0.25f, heavyHammerPush = 14f, swordWidth = 1.25f, hammerPush = 6f,
            chainReach = 3.5f, chainPullTo = 1.5f, chainSeconds = 0.2f
        };

        /// <summary>A plain copy for the rules, so that a fight never touches the asset.</summary>
        public WarriorSettings ToSettings()
        {
            return new WarriorSettings
            {
                Forward = (WeaponMoveSettings[])forward.Clone(),
                Around = (WeaponMoveSettings[])around.Clone(),
                Guard = guard,
                Charge = charge,
                Mix = mix
            };
        }
    }
}
