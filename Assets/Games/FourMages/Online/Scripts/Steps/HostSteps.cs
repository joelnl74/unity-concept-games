using System;
using System.IO;

namespace ConceptGames.FourMages.Online
{
    /// <summary>
    /// The host never waits for anybody. Each step it takes what has arrived from the others, plays the step, and
    /// tells everyone what was in it. What got lost on the way is sent again with the next step.
    /// </summary>
    public sealed class HostSteps : IBattleSteps, IDisposable
    {
        private const int StepsBetweenChecks = 25;
        private const int StepsKept = 512;
        /// <summary>Keeps a message under the size that networks split.</summary>
        private const int LargestMessage = 1000;

        private readonly IPartyLink link;
        private readonly int run;
        private readonly int ownSlot;
        private readonly RemotePlayer[] players = new RemotePlayer[Battle.PartySize];
        private readonly StepRecord[] kept = new StepRecord[StepsKept];
        private readonly MemoryStream buffer = new MemoryStream(2048);
        private readonly BinaryWriter writer;
        private MageCommand own;
        private bool hasCommand;

        /// <param name="run">Tells this run from the last one: a message can be late.</param>
        public HostSteps(IPartyLink link, int run, int ownSlot)
        {
            this.link = link;
            this.run = run;
            this.ownSlot = ownSlot;
            writer = new BinaryWriter(buffer);
            for (int i = 0; i < kept.Length; i++)
            {
                kept[i] = new StepRecord();
            }
            link.Received += OnReceived;
        }

        public void Dispose() => link.Received -= OnReceived;

        /// <summary>From now on this slot belongs to somebody else. The computer plays it until they are in the dungeon.</summary>
        public void Seat(int slot, ulong player) => players[slot] = new RemotePlayer(player);

        public void Leave(ulong player)
        {
            int slot = SlotOf(player);
            if (slot >= 0)
            {
                players[slot] = null;
            }
        }

        public void Offer(in MageCommand command)
        {
            buffer.SetLength(0);
            CommandCodec.Write(writer, command);
            buffer.Position = 0;
            own = CommandCodec.Read(new BinaryReader(buffer));
            hasCommand = true;
        }

        public bool TryStep(BattleRunner runner)
        {
            if (!hasCommand)
            {
                return false;
            }
            hasCommand = false;
            int number = runner.StepCount + 1;
            StepRecord record = kept[number % StepsKept];
            record.People = 1 << ownSlot;
            record.Commands[ownSlot] = own;
            for (int i = 0; i < players.Length; i++)
            {
                if (players[i] != null && players[i].IsPlaying)
                {
                    record.People |= 1 << i;
                    record.Commands[i] = players[i].Take(runner.Battle.Mages[i]);
                }
            }
            runner.Step(record.Commands, record.People);
            record.Checksum = number % StepsBetweenChecks == 0 ? runner.Checksum() : (uint?)null;
            Tell(runner);
            return true;
        }

        private void Tell(BattleRunner runner)
        {
            byte[] state = null;
            foreach (RemotePlayer player in players)
            {
                if (player == null)
                {
                    continue;
                }
                // Somebody who has not answered for ten seconds needs steps that are gone
                if (player.IsPlaying && runner.StepCount - player.StepsSeen >= StepsKept)
                {
                    player.NeedsState = true;
                }
                if (player.NeedsState)
                {
                    state ??= WithRun(runner.Save());
                    link.Send(player.Id, PartyMessage.State, state, true);
                    player.NeedsState = false;
                    player.IsPlaying = true;
                    player.StepsSeen = runner.StepCount;
                    continue;
                }
                if (player.IsPlaying)
                {
                    SendSteps(player, runner.StepCount);
                }
            }
        }

        private void SendSteps(RemotePlayer player, int last)
        {
            buffer.SetLength(0);
            int first = player.StepsSeen + 1;
            writer.Write(run);
            writer.Write(player.PressesSeen);
            writer.Write(first);
            for (int i = first; i <= last && buffer.Length < LargestMessage; i++)
            {
                kept[i % StepsKept].Write(writer);
            }
            link.Send(player.Id, PartyMessage.Steps, buffer.ToArray(), false);
        }

        private void OnReceived(ulong from, PartyMessage about, byte[] message)
        {
            int slot = SlotOf(from);
            bool isForRun = about == PartyMessage.NeedState || about == PartyMessage.Commands;
            if (slot < 0 || !isForRun || BitConverter.ToInt32(message, 0) != run)
            {
                return;
            }
            if (about == PartyMessage.NeedState)
            {
                players[slot].NeedsState = true;
            }
            else
            {
                players[slot].Read(new BinaryReader(new MemoryStream(message, sizeof(int), message.Length - sizeof(int))));
            }
        }

        private byte[] WithRun(byte[] state)
        {
            var message = new byte[sizeof(int) + state.Length];
            BitConverter.GetBytes(run).CopyTo(message, 0);
            state.CopyTo(message, sizeof(int));
            return message;
        }

        private int SlotOf(ulong player) => Array.FindIndex(players, each => each != null && each.Id == player);
    }
}
