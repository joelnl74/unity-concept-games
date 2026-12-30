using UnityEngine.InputSystem;

namespace OrangutanSandbox
{
    /// <summary>A binding that already uses the control the player wants for something else.</summary>
    public readonly struct InputRebindConflict
    {
        public InputRebindConflict(InputAction action, int binding)
        {
            Action = action;
            Binding = binding;
        }

        public InputAction Action { get; }
        public int Binding { get; }
    }
}
