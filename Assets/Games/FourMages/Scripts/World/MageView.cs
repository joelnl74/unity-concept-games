using UnityEngine;

namespace ConceptGames.FourMages
{
    /// <summary>The picture of one mage in the robe of the player, with the typed elements and, for your own mage, the white arrow.</summary>
    public sealed class MageView : MonoBehaviour
    {
        private const float HiddenStrength = 0.45f;

        [SerializeField, Tooltip("Turns on its side when the mage falls.")]
        private Transform figure;
        [SerializeField] private SpriteRenderer body;
        [SerializeField, Tooltip("Points to where the mage aims.")]
        private Transform staff;
        [SerializeField, Tooltip("Only above your own mage.")]
        private GameObject ownArrow;
        [SerializeField] private SpriteRenderer firstRune;
        [SerializeField] private SpriteRenderer secondRune;
        [SerializeField, Tooltip("Grows while a friend helps this mage up.")]
        private Transform reviveDisc;

        private LookConfig look;
        private WalkSheet sheet;
        private float walkOffset;

        public void Init(LookConfig lookConfig, int slot, bool isOwn)
        {
            look = lookConfig;
            sheet = look.MageSheet(slot);
            walkOffset = slot * 0.13f;
            ownArrow.SetActive(isOwn);
        }

        /// <param name="blend">How far between the last two steps of the fight, 0 to 1.</param>
        public void Show(Mage mage, float blend)
        {
            transform.localPosition = Vector2.Lerp(mage.PreviousPosition, mage.Position, blend);
            figure.localRotation = Quaternion.Euler(0f, 0f, mage.IsDown ? 90f : 0f);
            bool isFaint = mage.IsDown || mage.IsHidden || mage.IsDodging;
            body.color = new Color(1f, 1f, 1f, isFaint ? HiddenStrength : 1f);
            Vector2 toAim = mage.AimPoint - mage.Position;
            bool isWalking = mage.Position != mage.PreviousPosition;
            body.sprite = sheet.Pick(mage.IsDown ? Vector2.down : toAim, isWalking, Time.time + walkOffset);
            staff.localRotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(toAim.y, toAim.x) * Mathf.Rad2Deg);
            staff.gameObject.SetActive(!mage.IsDown);
            ShowRune(firstRune, mage.RuneCount > 0, mage.FirstRune);
            ShowRune(secondRune, mage.RuneCount > 1, mage.SecondRune);
            reviveDisc.localScale = Vector3.one * (mage.IsDown ? mage.RevivedShare * 2f : 0f);
        }

        private void ShowRune(SpriteRenderer rune, bool isTyped, Element element)
        {
            rune.enabled = isTyped;
            if (isTyped)
            {
                rune.sprite = look.ShapeOf(element);
            }
        }
    }
}
