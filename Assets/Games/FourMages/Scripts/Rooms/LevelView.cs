using UnityEngine;

namespace ConceptGames.FourMages
{
    /// <summary>Shows the room the fight is in. The other ones are off.</summary>
    public sealed class LevelView : MonoBehaviour
    {
        [SerializeField, Tooltip("In the order of the rooms in SwarmConfig.")]
        private RoomView[] rooms;
        [SerializeField] private CameraFollow follow;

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
                follow.Enter(battle.ArenaHalfSize, battle.Room.entrance);
            }
            Current.Show(battle.Phase == BattlePhase.Leaving || battle.Phase == BattlePhase.Travelling, battle.Mages, deltaSeconds);
        }
    }
}
