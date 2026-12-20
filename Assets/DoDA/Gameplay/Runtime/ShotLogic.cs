using System;
using UnityEngine;
using UnityEngine.Serialization;

namespace DoDA.Gameplay
{
    /// <summary>
    /// The tunable values of the ray cast shot, shown in the Inspector.
    /// </summary>
    /// <remarks>Ticket 23: placeholder values. All numbers are tuned in the Unity Inspector.</remarks>
    [Serializable]
    public class ShotSettings
    {
        /// <summary>The longest distance in world units that a shot can reach.</summary>
        [Tooltip("Longest distance in world units that a shot can reach. Higher: shots reach farther targets. Lower: distant targets cannot be hit.")]
        [Min(0.1f)] public float maxDistance = 50f;

        /// <summary>The strength of the push on a physics prop at the hit point.</summary>
        [Tooltip("Strength of the push on a physics prop at the hit point, along the shot direction. It is an impulse, so heavier props move less. Higher: props fly farther. Lower: props barely move.")]
        [Min(0f)] public float impulse = 5f;

        /// <summary>The shortest time in seconds between two shots.</summary>
        [Tooltip("Shortest time in seconds between two shots, even with fast clicking. Higher: slower fire. Lower: faster fire.")]
        [Min(0f)] public float minIntervalSeconds = 0.15f;

        /// <summary>The random spread in degrees (half angle of a cone) when the aim box is closed.</summary>
        [Tooltip("Random spread in degrees (half angle of a cone) when the aim box is closed, called hip fire. Higher: less accurate. Lower: more accurate.")]
        [Min(0f)] public float hipSpreadDegrees = 2f;

        /// <summary>The random spread in degrees (half angle of a cone) when the aim box is open.</summary>
        [Tooltip("Random spread in degrees (half angle of a cone) when the aim box is open and the shot goes through the reticle. Higher: less accurate. Lower: more accurate. 0 is a perfect shot.")]
        [Min(0f)] public float aimedSpreadDegrees = 0f;

        /// <summary>How long in seconds the debug marker stays at the last hit point.</summary>
        [Tooltip("How long in seconds the red debug marker stays at the last hit point. Higher: the marker stays longer. Lower: it disappears sooner.")]
        [Min(0f)] public float markerSeconds = 1.5f;

        /// <summary>How long in seconds the debug ray line stays visible after a shot.</summary>
        [Tooltip("How long in seconds the debug ray line stays visible after a shot, fading out. Higher: the line stays longer. Lower: it flashes briefly. 0 hides the line.")]
        [Min(0f)] public float rayVisibleSeconds = 0.25f;

        /// <summary>The thickness of the debug ray line in world units.</summary>
        [Tooltip("Thickness of the debug ray line in world units. Higher: a thicker line. Lower: a thinner line.")]
        [Min(0.001f)] public float rayWidth = 0.02f;

        /// <summary>
        /// Where the right hand muzzle is, relative to the camera. The left hand is its mirror image across the camera.
        /// </summary>
        [FormerlySerializedAs("rayStartOffset")]
        [Tooltip("Where the right hand muzzle is, relative to the camera (x right, y up, z forward). The shot and the visible line start at the active hand, and the left hand is the mirror image across the camera. If a wall is between the camera and the hand, the shot starts at the camera instead. Higher x: the hand is farther to the side. Negative y: below the eye so the line shows in first person. Higher z: farther ahead.")]
        public Vector3 rightHandOffset = new Vector3(0.2f, -0.15f, 0.3f);

        /// <summary>The half width of the middle hold band in the aim box, as a fraction of the box half width.</summary>
        [Tooltip("Half width of the middle hold band in the aim box, as a fraction of the box half width. The reticle must cross this band to switch hands, and staying inside it changes nothing. Higher: the reticle must go farther to the side before the hand switches. Lower: the hand switches sooner. 0 switches at the center line.")]
        [Range(0f, 0.95f)] public float handSwitchBandFraction = 0.3f;

        /// <summary>Whether the hand stays on the lean side while a lean is held.</summary>
        [Tooltip("When on (the default), the hand stays on the lean side while a lean is held, and the reticle crossing the aim box zones does not switch it. When off, whichever event comes last wins.")]
        public bool lockHandWhileLeaning = true;

        /// <summary>Where shots and the visible line start while tip-toe is active, relative to the camera.</summary>
        [Tooltip("Where shots and the visible line start while tip-toe (Q and E together) is active, relative to the camera (x right, y up, z forward). Tip-toe uses the bottom center of the view instead of a hand. Higher x moves the start to the right, and 0 is the center. Negative y is below the eye, so the line shows in first person. Higher z is farther ahead.")]
        public Vector3 tipToeOriginOffset = new Vector3(0f, -0.15f, 0.3f);
    }

    /// <summary>
    /// Semi-automatic trigger: one shot per new press, and never closer together than the minimum interval.
    /// </summary>
    public class TriggerGate
    {
        private float lastShotTime = float.NegativeInfinity;

        /// <summary>The time of the last shot that was allowed, or negative infinity before the first.</summary>
        public float LastShotTime { get { return lastShotTime; } }

        /// <summary>
        /// Decides whether a shot is allowed now.
        /// </summary>
        /// <param name="now">The current time in seconds.</param>
        /// <returns>True when the key was pressed this frame and the minimum interval has passed. The time is then recorded.</returns>
        public bool TryFire(bool pressedThisFrame, float now, float minIntervalSeconds)
        {
            if (!pressedThisFrame) return false;
            if (now - lastShotTime < minIntervalSeconds) return false;
            lastShotTime = now;
            return true;
        }

        /// <summary>Forgets the last shot time, so the next press can fire at once.</summary>
        public void Reset()
        {
            lastShotTime = float.NegativeInfinity;
        }
    }

    /// <summary>Spread of shots inside a cone, and the direction after a spread offset.</summary>
    public static class SpreadMath
    {
        /// <summary>
        /// Turns two random numbers in 0..1 into a yaw and pitch offset inside a cone of the given half angle.
        /// </summary>
        /// <remarks>The square root keeps the shots evenly spread over the cone area instead of bunched at the centre.</remarks>
        public static void Offset(float spreadDegrees, float u1, float u2, out float yawDegrees, out float pitchDegrees)
        {
            float spread = Mathf.Max(0f, spreadDegrees);
            float radius = spread * Mathf.Sqrt(Mathf.Clamp01(u1));
            float azimuth = 2f * Mathf.PI * Mathf.Clamp01(u2);
            yawDegrees = radius * Mathf.Cos(azimuth);
            pitchDegrees = radius * Mathf.Sin(azimuth);
        }

        /// <summary>
        /// Turns a direction by the yaw and pitch offsets in degrees. A zero direction is returned unchanged.
        /// </summary>
        public static Vector3 Apply(Vector3 direction, float yawDegrees, float pitchDegrees)
        {
            if (direction.sqrMagnitude < 1e-12f) return direction;
            Quaternion look = Quaternion.LookRotation(direction.normalized);
            return look * Quaternion.Euler(-pitchDegrees, yawDegrees, 0f) * Vector3.forward;
        }
    }

    /// <summary>Helpers for the push a shot gives a physics prop.</summary>
    public static class ImpactMath
    {
        /// <summary>
        /// The impulse vector: the shot direction scaled by the magnitude. It is zero for a zero direction, and a negative magnitude counts as 0.
        /// </summary>
        public static Vector3 Impulse(Vector3 shotDirection, float magnitude)
        {
            if (shotDirection.sqrMagnitude < 1e-12f) return Vector3.zero;
            return shotDirection.normalized * Mathf.Max(0f, magnitude);
        }
    }

    /// <summary>The hand that holds the weapon.</summary>
    public enum HandSide { Left, Right }

    /// <summary>
    /// Chooses which hand holds the weapon.
    /// </summary>
    /// <remarks>
    /// Two events change it and the latest event wins: starting a lean sets the hand to the lean side, and the reticle entering
    /// the left or right zone of the aim box sets the hand to that side. The middle band is the hysteresis hold band and changes nothing.
    /// Events are edges, so a reticle that stays in one zone does not keep overriding a later lean.
    /// </remarks>
    public class HandSelector
    {
        private int previousLean;
        private int previousZone;

        /// <summary>The hand that holds the weapon now.</summary>
        public HandSide Current { get; private set; }

        /// <summary>Creates the selector with the starting hand.</summary>
        public HandSelector(HandSide start)
        {
            Current = start;
        }

        /// <summary>
        /// Feeds the selector one frame of lean and reticle state.
        /// </summary>
        /// <param name="leanDirection">-1 leaning left, 0 not leaning, 1 leaning right.</param>
        /// <param name="aimActive">Whether the aim box is open.</param>
        /// <param name="reticleX">The reticle position across the aim box, -1 at the left edge to 1 at the right edge.</param>
        /// <param name="bandFraction">The half width of the middle hold band as a fraction of the box half width.</param>
        /// <param name="lockWhileLeaning">When true, the reticle zones do not switch the hand while a lean is held.</param>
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

    /// <summary>Where a shot record came from. Only Shot exists for now.</summary>
    public enum ShotSource { Shot }

    /// <summary>
    /// One shot, hit or miss.
    /// </summary>
    /// <remarks>Source lets a later context probe store records of the same type.</remarks>
    [Serializable]
    public struct LastHitRecord
    {
        /// <summary>True for a recorded shot.</summary>
        public bool Fired;
        /// <summary>True when the shot hit something.</summary>
        public bool Hit;
        /// <summary>Whether the shot was an aimed shot.</summary>
        public bool Aimed;
        /// <summary>The hand that was active for the shot.</summary>
        public HandSide Hand;
        /// <summary>Whether the shot started from the tip-toe origin.</summary>
        public bool TipToe;
        /// <summary>Where the record came from.</summary>
        public ShotSource Source;
        /// <summary>The time of the shot in seconds.</summary>
        public float TimeSeconds;
        /// <summary>Where the shot started.</summary>
        public Vector3 Origin;
        /// <summary>The direction of the shot.</summary>
        public Vector3 Direction;
        /// <summary>The hit point.</summary>
        public Vector3 Point;
        /// <summary>The surface normal at the hit point.</summary>
        public Vector3 Normal;
        /// <summary>The distance from the origin to the hit point.</summary>
        public float Distance;
        /// <summary>The name of the object that was hit.</summary>
        public string ObjectName;
    }

    /// <summary>
    /// Keeps the last shot and the last hit.
    /// </summary>
    /// <remarks>LastShot is the most recent shot, hit or miss. LastHit is the most recent shot that hit something, so a miss never overwrites the last hit.</remarks>
    public class ShotRecordKeeper
    {
        /// <summary>The most recent shot, hit or miss.</summary>
        public LastHitRecord LastShot { get; private set; }
        /// <summary>The most recent shot that hit something.</summary>
        public LastHitRecord LastHit { get; private set; }
        /// <summary>The number of shots recorded.</summary>
        public int ShotsFired { get; private set; }
        /// <summary>The number of recorded shots that hit.</summary>
        public int HitsLanded { get; private set; }

        /// <summary>
        /// Records a shot: sets Fired, updates LastShot and the counts, and updates LastHit when the shot hit.
        /// </summary>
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