using System;

namespace Orangutan.Playtest
{
    public sealed class PrivateGameException : Exception
    {
        public PrivateGameProblem Problem { get; }

        public PrivateGameException(PrivateGameProblem problem) : base("Private game: " + problem)
        {
            Problem = problem;
        }
    }
}
