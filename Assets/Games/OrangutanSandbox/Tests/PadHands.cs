using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;

namespace OrangutanSandbox.Tests
{
    public sealed class PadHands : TestHands
    {
        private readonly UnityEngine.InputSystem.Gamepad pad;

        public PadHands(InputStage stage, UnityEngine.InputSystem.Gamepad pad) : base(stage)
        {
            this.pad = pad;
        }

        public override PromptDevice Family => PromptDevice.Generic;

        public override void Move(Vector2 to) => Stage.Tilt(pad.leftStick, to);

        public override void Turn(float degrees) => Stage.Tilt(pad.rightStick, new Vector2(Mathf.Clamp(degrees / 25f, -1f, 1f), 0f));

        public override void Drive(float gas, float turn)
        {
            Stage.Pull(pad.rightTrigger, Mathf.Max(0f, gas));
            Stage.Pull(pad.leftTrigger, Mathf.Max(0f, -gas));
            Stage.Tilt(pad.leftStick, new Vector2(turn, 0f));
        }

        public override void Handbrake(bool isOn)
        {
            if (isOn)
            {
                Stage.Down(pad.leftShoulder);
            }
            else
            {
                Stage.Up(pad.leftShoulder);
            }
        }

        public override IEnumerator Traverse() => Stage.Tap(pad.buttonSouth);

        public override IEnumerator Drop() => Stage.Tap(pad.buttonEast);

        public override IEnumerator Interact() => Stage.Tap(pad.buttonWest);

        public override IEnumerator Use() => Stage.Tap(pad.rightTrigger);

        public override IEnumerator CallCart() => Stage.Tap(pad.buttonNorth);

        public override IEnumerator Pause() => Stage.Tap(pad.startButton);
    }
}
