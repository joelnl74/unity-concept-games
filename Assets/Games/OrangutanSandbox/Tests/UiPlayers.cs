using System.Reflection;

namespace OrangutanSandbox.Tests
{
    /// <summary>Lets the menus believe that two people play, without a session: only the words on them depend on it here.</summary>
    public static class UiPlayers
    {
        public static void Set(SandboxGame game, bool isShared, bool isHost)
        {
            foreach (var (name, value) in new[] { ("IsShared", isShared), ("DecidesWorld", isHost) })
            {
                typeof(SandboxGame).GetProperty(name).GetSetMethod(true).Invoke(game, BindingFlags.NonPublic | BindingFlags.Instance, null, new object[] { value }, null);
            }
        }
    }
}
