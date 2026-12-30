using System.Collections.Generic;
using UnityEngine;

namespace OrangutanSandbox
{
    /// <summary>
    /// Who is playing. Alone that is the orangutan placed in the scene, from the first frame on. In co-op a session calls Share
    /// as soon as the town is loaded, and hands over the orangutan of this window and the one of the other player later.
    /// Nothing here knows about a network.
    /// </summary>
    public partial class SandboxGame
    {
        private readonly List<IOrangutan> everyone = new List<IOrangutan>(2);
        private OrangutanController placed;

        /// <summary>Every orangutan in the town, the one of this window first. Empty while a shared town waits for its players.</summary>
        public IReadOnlyList<IOrangutan> Everyone => everyone;
        /// <summary>Two people play. Pausing then only blocks the input of this window.</summary>
        public bool IsShared { get; private set; }
        /// <summary>Townspeople, the job and everything else that belongs to nobody are decided here. True alone and for the host.</summary>
        public bool DecidesWorld { get; private set; } = true;
        /// <summary>Whether the orangutan of this window may pick things up and take them from people.</summary>
        public bool MayCarry { get; private set; } = true;
        /// <summary>The town is there, but not yet the orangutan of this window.</summary>
        public bool IsWaiting { get; private set; }

        private void StartAlone()
        {
            placed = ape;
            everyone.Add(ape);
        }

        /// <summary>Makes the town ready for two players: the orangutan placed for one steps aside.</summary>
        public void Share(bool decidesWorld)
        {
            IsShared = true;
            DecidesWorld = decidesWorld;
            if (localPlayer != null)
            {
                localPlayer.IsSolo = false;
            }
            StopPlaying();
        }

        /// <summary>Camera, HUD, input and sound of this window follow this orangutan from now on.</summary>
        public void PlayAs(OrangutanController own)
        {
            ape = own;
            ape.Init(this, Cart);
            everyone.Insert(0, ape);
            Feedback.Follow(ape);
            IsWaiting = false;
            Cam.Follow();
            FollowOwn();
        }

        /// <summary>The orangutan of this window is about to go away. Everything keeps a valid one to look at.</summary>
        public void StopPlaying()
        {
            if (ape.State == ApeState.Cart)
            {
                Cart.SetOccupied(false, false);
            }
            everyone.Remove(ape);
            ape = placed;
            ape.gameObject.SetActive(false);
            Feedback.Follow(ape);
            IsWaiting = true;
            FollowOwn();
        }

        private void FollowOwn()
        {
            Hud.Follow(ape, Cam.Cam);
            if (localPlayer != null)
            {
                localPlayer.Follow(ape.Input);
            }
        }

        public void Join(IOrangutan other) => everyone.Add(other);

        public void Leave(IOrangutan other)
        {
            everyone.Remove(other);
            Left?.Invoke(other);
        }

        public bool IsHere(IOrangutan one) => everyone.Contains(one);

        public IOrangutan NearestOrangutan(Vector3 p)
        {
            IOrangutan best = null;
            float bestGap = float.MaxValue;
            for (int i = 0; i < everyone.Count; i++)
            {
                float gap = (everyone[i].transform.position - p).sqrMagnitude;
                if (gap < bestGap)
                {
                    bestGap = gap;
                    best = everyone[i];
                }
            }
            return best;
        }
    }
}
