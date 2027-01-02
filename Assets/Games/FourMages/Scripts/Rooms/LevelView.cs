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
        private ThreatsView threats;
        private int ownSlot;
        private int shownRoom = -1;
        private float belowFloor;

        public RoomView Current => rooms[shownRoom];

        /// <param name="redAreas">Things in front of one of these turn faint.</param>
        /// <param name="darknessBelow">How much the picture shows below the lowest floor, metres.</param>
        public void Init(Battle shownBattle, ThreatsView redAreas, int slot, Transform ownHero, float darknessBelow)
        {
            belowFloor = darknessBelow;
            battle = shownBattle;
            threats = redAreas;
            ownSlot = slot;
            follow.Follow(ownHero);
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
                follow.Enter(battle.ArenaHalfSize, battle.Floor == null ? battle.Room.entrance : battle.Mages[ownSlot].Position,
                    battle.Arena.Grid, belowFloor);
            }
            follow.ShowUpTo(Current.TopSeenFrom(battle.Mages[ownSlot].Position));
            bool canLeave = battle.Phase == BattlePhase.Leaving || battle.Phase == BattlePhase.Travelling ||
                (battle.Floor != null && battle.Floor.IsStairOpen);
            Current.Show(canLeave, battle, threats, deltaSeconds);
            if (battle.Floor != null)
            {
                Current.ShowFloor(battle.Floor, battle.Weight, deltaSeconds);
            }
        }
    }
}
