using System;

namespace ConceptGames.FourMages.Online
{
    /// <summary>Carries messages between the computers of a party. The tests use one that loses some on purpose.</summary>
    public interface IPartyLink
    {
        /// <summary>From whom, about what, and the message.</summary>
        event Action<ulong, PartyMessage, byte[]> Received;

        /// <param name="isSure">True: arrives, and in order. False: faster, but it may get lost.</param>
        void Send(ulong to, PartyMessage about, byte[] message, bool isSure);
    }
}
