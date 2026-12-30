using UnityEngine;

namespace OrangutanSandbox
{
    public enum BelongingKind { Camera, Hat, Snack, Drink, Bag }

    /// <summary>What kind of thing somebody carries or wears. How it handles as a prop is in its Prop Definition.</summary>
    [CreateAssetMenu(menuName = "Orangutan Sandbox/Belonging Definition", fileName = "NewBelonging")]
    public class BelongingDefinition : ScriptableObject
    {
        [Tooltip("Camera also covers phones.")]
        public BelongingKind Kind;
        [Tooltip("In the prompt: Take the ...")]
        public string Label = "hat";
        [Tooltip("Slowest hit that breaks it, m/s. 0 for things that do not break. Knocked out of somebody's hands it always breaks on the first bounce.")]
        [Min(0f)] public float BreakSpeed;
        [Tooltip("When it broke or was not brought back, they have a new one after this long, s.")]
        [Min(1f)] public float ReplaceAfter = 30f;
    }
}
