using System;
using System.Threading;
using System.Threading.Tasks;
using OrangutanSandbox.Coop;
using Unity.Netcode;
using Unity.Services.Authentication;
using Unity.Services.Core;
using Unity.Services.Core.Environments;
using Unity.Services.Lobbies;
using Unity.Services.Multiplayer;
using UnityEngine;

namespace Orangutan.Playtest
{
    /// <summary>
    /// Private games over Unity Relay, in the test environment of the config and nowhere else. The services start, and the player is
    /// signed in without a name, only when one of them is asked for. The session belongs to the network manager: whenever that stops, in
    /// the room, in the town or because it broke, the session is closed too.
    /// Codes, tokens and player ids are never written to the log.
    /// </summary>
    public sealed class RelayGames : IPrivateGames
    {
        private const float QuitSeconds = 3f;
        private const float SlowDownSeconds = 3f;
        // The host itself counts the players and says so when it is full. Room to spare in the session lets somebody whose window
        // crashed back in at once: the service only notices after a while that the old one is gone.
        private const int SpareSeats = 2;

        // The services exist once per process, longer than this object.
        private static string startedFor;
        private static int gamesOpened;
        private static Task closing = Task.CompletedTask;

        private readonly NetworkManager manager;
        private readonly CoopSession coop;
        private readonly PlaytestCloudConfig cloud;
        private readonly string profile;
        private readonly SessionLink link;
        private ISession session;

        public RelayGames(NetworkManager manager, CoopSession coop, PlaytestCloudConfig cloud, string profileEnding, float connectSeconds)
        {
            this.manager = manager;
            this.coop = coop;
            this.cloud = cloud;
            profile = profileEnding.Length == 0 ? cloud.TestProfile : cloud.TestProfile + "_" + profileEnding;
            link = new SessionLink(manager, coop, connectSeconds);
        }

        // The services keep a list of open sessions by this name, on this computer only, and refuse a second one with the same. A game that
        // the host deleted before the guest had left it stays in that list for good, so no two games may share a name.
        private static string NewSessionType() => "town" + ++gamesOpened;

        private string Target => Application.cloudProjectId + "/" + cloud.EnvironmentName;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Forget()
        {
            startedFor = null;
            gamesOpened = 0;
            closing = Task.CompletedTask;
        }

        public async Task<string> HostAsync(CancellationToken cancel)
        {
            await SignInAsync(cancel);
            await KeepAsync(await PatientlyAsync(() => OpenAsync(cancel), cancel), cancel);
            return session.Code;
        }

        private async Task<ISession> OpenAsync(CancellationToken cancel)
        {
            var options = new SessionOptions { Type = NewSessionType(), MaxPlayers = coop.Config.MaxPlayers + SpareSeats, IsPrivate = true }
                .WithRelayNetwork().WithNetworkHandler(link);
            return await MultiplayerService.Instance.CreateSessionAsync(options, cancel);
        }

        public async Task JoinAsync(string code, CancellationToken cancel)
        {
            await SignInAsync(cancel);
            await KeepAsync(await PatientlyAsync(() => EnterAsync(code, cancel), cancel), cancel);
        }

        private async Task<ISession> EnterAsync(string code, CancellationToken cancel)
        {
            try
            {
                var options = new JoinSessionOptions { Type = NewSessionType() }.WithNetworkHandler(link);
                return await MultiplayerService.Instance.JoinSessionByCodeAsync(code, options, cancel);
            }
            catch (SessionException error) when (error.Error == SessionError.SessionConflict)
            {
                return await ComeBackAsync(code, cancel) ?? throw error;
            }
        }

        // The service allows only so many questions in a few seconds. Leaving one game and opening the next at once can be too many, which
        // is nothing a player did wrong, so it waits and tries once more before anybody is told.
        private async Task<ISession> PatientlyAsync(Func<Task<ISession>> open, CancellationToken cancel)
        {
            try
            {
                return await open();
            }
            catch (SessionException error) when (error.Error == SessionError.RateLimitExceeded)
            {
                Debug.Log("The online service asked to slow down. Trying once more.");
            }
            await link.StopAsync();
            await Task.Delay(TimeSpan.FromSeconds(SlowDownSeconds), cancel);
            return await open();
        }

        /// <summary>This player is still in that session, from a window that crashed.</summary>
        private async Task<ISession> ComeBackAsync(string code, CancellationToken cancel)
        {
            foreach (string id in await LobbyService.Instance.GetJoinedLobbiesAsync())
            {
                var lobby = await LobbyService.Instance.GetLobbyAsync(id);
                if (string.Equals(lobby.LobbyCode, code, StringComparison.OrdinalIgnoreCase))
                {
                    var options = new ReconnectSessionOptions { Type = NewSessionType() }.WithNetworkHandler(link);
                    return await MultiplayerService.Instance.ReconnectToSessionAsync(id, options, cancel);
                }
            }
            return null;
        }

        private async Task SignInAsync(CancellationToken cancel)
        {
            if (Application.isEditor && Application.isBatchMode)
            {
                throw new PrivateGameException(PrivateGameProblem.NotSetUp);        // no automated test ever reaches the cloud
            }
            await closing;
            cancel.ThrowIfCancellationRequested();
            if (cloud.BlockReason(Application.cloudProjectId) != null)
            {
                throw new PrivateGameException(PrivateGameProblem.NotSetUp);
            }
            if (UnityServices.State == ServicesInitializationState.Uninitialized)
            {
                var options = new InitializationOptions();
                options.SetEnvironmentName(cloud.EnvironmentName);
                options.SetProfile(profile);
                string target = Target;
                await UnityServices.InitializeAsync(options);
                startedFor = target;
            }
            // Somebody else may have started the services for another project or environment. There is no way to ask them which.
            if (UnityServices.State != ServicesInitializationState.Initialized || startedFor != Target || AuthenticationService.Instance.Profile != profile)
            {
                Debug.LogError("The Unity services were not started for the test environment of the playtest config. Online play stays off until the game is started again.");
                throw new PrivateGameException(PrivateGameProblem.NotSetUp);
            }
            cancel.ThrowIfCancellationRequested();
            if (!AuthenticationService.Instance.IsSignedIn)
            {
                await AuthenticationService.Instance.SignInAnonymouslyAsync();
            }
            cancel.ThrowIfCancellationRequested();
        }

        private async Task KeepAsync(ISession opened, CancellationToken cancel)
        {
            session = opened;
            if (manager != null)
            {
                manager.OnClientStopped += OnStopped;
                Application.wantsToQuit += OnWantsToQuit;
            }
            if (cancel.IsCancellationRequested || manager == null || !manager.IsListening)
            {
                await CloseAsync();
                cancel.ThrowIfCancellationRequested();
                throw new PrivateGameException(PrivateGameProblem.NoAnswer);
            }
        }

        private void OnStopped(bool wasHost) => _ = CloseAsync();

        public Task CloseAsync()
        {
            var active = session;
            session = null;
            if (active == null)
            {
                return closing;
            }
            if (manager != null)
            {
                manager.OnClientStopped -= OnStopped;
            }
            Application.wantsToQuit -= OnWantsToQuit;
            closing = EndAsync(active);
            return closing;
        }

        private static async Task EndAsync(ISession active)
        {
            try
            {
                await (active.IsHost ? active.AsHost().DeleteAsync() : active.LeaveAsync());
            }
            catch (SessionException error) when (error.Error == SessionError.SessionNotFound || error.Error == SessionError.SessionDeleted || error.Error == SessionError.NotInLobby)
            {
                // The host was quicker: there is nothing left to leave.
                Debug.Log("The game was gone before this window had left it: " + PrivateGameFault.NameOf(error));
            }
            catch (Exception error)
            {
                // Without internet nobody can be told. The service closes a session that nobody is connected to by itself.
                Debug.LogWarning("The online session was not closed properly: " + PrivateGameFault.NameOf(error));
            }
        }

        // Closing the window would leave the session open for a while, and the friend waiting for it.
        private bool OnWantsToQuit()
        {
            QuitWhenClosed(CloseAsync());
            return false;
        }

        private static async void QuitWhenClosed(Task closed)
        {
            float end = Time.realtimeSinceStartup + QuitSeconds;
            while (!closed.IsCompleted && Time.realtimeSinceStartup < end)
            {
                await Awaitable.NextFrameAsync();
            }
            Application.Quit();
        }
    }
}
