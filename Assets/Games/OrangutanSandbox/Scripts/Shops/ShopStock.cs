using UnityEngine;

namespace OrangutanSandbox
{
    /// <summary>
    /// A loose thing in a shop. Until it is paid for it cannot be picked up. After that it is a prop like any other, and once
    /// it was left lying somewhere for a while the shop has a new one.
    /// </summary>
    [RequireComponent(typeof(PropItem))]
    public sealed class ShopStock : MonoBehaviour
    {
        private const float CheckEvery = 1f;

        [SerializeField, Min(5f), Tooltip("The shop has a new one when the last one was left alone this long, seconds.")]
        private float restockAfter = 60f;
        [SerializeField, Min(0f), Tooltip("But never while an orangutan is this close to it, metres.")]
        private float keepNear = 12f;

        private PropItem prop;
        private float leftAlone;
        private float nextCheck;

        public PropItem Prop => prop != null ? prop : prop = GetComponent<PropItem>();
        /// <summary>Paid for goods were in somebody's hands. In the shop nobody can take them.</summary>
        public bool IsForSale => !Prop.Handled && !Prop.Held;

        private void Update()
        {
            if (Time.time < nextCheck)
            {
                return;
            }
            nextCheck = Time.time + CheckEvery;
            SandboxGame game = SandboxGame.Instance;
            if (game == null || !game.DecidesWorld || IsForSale || Prop.Held || !Prop.Settled || IsSomebodyNear(game))
            {
                leftAlone = 0f;
                return;
            }
            leftAlone += CheckEvery;
            if (leftAlone >= restockAfter)
            {
                leftAlone = 0f;
                Prop.SendHome();
            }
        }

        private bool IsSomebodyNear(SandboxGame game)
        {
            for (int i = 0; i < game.Everyone.Count; i++)
            {
                if ((game.Everyone[i].transform.position - Prop.Centre).sqrMagnitude < keepNear * keepNear)
                {
                    return true;
                }
            }
            return false;
        }
    }
}
