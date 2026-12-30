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
