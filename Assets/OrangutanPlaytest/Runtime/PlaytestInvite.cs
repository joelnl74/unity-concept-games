using System;
using System.Text;
using System.Text.RegularExpressions;

namespace Orangutan.Playtest
{
    // The host reads out or shows only the code. What Copy code puts on the clipboard reads build:environment:code, so that an honest
    // mix-up is caught before anyone goes online. Both can be pasted.
    public static class PlaytestInvite
    {
        /// <summary>Letters and digits in a code of the service. A longer one still works when it is pasted.</summary>
        public const int CodeLength = 6;

        public static string Format(string revision, string environment, string code)
        {
            return revision + ":" + environment + ":" + code;
        }

        /// <summary>The code in two halves, easier to read out and to type over.</summary>
        public static string Show(string code)
        {
            return code.Length == CodeLength ? code.Substring(0, CodeLength / 2) + " " + code.Substring(CodeLength / 2) : code;
        }

        public static InviteProblem Read(string text, string revision, string environment, out string code)
        {
            code = null;
            string[] parts = (text ?? "").Trim().Split(':');
            if (parts.Length == 1)
            {
                string bare = Tidy(parts[0]);
                if (!Regex.IsMatch(bare, @"\A[A-Z0-9]{6,12}\z"))
                {
                    return InviteProblem.Incomplete;
                }
                code = bare;
                return InviteProblem.None;
            }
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

        // Without the gap and the dashes people put into a code, and in capitals like the ones on the screen.
        private static string Tidy(string text)
        {
            var tidy = new StringBuilder(text.Length);
            foreach (char c in text)
            {
                if (!char.IsWhiteSpace(c) && c != '-')
                {
                    tidy.Append(char.ToUpperInvariant(c));
                }
            }
            return tidy.ToString();
        }
    }
}
