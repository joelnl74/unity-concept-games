using UnityEngine;

namespace ConceptGames.FourMages
{
    /// <summary>The music of the room you are in. It is softer while nobody attacks and stops at the end.</summary>
    public sealed class MusicView : MonoBehaviour
    {
        [SerializeField] private SoundConfig config;
        [SerializeField, Tooltip("Two, so that one can fade into the other.")]
        private AudioSource[] players;

        private Battle battle;
        private readonly float[] shares = new float[2];
        private int current;

        public void Init(Battle heardBattle) => battle = heardBattle;

        public void Show(float deltaSeconds)
        {
            AudioClip wanted = config.MusicOf(battle.RoomNumber);
            if (players[current].clip != wanted)
            {
                current = 1 - current;
                players[current].clip = wanted;
                players[current].Play();
            }
            float loudness = battle.IsOver ? 0f : battle.Phase == BattlePhase.Fighting ? 1f : config.CalmShare;
            for (int i = 0; i < players.Length; i++)
            {
                shares[i] = Mathf.MoveTowards(shares[i], i == current ? loudness : 0f, deltaSeconds / config.FadeSeconds);
                players[i].volume = shares[i] * config.MusicVolume * ConceptSettings.Master * ConceptSettings.Music;
            }
        }
    }
}
