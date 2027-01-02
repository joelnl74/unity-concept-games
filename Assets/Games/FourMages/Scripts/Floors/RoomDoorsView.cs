using UnityEngine;

namespace ConceptGames.FourMages
{
    /// <summary>The gates of a floor. They follow the doors of the fight.</summary>
    public sealed class RoomDoorsView : MonoBehaviour
    {
        [SerializeField, Tooltip("All of them shut and open together.")]
        private GateView[] gates;

        public void Show(RoomDoors doors, float deltaSeconds)
        {
            foreach (GateView gate in gates)
            {
                gate.Show(doors.AreShut, deltaSeconds);
            }
        }
    }
}
