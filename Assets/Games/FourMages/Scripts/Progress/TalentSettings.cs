using System;
using UnityEngine;

namespace ConceptGames.FourMages
{
    /// <summary>What the talents do, in numbers.</summary>
    [Serializable]
    public struct TalentSettings
    {
        [Tooltip("Marks stay longer, seconds.")]
        public float markSeconds;
        [Tooltip("How long the ring of stone stops arrows, seconds.")]
        public float ringSeconds;
        [Tooltip("How much more a finished mark puts in the meter for the team-up, as a share.")]
        public float bondShare;
        [Tooltip("Magic stays in the weapon for so many hits more.")]
        public int masterHits;
        [Tooltip("A hit on the shield gives light for so many hits.")]
        public int lightHits;
        [Tooltip("What a friend gets back when light uses up their mark, as a share of their health.")]
        public float lightHeal;
        [Tooltip("What the circle of the hammer gives back every second, as a share of somebody's health.")]
        public float circleHeal;
        [Tooltip("How long that circle stays, seconds.")]
        public float circleSeconds;
        [Tooltip("What is left of the damage of the hammer.")]
        public float circleHammerShare;
    }
}
