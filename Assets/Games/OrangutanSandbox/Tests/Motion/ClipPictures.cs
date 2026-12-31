using System;
using System.Collections;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace OrangutanSandbox.Tests
{
    /// <summary>
    /// Clip and calculated side by side: a sheet of twelve moments, from ahead and from the side, and every other frame of both for a short
    /// film. Checks nothing by itself; only with OSB_SHOTS and OSB_SIDE_BY_SIDE set.
    /// </summary>
    public class ClipPictures
    {
        private const int Moments = 12, FilmWide = 640, FilmHigh = 640, WholeSeconds = 48;
        private const float AllThreeSoon = 48f;         // facing this way it does each of them within the first three rounds
        private static readonly Vector3 Beside = new Vector3(2.8f, 0.1f, 0.1f), Behind = new Vector3(1.3f, 0.2f, -2.5f);

        private static readonly Vector3 StreetEye = new Vector3(-55f, 2.4f, 3.2f);       // see StyleViewTests
        private const float StreetFacing = 285f;

        private readonly List<GameObject> made = new List<GameObject>();
        private ClimbStage stage;

        [TearDown]
        public void CleanUp()
        {
            foreach (GameObject thing in made)
            {
                Object.Destroy(thing);
            }
            made.Clear();
            stage?.CleanUp();
            stage = null;
        }

        [UnityTest, Timeout(1800000)]
        public IEnumerator SideBySide()
        {
            if (!StyleCapture.Active || string.IsNullOrEmpty(Environment.GetEnvironmentVariable("OSB_SIDE_BY_SIDE")))
            {
                Assert.Ignore("A tool, not a check: set OSB_SIDE_BY_SIDE and OSB_SHOTS");
            }
            stage = new ClimbStage();
            yield return stage.Load();
            foreach (bool isClip in new[] { false, true })
            {
                stage.Game.ClipChoice.Drink = stage.Game.ClipChoice.Idle = isClip;
                string kind = isClip ? "new" : "old";
                yield return Stand(true);
                OrangutanPose pose = stage.Pose;
                float drinks = isClip ? pose.Clips.Drink.Seconds : pose.DrinkInHand.Config.Seconds;
                pose.Drink();
                yield return Take("Drink_" + kind, drinks + 0.35f, Beside);
                foreach ((string name, ActClip clip, IdleAct before) in new[] { ("Idle", pose.Clips.Idle, IdleAct.None), ("Scratch", pose.Clips.IdleMoments[0], IdleAct.ScratchSide), ("Bum", pose.Clips.IdleMoments[1], IdleAct.None), ("Head", pose.Clips.IdleMoments[2], IdleAct.Scratch) })
                {
                    if (!isClip && name == "Bum")
                    {
                        continue;       // there was none
                    }
                    yield return Stand(false);
                    if (isClip)
                    {
                        pose.WaitNow(clip == pose.Clips.Idle ? null : clip, false, clip == pose.Clips.Idle ? 2f * clip.Seconds : 0.8f);
                        yield return ClimbStage.Until(() => pose.Playing == clip, 4f);
                    }
                    else
                    {
                        pose.Play(before);
                    }
                    yield return Take(name + "_" + kind, clip.Seconds, name == "Bum" ? Behind : Beside);
                }
            }
            // everything as it comes by itself, once round it so that a scratch behind is seen too
            stage.Game.ClipChoice.Drink = stage.Game.ClipChoice.Idle = null;
            yield return Stand(false, AllThreeSoon);
            OrangutanPose waiting = stage.Pose;
            Vector3 middle = waiting.transform.position;
            middle.y = ClimbStage.Far.y + 0.62f;
            float round = 25f;
            for (int frame = 0; frame < WholeSeconds * 60; frame++)
            {
                bool isBehind = waiting.Playing == waiting.Clips.IdleMoments[1] && waiting.PlayingAge < 2.3f;
                round = Mathf.MoveTowards(round, isBehind ? 150f : 25f, 2.6f);
                if (frame % 2 == 0)
                {
                    StyleCapture.Frame(middle + Quaternion.Euler(0f, stage.Ape.Facing + round, 0f) * new Vector3(0f, 0.25f, 2.85f), middle, 32f);
                    StyleCapture.Shot("film/Whole/" + (frame / 2).ToString("000"), FilmWide, FilmHigh, false);
                    StyleCapture.Release();
                }
                yield return null;
            }
        }

        /// <summary>The scratch at the back of its head as in 01_Main_Street, in the street and from the place of that picture: four moments of it.</summary>
        [UnityTest]
        public IEnumerator LikeTheMainStreetPicture()
        {
            if (!StyleCapture.Active)
            {
                Assert.Ignore("A tool, not a check: set OSB_SHOTS");
            }
            yield return StyleCapture.Load();
            OrangutanController ape = SandboxGame.Instance.Ape;
            OrangutanPose pose = ape.GetComponentInChildren<OrangutanPose>();
            ape.Teleport(StreetEye + new Vector3(4.2f, 0.1f - StreetEye.y, -0.75f));
            SandboxGame.Instance.Cart.Place(StreetEye + new Vector3(7.6f, 0.05f - StreetEye.y, -2.4f), Quaternion.Euler(0f, 62f, 0f));
            typeof(OrangutanController).GetProperty(nameof(OrangutanController.Facing)).SetValue(ape, StreetFacing);
            yield return StyleCapture.Wait(1f);
            pose.WaitNow(pose.Clips.IdleMoments[2], false, 1.5f);
            foreach (float age in new[] { 1.2f, 1.9f, 2.7f, 3.3f })
            {
                yield return ClimbStage.Until(() => pose.Playing == pose.Clips.IdleMoments[2] && pose.PlayingAge >= age, 5f);
                Assert.AreSame(pose.Clips.IdleMoments[2], pose.Playing);
                StyleCapture.Frame(StreetEye, StreetEye + Quaternion.Euler(12.6f, 105.3f, 0f) * Vector3.forward, 50f);
                StyleCapture.Shot("street_" + age.ToString("0.0"), false);
                StyleCapture.Release();
            }
        }

        private IEnumerator Stand(bool withCan, float yaw = 180f)
        {
            stage.Pose.HoldInHand(null);
            foreach (GameObject thing in made)
            {
                Object.Destroy(thing);
            }
            made.Clear();
            UnityEngine.Random.InitState(7);
            yield return stage.Stand(Vector3.zero, yaw);
            if (withCan)
            {
                GameObject can = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Games/OrangutanSandbox/Prefabs/Props/BeerCanLook.prefab"));
                made.Add(can);
                stage.Pose.HoldInHand(can.GetComponent<DrinkCan>());
            }
            // shorter than until the first act of its own
            yield return ClimbStage.Wait(1.3f);
        }

        private IEnumerator Take(string name, float seconds, Vector3 from)
        {
            var sheet = new MotionSheet(new Vector3(0.7f, 0.2f, 2.7f), from);
            Vector3 middle = stage.Pose.transform.position;
            middle.y = ClimbStage.Far.y + 0.62f;
            float began = Time.time;
            int taken = 0;
            for (int frame = 0; Time.time - began <= seconds + 0.001f; frame++)
            {
                float t = Time.time - began;
                if (taken < Moments && t >= seconds * taken / (Moments - 1) - 0.001f)
                {
                    taken++;
                    sheet.Take(middle, stage.Ape.Facing);
                }
                if (frame % 2 == 0)
                {
                    StyleCapture.Frame(middle + Quaternion.Euler(0f, stage.Ape.Facing, 0f) * (from == Behind ? new Vector3(1.9f, 0.25f, -2.1f) : new Vector3(1.5f, 0.25f, 2.4f)), middle, 32f);
                    StyleCapture.Shot("film/" + name + "/" + (frame / 2).ToString("000"), FilmWide, FilmHigh, false);
                    StyleCapture.Release();
                }
                yield return null;
            }
            sheet.Save("sheets/" + name);
        }
    }
}
