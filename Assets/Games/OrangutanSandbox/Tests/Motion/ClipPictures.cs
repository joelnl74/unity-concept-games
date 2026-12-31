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
        private const int Moments = 12, FilmWide = 640, FilmHigh = 640;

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
                yield return Take("Drink_" + kind, drinks + 0.35f);
                yield return Stand(false);
                yield return Take("Idle_" + kind, pose.Clips.Idle.Seconds);
                yield return Stand(false);
                if (isClip)
                {
                    yield return ClimbStage.Until(() => pose.Playing == pose.Clips.IdleMoment, 14f);
                }
                else
                {
                    pose.Play(IdleAct.ScratchSide);
                }
                yield return Take("Scratch_" + kind, pose.Clips.IdleMoment.Seconds);
            }
        }

        private IEnumerator Stand(bool withCan)
        {
            stage.Pose.HoldInHand(null);
            foreach (GameObject thing in made)
            {
                Object.Destroy(thing);
            }
            made.Clear();
            UnityEngine.Random.InitState(7);
            yield return stage.Stand(Vector3.zero, 180f);
            if (withCan)
            {
                GameObject can = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Games/OrangutanSandbox/Prefabs/Props/BeerCanLook.prefab"));
                made.Add(can);
                stage.Pose.HoldInHand(can.GetComponent<DrinkCan>());
            }
            // long enough for the clip to be on two feet, and shorter than the first act of its own
            yield return ClimbStage.Wait(1.4f);
        }

        private IEnumerator Take(string name, float seconds)
        {
            var sheet = new MotionSheet(new Vector3(0.7f, 0.2f, 2.7f), new Vector3(2.8f, 0.1f, 0.1f));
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
                    StyleCapture.Frame(middle + Quaternion.Euler(0f, stage.Ape.Facing, 0f) * new Vector3(1.5f, 0.25f, 2.4f), middle, 32f);
                    StyleCapture.Shot("film/" + name + "/" + (frame / 2).ToString("000"), FilmWide, FilmHigh, false);
                    StyleCapture.Release();
                }
                yield return null;
            }
            sheet.Save("sheets/" + name);
        }
    }
}
