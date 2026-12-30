using UnityEngine;

namespace OrangutanSandbox
{
    /// <summary>For ProjectCheckTests, in the game's own namespace because only those types are checked for empty slots. Never saved.</summary>
    internal sealed class SlotFixture : ScriptableObject
    {
        [SerializeField] private Texture needed;
        [OptionalReference("only used by the tests")]
        [SerializeField] private Texture spare;
        [OptionalReference("only used by the tests")]
        [SerializeField] private Texture[] spares = new Texture[1];
    }
}
