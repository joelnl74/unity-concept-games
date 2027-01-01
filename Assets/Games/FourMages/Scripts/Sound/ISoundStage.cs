using UnityEngine;

namespace ConceptGames.FourMages
{
    /// <summary>Plays a sound at a place in the room. The tests use a fake one.</summary>
    public interface ISoundStage
    {
        /// <param name="share">Part of the volume of the sound, 0 to 1.</param>
        void Play(SoundKind kind, Vector2 place, float share = 1f);
    }
}
