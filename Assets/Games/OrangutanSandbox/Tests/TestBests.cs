using NUnit.Framework;

/// <summary>
/// Runs once around every test in this assembly (it is outside any namespace on purpose), so the stunts the tests do are
/// never written over the bests of whoever plays on this computer.
/// </summary>
[SetUpFixture]
public class TestBests
{
    public const string Prefix = "test.orangutan-sandbox.";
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
