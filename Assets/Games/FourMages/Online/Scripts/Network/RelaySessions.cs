using System;
using System.Threading;
using System.Threading.Tasks;
using Unity.Scripting.LifecycleManagement;
using Unity.Services.Authentication;
using Unity.Services.Core;
using Unity.Services.Core.Environments;
using Unity.Services.Lobbies;
using Unity.Services.Multiplayer;
using UnityEngine;

namespace ConceptGames.FourMages.Online
{
    /// <summary>
    /// Private parties through Unity Relay, found by a code. The services start, and the player is signed in
    /// without a name, only when a party is made or joined. Codes, tokens and player ids are never logged.
    /// </summary>
    internal sealed partial class RelaySessions
    {
        /// <summary>The service answers this question once a second for each player.</summary>
        private const float LookUpSeconds = 1.1f;

        /// <summary>
        /// The host counts the players itself. Spare places let somebody whose game crashed back in at once: the
        /// service only notices after a while that the old one is gone.
        /// </summary>
        private const int SpareSeats = 2;

        // The services refuse a second session with a name they have seen, and live longer than this object
        [AutoStaticsCleanup] private static int sessionsOpened;
        [AutoStaticsCleanup] private static Task closing = Task.CompletedTask;

        private readonly OnlineConfig config;
        private readonly SessionStarter starter;
        private readonly string profile;
        private ISession session;

        public RelaySessions(OnlineConfig config, SessionStarter starter, string profileEnding)
        {
            this.config = config;
            this.starter = starter;
            profile = "fm_" + config.EnvironmentName + profileEnding;
        }

        /// <summary>Returns the code that friends type.</summary>
        public async Task<string> HostAsync(CancellationToken cancel)
        {
            await SignInAsync(cancel);
            session = await OpenAsync(cancel);
            await CloseIfCancelledAsync(cancel);
            return session.Code;
        }

        public async Task JoinAsync(string code, CancellationToken cancel)
        {
            await SignInAsync(cancel);
            session = await EnterAsync(code, cancel);
            await CloseIfCancelledAsync(cancel);
        }

        public Task CloseAsync()
        {
            ISession active = session;
            session = null;
            if (active != null)
            {
                closing = EndAsync(active);
            }
            return closing;
        }

        private static string NewSessionType() => "party" + ++sessionsOpened;

        private async Task<ISession> OpenAsync(CancellationToken cancel)
        {
            SessionOptions options = new SessionOptions
            {
                Type = NewSessionType(), MaxPlayers = Battle.PartySize + SpareSeats, IsPrivate = true
            }.WithRelayNetwork().WithNetworkHandler(starter.ForNewSession());
            return await MultiplayerService.Instance.CreateSessionAsync(options, cancel);
        }

        private async Task<ISession> EnterAsync(string code, CancellationToken cancel)
        {
            try
            {
                JoinSessionOptions options = new JoinSessionOptions { Type = NewSessionType() }.WithNetworkHandler(starter.ForNewSession());
                return await MultiplayerService.Instance.JoinSessionByCodeAsync(code, options, cancel);
            }
            catch (SessionException error) when (error.Error == SessionError.SessionConflict)
            {
                return await ComeBackAsync(code, cancel) ?? throw error;
            }
        }

        /// <summary>This player is still in that session, from a game that crashed.</summary>
        private async Task<ISession> ComeBackAsync(string code, CancellationToken cancel)
        {
            foreach (string id in await LobbyService.Instance.GetJoinedLobbiesAsync())
            {
                var lobby = await LobbyService.Instance.GetLobbyAsync(id);
                // Before the next one, and also before coming back: that asks the same question again
                await Task.Delay(TimeSpan.FromSeconds(LookUpSeconds), cancel);
                if (string.Equals(lobby.LobbyCode, code, StringComparison.OrdinalIgnoreCase))
                {
                    ReconnectSessionOptions options = new ReconnectSessionOptions { Type = NewSessionType() }.WithNetworkHandler(starter.ForNewSession());
                    return await MultiplayerService.Instance.ReconnectToSessionAsync(id, options, cancel);
                }
            }
            return null;
        }

        private async Task SignInAsync(CancellationToken cancel)
        {
            bool isAutomatedTest = Application.isEditor && Application.isBatchMode;
            if (isAutomatedTest || string.IsNullOrEmpty(Application.cloudProjectId))
            {
                throw new OnlineException(OnlineFault.NotSetUp);
            }
            await closing;
            cancel.ThrowIfCancellationRequested();
            if (UnityServices.State == ServicesInitializationState.Uninitialized)
            {
                var options = new InitializationOptions();
                options.SetEnvironmentName(config.EnvironmentName);
                options.SetProfile(profile);
                await UnityServices.InitializeAsync(options);
            }
            if (!AuthenticationService.Instance.IsSignedIn)
            {
                await AuthenticationService.Instance.SignInAnonymouslyAsync();
            }
            cancel.ThrowIfCancellationRequested();
        }

        private async Task CloseIfCancelledAsync(CancellationToken cancel)
        {
            if (cancel.IsCancellationRequested)
            {
                await CloseAsync();
                cancel.ThrowIfCancellationRequested();
            }
        }

        private static async Task EndAsync(ISession active)
        {
            try
            {
                await (active.IsHost ? active.AsHost().DeleteAsync() : active.LeaveAsync());
            }
            catch (Exception error)
            {
                // The host was quicker, or there is no internet. The service closes an empty session by itself.
                Debug.Log("The online session had ended already: " + OnlineFaults.NameOf(error));
            }
        }
    }
}
