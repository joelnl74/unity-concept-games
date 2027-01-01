using UnityEngine;

namespace ConceptGames.FourMages
{
    /// <summary>Shows the room the fight is in. The other ones are off.</summary>
    public sealed class LevelView : MonoBehaviour
    {
        [SerializeField, Tooltip("In the order of the rooms in SwarmConfig.")]
        private RoomView[] rooms;
        [SerializeField] private CameraFollow follow;
        [SerializeField, Tooltip("Only on a dungeon floor that has one.")]
        private WeightView weight;
        [SerializeField, Tooltip("Only on a dungeon floor that has one.")]
        private ChestView chest;

        private Battle battle;
        private int shownRoom = -1;

        public RoomView Current => rooms[shownRoom];

        public void Init(Battle shownBattle)
        {
            battle = shownBattle;
            Show(0f);
        }

        public void Show(float deltaSeconds)
        {
            if (battle.RoomNumber != shownRoom)
            {
                shownRoom = battle.RoomNumber;
                for (int i = 0; i < rooms.Length; i++)
                {
                    rooms[i].gameObject.SetActive(i == shownRoom);
                }
                follow.Enter(battle.ArenaHalfSize, battle.Floor == null ? battle.Room.entrance : battle.Mages[0].Position);
            }
            bool canLeave = battle.Phase == BattlePhase.Leaving || battle.Phase == BattlePhase.Travelling ||
                (battle.Floor != null && battle.Floor.IsStairOpen);
            Current.Show(canLeave, battle.Mages, deltaSeconds);
            if (chest != null)
            {
                chest.Show(battle.Floor.IsChestOpen);
            }
            if (weight != null)
            {
                weight.Show(battle.Weight, deltaSeconds);
            }
        }
    }
}
