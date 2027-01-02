using System;
using System.Text;
using System.Text.RegularExpressions;
using Unity.Services.Core;
using Unity.Services.Lobbies;
using Unity.Services.Multiplayer;

namespace ConceptGames.FourMages.Online
{
    /// <summary>Finds out what an error of the services means for a player.</summary>
    public static class OnlineFaults
    {
        public static OnlineFault Of(Exception error, bool isOffline)
        {
            for (Exception at = error; at != null; at = at.InnerException)
            {
                if (at is OnlineException own)
                {
                    return own.Fault;
                }
            }
            if (isOffline)
            {
                return OnlineFault.NoInternet;
            }
            for (Exception at = error; at != null; at = at.InnerException)
            {
                OnlineFault found = at switch
                {
                    SessionException session => OfSession(session),
                    RequestFailedException request => OfRequest(request.ErrorCode),
                    _ => OnlineFault.Unknown
                };
                if (found != OnlineFault.Unknown)
                {
                    return found;
                }
            }
            return OnlineFault.Unknown;
        }

        /// <summary>What the services call it, for the log. Never their text: it may name the code or a player.</summary>
        public static string NameOf(Exception error)
        {
            var name = new StringBuilder();
            for (Exception at = error; at != null; at = at.InnerException)
            {
                name.Append(name.Length > 0 ? " < " : string.Empty).Append(at.GetType().Name);
                if (at is SessionException session)
                {
                    name.Append(' ').Append(session.Error);
                }
                else if (at is RequestFailedException request)
                {
                    name.Append(' ').Append(request.ErrorCode);
                }
                else if (at is OnlineException own)
                {
                    name.Append(' ').Append(own.Fault);
                }
            }
            return name.ToString();
        }

        private static OnlineFault OfSession(SessionException error)
        {
            switch (error.Error)
            {
                case SessionError.SessionNotFound:
                case SessionError.SessionDeleted:
                case SessionError.InvalidParameter:
                    return OnlineFault.WrongCode;
                case SessionError.RateLimitExceeded:
                    return OnlineFault.TooManyTries;
                case SessionError.Unknown:
                    // The service names these two only in its text; its error number for them is "unknown"
                    return Mentions(error, "full") ? OnlineFault.Full : Mentions(error, "code") ? OnlineFault.WrongCode : OnlineFault.Unknown;
                default:
                    return OnlineFault.Unknown;
            }
        }

        private static OnlineFault OfRequest(int code)
        {
            switch (code)
            {
                case CommonErrorCodes.TransportError:
                case CommonErrorCodes.Timeout:
                    return OnlineFault.NoInternet;
                case CommonErrorCodes.TooManyRequests:
                case (int)LobbyExceptionReason.RateLimited:
                    return OnlineFault.TooManyTries;
                default:
                    return OnlineFault.Unknown;
            }
        }

        private static bool Mentions(Exception error, string word)
        {
            return Regex.IsMatch(error.Message ?? string.Empty, $@"\b{word}\b", RegexOptions.IgnoreCase);
        }
    }
}
