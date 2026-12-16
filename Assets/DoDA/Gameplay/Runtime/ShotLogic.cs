using System;
using UnityEngine;
using UnityEngine.Serialization;

namespace DoDA.Gameplay
{
    // Ticket 23: placeholder values for the ray cast shot. All numbers are tuned in the Unity Inspector.
    [Serializable]
    public class ShotSettings
    {
        [Tooltip("Longest distance in world units that a shot can reach. Higher: shots reach farther targets. Lower: distant targets cannot be hit.")]
        [Min(0.1f)] public float maxDistance = 50f;

        [Tooltip("Strength of the push on a physics prop at the hit point, along the shot direction. It is an impulse, so heavier props move less. Higher: props fly farther. Lower: props barely move.")]
        [Min(0f)] public float impulse = 5f;

        [Tooltip("Shortest time in seconds between two shots, even with fast clicking. Higher: slower fire. Lower: faster fire.")]
        [Min(0f)] public float minIntervalSeconds = 0.15f;

        [Tooltip("Random spread in degrees (half angle of a cone) when the aim box is closed, called hip fire. Higher: less accurate. Lower: more accurate.")]
        [Min(0f)] public float hipSpreadDegrees = 2f;

        [Tooltip("Random spread in degrees (half angle of a cone) when the aim box is open and the shot goes through the reticle. Higher: less accurate. Lower: more accurate. 0 is a perfect shot.")]
        [Min(0f)] public float aimedSpreadDegrees = 0f;

        [Tooltip("How long in seconds the red debug marker stays at the last hit point. Higher: the marker stays longer. Lower: it disappears sooner.")]
        [Min(0f)] public float markerSeconds = 1.5f;

        [Tooltip("How long in seconds the debug ray line stays visible after a shot, fading out. Higher: the line stays longer. Lower: it flashes briefly. 0 hides the line.")]
        [Min(0f)] public float rayVisibleSeconds = 0.25f;

        [Tooltip("Thickness of the debug ray line in world units. Higher: a thicker line. Lower: a thinner line.")]
        [Min(0.001f)] public float rayWidth = 0.02f;

        [FormerlySerializedAs("rayStartOffset")]
        [Tooltip("Where the right hand muzzle is, relative to the camera (x right, y up, z forward). The shot and the visible line start at the active hand, and the left hand is the mirror image across the camera. If a wall is between the camera and the hand, the shot starts at the camera instead. Higher x: the hand is farther to the side. Negative y: below the eye so the line shows in first person. Higher z: farther ahead.")]
        public Vector3 rightHandOffset = new Vector3(0.2f, -0.15f, 0.3f);

        [Tooltip("Half width of the middle hold band in the aim box, as a fraction of the box half width. The reticle must cross this band to switch hands, and staying inside it changes nothing. Higher: the reticle must go farther to the side before the hand switches. Lower: the hand switches sooner. 0 switches at the center line.")]
        [Range(0f, 0.95f)] public float handSwitchBandFraction = 0.3f;

        [Tooltip("When on (the default), the hand stays on the lean side while a lean is held, and the reticle crossing the aim box zones does not switch it. When off, whichever event comes last wins.")]
        public bool lockHandWhileLeaning = true;

        [Tooltip("Where shots and the visible line start while tip-toe (Q and E together) is active, relative to the camera (x right, y up, z forward). Tip-toe uses the bottom center of the view instead of a hand. Higher x moves the start to the right, and 0 is the center. Negative y is below the eye, so the line shows in first person. Higher z is farther ahead.")]
        public Vector3 tipToeOriginOffset = new Vector3(0f, -0.15f, 0.3f);
    }

    // Semi-automatic trigger: one shot per new press, and never closer together than the minimum interval.
    public class TriggerGate
    {
        private float lastShotTime = float.NegativeInfinity;

        public float LastShotTime { get { return lastShotTime; } }

        public bool TryFire(bool pressedThisFrame, float now, float minIntervalSeconds)
        {
            if (!pressedThisFrame) return false;
            if (now - lastShotTime < minIntervalSeconds) return false;
            lastShotTime = now;
            return true;
        }

        public void Reset()
        {
            lastShotTime = float.NegativeInfinity;
        }
    }

    public static class SpreadMath
    {
        // Turns two random numbers in 0..1 into a yaw and pitch offset inside a cone of the given half angle.
        // The square root keeps the shots evenly spread over the cone area instead of bunched at the centre.
        public static void Offset(float spreadDegrees, float u1, float u2, out float yawDegrees, out float pitchDegrees)
        {
            float spread = Mathf.Max(0f, spreadDegrees);
            float radius = spread * Mathf.Sqrt(Mathf.Clamp01(u1));
            float azimuth = 2f * Mathf.PI * Mathf.Clamp01(u2);
            yawDegrees = radius * Mathf.Cos(azimuth);
            pitchDegrees = radius * Mathf.Sin(azimuth);
        }

        public static Vector3 Apply(Vector3 direction, float yawDegrees, float pitchDegrees)
        {
            if (direction.sqrMagnitude < 1e-12f) return direction;
            Quaternion look = Quaternion.LookRotation(direction.normalized);
            return look * Quaternion.Euler(-pitchDegrees, yawDegrees, 0f) * Vector3.forward;
        }
    }

    public static class ImpactMath
    {
        public static Vector3 Impulse(Vector3 shotDirection, float magnitude)
        {
            if (shotDirection.sqrMagnitude < 1e-12f) return Vector3.zero;
            return shotDirection.normalized * Mathf.Max(0f, magnitude);
        }
    }

    public enum HandSide { Left, Right }

    // Chooses which hand holds the weapon. Two events change it and the latest event wins:
    // starting a lean sets the hand to the lean side, and the reticle entering the left or right zone of the aim box
    // sets the hand to that side. The middle band is the hysteresis hold band and changes nothing.
    // Events are edges, so a reticle that stays in one zone does not keep overriding a later lean.
    public class HandSelector
    {
        private int previousLean;
        private int previousZone;

        public HandSide Current { get; private set; }

        public HandSelector(HandSide start)
        {
            Current = start;
        }

        // leanDirection: -1 leaning left, 0 not leaning, 1 leaning right.
        // reticleX: reticle position across the aim box, -1 at the left edge to 1 at the right edge.
        // bandFraction: half width of the middle hold band as a fraction of the box half width.
        public void Update(int leanDirection, bool aimActive, float reticleX, float bandFraction, bool lockWhileLeaning)
        {
            int lean = Mathf.Clamp(leanDirection, -1, 1);
            if (lean != 0 && lean != previousLean) Current = lean < 0 ? HandSide.Left : HandSide.Right;
            previousLean = lean;

            int zone = 0;
            if (aimActive)
            {
                float band = Mathf.Clamp(bandFraction, 0f, 0.99f);
                if (reticleX > band) zone = 1;
                else if (reticleX < -band) zone = -1;
            }
            if (zone != 0 && zone != previousZone && !(lockWhileLeaning && lean != 0))
            {
                Current = zone < 0 ? HandSide.Left : HandSide.Right;
            }
            previousZone = zone;
        }
    }

    public enum ShotSource { Shot }

    // One shot, hit or miss. Source lets a later context probe store records of the same type.
    [Serializable]
    public struct LastHitRecord
    {
        public bool Fired;
        public bool Hit;
        public bool Aimed;
        public HandSide Hand;
        public bool TipToe;
        public ShotSource Source;
        public float TimeSeconds;
        public Vector3 Origin;
        public Vector3 Direction;
        public Vector3 Point;
        public Vector3 Normal;
        public float Distance;
        public string ObjectName;
    }

    // LastShot is the most recent shot, hit or miss. LastHit is the most recent shot that hit something,
    // so a miss never overwrites the last hit.
    public class ShotRecordKeeper
    {
        public LastHitRecord LastShot { get; private set; }
        public LastHitRecord LastHit { get; private set; }
        public int ShotsFired { get; private set; }
        public int HitsLanded { get; private set; }

        public void Record(LastHitRecord record)
        {
            record.Fired = true;
            LastShot = record;
            ShotsFired++;
            if (record.Hit)
            {
                LastHit = record;
                HitsLanded++;
            }
        }
    }
}