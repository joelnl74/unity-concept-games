using System;
using UnityEngine;

namespace OrangutanSandbox
{
    /// <summary>Everything the light does at one hour. The hours between two of these are a mix of both.</summary>
    [Serializable]
    public struct DayMoment
    {
        [Range(0f, 24f)] public float Hour;

        [Header("Sun, or moon at night")]
        public Color LightColor;
        [Tooltip("0 where the sun hands over to the moon, or the shadows would jump.")]
        [Range(0f, 3f)] public float LightStrength;
        [Range(0f, 1f)] public float ShadowStrength;

        [Header("Light from all around")]
        public Color AmbientSky;
        public Color AmbientSides;
        public Color AmbientGround;
        [Range(0f, 2f)] public float Reflections;

        [Header("Edge of the orangutan")]
        [Tooltip("A soft light from behind that only falls on figures with Edge Lit, so the player finds them in the dark.")]
        public Color Edge;
        [Range(0f, 2f)] public float EdgeStrength;

        [Header("Haze")]
        public Color Haze;
        [Tooltip("Metres to where it begins.")]
        [Min(0f)] public float HazeFrom;
        [Tooltip("Metres to where nothing else is left.")]
        [Min(1f)] public float HazeTo;

        [Header("Sky, from straight up to below the horizon")]
        public Color SkyTop;
        public Color SkyHigh;
        public Color SkyMiddle;
        public Color SkyLow;
        public Color SkyHorizon;
        public Color SkyBelow;

        [Header("Around the sun and the moon")]
        public Color Glow;
        [Range(0f, 2f)] public float GlowStrength;
        [Tooltip("The burning strip along the horizon below a low sun.")]
        public Color Blaze;
        [Range(0f, 1f)] public float BlazeStrength;
        public Color Disc;

        [Header("Clouds and stars")]
        public Color CloudLight;
        public Color CloudShade;
        [Range(0f, 1f)] public float Stars;

        [Header("Things that carry their own colour")]
        [Tooltip("White leaves the water as its material says.")]
        public Color Water;
        [Tooltip("White leaves the clouds over the town as they are.")]
        public Color Daylight;

        [Header("Colour grading, share of each Volume")]
        [Range(0f, 1f)] public float DawnGrade;
        [Range(0f, 1f)] public float GoldenGrade;
        [Range(0f, 1f)] public float NightGrade;

        public static void Blend(in DayMoment a, in DayMoment b, float t, out DayMoment mix)
        {
            mix.Hour = Mathf.Lerp(a.Hour, b.Hour, t);
            mix.LightColor = Color.LerpUnclamped(a.LightColor, b.LightColor, t);
            mix.LightStrength = Mathf.LerpUnclamped(a.LightStrength, b.LightStrength, t);
            mix.ShadowStrength = Mathf.LerpUnclamped(a.ShadowStrength, b.ShadowStrength, t);
            mix.AmbientSky = Color.LerpUnclamped(a.AmbientSky, b.AmbientSky, t);
            mix.AmbientSides = Color.LerpUnclamped(a.AmbientSides, b.AmbientSides, t);
            mix.AmbientGround = Color.LerpUnclamped(a.AmbientGround, b.AmbientGround, t);
            mix.Reflections = Mathf.LerpUnclamped(a.Reflections, b.Reflections, t);
            mix.Edge = Color.LerpUnclamped(a.Edge, b.Edge, t);
            mix.EdgeStrength = Mathf.LerpUnclamped(a.EdgeStrength, b.EdgeStrength, t);
            mix.Haze = Color.LerpUnclamped(a.Haze, b.Haze, t);
            mix.HazeFrom = Mathf.LerpUnclamped(a.HazeFrom, b.HazeFrom, t);
            mix.HazeTo = Mathf.LerpUnclamped(a.HazeTo, b.HazeTo, t);
            mix.SkyTop = Color.LerpUnclamped(a.SkyTop, b.SkyTop, t);
            mix.SkyHigh = Color.LerpUnclamped(a.SkyHigh, b.SkyHigh, t);
            mix.SkyMiddle = Color.LerpUnclamped(a.SkyMiddle, b.SkyMiddle, t);
            mix.SkyLow = Color.LerpUnclamped(a.SkyLow, b.SkyLow, t);
            mix.SkyHorizon = Color.LerpUnclamped(a.SkyHorizon, b.SkyHorizon, t);
            mix.SkyBelow = Color.LerpUnclamped(a.SkyBelow, b.SkyBelow, t);
            mix.Glow = Color.LerpUnclamped(a.Glow, b.Glow, t);
            mix.GlowStrength = Mathf.LerpUnclamped(a.GlowStrength, b.GlowStrength, t);
            mix.Blaze = Color.LerpUnclamped(a.Blaze, b.Blaze, t);
            mix.BlazeStrength = Mathf.LerpUnclamped(a.BlazeStrength, b.BlazeStrength, t);
            mix.Disc = Color.LerpUnclamped(a.Disc, b.Disc, t);
            mix.CloudLight = Color.LerpUnclamped(a.CloudLight, b.CloudLight, t);
            mix.CloudShade = Color.LerpUnclamped(a.CloudShade, b.CloudShade, t);
            mix.Stars = Mathf.LerpUnclamped(a.Stars, b.Stars, t);
            mix.Water = Color.LerpUnclamped(a.Water, b.Water, t);
            mix.Daylight = Color.LerpUnclamped(a.Daylight, b.Daylight, t);
            mix.DawnGrade = Mathf.LerpUnclamped(a.DawnGrade, b.DawnGrade, t);
            mix.GoldenGrade = Mathf.LerpUnclamped(a.GoldenGrade, b.GoldenGrade, t);
            mix.NightGrade = Mathf.LerpUnclamped(a.NightGrade, b.NightGrade, t);
        }
    }
}
