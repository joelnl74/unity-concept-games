using System;

namespace ConceptGames.FourMages.Online
{
    /// <summary>Online play failed in a way that we can name to the player.</summary>
    public sealed class OnlineException : Exception
    {
        public OnlineException(OnlineFault fault) : base(fault.ToString())
        {
            Fault = fault;
        }

        public OnlineFault Fault { get; }
    }
}
