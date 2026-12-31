using System;
using System.Collections.Generic;
using UnityEngine;

namespace OrangutanSandbox
{
    /// <summary>Where a spot is, with every way it can look. All of them are placed in the prefab; one is switched on.</summary>
    [Serializable]
    public sealed class HomeSpotPlace
    {
        [SerializeField] private HomeSpot spot;
        [SerializeField, Tooltip("One for each variant of the spot, in the same order.")]
        private GameObject[] looks = { };
        [SerializeField, Tooltip("The camera of the page stands here and looks along the blue axis while this spot is chosen.")]
        private Transform view;

        public HomeSpot Spot => spot;
        public IReadOnlyList<GameObject> Looks => looks;
        public Transform View => view;

        public void Show(HomeVariant variant)
        {
            int index = spot.IndexOf(variant.Id);
            for (int i = 0; i < looks.Length; i++)
            {
                looks[i].SetActive(i == index);
            }
        }
    }
}
