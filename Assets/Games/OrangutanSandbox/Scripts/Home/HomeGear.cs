using UnityEngine;

namespace OrangutanSandbox
{
    /// <summary>A kind of equipment the tool rack can keep.</summary>
    [CreateAssetMenu(menuName = "Orangutan Sandbox/Home Gear", fileName = "HomeGear")]
    public sealed class HomeGear : ScriptableObject
    {
        [SerializeField, Tooltip("Written into the save. Never change it once players can have stored it.")]
        private string id = "gear.new_thing";
        [SerializeField, Tooltip("In the prompt, after Take or Hang up.")]
        private string displayName = "thing";
        [SerializeField, Tooltip("The loose thing of the town it is.")]
        private PropDefinition prop;

        public string Id => id;
        public string DisplayName => displayName;
        public PropDefinition Prop => prop;
    }
}
