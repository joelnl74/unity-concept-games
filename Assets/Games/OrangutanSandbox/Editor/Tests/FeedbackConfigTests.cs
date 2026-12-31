using NUnit.Framework;
using UnityEditor;

namespace OrangutanSandbox.EditorTools.Tests
{
    /// <summary>The notes of the coins as they are in the asset, not as the code has them by default.</summary>
    public class FeedbackConfigTests
    {
        private const string Asset = SandboxLevelTools.Root + "Config/FeedbackConfig.asset";

        [Test]
        public void EachCoinInARowSoundsHigher()
        {
            FeedbackConfig config = AssetDatabase.LoadAssetAtPath<FeedbackConfig>(Asset);
            CollectionAssert.AreEqual(new[] { 0, 2, 4, 7, 9, 12, 14, 16 }, config.CoinNotes);
        }
    }
}
