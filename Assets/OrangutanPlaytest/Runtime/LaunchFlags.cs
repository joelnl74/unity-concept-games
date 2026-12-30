using System;
using System.Collections.Generic;
using System.Globalization;

namespace Orangutan.Playtest
{
    // The start-up options for tests on one computer. Without -osLocal every other option is ignored.
    //   -osLocal            show the two local buttons
    //   -osPort 7801        use another port, the same one in both windows
    //   -osHostA, -osJoinB  press that button at once, add -osWave to send one wave when both are there
    //   -osSteps a,b,c      press and wait in order, see LocalTestScript
    //   -osShot file.png    save a picture of the window after the steps
    //   -osQuitAfter 30     close after this many seconds whatever happens
    //   -osSound            play sound; without it a local run is silent, see SilentTestRun
    public sealed class LaunchFlags
    {
        public const int LowestPort = 1024;
        public const int HighestPort = 65535;

        public bool LocalTools { get; private set; }
        /// <summary>A local run nobody asked to hear.</summary>
        public bool IsSilent { get; private set; }
        public int? Port { get; private set; }
        public string PortProblem { get; private set; }
        public float QuitAfterSeconds { get; private set; }
        public IReadOnlyList<string> Steps { get; private set; } = Array.Empty<string>();

        public static LaunchFlags Read(string[] arguments)
        {
            var flags = new LaunchFlags { LocalTools = Array.IndexOf(arguments, "-osLocal") >= 0 };
            if (!flags.LocalTools)
            {
                return flags;
            }
            flags.IsSilent = Array.IndexOf(arguments, "-osSound") < 0;
            string port = Value(arguments, "-osPort");
            if (int.TryParse(port, NumberStyles.None, CultureInfo.InvariantCulture, out int number) &&
                number >= LowestPort && number <= HighestPort)
            {
                flags.Port = number;
            }
            else if (Array.IndexOf(arguments, "-osPort") >= 0)
            {
                flags.PortProblem = $"-osPort needs a number from {LowestPort} to {HighestPort}. The normal port is used.";
            }
            if (float.TryParse(Value(arguments, "-osQuitAfter"), NumberStyles.Float, CultureInfo.InvariantCulture, out float seconds))
            {
                flags.QuitAfterSeconds = seconds;
            }
            var steps = new List<string>();
            if (Array.IndexOf(arguments, "-osHostA") >= 0) { steps.Add("host"); }
            if (Array.IndexOf(arguments, "-osJoinB") >= 0) { steps.Add("join"); }
            if (Array.IndexOf(arguments, "-osWave") >= 0) { steps.Add("paired"); steps.Add("wave"); }
            steps.AddRange((Value(arguments, "-osSteps") ?? "").Split(',', StringSplitOptions.RemoveEmptyEntries));
            string picture = Value(arguments, "-osShot");
            if (picture != null) { steps.Add("wait=2"); steps.Add("shot=" + picture); }
            flags.Steps = steps;
            return flags;
        }

        private static string Value(string[] arguments, string name)
        {
            int at = Array.IndexOf(arguments, name);
            return at >= 0 && at + 1 < arguments.Length ? arguments[at + 1] : null;
        }
    }
}
