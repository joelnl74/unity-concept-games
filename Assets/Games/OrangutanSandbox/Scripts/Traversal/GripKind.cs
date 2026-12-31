using UnityEngine;

namespace OrangutanSandbox
{
    public enum GripKind
    {
        Bar,
        [InspectorName("Ledge (leads up to a roof)")] Ledge,
        [InspectorName("Lamp post (not from the cart)")] LampPost,
        [InspectorName("Branch (leaves instead of dust)")] Branch,
        [InspectorName("Rope over the street (not from the cart)")] Rope,
    }
}
