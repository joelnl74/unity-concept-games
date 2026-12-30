using Unity.Netcode;
using UnityEngine;

namespace OrangutanSandbox.Coop
{
    /// <summary>
    /// One townsperson as the host has them, in the street or indoors for the night: 15 bytes, 6 more while they look at something, 4 more while they roll over the pavement
    /// and 1 more while they dive. The clock is told once for all of a message.
    /// </summary>
    public struct PersonSnapshot : INetworkSerializable, ITimedMotion
    {
        private const float StillPlace = 0.01f, StillTurn = 0.7f, StillLook = 0.15f, StillGlance = 4f;     // m, degrees

        // 24 bits: 0-2 state, 3-7 reaction, 8-11 step, 12-17 single flags, 18-22 sound, 23 goes back and forth with every sound.
        // There is room for 8 states, 32 reactions and 32 sounds. New sounds go at the end of the list
        private const int ReactionShift = 3, StepShift = 8, SoundShift = 18, StateMask = 7, FiveBits = 31, StepMask = 15;
        private const uint TidyFlag = 1 << 12, StareFlag = 1 << 13, DownFlag = 1 << 14, ChaseFlag = 1 << 15, GaveUpFlag = 1 << 16, LiftFlag = 1 << 17, OddFlag = 1 << 23;
        private static readonly string[] Sounds =
        {
            null, "voice_hm", "folk_gasp", "folk_whoa", "folk_grumble", "folk_film", "folk_boing", "folk_hum", "folk_hello", "folk_clap", "folk_hey", "folk_thanks"
        };

        private const byte AwayFlag = 128;

        private byte index;         // and whether they are indoors
        private uint bits;
        private ushort x, y, z;
        private uint speed;
        private byte yaw;
        private sbyte glance;
        private ushort lookX, lookY, lookZ;
        private uint rotation;
        private byte dodge;

        public ushort Clock { get; set; }
        public int Index => index & ~AwayFlag;
        public bool IsAway => (index & AwayFlag) != 0;
        public Vector3 Position => Quantize.Place(x, y, z);
        public Vector3 Velocity => Quantize.Speed(speed);
        public float Yaw => Quantize.Turn(yaw, 8);
        public bool IsDown => (bits & DownFlag) != 0;
        public Quaternion Rotation => IsDown ? Quantize.Rotation(rotation) : Quaternion.Euler(0f, Yaw, 0f);
        /// <summary>The last sound they made, or null.</summary>
        public string Sound => Sounds[Mathf.Min((int)(bits >> SoundShift & FiveBits), Sounds.Length - 1)];
        public bool IsOddSound => (bits & OddFlag) != 0;
        private bool Dives => (Reaction)(bits >> ReactionShift & FiveBits) == Reaction.Dodge;
        private bool Stares => (bits & StareFlag) != 0;

        public TownView View => new TownView
        {
            State = (TownState)(bits & StateMask),
            Reaction = (Reaction)(bits >> ReactionShift & FiveBits),
            Step = (int)(bits >> StepShift & StepMask),
            IsAboutToTidy = (bits & TidyFlag) != 0,
            Stares = Stares,
            IsDown = IsDown,
            IsChasing = (bits & ChaseFlag) != 0,
            HasGivenUp = (bits & GaveUpFlag) != 0,
            HasLifted = (bits & LiftFlag) != 0,
            Yaw = Yaw,
            Glance = glance,
            Look = Quantize.Place(lookX, lookY, lookZ),
            Dodge = Quaternion.Euler(0f, Quantize.Turn(dodge, 8), 0f) * Vector3.forward,
        };

        public static PersonSnapshot Take(int index, Townsperson person, ushort clock)
        {
            var view = person.View;
            var s = new PersonSnapshot { index = (byte)(index | (person.IsAway ? AwayFlag : 0)), Clock = clock };
            int sound = Mathf.Max(0, System.Array.IndexOf(Sounds, person.LastSound));
            s.bits = (uint)view.State | (uint)view.Reaction << ReactionShift | (uint)view.Step << StepShift | (uint)sound << SoundShift |
                (view.IsAboutToTidy ? TidyFlag : 0) | (view.Stares ? StareFlag : 0) | (view.IsDown ? DownFlag : 0) | (view.IsChasing ? ChaseFlag : 0) |
                (view.HasGivenUp ? GaveUpFlag : 0) | (view.HasLifted ? LiftFlag : 0) | (person.SoundsPlayed % 2 == 1 ? OddFlag : 0);
            Quantize.Place(person.transform.position, out s.x, out s.y, out s.z);
            s.speed = Quantize.Speed(person.IsAway ? Vector3.zero : person.Body.linearVelocity);
            s.yaw = (byte)Quantize.Turn(view.Yaw, 8);
            s.glance = (sbyte)Mathf.Clamp(Mathf.RoundToInt(view.Glance), -127, 127);
            Quantize.Place(view.Look, out s.lookX, out s.lookY, out s.lookZ);
            s.rotation = Quantize.Rotation(person.transform.rotation);
            s.dodge = (byte)Quantize.Turn(Mathf.Atan2(view.Dodge.x, view.Dodge.z) * Mathf.Rad2Deg, 8);
            return s;
        }

        /// <summary>The same behaviour, which must not get lost on the way.</summary>
        public bool ActsLike(in PersonSnapshot o) => bits == o.bits && IsAway == o.IsAway;

        /// <summary>Nothing anybody would notice has changed.</summary>
        public bool ShowsTheSame(in PersonSnapshot o)
        {
            return ActsLike(o) && Velocity.sqrMagnitude < 0.01f && o.Velocity.sqrMagnitude < 0.01f && (Position - o.Position).sqrMagnitude < StillPlace * StillPlace &&
                Mathf.Abs(Mathf.DeltaAngle(Yaw, o.Yaw)) <= StillTurn && Mathf.Abs(glance - o.glance) < StillGlance &&
                (!Stares || (View.Look - o.View.Look).sqrMagnitude < StillLook * StillLook) && (!IsDown || Quaternion.Angle(Rotation, o.Rotation) < 2f);
        }

        public void NetworkSerialize<TIo>(BufferSerializer<TIo> io) where TIo : IReaderWriter
        {
            io.SerializeValue(ref index);
            ushort low = (ushort)bits;
            byte high = (byte)(bits >> 16);
            io.SerializeValue(ref low);
            io.SerializeValue(ref high);
            bits = low | (uint)high << 16;
            io.SerializeValue(ref x);
            io.SerializeValue(ref y);
            io.SerializeValue(ref z);
            io.SerializeValue(ref speed);
            io.SerializeValue(ref yaw);
            io.SerializeValue(ref glance);
            if (Stares)
            {
                io.SerializeValue(ref lookX);
                io.SerializeValue(ref lookY);
                io.SerializeValue(ref lookZ);
            }
            if (IsDown)
            {
                io.SerializeValue(ref rotation);
            }
            if (Dives)
            {
                io.SerializeValue(ref dodge);
            }
        }
    }
}
