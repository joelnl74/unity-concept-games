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

        public IReadOnlyList<GateLight> Gates => gates;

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
    }
}
