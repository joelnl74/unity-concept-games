using UnityEngine;

namespace ConceptGames.FourMages
{
    /// <summary>The picture of one skeleton or dummy, with the mark and the warning.</summary>
    public sealed class EnemyView : MonoBehaviour
    {
        private const float SmallestStep = 0.005f;
        private const float MarkBesideSign = -0.75f;
        private const float SignBelowMark = -0.3f;
        private const float RearShade = 0.7f;

        /// <summary>The iron of the boss and that of a warrior in front of it are the same grey.</summary>
        private const float BossShade = 0.72f;
        private const float ShadePerSecond = 3f;

        /// <summary>A full flash turns the iron of the boss pinkish white.</summary>
        private const float BossHurtShare = 0.3f;

        [SerializeField] private SpriteRenderer body;
        [SerializeField, Tooltip("Red on the floor, and only on while an attack is about to land.")]
        private SpriteRenderer warning;
        [SerializeField, Tooltip("The red sign above it, at the same time.")]
        private SpriteRenderer warningSign;
        [SerializeField, Tooltip("The edge of the warning once more, over the figures that stand in front of it.")]
        private SpriteRenderer warningLine;
        [SerializeField, Tooltip("The shape and colour of the element.")]
        private SpriteRenderer mark;
        [SerializeField, Tooltip("In the colour of the mage who placed the mark. It runs out with the mark.")]
        private SpriteRenderer markBar;

        [SerializeField, Tooltip("How light falls on a skeleton.")]
        private Material lit;
        [SerializeField, Tooltip("The same for the boss. Its iron is easily burnt out in one place and dull in another, so it stays between closer limits.")]
        private Material litBoss;

        private LookConfig look;
        private float markHeight;
        private EnemyKind kind;
        private Vector2 facing = Vector2.down;
        private float walkOffset;
        private float warnedFor;
        private float shade = 1f;

        public void Init(LookConfig lookConfig, float clockOffset)
        {
            look = lookConfig;
            walkOffset = clockOffset;
        }

        public SpriteRenderer Body => body;

        /// <summary>Called when a new enemy takes this place.</summary>
        public void Begin(EnemyKind newKind)
        {
            kind = newKind;
            shade = 1f;
            body.sharedMaterial = kind == EnemyKind.Boss ? litBoss : lit;
            if (kind == EnemyKind.Dummy)
            {
                PlaceSigns(look.DummyMarkHeight);
                return;
            }
            EnemyLook own = look.OfEnemy(kind);
            warning.sprite = own.Warning;
            warningLine.sprite = own.WarningLine;
            PlaceSigns(own.MarkHeight);
        }

        /// <param name="markShare">How much of its time the mark has left, 0 to 1.</param>
        /// <param name="showsMark">Off for an enemy whose neighbour already shows the same mark.</param>
        /// <param name="showsSign">Off when a neighbour that is about to hit already shows the red sign.</param>
        /// <param name="signAside">How far the signs above it move to the side, metres.</param>
        /// <param name="isBehindOther">Another skeleton, or your own hero for the boss, stands in front: one step darker, so that they are not one shape.</param>
        public void Show(in Enemy enemy, float blend, float markShare, bool showsMark, bool showsSign, bool isBehindOther, float signAside)
        {
            transform.localPosition = Vector2.Lerp(enemy.PreviousPosition, enemy.Position, blend);
            bool isWarning = enemy.WarningSeconds > 0f;
            warnedFor = isWarning ? warnedFor + Time.deltaTime : 0f;
            ShowBody(enemy, isWarning);
            Color shown = ColourOf(enemy);
            float wanted = !isBehindOther ? 1f : enemy.Kind == EnemyKind.Boss ? BossShade : RearShade;
            shade = Mathf.MoveTowards(shade, wanted, ShadePerSecond * Time.deltaTime);
            body.color = new Color(shown.r * shade, shown.g * shade, shown.b * shade, shown.a);
            // The others have their own red area on the floor
            warning.enabled = isWarning && enemy.IsWalker;
            // The mark steps aside, so that neither covers the other
            MoveMark(signAside + (isWarning && showsSign ? MarkBesideSign : 0f));
            warningSign.transform.localPosition = new Vector3(signAside, markHeight + SignBelowMark);
            warningSign.enabled = isWarning && showsSign;
            warningLine.enabled = isWarning && enemy.IsWalker;
            mark.enabled = showsMark;
            markBar.enabled = showsMark;
            if (showsMark)
            {
                mark.sprite = look.MarkOf(enemy.Mark.Element);
                markBar.sprite = look.MarkBar.At(1f - markShare);
                markBar.color = look.OfPlayer(enemy.Mark.OwnerSlot);
            }
        }

        private void PlaceSigns(float height)
        {
            markHeight = height;
            warningSign.transform.localPosition = new Vector3(0f, height + SignBelowMark);
        }

        private void MoveMark(float aside)
        {
            mark.transform.localPosition = new Vector3(aside, markHeight);
            markBar.transform.localPosition = new Vector3(aside, markHeight - 0.5f);
        }

        private Color ColourOf(in Enemy enemy)
        {
            if (enemy.HurtSeconds > 0f)
            {
                return enemy.Kind == EnemyKind.Boss ? Color.Lerp(look.Boss, look.Hurt, BossHurtShare) : look.Hurt;
            }
            Color own = enemy.IsDummy ? look.Dummy : enemy.Kind == EnemyKind.Boss ? look.Boss : look.Skeleton;
            // The iron of the boss turns pink with a tint. The sign above it is enough.
            bool isTinted = enemy.Mark.IsActive && enemy.Kind != EnemyKind.Boss;
            return isTinted ? Color.Lerp(own, look.OfElement(enemy.Mark.Element), look.MarkTint) : own;
        }

        private void ShowBody(in Enemy enemy, bool isWarning)
        {
            if (enemy.IsDummy)
            {
                body.sprite = look.DummySprite;
                return;
            }
            Vector2 step = enemy.Position - enemy.PreviousPosition;
            bool isWalking = step.sqrMagnitude > SmallestStep * SmallestStep;
            // A skeleton that is pushed back keeps looking where it was going
            if (isWalking && enemy.PushVelocity.sqrMagnitude < 1f)
            {
                facing = step;
            }
            if (isWarning && !enemy.IsWalker)
            {
                facing = enemy.AimDirection;
            }
            body.sprite = PickPose(enemy, isWarning, isWalking);
        }

        private Sprite PickPose(in Enemy enemy, bool isWarning, bool isWalking)
        {
            WalkSheet sheet = look.OfEnemy(kind).Sheet;
            if (isWarning)
            {
                return enemy.Act == EnemyAct.Call ? sheet.PickCalling(facing, warnedFor) : sheet.PickWarning(facing, warnedFor);
            }
            if (enemy.StrikeSeconds > 0f)
            {
                return sheet.PickStriking(facing, 1f - enemy.StrikeSeconds / EnemyCrowd.StrikeSeconds);
            }
            if (enemy.HurtSeconds > 0f && sheet.HasHit)
            {
                return sheet.PickHit(facing);
            }
            return sheet.Pick(facing, isWalking, Time.time + walkOffset);
        }
    }
}
