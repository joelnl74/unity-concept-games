using System.Collections;
using UnityEngine;

namespace OrangutanSandbox.Tests
{
    /// <summary>What a player's hands can do, whatever they are holding. Only touches the devices, never the game.</summary>
    public abstract class TestHands
    {
        protected readonly InputStage Stage;

        protected TestHands(InputStage stage)
        {
            Stage = stage;
        }

        public abstract PromptDevice Family { get; }

        public abstract void Move(Vector2 to);

        /// <summary>Turns the view towards something this many degrees to the right. Zero stops.</summary>
        public abstract void Turn(float degrees);

        public abstract void Drive(float gas, float turn);

        public abstract void Handbrake(bool isOn);

        public abstract IEnumerator Traverse();

        public abstract IEnumerator Drop();

        public abstract IEnumerator Interact();

        public abstract IEnumerator Use();

        public abstract IEnumerator CallCart();

        public abstract IEnumerator Pause();
    }
}
