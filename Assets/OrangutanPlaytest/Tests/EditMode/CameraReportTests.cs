using NUnit.Framework;
using OrangutanSandbox;
using OrangutanSandbox.Coop;
using Unity.Collections;
using Unity.Netcode;
using UnityEngine;

namespace Orangutan.Playtest.Tests
{
    public sealed class CameraReportTests
    {
        private const float Far = 250f, Margin = 0.5f;

        private Camera camera;

        [SetUp]
        public void MakeCamera()
        {
            camera = new GameObject("Camera").AddComponent<Camera>();
            camera.enabled = false;
            camera.nearClipPlane = 0.1f;
            camera.farClipPlane = Far;
        }

        [TearDown]
        public void RemoveCamera() => Object.DestroyImmediate(camera.gameObject);

        private static CameraReport Sent(CameraReport report)
        {
            using var writer = new FastBufferWriter(64, Allocator.Temp);
            writer.WriteNetworkSerializable(report);
            Assert.AreEqual(12, writer.Length, "bytes");
            using var reader = new FastBufferReader(writer, Allocator.Temp);
            reader.ReadNetworkSerializable(out CameraReport read);
            return read;
        }

        // Whatever the camera shows is in the reported picture too, and not much more than that is.
        [Test]
        public void TheHostKnowsWhatTheCameraOfTheGuestShows()
        {
            var random = new System.Random(11);
            float Any(float from, float to) => from + (float)random.NextDouble() * (to - from);
            var real = new Plane[6];
            var told = new Plane[6];
            int inBoth = 0, onlyTold = 0;
            for (int look = 0; look < 60; look++)
            {
                camera.transform.SetPositionAndRotation(new Vector3(Any(-60f, 60f), Any(1f, 20f), Any(-30f, 30f)), Quaternion.Euler(Any(-20f, 60f), Any(0f, 360f), 0f));
                camera.fieldOfView = Any(40f, 80f);
                camera.aspect = Any(1.2f, 2.4f);
                GeometryUtility.CalculateFrustumPlanes(camera, real);
                Sent(new CameraReport(PlayerView.Of(camera))).View.Frame(told, Far);
                for (int i = 0; i < 200; i++)
                {
                    var at = camera.transform.position + new Vector3(Any(-60f, 60f), Any(-15f, 15f), Any(-60f, 60f));
                    var body = new Bounds(at, new Vector3(0.8f, 1.9f, 0.8f));
                    bool isShown = GeometryUtility.TestPlanesAABB(real, body);
                    body.Expand(Margin * 2f);
                    bool isTold = GeometryUtility.TestPlanesAABB(told, body);
                    Assert.IsTrue(isTold || !isShown, $"shown but not reported: {at - camera.transform.position}");
                    inBoth += isShown ? 1 : 0;
                    onlyTold += isTold && !isShown ? 1 : 0;
                }
            }
            Assert.Greater(inBoth, 1000);
            Assert.Less(onlyTold, inBoth / 5, "reports far more than there is to see");
        }

        [Test]
        public void AStillCameraIsNoNews()
        {
            camera.transform.SetPositionAndRotation(new Vector3(3f, 2f, 1f), Quaternion.Euler(10f, 40f, 0f));
            var one = new CameraReport(PlayerView.Of(camera));
            Assert.AreEqual(one, new CameraReport(PlayerView.Of(camera)));
            camera.transform.Rotate(0f, 5f, 0f);
            Assert.AreNotEqual(one, new CameraReport(PlayerView.Of(camera)));
        }
    }
}
