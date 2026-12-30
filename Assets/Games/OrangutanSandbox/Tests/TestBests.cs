using NUnit.Framework;

/// <summary>
/// Runs once around every test in this assembly (it is outside any namespace on purpose), so the stunts the tests do are
/// never written over the bests of whoever plays on this computer. Every test run has its own: runs can go side by side.
/// </summary>
[SetUpFixture]
public class TestBests
{
    /// <summary>One place per process: two test runs at once must not see each other's bests.</summary>
    public static readonly string Prefix = "test.orangutan-sandbox." + System.Diagnostics.Process.GetCurrentProcess().Id + ".";
    static string before;

    [OneTimeSetUp]
    public void Separate()
    {
        before = OrangutanSandbox.StuntBests.Prefix;
        OrangutanSandbox.StuntBests.Prefix = Prefix;
        OrangutanSandbox.StuntBests.Forget();
    }

    [OneTimeTearDown]
    public void GiveBack()
    {
        OrangutanSandbox.StuntBests.Forget();
        OrangutanSandbox.StuntBests.Prefix = before;
    }
}
