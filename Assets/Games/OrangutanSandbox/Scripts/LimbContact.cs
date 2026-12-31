using UnityEngine;

namespace OrangutanSandbox
{
    /// <summary>
    /// The record of one planted hand or foot. Point and normal are kept in the space of the support, so the limb stays
    /// where it was put while the support moves and turns.
    /// </summary>
    public sealed class LimbContact
    {
        bool hasSupport;
        float blendPerSecond;
        Vector3 point, normal, direction;

        /// <summary>Holding on. Off as soon as the limb is released, while Weight still fades.</summary>
        public bool IsPlanted { get; private set; }
        /// <summary>Planted, or on its way off.</summary>
        public bool IsActive => IsPlanted || Weight > 0f;
        public float Weight { get; private set; }
        public Transform Support { get; private set; }
        public HandUse Use { get; private set; }
        public Vector3 Hint { get; set; }
        public float HeelDegrees { get; set; }
        public float MaxStretch { get; private set; }
        /// <summary>Goes up with every planting, so whoever planted it can tell whether it is still theirs.</summary>
        public int Planting { get; private set; }

        public void Plant(in ContactTarget target, float blendSeconds)
        {
            Support = target.Support;
            hasSupport = Support != null;
            point = hasSupport ? Support.InverseTransformPoint(target.Point) : target.Point;
            normal = hasSupport ? Support.InverseTransformDirection(target.Normal) : target.Normal;
            direction = hasSupport ? Support.InverseTransformDirection(target.Direction) : target.Direction;
            Use = target.Use;
            Hint = target.Hint;
            HeelDegrees = target.HeelDegrees;
            MaxStretch = Mathf.Max(1f, target.MaxStretch);
            IsPlanted = true;
            Planting++;
            blendPerSecond = Rate(blendSeconds);
            Weight = blendSeconds > 0f ? 0f : 1f;
        }

        /// <summary>Lets go. The limb returns to the pose underneath within blendSeconds.</summary>
        public void Release(float blendSeconds)
        {
            if (!IsPlanted)
            {
                return;
            }
            IsPlanted = false;
            blendPerSecond = Rate(blendSeconds);
            if (blendSeconds <= 0f)
            {
                Clear();
            }
        }

        /// <summary>Forgets the contact at once, without a blend.</summary>
        public void Clear()
        {
            IsPlanted = false;
            hasSupport = false;
            Support = null;
            Weight = 0f;
        }

        /// <summary>What it stands on or holds has been destroyed or switched off since. There is no place left to ask for.</summary>
        public bool IsSupportGone => hasSupport && (Support == null || !Support.gameObject.activeInHierarchy);

        /// <summary>Moves the blend on. False when there is nothing left to hold: it has faded out or the support is gone.</summary>
        public bool Advance(float seconds)
        {
            if (IsSupportGone)
            {
                Clear();
                return false;
            }
            Weight = Mathf.MoveTowards(Weight, IsPlanted ? 1f : 0f, blendPerSecond * seconds);
            return IsActive;
        }

        /// <summary>The contact in world space at this moment.</summary>
        public void Resolve(out Vector3 worldPoint, out Vector3 worldNormal, out Vector3 worldDirection)
        {
            worldPoint = hasSupport ? Support.TransformPoint(point) : point;
            worldNormal = hasSupport ? Support.TransformDirection(normal) : normal;
            worldDirection = hasSupport ? Support.TransformDirection(direction) : direction;
        }

        static float Rate(float seconds) => seconds > 0f ? 1f / seconds : float.MaxValue;
    }
}
