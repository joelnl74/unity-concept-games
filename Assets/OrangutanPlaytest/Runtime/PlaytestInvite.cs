using System;
using System.Text.RegularExpressions;

namespace Orangutan.Playtest
{
    // An invite reads build:environment:code. The first two parts only catch honest mix-ups before anyone goes online.
    public static class PlaytestInvite
    {
        public static string Format(string revision, string environment, string code)
        {
            return revision + ":" + environment + ":" + code;
        }

        public static InviteProblem Read(string text, string revision, string environment, out string code)
        {
            code = null;
            string[] parts = (text ?? "").Trim().Split(':');
            if (parts.Length != 3 || !Regex.IsMatch(parts[2], @"\A[a-zA-Z0-9_-]{1,64}\z"))
            {
                return InviteProblem.Incomplete;
            }
            if (!string.Equals(parts[0], revision, StringComparison.OrdinalIgnoreCase))
            {
                return InviteProblem.OtherBuild;
            }
            if (!string.Equals(parts[1], environment, StringComparison.Ordinal))
            {
                return InviteProblem.OtherEnvironment;
            }
            code = parts[2];
            return InviteProblem.None;
        }
    }
}
