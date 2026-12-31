using System;
using System.Text;
using System.Text.RegularExpressions;
using Unity.Services.Core;
using Unity.Services.Multiplayer;

namespace Orangutan.Playtest
{
    /// <summary>What went wrong with a private game, and how to say it to a player.</summary>
    public static class PrivateGameFault
    {
        // The service names these two only in its text; its error number for them is "unknown".
        private static readonly Regex Full = new Regex(@"\bfull\b", RegexOptions.IgnoreCase);
        private static readonly Regex BadCode = new Regex(@"\bcode\b", RegexOptions.IgnoreCase);

        public static PrivateGameProblem Of(Exception error, bool isOffline)
        {
            for (var at = error; at != null; at = at.InnerException)
            {
                if (at is PrivateGameException own)
                {
                    return own.Problem;
                }
            }
            if (isOffline)
            {
                return PrivateGameProblem.NoInternet;
            }
            for (var at = error; at != null; at = at.InnerException)
            {
                var found = at switch
                {
                    SessionException session => OfSession(session),
                    RequestFailedException request => OfRequest(request.ErrorCode),
                    _ => PrivateGameProblem.Unknown
                };
                if (found != PrivateGameProblem.Unknown)
                {
                    return found;
                }
            }
            return PrivateGameProblem.Unknown;
        }

        /// <summary>What the services call it, for the log. Never their text: it may name the code or a player.</summary>
        public static string NameOf(Exception error)
        {
            var name = new StringBuilder();
            for (var at = error; at != null; at = at.InnerException)
            {
                name.Append(name.Length > 0 ? " < " : "").Append(at.GetType().Name);
                if (at is SessionException session)
                {
                    name.Append(' ').Append(session.Error);
                }
                else if (at is RequestFailedException request)
                {
                    name.Append(' ').Append(request.ErrorCode);
                }
            }
            return name.ToString();
        }

        private static PrivateGameProblem OfSession(SessionException error)
        {
            switch (error.Error)
            {
                case SessionError.SessionNotFound:
                case SessionError.SessionDeleted:
                case SessionError.InvalidParameter:
                    return PrivateGameProblem.WrongCode;
                case SessionError.RateLimitExceeded:
                    return PrivateGameProblem.TooManyTries;
                case SessionError.Unknown:
                    return Full.IsMatch(error.Message ?? "") ? PrivateGameProblem.Full :
                        BadCode.IsMatch(error.Message ?? "") ? PrivateGameProblem.WrongCode : PrivateGameProblem.Unknown;
                default:
                    return PrivateGameProblem.Unknown;
            }
        }

        private static PrivateGameProblem OfRequest(int code)
        {
            switch (code)
            {
                case CommonErrorCodes.TransportError:
                case CommonErrorCodes.Timeout:
                    return PrivateGameProblem.NoInternet;
                case CommonErrorCodes.TooManyRequests:
                    return PrivateGameProblem.TooManyTries;
                default:
                    return PrivateGameProblem.Unknown;
            }
        }

        public static string TextOf(PrivateGameProblem problem)
        {
            switch (problem)
            {
                case PrivateGameProblem.None:
                    return "";
                case PrivateGameProblem.NotSetUp:
                    return "Online play is not set up in this build.";
                case PrivateGameProblem.NoInternet:
                    return "No internet connection. Check it and try again, or play solo.";
                case PrivateGameProblem.WrongCode:
                    return "There is no game with this code. Check the code, and ask your friend if the game is still open.";
                case PrivateGameProblem.Full:
                    return "This game already has two players. Ask the host to make room, or play solo.";
                case PrivateGameProblem.OtherVersion:
                    return "You and your friend have different versions of the game. Get the same one, then try again.";
                case PrivateGameProblem.NoAnswer:
                    return "Your friend’s game did not answer. Ask if it is still open, then try again.";
                case PrivateGameProblem.TooManyTries:
                    return "Too many tries in a short time. Wait a minute, then try again.";
                default:
                    return "Could not connect. Try again in a moment, or play solo.";
            }
        }

        public static string TextOf(InviteProblem problem)
        {
            switch (problem)
            {
                case InviteProblem.None:
                    return "";
                case InviteProblem.OtherBuild:
                    return TextOf(PrivateGameProblem.OtherVersion);
                case InviteProblem.OtherEnvironment:
                    return "This code comes from another test environment. Both of you need the same download of the game.";
                default:
                    return "There is no game code to paste. Ask your friend to choose Copy code and send you that.";
            }
        }
    }
}
