using System;
using System.Collections.Generic;
using System.Globalization;
using System.Reflection;
using UnityEditor;
using UnityEngine;

namespace OrangutanSandbox.EditorTools
{
    /// <summary>
    /// Numbers that cannot be right: not a number, outside the [Min] or [Range] of their field, a list with too few entries,
    /// or two that contradict each other. The Inspector only applies [Min] and [Range] to what is typed into it, not to
    /// what a merge or a script leaves behind.
    /// </summary>
    public static class ValueChecks
    {
        private const float Slack = 1e-4f;

        /// <summary>The first may not be more than the second. A test makes sure that both still exist.</summary>
        internal static readonly (Type type, string low, string high)[] Orders =
        {
            (typeof(ChaseCameraConfig), "MousePitch.x", "MousePitch.y"),
            (typeof(ChaseCameraConfig), "SpeedWidenRange.x", "SpeedWidenRange.y"),
            (typeof(ChaseCameraConfig), "LeadPitch.x", "LeadPitch.y"),
            (typeof(ChaseCameraConfig), "MousePitch.x", "RestPitch"),
            (typeof(ChaseCameraConfig), "RestPitch", "MousePitch.y"),
            (typeof(ChaseCameraConfig), "MousePitch.x", "RestPitchDriving"),
            (typeof(ChaseCameraConfig), "RestPitchDriving", "MousePitch.y"),
            (typeof(FeedbackConfig), "Shake.x", "Shake.y"),
            (typeof(GolfCartConfig), "ReverseSpeed", "TopSpeed"),
            (typeof(GolfCartConfig), "SteerFast", "SteerSlow"),
            (typeof(GolfCartConfig), "HandbrakeGrip", "RearGrip"),
            (typeof(GolfCartConfig), "CruiseMinStart", "CruiseTopSpeed"),
            (typeof(GullConfig), "SnackEvery.x", "SnackEvery.y"),
            (typeof(GullConfig), "BedTime.x", "BedTime.y"),
            (typeof(GullConfig), "WakeTime.x", "WakeTime.y"),
            (typeof(GullConfig), "SleepScare", "SleepRunScare"),
            (typeof(MotionConfig), "spineAirExtra", "spineMaxExtra"),
            (typeof(MotionConfig), "spineReachExtra", "spineMaxExtra"),
            (typeof(MotionConfig), "fourSpineExtra", "spineMaxExtra"),
            (typeof(OrangutanTuning), "HardImpact", "TumbleImpact"),
            (typeof(OrangutanTuning), "ReachSpeedBackswing", "ReachSpeed"),
            (typeof(OrangutanTuning), "ReachSpeed", "ReachSpeedTimed"),
            (typeof(OrangutanTuning), "ThrowHeavy", "ThrowLight"),
            (typeof(PropDefinition), "MinHit", "DustHit"),
            (typeof(SandboxRules), "QuietLanding", "ScaryLanding"),
            (typeof(TownspersonConfig), "TooClose", "SightRange"),
            (typeof(TownNightConfig), "leaveWithin.x", "leaveWithin.y"),
            (typeof(TownNightConfig), "returnWithin.x", "returnWithin.y"),
            (typeof(TownNightConfig), "doorGap", "streetGap"),
            (typeof(PlayArea), "bottom", "top"),
            (typeof(SandboxLife), "salmonEvery.x", "salmonEvery.y"),
            (typeof(SandboxLife), "salmonX.x", "salmonX.y"),
            (typeof(SandboxLife), "salmonZ.x", "salmonZ.y"),
            (typeof(TargetHighlight), "sizeRange.x", "sizeRange.y"),
        };

        /// <summary>Lists that the code reads by number: left and right, or four wheels.</summary>
        internal static readonly (Type type, string list, int count)[] Counts =
        {
            (typeof(GolfCart), "wheels", 4),
            (typeof(OrangutanPose), "upperArmParts", 2),
            (typeof(OrangutanPose), "forearmParts", 2),
            (typeof(OrangutanPose), "thighParts", 2),
            (typeof(OrangutanPose), "shinParts", 2),
            (typeof(OrangutanPose), "handParts", 2),
            (typeof(OrangutanPose), "handOpenParts", 2),
            (typeof(OrangutanPose), "footParts", 2),
            (typeof(TownspersonPose), "arms", 2),
            (typeof(TownspersonPose), "forearms", 2),
            (typeof(TownspersonPose), "palms", 2),
            (typeof(TownspersonPose), "legs", 2),
            (typeof(TownspersonPose), "shins", 2),
            (typeof(TownspersonPose), "faces", 4),
            (typeof(Gull), "wings", 2),
            (typeof(Gull), "tips", 2),
        };

        public static void Check(GameObject root, List<Finding> found, string asset = null)
        {
            foreach (MonoBehaviour component in root.GetComponentsInChildren<MonoBehaviour>(true))
            {
                if (component == null || !ReferenceChecks.IsOwn(component.GetType()))
                {
                    continue;
                }
                foreach ((string field, string problem, string fix) in Wrong(component))
                {
                    found.Add(Finding.On(component, FindingSeverity.Error, field, problem, fix, asset));
                }
            }
        }

        public static void Check(ScriptableObject config, List<Finding> found, string asset = null)
        {
            foreach ((string field, string problem, string fix) in Wrong(config))
            {
                found.Add(Finding.On(config, config.GetType().Name, FindingSeverity.Error, field, problem, fix, asset));
            }
        }

        private static IEnumerable<(string field, string problem, string fix)> Wrong(UnityEngine.Object target)
        {
            Type type = target.GetType();
            using (SerializedObject values = new SerializedObject(target))
            {
                foreach (SerializedProperty property in SerializedFields.All(values))
                {
                    string label = SerializedFields.Label(property.propertyPath);
                    if (!IsFinite(property))
                    {
                        yield return (label, "it is not a finite number.", "type a normal number.");
                    }
                    else if (OutsideLimits(property, type) is string limits)
                    {
                        yield return (label, Text(NumberIn(property)) + " is outside what is allowed, " + limits + ".", "choose a value inside it.");
                    }
                }
                foreach ((Type owner, string low, string high) in Orders)
                {
                    if (owner != type)
                    {
                        continue;
                    }
                    float least = NumberIn(values.FindProperty(low)), most = NumberIn(values.FindProperty(high));
                    if (least > most + Slack)
                    {
                        yield return (SerializedFields.Label(low), Text(least) + " is more than " + SerializedFields.Label(high) + ", " + Text(most) + ".", "lower this one or raise the other.");
                    }
                }
                foreach ((Type owner, string list, int count) in Counts)
                {
                    int size = owner == type ? values.FindProperty(list)?.arraySize ?? count : count;
                    if (size != count)
                    {
                        yield return (SerializedFields.Label(list), "it has " + size + " entries.", "it needs exactly " + count + ", in the order given in its tooltip.");
                    }
                }
            }
        }

        private static string OutsideLimits(SerializedProperty property, Type type)
        {
            if (property.propertyType != SerializedPropertyType.Float && property.propertyType != SerializedPropertyType.Integer)
            {
                return null;
            }
            FieldInfo field = SerializedFields.FieldOf(type, property.propertyPath);
            if (field == null)
            {
                return null;
            }
            float value = NumberIn(property);
            RangeAttribute range = field.GetCustomAttribute<RangeAttribute>();
            if (range != null && (value < range.min - Slack || value > range.max + Slack))
            {
                return Text(range.min) + " to " + Text(range.max);
            }
            MinAttribute least = field.GetCustomAttribute<MinAttribute>();
            return least != null && value < least.min - Slack ? "at least " + Text(least.min) : null;
        }

        /// <summary>NaN when there is no such number; that never counts as more than anything.</summary>
        private static float NumberIn(SerializedProperty property)
        {
            return property == null ? float.NaN
                : property.propertyType == SerializedPropertyType.Float ? property.floatValue
                : property.propertyType == SerializedPropertyType.Integer ? property.longValue : float.NaN;
        }

        private static bool IsFinite(SerializedProperty property)
        {
            switch (property.propertyType)
            {
                case SerializedPropertyType.Float: return IsFinite(property.floatValue);
                case SerializedPropertyType.Vector2: return IsFinite(property.vector2Value.x + property.vector2Value.y);
                case SerializedPropertyType.Vector3: return IsFinite(property.vector3Value.x + property.vector3Value.y + property.vector3Value.z);
                case SerializedPropertyType.Vector4: return IsFinite(property.vector4Value.x + property.vector4Value.y + property.vector4Value.z + property.vector4Value.w);
                case SerializedPropertyType.Color: return IsFinite(property.colorValue.r + property.colorValue.g + property.colorValue.b + property.colorValue.a);
                default: return true;
            }
        }

        private static bool IsFinite(float value)
        {
            return !float.IsNaN(value) && !float.IsInfinity(value);
        }

        private static string Text(float value)
        {
            return value.ToString("0.###", CultureInfo.InvariantCulture);
        }
    }
}
