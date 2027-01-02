using UnityEngine;

namespace ConceptGames.FourMages
{
    /// <summary>The warrior on screen: the pose, the magic around the weapon, the cut through the air and the chain.</summary>
    public sealed class WarriorView : MonoBehaviour
    {
        private const float GuardStart = 0.05f;

        [SerializeField] private WarriorLook pictures;
        [SerializeField, Tooltip("Around the weapon, in the colour of the element.")]
        private SpriteRenderer glow;
        [SerializeField, Tooltip("What the sword leaves in the air.")]
        private SpriteRenderer cut;
        [SerializeField, Tooltip("Repeats between the hand and the hook.")]
        private SpriteRenderer chain;
        [SerializeField] private SpriteRenderer hook;

        private LookConfig look;
        private int slot;
        private float downSince;
        private float guardSince;
        private Color swingColour;

        public WarriorLook Pictures => pictures;

        public void Init(LookConfig lookConfig, int ownerSlot)
        {
            look = lookConfig;
            slot = ownerSlot;
        }

        public void Hide()
        {
            glow.enabled = false;
            cut.enabled = false;
            chain.enabled = false;
            hook.enabled = false;
        }

        /// <summary>Returns the picture of the body.</summary>
        public Sprite Show(Mage warrior, bool isWalking)
        {
            WarriorStance stance = warrior.Warrior;
            downSince = warrior.IsDown ? downSince : Time.time;
            guardSince = stance.IsGuarding ? guardSince : Time.time;
            WarriorPose pose = PickPose(warrior, isWalking, out float elapsed);
            int picture = pictures.Find(pose, warrior.Facing, elapsed);
            Color magic = stance.Charge.HasValue ? look.OfElement(stance.Charge.Value) : stance.HasLight ? look.LightColour : Color.white;
            glow.enabled = (stance.IsCharged || stance.HasLight) && pictures.GlowOf(picture) != null;
            glow.sprite = pictures.GlowOf(picture);
            glow.color = magic;
            swingColour = stance.IsStriking || !warrior.IsCasting ? magic : swingColour;
            ShowCut(warrior, pose, elapsed);
            ShowChain(warrior, pose, elapsed);
            return pictures.BodyOf(slot, picture);
        }

        private WarriorPose PickPose(Mage warrior, bool isWalking, out float elapsed)
        {
            WeaponMove move = warrior.Warrior.Move;
            elapsed = Time.time;
            if (warrior.IsDown)
            {
                elapsed = Time.time - downSince;
                return WarriorPose.Fall;
            }
            if (warrior.IsCasting && move.Weapon != WeaponKind.Shield)
            {
                elapsed = warrior.CastElapsed;
                return move.Weapon switch
                {
                    WeaponKind.Hammer => WarriorPose.Slam,
                    WeaponKind.Chain => WarriorPose.Throw,
                    _ => move.IsAround ? WarriorPose.Spin : WarriorPose.Sweep
                };
            }
            if (warrior.IsGuarding)
            {
                elapsed = Time.time - guardSince + GuardStart;
                return WarriorPose.Guard;
            }
            return isWalking ? WarriorPose.Walk : WarriorPose.Idle;
        }

        private void ShowCut(Mage warrior, WarriorPose pose, float elapsed)
        {
            float share = (elapsed - pictures.CutDelay) / pictures.CutSeconds;
            bool isAround = pose == WarriorPose.Spin;
            cut.enabled = (pose == WarriorPose.Sweep || isAround) && share >= 0f && share < 1f;
            if (cut.enabled)
            {
                cut.sprite = pictures.CutOf(warrior.Facing, isAround).At(share);
                Color shown = swingColour;
                shown.a = shown == Color.white ? pictures.PlainCutStrength : shown.a;
                cut.color = shown;
            }
        }

        /// <summary>Out to the full length and back again.</summary>
        private void ShowChain(Mage warrior, WarriorPose pose, float elapsed)
        {
            float share = (elapsed - pictures.ChainDelay) / pictures.ChainSeconds;
            bool isFlying = pose == WarriorPose.Throw && !warrior.Warrior.Move.IsAround && share > 0f && share < 1f;
            chain.enabled = isFlying;
            hook.enabled = isFlying;
            if (!isFlying)
            {
                return;
            }
            float length = warrior.Warrior.Move.Settings.reach * Mathf.Clamp01(2f - Mathf.Abs(share * 4f - 2f));
            Vector2 facing = warrior.Facing;
            Quaternion turn = Quaternion.Euler(0f, 0f, Vector2.SignedAngle(Vector2.right, facing));
            Vector2 hand = new Vector2(0f, pictures.HandHeight);
            chain.transform.localRotation = turn;
            chain.transform.localPosition = hand + facing * (length * 0.5f);
            chain.size = new Vector2(length, chain.size.y);
            hook.transform.localRotation = turn;
            hook.transform.localPosition = hand + facing * length;
            hook.color = swingColour;
        }
    }
}
