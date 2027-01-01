using UnityEngine;

namespace ConceptGames.FourMages
{
    /// <summary>A chest that glows until the party has opened it.</summary>
    public sealed class ChestView : MonoBehaviour
    {
        [SerializeField] private GameObject closed;
        [SerializeField] private GameObject open;

        public void Show(bool isOpen)
        {
            closed.SetActive(!isOpen);
            open.SetActive(isOpen);
        }
    }
}
