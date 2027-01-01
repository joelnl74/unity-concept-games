using UnityEngine;

namespace ConceptGames.FourMages
{
    /// <summary>A door to another room: shut during the fight, open with a light and a sign after it.</summary>
    public sealed class ExitView : MonoBehaviour
    {
        [SerializeField, Tooltip("On while the door is shut. Empty for a gate that always stands open.")]
        private GameObject shut;
        [SerializeField, Tooltip("On when you can go through: the open door, its light and its sign.")]
        private GameObject open;

        public void Show(bool isOpen)
        {
            if (open.activeSelf == isOpen)
            {
                return;
            }
            open.SetActive(isOpen);
            if (shut != null)
            {
                shut.SetActive(!isOpen);
            }
        }
    }
}
