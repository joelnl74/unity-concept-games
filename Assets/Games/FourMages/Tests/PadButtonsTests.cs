using NUnit.Framework;
using UnityEngine.InputSystem;

namespace ConceptGames.FourMages.Tests
{
    public sealed class PadButtonsTests
    {
        private Gamepad pad;

        [SetUp]
        public void SetUp() => pad = InputSystem.AddDevice<Gamepad>();

        [TearDown]
        public void TearDown() => InputSystem.RemoveDevice(pad);

        [Test]
        public void ShownFor_TrackpadOfASteamDeck_KeepsTheButtons()
        {
            Assert.AreSame(pad, PadButtons.ShownFor(null, pad, true));
        }

        [Test]
        public void ShownFor_MouseOnAPcWithAController_ShowsTheKeys()
        {
            Assert.IsNull(PadButtons.ShownFor(null, pad, false));
        }

        [Test]
        public void ShownFor_ControllerInUse_ShowsItsButtons([Values(false, true)] bool isSteamDeck)
        {
            Assert.AreSame(pad, PadButtons.ShownFor(pad, pad, isSteamDeck));
        }

        [TestCase("1", "Some processor", true)]
        [TestCase(null, "AMD Custom APU 0405", true)]
        [TestCase(null, "AMD Custom APU 0932", true)]
        [TestCase(null, "AMD Ryzen 7 5800X 8-Core Processor", false)]
        [TestCase("0", "Some processor", false)]
        public void IsDeck_VariableOrProcessor_TellsIt(string variable, string processor, bool isDeck)
        {
            Assert.AreEqual(isDeck, PadButtons.IsDeck(variable, processor));
        }
    }
}
