using System;
using UnityEngine;

namespace OrangutanSandbox
{
    /// <summary>
    /// What one player chose for their devices: speeds, invert, hold or toggle, rumble. Saved at once. Speeds multiply the
    /// ones in <see cref="PlayerInputConfig"/>, so 1 is as delivered.
    /// </summary>
    public sealed class InputOptions
    {
        public const float SlowestSpeed = 0.2f, FastestSpeed = 3f;
        public const string DefaultStore = "osb.input.";

        private readonly string store;
        private bool saves = true;
        private Vector2 mouseSpeed;
        private Vector2 stickSpeed;
        private bool invertMouseX;
        private bool invertMouseY;
        private bool invertStickX;
        private bool invertStickY;
        private bool toggleUse;
        private bool toggleHandbrake;
        private KeepMovingMode keepMoving;
        private float rumble;

        /// <summary>"store" is the start of every key in PlayerPrefs. Another player on this machine gets another one.</summary>
        public InputOptions(string store = DefaultStore)
        {
            this.store = store;
            mouseSpeed = new Vector2(LoadSpeed("mouseX"), LoadSpeed("mouseY"));
            stickSpeed = new Vector2(LoadSpeed("stickX"), LoadSpeed("stickY"));
            invertMouseX = LoadSwitch("invertMouseX");
            invertMouseY = LoadSwitch("invertMouseY");
            invertStickX = LoadSwitch("invertStickX");
            invertStickY = LoadSwitch("invertStickY");
            toggleUse = LoadSwitch("toggleUse");
            toggleHandbrake = LoadSwitch("toggleHandbrake");
            keepMoving = (KeepMovingMode)Mathf.Clamp(PlayerPrefs.GetInt(store + "keepMoving", (int)KeepMovingMode.Hold), 0, (int)KeepMovingMode.Off);
            rumble = Mathf.Clamp01(PlayerPrefs.GetFloat(store + "rumble", 1f));
        }

        public event Action Changed;

        public Vector2 MouseSpeed { get => mouseSpeed; set { mouseSpeed = Limit(value); Save("mouseX", mouseSpeed.x); Save("mouseY", mouseSpeed.y); Tell(); } }
        public Vector2 StickSpeed { get => stickSpeed; set { stickSpeed = Limit(value); Save("stickX", stickSpeed.x); Save("stickY", stickSpeed.y); Tell(); } }
        public bool InvertMouseX { get => invertMouseX; set { invertMouseX = value; Save("invertMouseX", value); } }
        public bool InvertMouseY { get => invertMouseY; set { invertMouseY = value; Save("invertMouseY", value); } }
        public bool InvertStickX { get => invertStickX; set { invertStickX = value; Save("invertStickX", value); } }
        public bool InvertStickY { get => invertStickY; set { invertStickY = value; Save("invertStickY", value); } }

        /// <summary>One press starts the leaf blower and the next one stops it.</summary>
        public bool ToggleUse { get => toggleUse; set { toggleUse = value; Save("toggleUse", value); } }

        public bool ToggleHandbrake { get => toggleHandbrake; set { toggleHandbrake = value; Save("toggleHandbrake", value); } }

        /// <summary>What the traverse button does when it stays down on a hold.</summary>
        public KeepMovingMode KeepMoving { get => keepMoving; set { keepMoving = value; Save("keepMoving", (int)value); } }

        /// <summary>0 is off, 1 is as designed.</summary>
        public float Rumble { get => rumble; set { rumble = Mathf.Clamp01(value); Save("rumble", rumble); Tell(); } }

        /// <summary>The same choices as another player's, without saving them again.</summary>
        public void CopyFrom(InputOptions other)
        {
            mouseSpeed = other.mouseSpeed;
            stickSpeed = other.stickSpeed;
            invertMouseX = other.invertMouseX;
            invertMouseY = other.invertMouseY;
            invertStickX = other.invertStickX;
            invertStickY = other.invertStickY;
            toggleUse = other.toggleUse;
            toggleHandbrake = other.toggleHandbrake;
            keepMoving = other.keepMoving;
            rumble = other.rumble;
            Tell();
        }

        /// <summary>From here on changes stay in this object. For tests and for a guest on someone else's machine.</summary>
        public void StopSaving() => saves = false;

        public void ResetLook()
        {
            MouseSpeed = StickSpeed = Vector2.one;
            InvertMouseX = InvertMouseY = InvertStickX = InvertStickY = false;
        }

        public void Reset()
        {
            ResetLook();
            ToggleUse = ToggleHandbrake = false;
            KeepMoving = KeepMovingMode.Hold;
            Rumble = 1f;
        }

        private static Vector2 Limit(Vector2 speed) => new(Limit(speed.x), Limit(speed.y));

        private static float Limit(float speed) => Mathf.Clamp(speed, SlowestSpeed, FastestSpeed);

        private float LoadSpeed(string key) => Limit(PlayerPrefs.GetFloat(store + key, 1f));

        private bool LoadSwitch(string key) => PlayerPrefs.GetInt(store + key, 0) == 1;

        private void Save(string key, float value)
        {
            if (saves)
            {
                PlayerPrefs.SetFloat(store + key, value);
            }
        }

        private void Save(string key, bool value) => Save(key, value ? 1 : 0);

        private void Save(string key, int value)
        {
            if (saves)
            {
                PlayerPrefs.SetInt(store + key, value);
            }
            Tell();
        }

        private void Tell() => Changed?.Invoke();
    }
}
