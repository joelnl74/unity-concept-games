using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace ConceptGames.FourMages
{
    /// <summary>The two lights of one fire.</summary>
    public sealed class FlameView : MonoBehaviour
    {
        private const float RowPerMetre = 7.3f;

        [SerializeField] private FlameConfig config;
        [SerializeField] private Light2D core;
        [SerializeField] private Light2D wide;

        private Flame flame;
        private Vector2 place;

        public FlameConfig Config => config;
        public Vector2 Place => place;
        public ShadowLight Shadow => new ShadowLight(
            place + flame.Sway, config.ShadowReach, config.ShadowStrength * flame.Glow);

        private void Awake()
        {
            place = transform.position;
            flame = new Flame(config, place.x * RowPerMetre + place.y);
            core.color = config.CoreColour;
            wide.color = config.WideColour;
            Show();
        }

        public void Duck(float share) => flame.Duck(share);

        public void Tick(float deltaSeconds)
        {
            flame.Tick(deltaSeconds);
            Show();
        }

        private void Show()
        {
            core.intensity = config.CoreStrength * flame.Strength;
            core.pointLightOuterRadius = config.CoreReach * SizeAt(flame.Strength);
            wide.intensity = config.WideStrength * flame.Glow;
            wide.pointLightOuterRadius = config.WideReach * SizeAt(flame.Glow);
            transform.position = place + flame.Sway;
        }

        private float SizeAt(float strength) => 1f - config.Shrink * (1f - strength);
    }
}
