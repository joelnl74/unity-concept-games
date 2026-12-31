using UnityEngine;

namespace OrangutanSandbox
{
    /// <summary>
    /// Brings the hand of an arm that is already posed, such as by a clip, to a place close by. It keeps the elbow and the twist of the
    /// arm as they are and only adds what is missing. LimbIk.Solve on the other hand makes an arm from nothing but its two ends.
    /// </summary>
    public static class ArmReach
    {
        /// <summary>Both turns are of parts that hang straight down at rest.</summary>
        public static void Correct(Vector3 toTarget, float upperLength, float foreLength, ref Quaternion upper, ref Quaternion fore)
        {
            Vector3 upperWay = upper * Vector3.down, foreWay = fore * Vector3.down;
            Vector3 along = (upperWay * upperLength + foreWay * foreLength).normalized, hinge = Vector3.Cross(along, upperWay);
            if (hinge.sqrMagnitude < 1e-8f)
            {
                hinge = upper * Vector3.right;       // straight: it bends like an elbow does
            }
            float length = Mathf.Clamp(toTarget.magnitude, Mathf.Abs(upperLength - foreLength) + 0.05f, upperLength + foreLength - 0.0005f);
            float cos = (upperLength * upperLength + length * length - foreLength * foreLength) / (2f * upperLength * length);
            Vector3 newUpper = Quaternion.AngleAxis(Mathf.Acos(Mathf.Clamp(cos, -1f, 1f)) * Mathf.Rad2Deg, hinge.normalized) * along;
            Vector3 newFore = along * length - newUpper * upperLength;
            Quaternion swing = Quaternion.FromToRotation(along, toTarget);
            upper = swing * Quaternion.FromToRotation(upperWay, newUpper) * upper;
            fore = swing * Quaternion.FromToRotation(foreWay, newFore) * fore;
        }
    }
}
