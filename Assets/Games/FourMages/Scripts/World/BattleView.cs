using UnityEngine;

namespace ConceptGames.FourMages
{
    /// <summary>Shows a fight and decides nothing in it.</summary>
    public sealed class BattleView : MonoBehaviour
    {
        [SerializeField] private LookConfig look;
        [SerializeField, Tooltip("One per slot.")]
        private MageView[] mages;
        [SerializeField] private EnemyView enemyPrefab;
        [SerializeField] private Transform enemyParent;
        [SerializeField] private SpellEffectsView spells;
        [SerializeField] private BattleEffectsView effects;
        [SerializeField] private LightingView lighting;
        [SerializeField] private RoomLifeView roomLife;
        [SerializeField] private AimView aim;
        [SerializeField] private ThreatsView threats;
        [SerializeField] private LevelView level;
        [SerializeField] private TeamUpView teamUp;

        private Battle battle;
        private float markSeconds;
        private EnemyView[] enemies;
        private readonly int[] generations = new int[EnemyCrowd.Capacity];
        private readonly bool[] showsMark = new bool[EnemyCrowd.Capacity];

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
                enemies[i].Init(look, i * 0.37f);
                enemies[i].gameObject.SetActive(false);
                generations[i] = -1;
            }
            level.Init(battle);
            threats.Init(battle);
            spells.Init(battle, look, ownSlot);
            effects.Init(battle, look, ownSlot);
            lighting.Init(battle, look, ownSlot, effects.Flashes, level);
            roomLife.Init(level);
            aim.Init(battle, look, ownSlot);
            teamUp.Init(battle, look);
        }

        public void PlayEvents()
        {
            spells.Play(battle.Events);
            effects.Play(battle.Events);
            lighting.Play(battle.Events);
            roomLife.Play(battle.Events);
        }

        /// <param name="blend">How far between the last two steps of the fight, 0 to 1.</param>
        public void Show(float blend, float deltaSeconds)
        {
            level.Show(deltaSeconds);
            threats.Show(blend);
            teamUp.Show();
            roomLife.Show(deltaSeconds);
            lighting.Show(deltaSeconds);
            for (int i = 0; i < mages.Length; i++)
            {
                mages[i].Show(battle.Mages[i], blend, spells.Covers(battle.Mages[i].Position) || IsBehindBoss(battle.Mages[i].Position));
                lighting.AddFigure(mages[i].Body);
            }
            PickMarks(aim.Show());
            for (int i = 0; i < enemies.Length; i++)
            {
                ref readonly Enemy enemy = ref battle.Crowd.Enemies[i];
                if (enemies[i].gameObject.activeSelf != enemy.IsAlive)
                {
                    enemies[i].gameObject.SetActive(enemy.IsAlive);
                }
                if (enemy.IsAlive)
                {
                    if (generations[i] != enemy.Generation)
                    {
                        generations[i] = enemy.Generation;
                        enemies[i].Begin(enemy.Kind);
                        if (!enemy.IsDummy)
                        {
                            lighting.ShowEntrance(enemy.Position);
                        }
                    }
                    enemies[i].Show(enemy, blend, enemy.Mark.RemainingSeconds / markSeconds, showsMark[i]);
                    lighting.AddFigure(enemies[i].Body);
                }
            }
            lighting.EndFigures();
            spells.Show(blend, deltaSeconds);
            effects.Show(deltaSeconds);
        }

        private bool IsBehindBoss(Vector2 place)
        {
            int boss = battle.Crowd.FindBoss();
            if (boss < 0)
            {
                return false;
            }
            Vector2 away = place - battle.Crowd.Enemies[boss].Position;
            return away.y > 0f && away.y < look.BossCover.y && Mathf.Abs(away.x) < look.BossCover.x;
        }

        /// <summary>A group with the same mark shows it once, so that the marks do not cover the fight.</summary>
        private void PickMarks(int foreseenIndex)
        {
            Enemy[] crowd = battle.Crowd.Enemies;
            float spacing = look.MarkSpacing * look.MarkSpacing;
            for (int i = 0; i < crowd.Length; i++)
            {
                showsMark[i] = crowd[i].IsAlive && crowd[i].Mark.IsActive;
                for (int j = 0; j < i && showsMark[i] && i != foreseenIndex; j++)
                {
                    bool isSame = showsMark[j] && crowd[j].Mark.Element == crowd[i].Mark.Element &&
                        crowd[j].Mark.OwnerSlot == crowd[i].Mark.OwnerSlot;
                    showsMark[i] = !isSame || (crowd[j].Position - crowd[i].Position).sqrMagnitude > spacing;
                }
            }
        }
    }
}
