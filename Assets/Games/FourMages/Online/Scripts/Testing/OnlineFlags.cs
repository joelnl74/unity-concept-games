using System;

namespace ConceptGames.FourMages.Online
{
    /// <summary>
    /// Start options for a test with several games on one computer:
    /// -fmHost and -fmJoin connect directly, without internet. -fmRelayHost and -fmRelayJoin use the real service
    /// and pass the code through the file of -fmCodeFile. -fmStart 2 begins the run when two people are there.
    /// -fmPlay lets a pilot play, -fmSilent without sound, -fmWarrior as a warrior. -fmLag 80 makes every message 80 to 120 milliseconds late. -fmProfile b is a second player.
    /// -fmLevel 3 plays with that level and as many talents, whatever was earned.
    /// -fmFail 1 lets the first try of a guest fail, as if the host did not answer.
    /// -fmPad makes -fmRelayHost and -fmRelayJoin go through the lobby with a controller that does not exist.
    /// -fmBack 20 goes back to the lobby so many seconds after the end of a run.
    /// </summary>
    internal sealed class OnlineFlags
    {
        private readonly string[] arguments = Environment.GetCommandLineArgs();

        /// <summary>A test neither reads nor changes the name and class that a person saved on this computer.</summary>
        public bool IsTest => Array.Exists(arguments, each => each.StartsWith("-fm", StringComparison.Ordinal));
        public bool IsDirectHost => Has("-fmHost");
        public bool IsDirectGuest => Has("-fmJoin");
        public bool IsRelayHost => Has("-fmRelayHost");
        public bool IsRelayGuest => Has("-fmRelayJoin");
        public bool IsWithPad => Has("-fmPad");
        public bool IsPiloted => Has("-fmPlay");
        public bool IsSilent => Has("-fmSilent");
        public bool IsWarrior => Has("-fmWarrior");
        public string CodeFile => ValueOf("-fmCodeFile");
        public string Name => ValueOf("-fmName");
        public string Profile => ValueOf("-fmProfile") ?? string.Empty;
        public int PeopleToStart => NumberOf("-fmStart");
        public int BackSeconds => NumberOf("-fmBack");
        public int Level => NumberOf("-fmLevel");
        public int Lag => NumberOf("-fmLag");
        public int Failures => NumberOf("-fmFail");

        private bool Has(string flag) => Array.IndexOf(arguments, flag) >= 0;

        private int NumberOf(string flag) => int.TryParse(ValueOf(flag), out int number) ? number : 0;

        private string ValueOf(string flag)
        {
            int at = Array.IndexOf(arguments, flag);
            return at >= 0 && at + 1 < arguments.Length ? arguments[at + 1] : null;
        }
    }
}
