using System.Collections;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace OrangutanSandbox.Tests
{
    /// <summary>The block is laid out by hand in the scene, so these check what a slip of the mouse could break.</summary>
    public class SceneSetupTests
    {
        SandboxGame game;

        IEnumerator Load()
        {
            yield return SceneManager.LoadSceneAsync("OrangutanSandbox");
            game = SandboxGame.Instance;
        }

        [UnityTest]
        public IEnumerator NoReferenceIsEmpty()
        {
            yield return Load();
            var empty = new List<string>();
            foreach (var c in Object.FindObjectsByType<MonoBehaviour>(FindObjectsInactive.Include))
            {
                if (c.GetType().Namespace != "OrangutanSandbox") continue;
                foreach (var f in c.GetType().GetFields(System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Public))
                {
                    if (!System.Attribute.IsDefined(f, typeof(SerializeField)) || System.Attribute.IsDefined(f, typeof(OptionalReferenceAttribute))) continue;
                    object v = f.GetValue(c);
                    bool bad = typeof(Object).IsAssignableFrom(f.FieldType) ? (Object)v == null : v is Object[] many && many.Any(o => o == null);
                    if (bad) empty.Add(c.name + "." + c.GetType().Name + "." + f.Name);
                }
            }
            Assert.IsEmpty(empty, string.Join("\n", empty));
        }

        [UnityTest]
        public IEnumerator CopiesOfHoldsAndPropsJustWork()
        {
            yield return Load();
            var level = game.Level;
            int grips = level.Grips.Count, props = level.Props.Count;
            var gripCopy = Object.Instantiate(level.Grips[0], level.Grips[0].transform.parent);
            var prop = level.Props.First(p => p.Chain == null);
            var propCopy = Object.Instantiate(prop, prop.transform.parent);
            level.Collect();
            int gripsNow = level.Grips.Count, propsNow = level.Props.Count;
            // gone again before the next step: only a copy made in the editor is set up with the rest
            Object.DestroyImmediate(gripCopy.gameObject);
            Object.DestroyImmediate(propCopy.gameObject);
            level.Collect();
            Assert.AreEqual(grips + 1, gripsNow);
            Assert.AreEqual(props + 1, propsNow);
        }

        /// <summary>Loose things sleep until somebody touches them, so one that is placed too high stays in the air.</summary>
        [UnityTest]
        public IEnumerator NoPropHangsInTheAir()
        {
            const float Lift = 0.1f, Reach = 1f, MostGap = 0.015f;
            yield return Load();
            var hanging = new List<string>();
            foreach (var p in game.Level.Props)
            {
                if (p.Held || p.Body.isKinematic) continue;
                var stands = p.transform.position;
                p.transform.position = stands + Vector3.up * Lift;      // a sweep does not see what it already touches
                Physics.SyncTransforms();
                bool isAbove = p.Body.SweepTest(Vector3.down, out var below, Reach, QueryTriggerInteraction.Ignore);
                p.transform.position = stands;
                Physics.SyncTransforms();
                float gap = isAbove ? below.distance - Lift : Reach;
                if (gap > MostGap)
                {
                    hanging.Add(p.name + " at " + stands + " hangs " + (gap * 100f).ToString("0.0") + " cm above " + (isAbove ? below.collider.name : "nothing"));
                }
            }
            Assert.IsEmpty(hanging, string.Join("\n", hanging));
        }

        [UnityTest]
        public IEnumerator EverySoundIsInTheLibrary()
        {
            yield return Load();
            foreach (var s in game.Audio.Library.Sounds) Assert.IsNotNull(s.Clip);
            Assert.Greater(game.Audio.Library.Sounds.Count, 30);
        }

        [UnityTest]
        public IEnumerator PlayersAndCartStartWhereTheyStandInTheScene()
        {
            yield return Load();
            yield return new WaitForSeconds(0.5f);
            Assert.AreEqual(ApeState.Ground, game.Ape.State);
            Assert.Less(Vector3.Angle(game.Cart.transform.up, Vector3.up), 5f);
            Assert.Greater(game.Cart.WheelsDown, 2);
        }
    }
}
