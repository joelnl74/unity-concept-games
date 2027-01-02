using UnityEngine;

namespace ConceptGames.FourMages
{
    /// <summary>Everything you hear of a fight.</summary>
    public sealed class SoundView : MonoBehaviour
    {
        [SerializeField] private SoundConfig config;
        [SerializeField] private SoundStage stage;
        [SerializeField] private MusicView music;

        private BattleSounds sounds;

        public void Init(Battle battle, int ownSlot)
        {
            sounds = new BattleSounds(battle, config, stage, ownSlot);
            music.Init(battle);
        }

        /// <summary>Called after every step of the fight.</summary>
        public void PlayEvents() => sounds.Listen();

        public void Show(float deltaSeconds) => music.Show(deltaSeconds);
    }
}
