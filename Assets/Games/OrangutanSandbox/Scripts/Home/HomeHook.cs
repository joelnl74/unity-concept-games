using UnityEngine;

namespace OrangutanSandbox
{
    /// <summary>
    /// One place on the tool rack, for one kind of equipment. What hangs here is only a picture of it: the thing itself is back in
    /// the town, and comes from there when it is taken down. So there is never a second one.
    /// </summary>
    public sealed class HomeHook : MonoBehaviour
    {
        [SerializeField, Tooltip("Written into the save. Never change it once players can have stored something here.")]
        private string id = "home.tool_rack.hook_0";
        [SerializeField, Tooltip("What fits on it.")]
        private HomeGear gear;
        [SerializeField, Tooltip("The look of it, without a body or colliders. Shown while it hangs here.")]
        private GameObject look;

        public string Id => id;
        public HomeGear Gear => gear;
        public Vector3 Point => transform.position;
        /// <summary>It hangs here now, in the home that is shown.</summary>
        public bool IsFull { get; private set; }

        public void Show(bool isFull)
        {
            IsFull = isFull;
            look.SetActive(isFull);
        }
    }
}
