using UnityEngine;

namespace ConceptGames.FourMages
{
    /// <summary>
    /// Shows your own mage what a cast would do now: how large the hit is where you aim, and which friend's mark it
    /// would finish.
    /// </summary>
    public sealed class AimView : MonoBehaviour
    {
        private const float BlinksPerSecond = 2.5f;
        private const float ForeseenRadius = 0.75f;

        [SerializeField] private CircleLine area;
        [SerializeField, Tooltip("Around the enemy whose mark you are about to finish.")]
        private CircleLine foreseen;
        [SerializeField, Range(0f, 1f)] private float areaStrength = 0.75f;

        private Battle battle;
        private LookConfig look;
        private Mage own;

        public void Init(Battle shownBattle, LookConfig lookConfig, int slot)
        {
            battle = shownBattle;
            look = lookConfig;
            own = battle.Mages[slot];
        }

        /// <summary>The enemy whose mark is about to be finished, or -1.</summary>
        public int Show()
        {
            bool hasSpell = own.TryGetSpell(out SpellRecipe recipe) && !own.IsDown;
            area.gameObject.SetActive(hasSpell);
            int enemyIndex = -1;
            bool isForeseen = hasSpell && battle.TryForesee(own, out enemyIndex, out _);
            foreseen.gameObject.SetActive(isForeseen);
            if (!hasSpell)
            {
                return -1;
            }
            // Your own colour: an element such as fire comes too close to the red of a warning
            Color tint = look.OfPlayer(own.Slot);
            tint.a = areaStrength;
            area.Show(battle.FindLanding(own, recipe), battle.RadiusOf(recipe), tint);
            if (!isForeseen)
            {
                return -1;
            }
            ref readonly Enemy enemy = ref battle.Crowd.Enemies[enemyIndex];
            float beat = 0.5f + 0.5f * Mathf.Sin(Time.time * BlinksPerSecond * Mathf.PI * 2f);
            Color owner = look.OfPlayer(enemy.Mark.OwnerSlot);
            foreseen.Show(enemy.Position, enemy.Radius + ForeseenRadius * (0.5f + 0.5f * beat), owner);
            return enemyIndex;
        }
    }
}
