using UnityEngine;
using UnityEngine.Rendering;

namespace ConceptGames.FourMages
{
    /// <summary>The picture of one mage in the robe of the player, with the typed elements and the ring under your own feet.</summary>
    public sealed class MageView : MonoBehaviour
    {
        private const float HiddenStrength = 0.85f;

        /// <summary>Less than this, and a hero who rolls through a red area turns red and grey itself.</summary>
        private const float DodgingStrength = 0.88f;

        /// <summary>It blinks between this and full while no hit lands.</summary>
        private const float SafeStrength = 0.35f;
        private const float SafeBlinksPerSecond = 4f;
        private const float BeaconFramesPerSecond = 6f;
        private const float PlateBorder = 0.25f;
        private const int ForwardOrder = 24;
        private const float CrowdLineLight = 0.7f;
        private const float WeaponRuneScale = 0.67f;

        [SerializeField, Tooltip("Turns on its side when the mage falls.")]
        private Transform figure;
        [SerializeField] private SpriteRenderer body;
        [SerializeField, Tooltip("The light at the tip of the wand.")]
        private Transform wandLight;
        [SerializeField, Tooltip("Under the feet, in the colour of the player.")]
        private SpriteRenderer ring;
        [SerializeField, Tooltip("Only above your own mage.")]
        private GameObject ownArrow;
        [SerializeField, Tooltip("The typed elements, from left to right.")]
        private SpriteRenderer[] runes;
        [SerializeField, Tooltip("Behind the typed elements, so that nobody takes them for marks on an enemy.")]
        private SpriteRenderer runePlate;
        [SerializeField, Min(0f), Tooltip("Metres between two typed elements of your own mage.")]
        private float runeSpacing = 1f;
        [SerializeField, Min(0f), Tooltip("The same for your friends, who get smaller ones.")]
        private float friendRuneSpacing = 0.75f;
        [SerializeField, Tooltip("Stands above a fallen mage, so that everybody finds it.")]
        private SpriteRenderer beacon;
        [SerializeField, Tooltip("Fills while a friend helps this mage up.")]
        private SpriteRenderer reviveRing;
        [SerializeField, Tooltip("Takes over the pictures when this is a warrior.")]
        private WarriorView warrior;
        [SerializeField, Tooltip("The dodge of a mage. A warrior rolls.")]
        private BlinkView blink;
        [SerializeField, Tooltip("The line around the figure, above everything, while something covers it.")]
        private SpriteRenderer outline;

        [SerializeField, Tooltip("Only the line.")]
        private Material lineOnly;
        [SerializeField, Tooltip("A dim shape in its colour, for a friend behind the boss.")]
        private Material dimmed;
        [SerializeField, Tooltip("The faint figure with its line, for your own mage behind the boss.")]
        private Material filled;

        [SerializeField, Tooltip("The figure and everything it holds. Comes forward when a large effect lies over it.")]
        private SortingGroup standing;

        private LookConfig look;
        private MageSheet sheet;
        private float lastCastTime = float.NegativeInfinity;
        private float walkOffset;
        private bool isOwn;
        private bool isForward;

        public SpriteRenderer Body => body;

        public void Init(LookConfig lookConfig, int slot, bool isOwnMage)
        {
            isOwn = isOwnMage;
            look = lookConfig;
            sheet = look.MageSheet(slot);
            warrior.Init(look, slot);
            warrior.Hide();
            walkOffset = slot * 0.13f;
            ownArrow.SetActive(isOwn);
            ring.sprite = isOwn ? look.OwnRing : look.FriendRing;
            ring.color = look.OfPlayer(slot);
            outline.color = look.OfPlayer(slot);
            beacon.color = look.OfPlayer(slot);
            reviveRing.color = look.OfPlayer(slot);
            runePlate.color = look.OfPlayer(slot);
        }

        /// <param name="blend">How far between the last two steps of the fight, 0 to 1.</param>
        /// <param name="isInCrowd">Skeletons stand in front of it: it gets a light line.</param>
        /// <param name="isBehindBoss">Only its shape shows.</param>
        /// <param name="showsRunes">Off while the box would lie over somebody else.</param>
        /// <param name="boxAside">How far the box with what it typed moves to the side, metres.</param>
        /// <param name="isInEffect">A large effect lies over it: then it stands in front of that.</param>
        public void Show(Mage mage, float blend, bool isBehindBoss, bool isInEffect, bool showsRunes, float boxAside, bool isInCrowd)
        {
            BringForward((isInEffect || isInCrowd) && !isBehindBoss);
            transform.localPosition = Vector2.Lerp(mage.PreviousPosition, mage.Position, blend);
            figure.localRotation = Quaternion.Euler(0f, 0f, mage.IsDown && mage.Warrior == null ? 90f : 0f);
            float strength = mage.IsDown ? 1f : mage.IsHidden ? HiddenStrength : mage.IsDodging ? DodgingStrength
                : mage.IsSafe ? Mathf.Lerp(SafeStrength, 1f, Mathf.PingPong(Time.time * 2f * SafeBlinksPerSecond, 1f)) : 1f;
            body.color = new Color(1f, 1f, 1f, strength);
            Vector2 toAim = mage.AimPoint - mage.Position;
            bool isWalking = mage.Position != mage.PreviousPosition;
            body.sprite = mage.Warrior != null ? warrior.Show(mage, isWalking) : PickPose(mage, toAim, isWalking);
            bool isAway = mage.IsDodging && mage.Warrior == null;
            blink.Show(isAway, transform.localPosition, body.sprite, ring.color);
            body.enabled = !isAway;
            outline.enabled = !isAway && (isBehindBoss || isInCrowd || (isOwn && isInEffect)) && !mage.IsDown;
            outline.sharedMaterial = !isBehindBoss ? lineOnly : isOwn ? filled : dimmed;
            outline.color = isBehindBoss && !isOwn ? ring.color : Color.Lerp(ring.color, Color.white, CrowdLineLight);
            outline.sprite = body.sprite;
            wandLight.localPosition = WandTip.PlaceOf(mage);
            wandLight.gameObject.SetActive(!mage.IsDown && (mage.Warrior == null || mage.Warrior.IsCharged));
            ring.enabled = !mage.IsDown;
            ShowRunes(mage, showsRunes ? mage.RuneCount : 0, boxAside);
            ShowFallen(mage);
        }

        private void BringForward(bool isWanted)
        {
            if (isWanted == isForward)
            {
                return;
            }
            isForward = isWanted;
            // The parts are sorted among themselves only, so the whole group has to move
            standing.sortingOrder = isForward ? ForwardOrder : 0;
        }

        private Sprite PickPose(Mage mage, Vector2 toAim, bool isWalking)
        {
            if (mage.IsDown)
            {
                return sheet.Pick(Vector2.down, false, 0f);
            }
            if (mage.IsCasting)
            {
                lastCastTime = Time.time;
                return sheet.PickCasting(toAim, mage.CastShare);
            }
            return Time.time - lastCastTime < sheet.ReturnSeconds
                ? sheet.PickReturning(toAim)
                : sheet.Pick(toAim, isWalking, Time.time + walkOffset);
        }

        private void ShowRunes(Mage mage, int count, float aside)
        {
            float spacing = isOwn ? runeSpacing : friendRuneSpacing;
            runePlate.enabled = count > 0;
            Vector3 plate = runePlate.transform.localPosition;
            runePlate.transform.localPosition = new Vector3(aside, plate.y, plate.z);
            runePlate.size = new Vector2(mage.RuneCount * spacing + PlateBorder, spacing + PlateBorder);
            for (int i = 0; i < runes.Length; i++)
            {
                bool isTyped = i < count;
                runes[i].enabled = isTyped;
                if (isTyped)
                {
                    runes[i].sprite = mage.Warrior != null ? warrior.Pictures.ShapeOf((WeaponKind)mage.RuneAt(i))
                        : look.MarkOf(mage.RuneAt(i));
                    runes[i].transform.localScale = Vector3.one * (mage.Warrior != null ? WeaponRuneScale : 1f);
                    Vector3 place = runes[i].transform.localPosition;
                    place.x = aside + (i - (mage.RuneCount - 1) * 0.5f) * spacing;
                    runes[i].transform.localPosition = place;
                }
            }
        }

        private void ShowFallen(Mage mage)
        {
            beacon.enabled = mage.IsDown;
            reviveRing.enabled = mage.IsDown;
            if (mage.IsDown)
            {
                beacon.sprite = look.Beacon.Loop(Time.time, BeaconFramesPerSecond);
                reviveRing.sprite = look.ReviveRing.At(mage.RevivedShare);
            }
        }
    }
}
