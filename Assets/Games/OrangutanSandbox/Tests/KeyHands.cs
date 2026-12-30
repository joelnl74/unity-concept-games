using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;

namespace OrangutanSandbox.Tests
{
    public sealed class KeyHands : TestHands
    {
        private readonly Keyboard keys;
        private readonly Mouse mouse;

        public KeyHands(InputStage stage, Keyboard keys, Mouse mouse) : base(stage)
        {
            this.keys = keys;
            this.mouse = mouse;
        }

        public override PromptDevice Family => PromptDevice.KeyboardMouse;

        public override void Move(Vector2 to)
        {
            Hold(keys.wKey, to.y > 0.5f);
            Hold(keys.sKey, to.y < -0.5f);
            Hold(keys.dKey, to.x > 0.5f);
            Hold(keys.aKey, to.x < -0.5f);
        }

        public override void Turn(float degrees)
        {
            if (degrees != 0f)
            {
                Stage.Slide(mouse, new Vector2(Mathf.Clamp(degrees / 0.105f * 0.2f, -60f, 60f), 0f));
            }
        }

        public override void Drive(float gas, float turn) => Move(new Vector2(turn, gas));

        public override void Handbrake(bool isOn) => Hold(keys.leftShiftKey, isOn);

        public override IEnumerator Traverse() => Stage.Tap(keys.spaceKey);

        public override IEnumerator Drop() => Stage.Tap(keys.cKey);

        public override IEnumerator Interact() => Stage.Tap(keys.eKey);

        public override IEnumerator Use() => Stage.Tap(mouse.leftButton);

        public override IEnumerator CallCart() => Stage.Tap(keys.rKey);

        public override IEnumerator Pause() => Stage.Tap(keys.escapeKey);

        private void Hold(ButtonControl key, bool isOn)
        {
            if (isOn)
            {
                Stage.Down(key);
            }
            else
            {
                Stage.Up(key);
            }
        }
    }
}
