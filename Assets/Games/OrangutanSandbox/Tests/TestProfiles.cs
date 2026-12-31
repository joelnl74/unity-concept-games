using System.IO;
using NUnit.Framework.Interfaces;
using OrangutanSandbox;
using UnityEngine;
using UnityEngine.TestRunner;

[assembly: TestRunCallback(typeof(TestProfiles))]

/// <summary>
/// Runs once around every play mode test run, so nothing a test finds or wears gets into the save of whoever plays on this
/// computer. One folder per process: two test runs at once never meet. Not a SetUpFixture: Unity runs only one of those
/// outside a namespace, and that is TestBests.
/// </summary>
public class TestProfiles : ITestRunCallback
{
    private static string before;

    public static string Folder => Path.Combine(Application.temporaryCachePath, "TestProfiles", System.Diagnostics.Process.GetCurrentProcess().Id.ToString());

    /// <summary>False means that a test would write to, or delete, the save of the player.</summary>
    public static bool IsInUse => ProfileStore.Folder == Folder;

    public void RunStarted(ITest testsToRun)
    {
        if (!Application.isPlaying)
        {
            return;
        }
        before = ProfileStore.Folder;
        ProfileStore.Folder = Folder;
        Clear();
    }

    public void RunFinished(ITestResult testResults)
    {
        if (before == null)
        {
            return;
        }
        Clear();
        ProfileStore.Folder = before;
        before = null;
    }

    public void TestStarted(ITest test) { }

    public void TestFinished(ITestResult result) { }

    /// <summary>Something else on the computer, such as a virus scanner, may hold a file for a moment.</summary>
    public static void Clear()
    {
        ProfileStore.FinishWriting();
        for (int left = 20; Directory.Exists(Folder); left--)
        {
            try
            {
                Directory.Delete(Folder, true);
            }
            catch (IOException) when (left > 0)
            {
                System.Threading.Thread.Sleep(25);
            }
        }
    }
}
