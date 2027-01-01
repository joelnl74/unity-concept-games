using System;
using Unity.Collections;
using Unity.Netcode;

namespace ConceptGames.FourMages.Online
{
    /// <summary>Sends the messages of the party through a network manager that is running.</summary>
    internal sealed class PartyLink : IPartyLink, IDisposable
    {
        private const string MessageName = "party";

        private readonly NetworkManager manager;

        public PartyLink(NetworkManager manager)
        {
            this.manager = manager;
            manager.CustomMessagingManager.RegisterNamedMessageHandler(MessageName, OnMessage);
        }

        public event Action<ulong, PartyMessage, byte[]> Received;

        public void Send(ulong to, PartyMessage about, byte[] message, bool isSure)
        {
            if (!manager.IsListening || manager.ShutdownInProgress)
            {
                return;
            }
            using var writer = new FastBufferWriter(message.Length + 1, Allocator.Temp);
            writer.WriteByteSafe((byte)about);
            writer.WriteBytesSafe(message);
            manager.CustomMessagingManager.SendNamedMessage(MessageName, to, writer,
                isSure ? NetworkDelivery.ReliableFragmentedSequenced : NetworkDelivery.Unreliable);
        }

        public void Dispose() => manager.CustomMessagingManager?.UnregisterNamedMessageHandler(MessageName);

        private void OnMessage(ulong from, FastBufferReader reader)
        {
            reader.ReadByteSafe(out byte about);
            var message = new byte[reader.Length - reader.Position];
            reader.ReadBytesSafe(ref message, message.Length);
            Received?.Invoke(from, (PartyMessage)about, message);
        }
    }
}
