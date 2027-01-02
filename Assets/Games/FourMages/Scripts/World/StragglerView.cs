using UnityEngine;

namespace ConceptGames.FourMages
{
    /// <summary>
    /// An arrow beside your own hero. It points to the nearest skeleton when only a few are left and none is on screen,
    /// to the stairs when a friend waits there, and to the door that is about to shut.
    /// </summary>
    public sealed class StragglerView : MonoBehaviour
    {
        [SerializeField, Tooltip("A picture that points down.")]
        private SpriteRenderer arrow;
        [SerializeField, Min(1), Tooltip("It only helps with this many skeletons or fewer.")]
        private int fewEnemies = 3;
        [SerializeField, Tooltip("An enemy this close to your hero is on screen: to each side and up or down, metres.")]
        private Vector2 view = new Vector2(17f, 9f);
        [SerializeField, Min(0f), Tooltip("How far from your hero the arrow floats, metres.")]
        private float distance = 2.6f;
        [SerializeField, Min(0f), Tooltip("How far it moves back and forth, metres.")]
        private float swing = 0.25f;
        [SerializeField, Min(0f)] private float swingsPerSecond = 1.2f;

        private Battle battle;
        private Mage own;

        public void Init(Battle shownBattle, int slot)
        {
            battle = shownBattle;
            own = battle.Mages[slot];
        }

        public void Show()
        {
            arrow.enabled = TryFind(out Vector2 away);
            if (!arrow.enabled)
            {
                return;
            }
            float beat = Mathf.Sin(Time.time * swingsPerSecond * Mathf.PI * 2f) * swing;
            Vector2 middle = own.Position + Vector2.up;
            arrow.transform.position = middle + away.normalized * (distance + beat);
            arrow.transform.rotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(away.y, away.x) * Mathf.Rad2Deg + 90f);
        }

        private bool TryFind(out Vector2 away)
        {
            if (battle.IsAwaitedAtStair(own, out Vector2 stair))
            {
                away = stair - own.Position;
                return true;
            }
            if (battle.IsAwaitedInside(own, out Vector2 entrance))
            {
                away = entrance - own.Position;
                return true;
            }
            away = Vector2.zero;
            if (battle.EnemiesLeft == 0 || battle.EnemiesLeft > fewEnemies)
            {
                return false;
            }
            bool isFound = false;
            foreach (Enemy enemy in battle.Crowd.Enemies)
            {
                if (!enemy.IsAlive || enemy.IsDummy)
                {
                    continue;
                }
                Vector2 toEnemy = enemy.Position - own.Position;
                if (Mathf.Abs(toEnemy.x) < view.x && Mathf.Abs(toEnemy.y) < view.y)
                {
                    return false;
                }
                if (!isFound || toEnemy.sqrMagnitude < away.sqrMagnitude)
                {
                    away = toEnemy;
                    isFound = true;
                }
            }
            return isFound;
        }
    }
}
