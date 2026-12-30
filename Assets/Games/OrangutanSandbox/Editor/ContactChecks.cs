using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace OrangutanSandbox.EditorTools
{
    /// <summary>
    /// Checks the holds, climb surfaces and their supports. A part of ProjectCheck. Nothing is ever changed here.
    /// </summary>
    public static class ContactChecks
    {
        private const float HangDrop = 0.85f, ShoulderDrop = 0.45f, SlimBody = 0.22f;
        private const float MaxRise = 6.2f, MaxDrop = 7f;       // the same as for a swing in OrangutanController
        private const float LeastSpan = 0.3f;
        private const string PlacementField = "Placement Id";

        /// <summary>Everything that is switched on in the open scenes.</summary>
        public static List<Finding> CheckAll()
        {
            Grip[] grips = InScene<Grip>();
            ClimbSurface[] surfaces = InScene<ClimbSurface>();
            ContactSupport[] supports = InScene<ContactSupport>();
            List<Finding> found = CheckIdentity(grips, surfaces, supports);
            found.AddRange(CheckPlacement(grips, surfaces, supports));
            found.AddRange(CheckSetup(grips, surfaces, supports));
            found.AddRange(CheckReach(grips));
            return found;
        }

        /// <summary>What can be said about a prefab on its own: a placement ID belongs to the placed copy, and reach to the street.</summary>
        public static void CheckPrefab(GameObject root, string asset, List<Finding> found)
        {
            Grip[] grips = root.GetComponentsInChildren<Grip>(true);
            ClimbSurface[] surfaces = root.GetComponentsInChildren<ClimbSurface>(true);
            ContactSupport[] supports = root.GetComponentsInChildren<ContactSupport>(true);
            found.AddRange(CheckIdentity(grips, surfaces, supports, asset));
            found.AddRange(CheckSetup(grips, surfaces, supports, asset));
        }

        /// <summary>IDs that are used twice.</summary>
        public static List<Finding> CheckIdentity(Grip[] grips, ClimbSurface[] surfaces, ContactSupport[] supports, string asset = null)
        {
            List<Finding> found = new List<Finding>();
            foreach (var same in supports.Where(s => !string.IsNullOrWhiteSpace(s.PlacementId)).GroupBy(s => s.PlacementId).Where(g => g.Count() > 1))
            {
                foreach (ContactSupport support in same.Skip(1))
                {
                    found.Add(Finding.On(support, FindingSeverity.Error, PlacementField, "\"" + same.Key + "\" is also used by " + Finding.PathOf(same.First().transform) + ".", "right-click the component on the copy > Give A New Placement ID.", asset));
                }
            }
            var contacts = grips.Select(g => (id: g.Id, text: g.IdText, where: (Component)g)).Concat(surfaces.Select(s => (id: s.Id, text: s.IdText, where: (Component)s)));
            foreach (var same in contacts.GroupBy(c => c.id).Where(g => g.Count() > 1))
            {
                foreach (var contact in same)
                {
                    found.Add(Finding.On(contact.where, FindingSeverity.Error, "Contact Id", "\"" + contact.text + "\" is also used by " + Finding.PathOf(same.First(c => c.where != contact.where).where.transform) + ".", "give one of them another Contact Id or name.", asset));
                }
            }
            return found;
        }

        /// <summary>Things in the scene without a lasting name of their own.</summary>
        public static List<Finding> CheckPlacement(Grip[] grips, ClimbSurface[] surfaces, ContactSupport[] supports)
        {
            List<Finding> found = new List<Finding>();
            foreach (ContactSupport support in supports)
            {
                if (string.IsNullOrWhiteSpace(support.PlacementId))
                {
                    found.Add(Finding.On(support, FindingSeverity.Error, PlacementField, "it is empty.", "give this placed object a lasting name of its own."));
                }
            }
            // one remark for everything that is loose in the same place, because one support above it is the answer
            var loose = grips.Where(g => g.Support == null).Cast<Component>().Concat(surfaces.Where(s => s.Support == null)).GroupBy(c => c.transform.parent);
            foreach (var together in loose)
            {
                Component first = together.First();
                string problem = together.Count() + " holds or climb surfaces, " + first.name + " first, have no Contact Support above them, so only their own name tells them apart.";
                const string fix = "add a Contact Support with a Placement Id to what they are on.";
                found.Add(together.Key == null ? Finding.On(first, FindingSeverity.Warning, "", problem, fix) : Finding.On(together.Key.gameObject, FindingSeverity.Warning, problem, fix));
            }
            return found;
        }

        /// <summary>Fields that contradict each other.</summary>
        public static List<Finding> CheckSetup(Grip[] grips, ClimbSurface[] surfaces, ContactSupport[] supports, string asset = null)
        {
            List<Finding> found = new List<Finding>();
            foreach (Grip grip in grips)
            {
                if (grip.MarkerCount != 0 && !grip.IsSpan)
                {
                    found.Add(Finding.On(grip, FindingSeverity.Error, "Span Markers", "it has " + grip.MarkerCount + " entries or an empty one.", "none for a single point, or the start and the end of the bar.", asset));
                }
                else if (grip.IsSpan && (grip.End - grip.Start).magnitude < LeastSpan)
                {
                    found.Add(Finding.On(grip, FindingSeverity.Error, "Span Markers", "both are in the same place.", "move them to the two ends of the bar.", asset));
                }
                if (grip.Hands == HandMask.None)
                {
                    found.Add(Finding.On(grip, FindingSeverity.Error, "Hands", "it is empty, so nobody can take it.", "choose Left, Right or Both.", asset));
                }
                if ((grip.Actions & GripActions.Hang) == 0)
                {
                    found.Add(Finding.On(grip, FindingSeverity.Error, "Actions", "there is no Hang, so Space never goes for it.", "add Hang, or remove the hold.", asset));
                }
                CheckMotion(grip, grip.Support, found, asset);
            }
            foreach (ClimbSurface surface in surfaces)
            {
                CheckMotion(surface, surface.Support, found, asset);
            }
            foreach (ContactSupport support in supports)
            {
                if (support.Motion == SupportMotion.Rigidbody && support.GetComponentInParent<Rigidbody>(true) == null)
                {
                    found.Add(Finding.On(support, FindingSeverity.Error, "Motion", "it is Rigidbody, but there is none on it or above it.", "choose Still or Animated, or add the Rigidbody.", asset));
                }
            }
            return found;
        }

        /// <summary>
        /// Holds that nobody can use: the body would hang inside something solid, or no other hold is within reach of a swing.
        /// Uses the reach in OrangutanTuning, and only knows about things with a collider.
        /// </summary>
        public static List<Finding> CheckReach(Grip[] grips)
        {
            List<Finding> found = new List<Finding>();
            var tuning = AssetDatabase.LoadAssetAtPath<OrangutanTuning>(SandboxLevelTools.Root + "Config/OrangutanTuning.asset");
            Grip[] usable = grips.Where(g => g.IsUsable).ToArray();
            Physics.SyncTransforms();
            foreach (Grip grip in usable)
            {
                Vector3[] spots = grip.IsSpan ? new[] { grip.Start, (grip.Start + grip.End) * 0.5f, grip.End } : new[] { grip.Position };
                int inside = spots.Count(p => Physics.CheckSphere(p + Vector3.down * HangDrop, SlimBody, Layers.World, QueryTriggerInteraction.Ignore));
                if (inside > 0)
                {
                    found.Add(Finding.On(grip, FindingSeverity.Warning, "", "the body would hang inside something solid at " + inside + " of " + spots.Length + " spots.", "move it away from the wall or up."));
                }
                int inReach = 0, open = 0;
                foreach (Grip other in usable)
                {
                    if (other == grip)
                    {
                        continue;
                    }
                    Vector3 to = other.Closest(grip.Closest(other.Position)), hand = grip.Closest(to);
                    Vector3 shoulder = hand + Vector3.down * ShoulderDrop, gap = to - shoulder;
                    if (gap.magnitude > tuning.RangeSwing || gap.y > MaxRise || gap.y < -MaxDrop)
                    {
                        continue;
                    }
                    inReach++;
                    // straight there, or first over the hold itself, as when letting go of a rail
                    if (!OrangutanController.Blocked(shoulder, to) || !OrangutanController.Blocked(hand + Vector3.up * 0.6f, to))
                    {
                        open++;
                    }
                }
                if (inReach == 0)
                {
                    found.Add(Finding.On(grip, FindingSeverity.Note, "", "dead end: no other hold within " + tuning.RangeSwing + " m.", "add one nearby, unless this is meant to be an end."));
                }
                else if (open == 0)
                {
                    found.Add(Finding.On(grip, FindingSeverity.Note, "", "dead end: something solid is in the way to all " + inReach + " holds within reach.", "move it, or add one in the open."));
                }
            }
            return found;
        }

        private static void CheckMotion(Component contact, ContactSupport support, List<Finding> found, string asset)
        {
            Rigidbody body = contact.GetComponentInParent<Rigidbody>(true);
            if (body != null && (support == null || support.Motion == SupportMotion.Still))
            {
                found.Add(Finding.On(contact, FindingSeverity.Error, "", "it is on the Rigidbody of " + body.name + " but would be treated as standing still.", "put a Contact Support on " + body.name + " with Motion > Rigidbody.", asset));
            }
        }

        private static T[] InScene<T>() where T : Component
        {
            return Object.FindObjectsByType<T>(FindObjectsInactive.Exclude).OrderBy(c => Finding.PathOf(c.transform), System.StringComparer.Ordinal).ToArray();
        }
    }
}
