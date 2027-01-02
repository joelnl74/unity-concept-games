using System.Collections.Generic;
using UnityEngine;

namespace ConceptGames.FourMages
{
    /// <summary>The picture of one room with everything that stands, burns and moves in it.</summary>
    public sealed class RoomView : MonoBehaviour
    {
        [SerializeField, Tooltip("One per door, in the order of the doors in SwarmConfig.")]
        private GateLight[] gates;
        [SerializeField, Tooltip("In the order of the exits in SwarmConfig.")]
        private ExitView[] exits;
        [SerializeField, Tooltip("Everything a mage can stand behind.")]
        private SeeThrough[] things;
        [SerializeField, Tooltip("Everything that burns.")]
        private FlameView[] flames;
        [SerializeField, Tooltip("Dust, mist and drops.")]
        private DriftSpot[] drifts;
        [SerializeField, Tooltip("Only on a dungeon floor that has one.")]
        private WeightView weight;
        [SerializeField, Tooltip("Only on a dungeon floor that has one.")]
        private ChestView chest;

        public IReadOnlyList<GateLight> Gates => gates;
        public IReadOnlyList<FlameView> Flames => flames;
        public IReadOnlyList<DriftSpot> Drifts => drifts;

        public void Show(bool canLeave, Mage[] mages, float deltaSeconds)
        {
            foreach (SeeThrough thing in things)
            {
                thing.Show(mages, deltaSeconds);
            }
            foreach (ExitView exit in exits)
            {
                exit.Show(canLeave);
            }
        }

        public void ShowFloor(FloorRun floor, HangingWeight hanging, float deltaSeconds)
        {
            if (chest != null)
            {
                chest.Show(floor.IsChestOpen);
            }
            if (weight != null)
            {
                weight.Show(hanging, deltaSeconds);
            }
        }
    }
}
