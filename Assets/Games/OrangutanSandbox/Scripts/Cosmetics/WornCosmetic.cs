using System.Collections.Generic;
using UnityEngine;

namespace OrangutanSandbox
{
    /// <summary>What an orangutan has on in one place.</summary>
    public sealed class WornCosmetic
    {
        private readonly List<GameObject> pieces = new List<GameObject>();
        private readonly List<Renderer> looks = new List<Renderer>();

        public WornCosmetic(CosmeticDefinition item) => Item = item;

        public CosmeticDefinition Item { get; }
        /// <summary>The main piece. Null for an item that is a part of the body's own model.</summary>
        public Transform Visual => pieces.Count > 0 ? pieces[0].transform : null;
        public IReadOnlyList<GameObject> Pieces => pieces;
        /// <summary>Everything of it that is drawn, without parts of the body's own model.</summary>
        public IReadOnlyList<Renderer> Looks => looks;

        public void SetShown(bool isShown)
        {
            foreach (GameObject piece in pieces)
            {
                piece.SetActive(isShown);
            }
        }

        public void Add(GameObject piece)
        {
            pieces.Add(piece);
            looks.AddRange(piece.GetComponentsInChildren<Renderer>(true));
        }
    }
}
