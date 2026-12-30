using UnityEngine;
using UnityEngine.Rendering;

namespace OrangutanSandbox
{
    /// <summary>
    /// Shows the hour of the day clock: turns and colours the one light of the scene (sun by day, moon at night), sets the light
    /// from all around, the haze, the painted sky and water, and how much of each colour grading Volume counts. All values are in
    /// the Day Look asset. In the editor, outside Play mode, the sky is shown as at the starting hour and nothing is changed.
    /// </summary>
    [ExecuteAlways]
    public sealed class DayNightLook : MonoBehaviour
    {
        private const float JumpHours = 0.5f;

        [SerializeField] private DayClock clock;
        [SerializeField] private DayLookConfig look;
        [Tooltip("The only directional light. It has to be the Sun Source in the lighting settings as well.")]
        [SerializeField] private Light sunOrMoon;
        [Tooltip("The camera. The edge light of the orangutan comes from behind it as seen from here.")]
        [SerializeField] private Transform viewer;

        [Header("Colour grading")]
        [SerializeField] private Volume dawn;
        [SerializeField] private Volume golden;
        [SerializeField] private Volume night;

        private static readonly int SkyTop = Shader.PropertyToID("_DaySkyTop"), SkyHigh = Shader.PropertyToID("_DaySkyHigh"), SkyMiddle = Shader.PropertyToID("_DaySkyMiddle"),
            SkyLow = Shader.PropertyToID("_DaySkyLow"), SkyHorizon = Shader.PropertyToID("_DaySkyHorizon"), SkyBelow = Shader.PropertyToID("_DaySkyBelow"),
            Glow = Shader.PropertyToID("_DaySkyGlow"), Blaze = Shader.PropertyToID("_DaySkyBlaze"), Disc = Shader.PropertyToID("_DaySkyDisc"),
            CloudLight = Shader.PropertyToID("_DaySkyCloudLight"), CloudShade = Shader.PropertyToID("_DaySkyCloudShade"),
            SunWay = Shader.PropertyToID("_DaySkySun"), MoonWay = Shader.PropertyToID("_DaySkyMoon"), WaterDark = Shader.PropertyToID("_DayWaterDark");

        private GlowMaterial[] daylight;
        private DayMoment now;
        private float reflectedHour = -99f;
        private float nextReflection;

        /// <summary>What is shown right now.</summary>
        public ref readonly DayMoment Now => ref now;
        public DayLookConfig Config => look;
        /// <summary>How often the reflections were made anew. For the cost test.</summary>
        public int ReflectionsMade { get; private set; }

        private void OnEnable()
        {
            if (clock == null || clock.Config == null || look == null || look.Count == 0)
            {
                return;         // being set up in the editor
            }
            if (!Application.isPlaying)
            {
                look.At(clock.Config.StartHour, out now);
                ShowSky(clock.Config.StartHour);
                return;
            }
            var materials = look.DaylightMaterials;
            daylight = new GlowMaterial[materials.Length];
            for (int i = 0; i < daylight.Length; i++)
            {
                daylight[i] = new GlowMaterial(materials[i]);
            }
            // the picture for the map is taken while the scene starts, and that has to be a day picture whatever the hour is
            Show(clock.Config.StartHour);
        }

        private void OnDisable()
        {
            Shader.SetGlobalColor(WaterDark, Color.clear);
            if (daylight == null)
            {
                return;
            }
            foreach (var material in daylight)
            {
                material.PutBack();
            }
            daylight = null;
        }

        private void OnValidate()
        {
            if (!Application.isPlaying && isActiveAndEnabled)
            {
                OnEnable();
            }
        }

        // not before every Start has run, see OnEnable
        private void LateUpdate()
        {
            if (!Application.isPlaying)
            {
                return;
            }
            Show(clock.Hour);
        }

        /// <summary>Shows an hour without touching the clock. The next frame shows the clock again.</summary>
        public void Show(float hour)
        {
            look.At(hour, out now);
            Turn(hour);
            sunOrMoon.color = now.LightColor;
            sunOrMoon.intensity = now.LightStrength;
            sunOrMoon.shadowStrength = now.ShadowStrength;
            RenderSettings.ambientSkyColor = now.AmbientSky;
            RenderSettings.ambientEquatorColor = now.AmbientSides;
            RenderSettings.ambientGroundColor = now.AmbientGround;
            RenderSettings.reflectionIntensity = now.Reflections;
            RenderSettings.fogColor = now.Haze;
            RenderSettings.fogStartDistance = now.HazeFrom;
            RenderSettings.fogEndDistance = now.HazeTo;
            dawn.weight = now.DawnGrade;
            golden.weight = now.GoldenGrade;
            night.weight = now.NightGrade;
            for (int i = 0; i < daylight.Length; i++)
            {
                daylight[i].Show(daylight[i].Own * now.Daylight);
            }
            Vector3 ahead = viewer.forward;
            EdgeLit.Show(now.Edge, now.EdgeStrength, new Vector3(ahead.x, 0.55f, ahead.z).normalized);
            ShowSky(hour);
            Reflect(hour);
        }

        private void Turn(float hour)
        {
            bool isSun = look.IsSunLight(hour);
            SkyPath path = isSun ? look.Sun : look.Moon;
            float hoursUp = Mathf.Repeat(path.SetHour - path.RiseHour, DayCycle.HoursPerDay);
            float step = look.LightStep * hoursUp / 180f;
            float shown = step > 0f ? Mathf.Round(hour / step) * step : hour;
            Vector3 towards = path.Towards(shown);
            // never from below: at dusk and dawn the last light comes in flat
            towards.y = Mathf.Max(towards.y, 0.02f);
            sunOrMoon.transform.rotation = Quaternion.LookRotation(-towards, path.Axis);
        }

        /// <summary>The painted sky works with the colours as they look in a colour field, hence no conversion.</summary>
        private void ShowSky(float hour)
        {
            Shader.SetGlobalVector(SkyTop, now.SkyTop);
            Shader.SetGlobalVector(SkyHigh, now.SkyHigh);
            Shader.SetGlobalVector(SkyMiddle, now.SkyMiddle);
            Shader.SetGlobalVector(SkyLow, now.SkyLow);
            Shader.SetGlobalVector(SkyHorizon, now.SkyHorizon);
            Shader.SetGlobalVector(SkyBelow, now.SkyBelow);
            Shader.SetGlobalVector(Glow, WithAmount(now.Glow, now.GlowStrength));
            Shader.SetGlobalVector(Blaze, WithAmount(now.Blaze, now.BlazeStrength));
            Shader.SetGlobalVector(Disc, now.Disc);
            Shader.SetGlobalVector(CloudLight, now.CloudLight);
            Shader.SetGlobalVector(CloudShade, now.CloudShade);
            Vector4 sun = look.Sun.Towards(hour), moon = look.Moon.Towards(hour);
            sun.w = look.IsSunLight(hour) ? 1f : 0f;
            moon.w = now.Stars;
            Shader.SetGlobalVector(SunWay, sun);
            Shader.SetGlobalVector(MoonWay, moon);
            // what the water loses, so that 0, which is what a scene without a day has, leaves it as it is
            Color water = now.Water;
            Shader.SetGlobalVector(WaterDark, new Vector4(1f - water.r, 1f - water.g, 1f - water.b, 0f));
        }

        private static Vector4 WithAmount(Color color, float amount)
        {
            return new Vector4(color.r, color.g, color.b, amount);
        }

        private void Reflect(float hour)
        {
            float moved = Mathf.Abs(DayCycle.Gap(reflectedHour, hour));
            bool isJump = moved > JumpHours;
            if (moved < look.ReflectionHours || (!isJump && Time.unscaledTime < nextReflection))
            {
                return;
            }
            reflectedHour = hour;
            nextReflection = Time.unscaledTime + look.ReflectionSeconds;
            ReflectionsMade++;
            DynamicGI.UpdateEnvironment();
        }
    }
}
