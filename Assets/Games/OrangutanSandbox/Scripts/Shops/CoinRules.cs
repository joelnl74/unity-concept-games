using UnityEngine;

namespace OrangutanSandbox
{
    /// <summary>How the orangutan comes by coins, besides selling things.</summary>
    [CreateAssetMenu(menuName = "Orangutan Sandbox/Coin Rules", fileName = "CoinRules")]
    public sealed class CoinRules : ScriptableObject
    {
        [SerializeField, Min(0), Tooltip("For landing the cart stunt.")]
        private int stunt = 30;
        [SerializeField, Min(0), Tooltip("For finishing the job.")]
        private int job = 40;
        [SerializeField, Min(0), Tooltip("For giving somebody their belonging back.")]
        private int givingBack = 4;
        [SerializeField, Min(0f), Tooltip("The same person thanks with coins only once in this time, seconds. Otherwise taking and giving back would be a mint.")]
        private float givingBackPause = 120f;
        [SerializeField, Tooltip("{0} is the number of coins.")]
        private string stuntText = "+{0} coins for the stunt";
        [SerializeField, Tooltip("{0} is the number of coins.")]
        private string jobText = "+{0} coins for the job";
        [SerializeField, Tooltip("{0} is the number of coins.")]
        private string givingBackText = "+{0} coins as a thank you";

        public int Stunt => stunt;
        public int Job => job;
        public int GivingBack => givingBack;
        public float GivingBackPause => givingBackPause;
        public string StuntText => stuntText;
        public string JobText => jobText;
        public string GivingBackText => givingBackText;
    }
}
