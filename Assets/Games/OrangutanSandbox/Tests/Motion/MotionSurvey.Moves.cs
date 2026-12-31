using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace OrangutanSandbox.Tests
{
    /// <summary>Everything it does with the stick and the buttons, and the ways from one into the next.</summary>
    public partial class MotionSurvey
    {
        private const float High = 5f;      // m, holds above the floor
        private bool isBuilt;

        [UnityTest, Timeout(3600000)]
        public IEnumerator Moving() => Record("move", Moves());

        // ------------------------------------------------------------------ the stage
        private static readonly Vector3 AtWall = new Vector3(0f, 0f, 20f), AtBench = new Vector3(30f, 0f, 20f), AtEaves = new Vector3(-30f, 0f, 20f), AtPole = new Vector3(-45f, 0f, 0f),
            AtHolds = new Vector3(45f, 0f, 0f), AtSlope = new Vector3(15f, 0f, -30f), AtStairs = new Vector3(-15f, 0f, -30f), AtTower = new Vector3(40f, 0f, -40f);

        private readonly List<Grip> holds = new List<Grip>(), lowHolds = new List<Grip>();

        private void Build()
        {
            isBuilt = true;
            stage.Box("Wall", AtWall + new Vector3(0f, 3f, 2f), new Vector3(10f, 6f, 4f));
            stage.Box("Bench", AtBench + new Vector3(0f, 0.3f, 6f), new Vector3(3f, 0.6f, 0.5f));
            stage.Box("Canopy", AtEaves + new Vector3(0f, 2.9f, 3f), new Vector3(4f, 0.1f, 3f)).AddComponent<NotClimbable>();
            stage.Box("Wing", AtEaves + new Vector3(12f, 2.9f, 3f), new Vector3(6f, 0.1f, 3f)).AddComponent<NotClimbable>();
            stage.Box("Wing 2", AtEaves + new Vector3(15.5f, 2.9f, 0f), new Vector3(3f, 0.1f, 9f)).AddComponent<NotClimbable>();
            stage.Post("Pole", AtPole + new Vector3(0f, 0f, 1.6f), 6f, 0.08f);
            stage.Post("Trunk", AtPole + new Vector3(8f, 0f, 1.9f), 6f, 0.35f);
            Quaternion lean = Quaternion.Euler(-20f, 0f, 0f);
            GameObject slope = stage.Box("Slope", AtSlope + lean * Vector3.forward * 6f - lean * Vector3.up * 0.5f, new Vector3(6f, 1f, 12f));
            slope.transform.rotation = lean;
            for (int i = 0; i < 8; i++)
            {
                stage.Box("Step", AtStairs + new Vector3(0f, 0.08f * (i + 1), 2f + 0.35f * i + 2f), new Vector3(4f, 0.16f * (i + 1), 4f));
            }
            stage.Box("Tower", AtTower + new Vector3(0f, 5f, -4f), new Vector3(4f, 10f, 4f));
            stage.Box("Low tower", AtTower + new Vector3(8f, 1.5f, -4f), new Vector3(4f, 3f, 4f));
            for (int i = 0; i < 4; i++)
            {
                holds.Add(stage.Hold("Hold" + i, AtHolds + new Vector3(0f, High + 0.3f * i, 7f * i)));
            }
            for (int i = 0; i < 3; i++)
            {
                lowHolds.Add(stage.Hold("Low" + i, AtHolds + new Vector3(0f, 2.9f, -9f * (i + 1))));
            }
            stage.Game.Level.Collect();
            Physics.SyncTransforms();
        }

        private IEnumerator Stand(Vector3 at, float yaw = 0f)
        {
            if (!isBuilt)
            {
                Build();
            }
            Pose.LieIn(null);
            Pose.HoldInHand(null);
            Pose.ExternalStyle = Pose.ExternalLeap = -1;
            stage.Game.Cam.enabled = true;
            if (Ape.Carried != null)
            {
                PropItem had = Ape.Carried;
                Ape.Forget(had);
                had.SendHome();
            }
            yield return stage.Stand(at, yaw);
            yield return For(0.6f);
        }

        private Func<IEnumerator> From(Vector3 at, float yaw = 0f) => () => Stand(at, yaw);

        private IEnumerator Push(Vector3 way, float seconds)
        {
            Ape.ExternalMove = way;
            yield return For(seconds);
        }

        private IEnumerator Pushes(params (Vector3 way, float seconds)[] all)
        {
            yield return For(0.1f);
            foreach ((Vector3 way, float seconds) in all)
            {
                yield return Push(way, seconds);
            }
            yield return Push(Vector3.zero, 0.8f);
        }

        // ------------------------------------------------------------------ the moves
        private IEnumerable<Move> Moves()
        {
            Vector3 f = Vector3.forward, r = Vector3.right, l = Vector3.left, b = Vector3.back, o = Vector3.zero;
            yield return new Move("Walk", From(o), () => Pushes((f * 0.25f, 2.5f)));
            yield return new Move("Run", From(o), () => Pushes((f, 2.5f)));
            yield return new Move("Walk to run and back", From(o), () => Pushes((f * 0.25f, 1f), (f, 1.2f), (f * 0.25f, 1f), (f, 0.6f)));
            yield return new Move("Start and stop", From(o), () => Pushes((f, 0.35f), (o, 0.3f), (f, 0.6f), (o, 0.4f), (f * 0.4f, 0.5f), (o, 0.5f)));
            yield return new Move("Turn round running", From(o), () => Pushes((f, 1f), (b, 1f), (f, 1f)));
            yield return new Move("Turn on the spot", From(o), () => Pushes((r * 0.12f, 0.5f), (b * 0.12f, 0.5f), (l * 0.12f, 0.5f), (f * 0.12f, 0.5f), (b * 0.12f, 0.8f)));
            yield return new Move("Circle", From(o), Circle);
            yield return new Move("Up the slope", From(AtSlope + b), () => Pushes((f, 1.4f), (o, 0.5f), (f * 0.25f, 1f), (b, 1.2f)));
            yield return new Move("Up the stairs", From(AtStairs), () => Pushes((f * 0.3f, 3f), (f, 0.7f), (o, 0.4f), (b, 1.2f)));
            for (int style = 0; style < 4; style++)
            {
                int now = style;
                yield return new Move("Jump running " + style, From(o), () => Jump(f, 0.7f, now));
            }
            yield return new Move("Jump standing", From(o), () => Jump(o, 0.1f, 0));
            yield return new Move("Fall three metres", From(AtTower + new Vector3(8f, 3f, -4f)), () => Pushes((f, 1.6f)));
            yield return new Move("Tumble", From(AtTower + new Vector3(0f, 10f, -4f)), () => Fall(false));
            yield return new Move("Tumble and run", From(AtTower + new Vector3(0f, 10f, -4f)), () => Fall(true));
            yield return new Move("Vault", From(AtBench), VaultOver);
            yield return new Move("Vault with the other hand", From(AtBench), VaultOver);
            foreach ((string name, Vector3 way) in new[] { ("up", f), ("up right", (f + r).normalized), ("right", r), ("down right", (b + r).normalized), ("down", b), ("down left", (b + l).normalized), ("left", l), ("up left", (f + l).normalized) })
            {
                Vector3 there = way;
                yield return new Move("Wall " + name, From(AtWall + b * 0.8f), () => OnTheWall(there));
            }
            yield return new Move("Wall about", From(AtWall + b * 0.8f), WallAbout);
            yield return new Move("Wall over the top", From(AtWall + b * 0.8f), WallToTheTop);
            yield return new Move("Wall and off", From(AtWall + b * 0.8f), WallAndOff);
            yield return new Move("Pole", From(AtPole), UpThePole);
            yield return new Move("Trunk", From(AtPole + r * 8f), UpThePole);
            foreach (float side in new[] { -1f, 1f })
            {
                float now = side;
                string name = side < 0f ? "left" : "right";
                yield return new Move("Eaves outer corner " + name, From(AtEaves + b * 0.6f), () => AlongTheEaves(now, 3.2f));
                yield return new Move("Eaves up " + name, From(AtEaves + b * 0.6f), () => EavesUp(now));
            }
            yield return new Move("Eaves inner corner", From(AtEaves + new Vector3(12f, 0f, -0.6f)), () => AlongTheEaves(1f, 2.6f));
            for (int style = 0; style < 4; style++)
            {
                int now = style;
                yield return new Move("Swing " + style, From(AtHolds), () => SwingAbout(now, 3.4f));
                yield return new Move("Swing on " + style, From(AtHolds), () => SwingOn(now));
            }
            for (int i = 0; i < 3; i++)
            {
                float away = 1.6f + 0.8f * i;
                Vector3 below = AtHolds + new Vector3(0f, 0f, -9f * (i + 1) - away);
                yield return new Move("Up to a hold " + away.ToString("0.0"), From(below), () => UpToAHold(false));
                yield return new Move("Up to a hold with a can " + away.ToString("0.0"), From(below), () => UpToAHold(true));
            }
            yield return new Move("Hang still", From(AtHolds), HangStill);
            yield return new Move("Swing let go", From(AtHolds), SwingLetGo);
            yield return new Move("Swing with a can", From(AtHolds), SwingWithCan);
            yield return new Move("Swing miss", From(AtHolds), Miss);
            yield return new Move("Carry and throw", From(o), CarryAndThrow);
            yield return new Move("Carry heavy", From(o), CarryHeavy);
            yield return new Move("Carry up the wall", From(AtWall + b * 0.8f), CarryUpTheWall);
            yield return new Move("Cart in and out", From(o), CartInAndOut);
        }

        private IEnumerator Circle()
        {
            for (float begin = Time.time; Time.time - begin < 3f;)
            {
                Ape.ExternalMove = Quaternion.Euler(0f, 150f * (Time.time - begin), 0f) * Vector3.forward * (Time.time - begin < 1.5f ? 0.4f : 1f);
                yield return null;
            }
            yield return Push(Vector3.zero, 0.7f);
        }

        private IEnumerator Jump(Vector3 way, float runs, int style)
        {
            Pose.ExternalLeap = style;
            yield return Push(way, runs);
            Ape.PressTraverse();
            yield return For(0.1f);
            yield return ClimbStage.Until(() => Ape.State == ApeState.Ground, 2f);
            yield return For(0.5f);
            yield return Push(Vector3.zero, 0.8f);
        }

        private IEnumerator Fall(bool runs)
        {
            Ape.ExternalMove = Vector3.forward;
            yield return ClimbStage.Until(() => Ape.State == ApeState.Air, 2f);
            yield return For(0.2f);
            Ape.ExternalMove = Vector3.zero;
            yield return ClimbStage.Until(() => Ape.State == ApeState.Flop, 3f);
            if (runs)
            {
                yield return For(0.25f);
                yield return Push(Vector3.forward, 1f);
                Ape.ExternalMove = Vector3.zero;
            }
            yield return For(2.6f);
        }

        private IEnumerator VaultOver()
        {
            Ape.ExternalMove = Vector3.forward;
            yield return ClimbStage.Until(() => Ape.Offer == TraverseOffer.Vault, 2f);
            Ape.PressTraverse();
            yield return For(1.3f);
            yield return Push(Vector3.zero, 0.7f);
        }

        private IEnumerator TakeHold()
        {
            Ape.ExternalMove = Quaternion.Euler(0f, Ape.Facing, 0f) * Vector3.forward;
            yield return ClimbStage.Until(() => Ape.Offer == TraverseOffer.Climb, 1.5f);
            Ape.PressTraverse();
            yield return ClimbStage.Until(() => Ape.State == ApeState.Climb, 0.5f);
        }

        private IEnumerator OnTheWall(Vector3 way)
        {
            yield return TakeHold();
            yield return Push(Vector3.forward, way.z < 0f ? 1.6f : 0.6f);
            yield return Push(way, way.z > 0.5f ? 0.8f : 1.5f);
            yield return Push(Vector3.zero, 0.8f);
        }

        private IEnumerator WallAbout()
        {
            yield return TakeHold();
            yield return Push(Vector3.forward, 0.7f);
            for (int i = 0; i < 12; i++)
            {
                yield return Push(i % 4 == 0 ? Vector3.right : i % 4 == 1 ? Vector3.left : i % 4 == 2 ? Vector3.back : Vector3.forward, 0.22f + 0.05f * i);
                if (i % 3 == 0)
                {
                    yield return Push(Vector3.zero, 0.1f + 0.06f * i);
                }
            }
        }

        private IEnumerator WallToTheTop()
        {
            yield return TakeHold();
            yield return ClimbStage.Until(() => Ape.State == ApeState.Ground, 6f);
            yield return For(0.5f);
            yield return Push(Vector3.zero, 0.7f);
        }

        private IEnumerator WallAndOff()
        {
            yield return TakeHold();
            yield return Push(Vector3.forward, 1f);
            Ape.PressDrop();
            yield return ClimbStage.Until(() => Ape.State == ApeState.Ground, 2f);
            yield return For(0.5f);
            yield return TakeHold();
            yield return Push(Vector3.forward, 1f);
            Ape.ExternalMove = Vector3.back;
            yield return null;
            Ape.PressTraverse();
            yield return ClimbStage.Until(() => Ape.State == ApeState.Ground, 2f);
            yield return For(0.5f);
            Ape.ExternalMove = Vector3.zero;
        }

        private IEnumerator UpThePole()
        {
            yield return TakeHold();
            yield return ClimbStage.Up(Ape, () => false, 1.4f);
            yield return Sideways(1f, 1.4f);
            yield return Sideways(-1f, 0.7f);
            yield return Push(Vector3.zero, 0.8f);
        }

        /// <summary>To the right or left of somebody who faces the wall, wherever that turns.</summary>
        private IEnumerator Sideways(float side, float seconds) => ClimbStage.Until(() =>
        {
            Ape.ExternalMove = Vector3.Cross(Vector3.up, Vector3.ProjectOnPlane(-Ape.WallNormal, Vector3.up).normalized) * side;
            return Ape.State != ApeState.Climb;
        }, seconds);

        private IEnumerator TakeTheEaves()
        {
            Ape.ExternalMove = Vector3.forward;
            yield return For(0.1f);
            Ape.PressTraverse();
            yield return ClimbStage.Until(() => Ape.State == ApeState.Air && Ape.Offer == TraverseOffer.Climb, 1f);
            Ape.PressTraverse();
            yield return ClimbStage.Until(() => Ape.State == ApeState.Climb, 0.3f);
            yield return Push(Vector3.zero, 0.7f);
        }

        private IEnumerator AlongTheEaves(float side, float seconds)
        {
            yield return TakeTheEaves();
            yield return Sideways(side, seconds);
            yield return Push(Vector3.zero, 0.5f);
            yield return Sideways(-side, 1f);
            yield return Push(Vector3.zero, 0.5f);
        }

        private IEnumerator EavesUp(float side)
        {
            yield return TakeTheEaves();
            yield return Sideways(side, 0.5f);
            Ape.ExternalMove = Vector3.forward;
            yield return ClimbStage.Until(() => Ape.State == ApeState.Ground, 2f);
            yield return For(0.4f);
            yield return Push(Vector3.zero, 0.6f);
        }

        private IEnumerator Pump(Func<bool> done, float seconds) => ClimbStage.Until(() =>
        {
            Ape.ExternalMove = (Ape.Velocity - Ape.HoldVelocity).z < -0.1f ? Vector3.back : Vector3.forward;
            return Ape.State != ApeState.Swing || done();
        }, seconds);

        private IEnumerator SwingAbout(int style, float seconds)
        {
            Pose.ExternalStyle = style;
            stage.Game.Cam.Yaw = 0f;
            Ape.HangFrom(holds[0]);
            yield return Pump(() => false, seconds);
            Ape.ExternalMove = Vector3.zero;
            yield return For(0.8f);
        }

        private IEnumerator SwingOn(int style)
        {
            Pose.ExternalStyle = style;
            stage.Game.Cam.Yaw = 0f;
            Ape.HangFrom(holds[0]);
            for (int i = 1; i < 4; i++)
            {
                Grip next = holds[i];
                yield return Pump(() => false, 1f);
                yield return Pump(() => Ape.Target == next && Ape.Velocity.z > 4f, 3f);
                if (Ape.Target != next)
                {
                    break;
                }
                Ape.ExternalMove = Vector3.forward;
                Ape.PressTraverse();
                yield return ClimbStage.Until(() => Ape.State != ApeState.Reach, 2f);
            }
            yield return For(0.5f);
            Ape.ExternalMove = Vector3.zero;
            yield return For(0.5f);
        }

        private IEnumerator UpToAHold(bool hasCan)
        {
            stage.Game.Cam.Yaw = 0f;
            if (hasCan)
            {
                Ape.Receive(Find(p => p.Drink != null));
            }
            yield return For(0.8f);
            Ape.PressTraverse();
            yield return For(1.4f);
        }

        private IEnumerator HangStill()
        {
            stage.Game.Cam.Yaw = 180f;
            Ape.HangFrom(holds[0]);
            yield return For(9f);
        }

        private IEnumerator SwingLetGo()
        {
            stage.Game.Cam.Yaw = 180f;
            Ape.HangFrom(holds[0]);
            yield return Pump(() => Ape.StateTime > 1.2f && Ape.Velocity.z < -4f, 4f);
            Ape.ExternalMove = Vector3.back;
            Ape.PressTraverse();
            yield return ClimbStage.Until(() => Ape.State == ApeState.Ground, 3f);
            yield return For(0.8f);
            Ape.ExternalMove = Vector3.zero;
            Ape.HangFrom(holds[0]);
            yield return For(0.6f);
            Ape.PressDrop();
            yield return ClimbStage.Until(() => Ape.State == ApeState.Ground, 3f);
            yield return For(0.6f);
        }

        private PropItem Find(Func<PropItem, bool> fits) => stage.Game.Level.Props.First(p => !p.IsShopStock && p.Belonging == null && !p.Held && fits(p));

        private IEnumerator SwingWithCan()
        {
            Ape.Receive(Find(p => p.Drink != null));
            yield return For(0.5f);
            yield return SwingOn(0);
        }

        private IEnumerator Miss()
        {
            Ape.PressTraverse();
            yield return For(0.45f);
            Pose.ReactMiss();
            yield return ClimbStage.Until(() => Ape.State == ApeState.Ground, 3f);
            yield return For(0.6f);
        }

        private IEnumerator CarryAndThrow()
        {
            Ape.Receive(Find(p => p.Definition.Food));
            yield return For(3f);
            yield return Push(Vector3.forward * 0.3f, 0.8f);
            yield return Push(Vector3.forward, 0.8f);
            Ape.Throw();
            yield return For(0.8f);
            yield return Push(Vector3.zero, 0.6f);
        }

        private IEnumerator CarryHeavy()
        {
            Ape.Receive(Find(p => p.Body.mass > 5f && !p.IsBlower));
            yield return For(0.8f);
            yield return Push(Vector3.forward, 1f);
            yield return Push(Vector3.back, 0.8f);
            Ape.Throw();
            yield return For(0.5f);
            yield return Push(Vector3.zero, 0.8f);
        }

        private IEnumerator CarryUpTheWall()
        {
            Ape.Receive(Find(p => p.Drink != null));
            yield return For(0.5f);
            yield return OnTheWall(Vector3.right);
            yield return Push(Vector3.left, 1f);
            yield return ClimbStage.Until(() =>
            {
                Ape.ExternalMove = Vector3.forward;
                return Ape.State == ApeState.Ground;
            }, 6f);
            yield return Push(Vector3.zero, 0.7f);
        }

        private IEnumerator CartInAndOut()
        {
            Ape.SitInCart();
            yield return For(1f);
            yield return Push(Vector3.forward, 1f);
            yield return Push((Vector3.forward + Vector3.right).normalized, 0.7f);
            Pose.ReactCartImpact(Vector3.forward, 0.7f);
            yield return For(0.6f);
            Ape.PressTraverse();
            yield return ClimbStage.Until(() => Ape.State == ApeState.Ground, 3f);
            yield return Push(Vector3.zero, 0.8f);
        }
    }
}
