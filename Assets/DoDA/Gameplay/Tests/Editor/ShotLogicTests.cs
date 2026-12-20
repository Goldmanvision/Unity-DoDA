using NUnit.Framework;
using UnityEngine;

namespace DoDA.Gameplay.Tests
{
    /// <summary>EditMode tests for the shot logic: TriggerGate, SpreadMath, ImpactMath, the ShotSettings defaults and ShotRecordKeeper.</summary>
    public class ShotLogicTests
    {
        [Test]
        public void Gate_NoPress_NeverFires()
        {
            TriggerGate gate = new TriggerGate();
            Assert.IsFalse(gate.TryFire(false, 1f, 0.15f));
            Assert.IsFalse(gate.TryFire(false, 5f, 0.15f));
        }

        [Test]
        public void Gate_FirstPress_Fires()
        {
            TriggerGate gate = new TriggerGate();
            Assert.IsTrue(gate.TryFire(true, 0f, 0.15f));
        }

        [Test]
        public void Gate_SecondPressInsideInterval_IsBlocked()
        {
            TriggerGate gate = new TriggerGate();
            Assert.IsTrue(gate.TryFire(true, 1f, 0.15f));
            Assert.IsFalse(gate.TryFire(true, 1.1f, 0.15f));
        }

        [Test]
        public void Gate_PressAfterInterval_Fires()
        {
            TriggerGate gate = new TriggerGate();
            Assert.IsTrue(gate.TryFire(true, 1f, 0.15f));
            Assert.IsTrue(gate.TryFire(true, 1.16f, 0.15f));
        }

        [Test]
        public void Gate_BlockedPress_DoesNotRestartTheInterval()
        {
            TriggerGate gate = new TriggerGate();
            gate.TryFire(true, 1f, 0.15f);
            gate.TryFire(true, 1.1f, 0.15f);
            Assert.IsTrue(gate.TryFire(true, 1.16f, 0.15f));
        }

        [Test]
        public void Gate_Reset_AllowsAnImmediateShot()
        {
            TriggerGate gate = new TriggerGate();
            gate.TryFire(true, 1f, 0.15f);
            gate.Reset();
            Assert.IsTrue(gate.TryFire(true, 1f, 0.15f));
        }

        [Test]
        public void Spread_ZeroSpread_GivesZeroOffset()
        {
            float yaw, pitch;
            SpreadMath.Offset(0f, 0.7f, 0.3f, out yaw, out pitch);
            Assert.AreEqual(0f, yaw, 1e-5f);
            Assert.AreEqual(0f, pitch, 1e-5f);
        }

        [Test]
        public void Spread_NegativeSpread_IsTreatedAsZero()
        {
            float yaw, pitch;
            SpreadMath.Offset(-3f, 0.7f, 0.3f, out yaw, out pitch);
            Assert.AreEqual(0f, yaw, 1e-5f);
            Assert.AreEqual(0f, pitch, 1e-5f);
        }

        [Test]
        public void Spread_FirstRandomZero_GivesZeroOffset()
        {
            float yaw, pitch;
            SpreadMath.Offset(2f, 0f, 0.4f, out yaw, out pitch);
            Assert.AreEqual(0f, yaw, 1e-5f);
            Assert.AreEqual(0f, pitch, 1e-5f);
        }

        [Test]
        public void Spread_FullRadiusAtAzimuthZero_IsAllYaw()
        {
            float yaw, pitch;
            SpreadMath.Offset(2f, 1f, 0f, out yaw, out pitch);
            Assert.AreEqual(2f, yaw, 1e-4f);
            Assert.AreEqual(0f, pitch, 1e-4f);
        }

        [Test]
        public void Spread_OffsetNeverExceedsTheSpread()
        {
            for (int i = 0; i <= 10; i++)
            {
                for (int j = 0; j <= 10; j++)
                {
                    float yaw, pitch;
                    SpreadMath.Offset(2f, i / 10f, j / 10f, out yaw, out pitch);
                    Assert.LessOrEqual(Mathf.Sqrt(yaw * yaw + pitch * pitch), 2f + 1e-4f);
                }
            }
        }

        [Test]
        public void Spread_RandomValuesOutsideZeroToOne_AreClamped()
        {
            float yaw, pitch;
            SpreadMath.Offset(2f, 5f, -3f, out yaw, out pitch);
            Assert.LessOrEqual(Mathf.Sqrt(yaw * yaw + pitch * pitch), 2f + 1e-4f);
        }

        [Test]
        public void Apply_ZeroOffset_KeepsTheDirection()
        {
            Vector3 d = new Vector3(0.3f, 0.2f, 0.9f).normalized;
            Vector3 r = SpreadMath.Apply(d, 0f, 0f);
            Assert.AreEqual(0f, Vector3.Angle(d, r), 0.01f);
        }

        [Test]
        public void Apply_YawOffset_TurnsByThatAngle()
        {
            Vector3 r = SpreadMath.Apply(Vector3.forward, 2f, 0f);
            Assert.AreEqual(2f, Vector3.Angle(Vector3.forward, r), 0.01f);
        }

        [Test]
        public void Apply_PitchOffset_TurnsByThatAngle()
        {
            Vector3 r = SpreadMath.Apply(Vector3.forward, 0f, 2f);
            Assert.AreEqual(2f, Vector3.Angle(Vector3.forward, r), 0.01f);
        }

        [Test]
        public void Apply_ZeroDirection_IsReturnedUnchanged()
        {
            Assert.AreEqual(Vector3.zero, SpreadMath.Apply(Vector3.zero, 2f, 2f));
        }

        [Test]
        public void Settings_HipSpreadIsLargerThanAimedSpreadByDefault()
        {
            ShotSettings s = new ShotSettings();
            Assert.Greater(s.hipSpreadDegrees, s.aimedSpreadDegrees);
        }

        [Test]
        public void Impact_ImpulseFollowsTheShotDirectionWithTheGivenMagnitude()
        {
            Vector3 v = ImpactMath.Impulse(new Vector3(0f, 0f, 4f), 5f);
            Assert.AreEqual(0f, v.x, 1e-5f);
            Assert.AreEqual(0f, v.y, 1e-5f);
            Assert.AreEqual(5f, v.z, 1e-4f);
        }

        [Test]
        public void Impact_ZeroDirection_GivesNoImpulse()
        {
            Assert.AreEqual(Vector3.zero, ImpactMath.Impulse(Vector3.zero, 5f));
        }

        [Test]
        public void Impact_NegativeMagnitude_GivesNoImpulse()
        {
            Assert.AreEqual(Vector3.zero, ImpactMath.Impulse(Vector3.forward, -2f));
        }

        [Test]
        public void Records_StartEmpty()
        {
            ShotRecordKeeper keeper = new ShotRecordKeeper();
            Assert.IsFalse(keeper.LastShot.Fired);
            Assert.IsFalse(keeper.LastHit.Fired);
            Assert.AreEqual(0, keeper.ShotsFired);
        }

        [Test]
        public void Records_AHitUpdatesBothRecords()
        {
            ShotRecordKeeper keeper = new ShotRecordKeeper();
            LastHitRecord r = new LastHitRecord();
            r.Hit = true;
            r.ObjectName = "ball";
            keeper.Record(r);
            Assert.IsTrue(keeper.LastShot.Fired);
            Assert.AreEqual("ball", keeper.LastShot.ObjectName);
            Assert.AreEqual("ball", keeper.LastHit.ObjectName);
            Assert.AreEqual(1, keeper.HitsLanded);
        }

        [Test]
        public void Records_AMissDoesNotOverwriteTheLastHit()
        {
            ShotRecordKeeper keeper = new ShotRecordKeeper();
            LastHitRecord hit = new LastHitRecord();
            hit.Hit = true;
            hit.ObjectName = "wall";
            keeper.Record(hit);
            LastHitRecord miss = new LastHitRecord();
            miss.Hit = false;
            keeper.Record(miss);
            Assert.IsFalse(keeper.LastShot.Hit);
            Assert.AreEqual("wall", keeper.LastHit.ObjectName);
            Assert.AreEqual(2, keeper.ShotsFired);
            Assert.AreEqual(1, keeper.HitsLanded);
        }

        [Test]
        public void Records_AMissBeforeAnyHitLeavesTheLastHitEmpty()
        {
            ShotRecordKeeper keeper = new ShotRecordKeeper();
            keeper.Record(new LastHitRecord());
            Assert.IsTrue(keeper.LastShot.Fired);
            Assert.IsFalse(keeper.LastHit.Fired);
        }
    }
}