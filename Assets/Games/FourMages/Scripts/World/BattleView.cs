using UnityEngine;

namespace ConceptGames.FourMages
{
    /// <summary>Shows a fight and decides nothing in it. A finished art style can take its place without touching a rule.</summary>
    public sealed class BattleView : MonoBehaviour
    {
        [SerializeField] private LookConfig look;
        [SerializeField, Tooltip("One per slot.")]
        private MageView[] mages;
        [SerializeField] private EnemyView enemyPrefab;
        [SerializeField] private Transform enemyParent;
        [SerializeField] private SpellEffectsView effects;

        private Battle battle;
        private float markSeconds;
        private EnemyView[] enemies;

        public LookConfig Look => look;

        public void Init(Battle shownBattle, int ownSlot, float markLifeSeconds)
        {
            battle = shownBattle;
            markSeconds = markLifeSeconds;
            for (int i = 0; i < mages.Length; i++)
            {
                mages[i].Init(look, i, i == ownSlot);
            }
            enemies = new EnemyView[EnemyCrowd.Capacity];
            for (int i = 0; i < enemies.Length; i++)
            {
                enemies[i] = Instantiate(enemyPrefab, enemyParent);
                enemies[i].Init(look);
                enemies[i].gameObject.SetActive(false);
            }
            effects.Init(battle, look, ownSlot);
        }

        public void PlayEvents() => effects.Play(battle.Events);

        /// <param name="blend">How far between the last two steps of the fight, 0 to 1.</param>
        public void Show(float blend, float deltaSeconds)
        {
            for (int i = 0; i < mages.Length; i++)
            {
                mages[i].Show(battle.Mages[i], blend);
            }
            for (int i = 0; i < enemies.Length; i++)
            {
                ref readonly Enemy enemy = ref battle.Crowd.Enemies[i];
                if (enemies[i].gameObject.activeSelf != enemy.IsAlive)
                {
                    enemies[i].gameObject.SetActive(enemy.IsAlive);
                }
                if (enemy.IsAlive)
                {
                    enemies[i].Show(enemy, blend, enemy.Mark.RemainingSeconds / markSeconds);
                }
            }
            effects.Show(blend, deltaSeconds);
        }
    }
}
