using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.UI;

namespace ConceptGames.FourMages.Tests
{
    public sealed class PadMenuTests
    {
        private readonly List<Selectable> made = new List<Selectable>();

        [TearDown]
        public void TearDown()
        {
            foreach (Selectable each in made)
            {
                Object.DestroyImmediate(each.gameObject);
            }
            made.Clear();
            PadMenu.Release();
        }

        [Test]
        public void LinkColumn_InAnyOrder_GoesFromTheHighestToTheLowest()
        {
            Selectable middle = MakeAt(2f);
            Selectable bottom = MakeAt(1f);
            Selectable top = MakeAt(3f);
            PadMenu.LinkColumn(new List<Selectable> { middle, bottom, top });
            Assert.AreSame(middle, top.FindSelectableOnDown());
            Assert.AreSame(bottom, middle.FindSelectableOnDown());
            Assert.AreSame(top, middle.FindSelectableOnUp());
        }

        [Test]
        public void LinkColumn_AtItsEnds_StaysInTheMenu()
        {
            Selectable top = MakeAt(3f);
            Selectable bottom = MakeAt(2f);
            MakeAt(4f);
            MakeAt(1f);
            PadMenu.LinkColumn(new List<Selectable> { top, bottom });
            Assert.IsNull(top.FindSelectableOnUp());
            Assert.IsNull(bottom.FindSelectableOnDown());
        }

        [Test]
        public void Release_AfterLinking_GivesTheButtonsBackAsTheyWere()
        {
            Selectable top = MakeAt(3f);
            Selectable bottom = MakeAt(2f);
            PadMenu.LinkColumn(new List<Selectable> { top, bottom });
            PadMenu.Release();
            Assert.AreEqual(Navigation.defaultNavigation, top.navigation);
            Assert.AreEqual(Navigation.defaultNavigation, bottom.navigation);
        }

        private Selectable MakeAt(float height)
        {
            var button = new GameObject("Button", typeof(RectTransform)).AddComponent<Button>();
            button.transform.position = Vector3.up * height;
            made.Add(button);
            return button;
        }
    }
}
