using UnityEngine;

namespace OrangutanSandbox
{
    /// <summary>
    /// What somebody is like: how likely each of the small things they do when the orangutan walks by is. Relative numbers;
    /// 0 is never. A reaction that makes no sense at that moment, such as hugging a bag they do not have, is skipped.
    /// </summary>
    [CreateAssetMenu(menuName = "Orangutan Sandbox/Town Character", fileName = "NewCharacter")]
    public class TownCharacter : ScriptableObject
    {
        [Tooltip("Follows the orangutan with their eyes and scratches their chin.")]
        [Min(0f)] public float Look = 1f;
        [Min(0f)] public float Wave = 1f;
        [Tooltip("One step to the side and an arm that says: after you. Only when the orangutan comes their way.")]
        [Min(0f)] public float StepAside = 1f;
        [Tooltip("Nudges whoever stands next to them, who then looks as well.")]
        [Min(0f)] public float Nudge = 1f;
        [Tooltip("Hugs what they carry until the orangutan is past.")]
        [Min(0f)] public float Clutch = 1f;
        [Tooltip("Turns round for a picture with the orangutan in the background.")]
        [Min(0f)] public float Selfie = 1f;
        [Tooltip("Photographs it, when it does not stand still. When it does, they always reach for the camera first.")]
        [Min(0f)] public float Film = 1f;
    }
}
