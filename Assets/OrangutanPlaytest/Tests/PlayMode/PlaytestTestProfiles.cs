using System.IO;
using NUnit.Framework;
using OrangutanSandbox;
using UnityEngine;

/// <summary>
/// Runs once around every test in this assembly (it is outside any namespace on purpose), so nothing a test finds or wears
/// gets into the save of whoever plays on this computer. One folder per process: two test runs at once never meet.
/// </summary>
[SetUpFixture]
public class PlaytestTestProfiles
{
    public static string Folder => Path.Combine(Application.temporaryCachePath, "PlaytestTestProfiles", System.Diagnostics.Process.GetCurrentProcess().Id.ToString());

    private string before;

    [OneTimeSetUp]
    public void Separate()
    {
        before = ProfileStore.Folder;
        ProfileStore.Folder = Folder;
        Clear();
    }

    [OneTimeTearDown]
    public void GiveBack()
    {
        Clear();
        ProfileStore.Folder = before;
    }

    private static void Clear()
    {
        ProfileStore.FinishWriting();
        if (Directory.Exists(Folder))
        {
            Directory.Delete(Folder, true);
        }
    }
}
