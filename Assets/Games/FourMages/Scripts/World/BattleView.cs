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
        [SerializeField] private StragglerView stragglers;

        private const int SmallestCrowd = 1;
        private static readonly Vector2 CrowdReach = new Vector2(0.9f, 1.3f);
        private static readonly Vector2 RearReach = new Vector2(0.9f, 1.3f);
        private static readonly Vector2 SignReach = new Vector2(1.1f, 2f);
        private const float BoxHeight = 2.3f;
        private const float BossFeetReach = 1.2f;
        private static readonly Vector2 OwnBoxReach = new Vector2(1.6f, 0.9f);
        private static readonly Vector2 BoxReach = new Vector2(1.1f, 1.7f);

        private Battle battle;
        private int ownSlot;
        private float markSeconds;
        private EnemyView[] enemies;
        private readonly int[] generations = new int[EnemyCrowd.Capacity];
        private readonly bool[] showsMark = new bool[EnemyCrowd.Capacity];
        private readonly bool[] showsSign = new bool[EnemyCrowd.Capacity];

        public LookConfig Look => look;

        /// <param name="doorPrefabs">The gates of each floor.</param>
        public void Init(Battle shownBattle, int slot, float markLifeSeconds, RoomDoorsView[] doorPrefabs)
        {
            ownSlot = slot;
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
            threats.Init(battle);
            level.Init(battle, threats, ownSlot, mages[ownSlot].transform, look.BelowFloor, doorPrefabs);
            spells.Init(battle, look, ownSlot);
            effects.Init(battle, look, ownSlot);
            lighting.Init(battle, look, ownSlot, effects.Flashes, level);
            roomLife.Init(level);
            aim.Init(battle, look, ownSlot);
            teamUp.Init(battle, look);
            stragglers.Init(battle, ownSlot);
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
            stragglers.Show();
            roomLife.Show(deltaSeconds);
            lighting.Show(deltaSeconds);
            for (int i = 0; i < mages.Length; i++)
            {
                bool isOwn = i == ownSlot;
                Vector2 place = battle.Mages[i].Position;
                // Every hero stands in front of a warning. Beside the boss only your own comes to the front
                bool isCovered = spells.Covers(place) || threats.Touches(place) || (isOwn && IsBehindBoss(place, 0f));
                mages[i].Show(battle.Mages[i], blend, IsBehindBoss(place, isOwn ? look.BesideBoss : 0f), isCovered, isOwn || !IsBoxOverSomebody(i),
                    isOwn ? OwnBoxAside() : 0f,
                    isOwn && IsInCrowd(place));
                lighting.AddFigure(mages[i].Body);
            }
            PickMarks(aim.Show());
            PickSigns();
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
                    enemies[i].Show(enemy, blend, enemy.Mark.RemainingSeconds / markSeconds, showsMark[i], showsSign[i],
                        IsSomebodyInFront(i), SignAsideOf(enemy));
                    lighting.AddFigure(enemies[i].Body);
                }
            }
            lighting.EndFigures();
            spells.Show(blend, deltaSeconds);
            effects.Show(deltaSeconds);
        }

        /// <summary>A sign that would lie over your own hero moves to the side, metres.</summary>
        private float SignAsideOf(in Enemy enemy)
        {
            if (enemy.IsDummy || enemy.Kind == EnemyKind.Boss)
            {
                return 0f;
            }
            Vector2 away = enemy.Position + Vector2.up * look.OfEnemy(enemy.Kind).MarkHeight - battle.Mages[ownSlot].Position;
            bool isOver = Mathf.Abs(away.x) < SignReach.x && away.y > 0f && away.y < SignReach.y;
            return !isOver ? 0f : (away.x < 0f ? -SignReach.x : SignReach.x) - away.x;
        }

        /// <summary>A warning, an enemy or a hero is there.</summary>
        /// <param name="part">A part of the world.</param>
        public bool IsNeeded(in Rect part) => Coverage.HidesSomebody(battle, part) || threats.LiesUnder(part);

        private bool IsSomebodyInFront(int index)
        {
            Enemy[] crowd = battle.Crowd.Enemies;
            if (crowd[index].Kind == EnemyKind.Boss)
            {
                return IsBehindBoss(battle.Mages[ownSlot].Position, -BossFeetReach);
            }
            for (int i = 0; i < crowd.Length; i++)
            {
                Vector2 away = crowd[i].Position - crowd[index].Position;
                if (i != index && crowd[i].IsAlive && away.y < 0f && away.y > -RearReach.y && Mathf.Abs(away.x) < RearReach.x)
                {
                    return true;
                }
            }
            return false;
        }

        /// <summary>Skeletons stand in front of this place.</summary>
        private bool IsInCrowd(Vector2 place)
        {
            int count = 0;
            foreach (Enemy enemy in battle.Crowd.Enemies)
            {
                Vector2 away = enemy.Position - place;
                count += enemy.IsAlive && away.y < 0f && away.y > -CrowdReach.y && Mathf.Abs(away.x) < CrowdReach.x ? 1 : 0;
            }
            return count >= SmallestCrowd;
        }

        /// <summary>The typed elements of this friend would hide another one who stands behind.</summary>
        private bool IsBoxOverSomebody(int slot)
        {
            Vector2 box = battle.Mages[slot].Position + Vector2.up * BoxHeight;
            foreach (Mage other in battle.Mages)
            {
                Vector2 away = other.Position + Vector2.up - box;
                if (other.Slot != slot && Mathf.Abs(away.x) < BoxReach.x && Mathf.Abs(away.y) < BoxReach.y)
                {
                    return true;
                }
            }
            return false;
        }

        /// <summary>A group of small skeletons that is about to hit shows one red sign. Each keeps its red ring on the floor.</summary>
        private void PickSigns()
        {
            Enemy[] crowd = battle.Crowd.Enemies;
            float spacing = look.MarkSpacing * look.MarkSpacing;
            for (int i = 0; i < crowd.Length; i++)
            {
                showsSign[i] = crowd[i].IsAlive && crowd[i].WarningSeconds > 0f;
                for (int j = 0; j < i && showsSign[i] && crowd[i].IsWalker; j++)
                {
                    bool isSame = showsSign[j] && crowd[j].IsWalker;
                    showsSign[i] = !isSame || (crowd[j].Position - crowd[i].Position).sqrMagnitude > spacing;
                }
            }
        }

        /// <summary>How far the box of your own hero moves, so that it does not lie on a friend, metres.</summary>
        private float OwnBoxAside()
        {
            Mage own = battle.Mages[ownSlot];
            Vector2 box = own.Position + Vector2.up * BoxHeight;
            foreach (Mage other in battle.Mages)
            {
                Vector2 away = other.Position + Vector2.up - box;
                if (own.RuneCount > 0 && other.Slot != ownSlot && Mathf.Abs(away.x) < OwnBoxReach.x && Mathf.Abs(away.y) < OwnBoxReach.y)
                {
                    return away.x + (away.x > 0f ? -OwnBoxReach.x : OwnBoxReach.x);
                }
            }
            return 0f;
        }

        /// <summary>The mark of this enemy would hide what you are typing.</summary>
        private bool IsMarkOverOwnBox(in Enemy enemy)
        {
            Mage own = battle.Mages[ownSlot];
            if (own.RuneCount == 0 || enemy.IsDummy)
            {
                return false;
            }
            Vector2 away = enemy.Position + Vector2.up * look.OfEnemy(enemy.Kind).MarkHeight - own.Position - Vector2.up * BoxHeight;
            return Mathf.Abs(away.x) < OwnBoxReach.x && Mathf.Abs(away.y) < OwnBoxReach.y;
        }

        /// <summary>
        /// A small skeleton shows its mark only when your own hero can do something with it now: it is close, and what
        /// you typed finishes it. Your own marks always show.
        /// </summary>
        private bool IsMarkUseful(in Enemy enemy)
        {
            Mage own = battle.Mages[ownSlot];
            if (!enemy.IsWalker || enemy.Mark.OwnerSlot == ownSlot)
            {
                return true;
            }
            bool isNear = (enemy.Position - own.Position).sqrMagnitude <= look.MarkReach * look.MarkReach;
            return isNear && (!own.TryGetSpell(out SpellRecipe typed) || RecipeRules.TryFinish(typed.Spell, enemy.Mark.Element, out _));
        }

        private bool IsBehindBoss(Vector2 place, float from)
        {
            int boss = battle.Crowd.FindBoss();
            if (boss < 0)
            {
                return false;
            }
            Vector2 away = place - battle.Crowd.Enemies[boss].Position;
            return away.y > from && away.y < look.BossCover.y && Mathf.Abs(away.x) < look.BossCover.x;
        }

        /// <summary>A group with the same mark shows it once, so that the marks do not cover the fight.</summary>
        private void PickMarks(int foreseenIndex)
        {
            Enemy[] crowd = battle.Crowd.Enemies;
            float spacing = look.MarkSpacing * look.MarkSpacing;
            for (int i = 0; i < crowd.Length; i++)
            {
                showsMark[i] = crowd[i].IsAlive && crowd[i].Mark.IsActive && !IsMarkOverOwnBox(crowd[i]) && IsMarkUseful(crowd[i]);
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
