using System;
using OrangutanSandbox;
using Unity.Netcode;

namespace Orangutan.Playtest
{
    // The day anchor as it goes over the network: 16 bytes, and only when the host sets the clock.
    public struct SharedDay : INetworkSerializable, IEquatable<SharedDay>
    {
        private float hour;
        private double at;
        private float speed;

        public SharedDay(DayAnchor anchor)
        {
            hour = anchor.Hour;
            at = anchor.At;
            speed = anchor.Speed;
        }

        public DayAnchor Anchor => new DayAnchor(hour, at, speed);

        public void NetworkSerialize<T>(BufferSerializer<T> serializer) where T : IReaderWriter
        {
            serializer.SerializeValue(ref hour);
            serializer.SerializeValue(ref at);
            serializer.SerializeValue(ref speed);
        }

        public bool Equals(SharedDay other)
        {
            return hour == other.hour && at == other.at && speed == other.speed;
        }

        public override bool Equals(object other)
        {
            return other is SharedDay day && Equals(day);
        }

        public override int GetHashCode()
        {
            return HashCode.Combine(hour, at, speed);
        }
    }
}
