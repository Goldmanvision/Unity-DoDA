using System;
using UnityEngine;

namespace DoDA.Gameplay
{
    /// <summary>Whether a key works while it is held, or by pressing once to start and again to stop.</summary>
    public enum ActivationMode { Hold, Toggle }

    /// <summary>
    /// The tunable movement values, shown in the Inspector.
    /// </summary>
    /// <remarks>
    /// Ticket 22 placeholder values. World, player and object scale are not set yet, so tune these in the Inspector.
    /// Crouch is half and prone a quarter of the standing height (Input Bindings page, December 1, 2026).
    /// </remarks>
    [Serializable]
    public class PlayerMovementSettings
    {
        /// <summary>The walking speed in units per second.</summary>
        [Tooltip("Walking speed in units per second. Higher: faster walk. Lower: slower walk. Scale is a placeholder until world scale is set.")]
        public float walkSpeed = 2f;
        /// <summary>The running speed in units per second.</summary>
        [Tooltip("Running speed in units per second. Should sit between walk and sprint speed. Higher: faster run. Lower: closer to a walk.")]
        public float runSpeed = 4f;
        /// <summary>The sprint speed in units per second.</summary>
        [Tooltip("Sprint speed in units per second, the fastest gait. Higher: faster sprint and harder to control in tight spaces. Lower: sprint feels closer to a run.")]
        public float sprintSpeed = 6f;
        /// <summary>The fraction of the gait speed used while crouched.</summary>
        [Tooltip("Fraction of the current gait speed used while crouched. 1 means no slowdown. Lower: crouched movement is slower.")]
        public float crouchSpeedMultiplier = 0.5f;
        /// <summary>The fraction of the gait speed used while prone.</summary>
        [Tooltip("Fraction of the current gait speed used while prone. Lower: crawling is slower. Should be at or below the crouch multiplier.")]
        public float proneSpeedMultiplier = 0.25f;

        /// <summary>The collision capsule height in units while standing.</summary>
        [Tooltip("Collision capsule height in units while standing. Higher: a taller player that fits fewer gaps. Lower: a shorter player. Crouch and prone heights are fractions of this.")]
        public float standingHeight = 1.8f;
        /// <summary>The crouch height as a fraction of the standing height.</summary>
        [Tooltip("Crouch height as a fraction of standing height. The Input Bindings page sets half height as the starting value. Higher: crouching is taller and hides less. Lower: crouching is smaller.")]
        public float crouchHeightFraction = 0.5f;
        /// <summary>The prone height as a fraction of the standing height.</summary>
        [Tooltip("Prone height as a fraction of standing height. The Input Bindings page sets a quarter as the starting value. Higher: prone is taller. Lower: prone is flatter and can hide behind lower cover.")]
        public float proneHeightFraction = 0.25f;
        /// <summary>The camera height above the feet while standing, in units.</summary>
        [Tooltip("Camera height above the feet while standing, in units. Crouch and prone eye heights scale from it. Higher: the view sits higher and clears lower cover. Lower: the view sits lower.")]
        public float standingEyeHeight = 1.6f;
        /// <summary>How fast the height and the view change between stances.</summary>
        [Tooltip("How fast height and view change between stances. Higher: quicker transitions. Lower: slower, smoother transitions.")]
        public float stanceChangeSpeed = 6f;
        /// <summary>The extra view height in units when standing and holding both lean keys.</summary>
        [Tooltip("Extra view height in units when standing and holding Q and E together. A small placeholder until the ledge peek over low cover is designed. Higher: the view rises more. Lower: it rises less. 0 disables it while standing.")]
        public float tipToeRaise = 0.1f;
        /// <summary>
        /// The view height while crouched and holding both lean keys, as a fraction of the standing eye height.
        /// </summary>
        [Tooltip("View height while crouched and holding Q and E together, as a fraction of standing eye height. Prone tip-toe rises to the crouch eye height. Higher: closer to standing height. Lower: a smaller rise.")]
        public float crouchTipToeEyeFraction = 0.9f;

        /// <summary>The sideways camera shift in units at full lean.</summary>
        [Tooltip("Sideways camera shift in units at full lean. Higher: the player peeks further around cover and is more exposed. Lower: a smaller peek.")]
        public float leanOffset = 0.4f;
        /// <summary>The camera tilt in degrees at full lean.</summary>
        [Tooltip("Camera tilt in degrees at full lean. 0 means no tilt, the current owner decision. Higher: the view tilts more. Negative values tilt the other way.")]
        public float leanRollDegrees = 0f;
        /// <summary>How fast the lean and the tip-toe ramp in and out.</summary>
        [Tooltip("How fast lean and tip-toe ramp in and out. A full lean takes 1 divided by this value in seconds. Higher: snappier. Lower: slower and smoother.")]
        public float leanSpeed = 8f;
        /// <summary>The seconds a single lean key must be held before the lean starts.</summary>
        [Tooltip("Seconds a single lean key must be held before the lean starts. Lets the second key of a Q+E tip-toe arrive first so there is no sideways flick. Higher: tip-toe is more forgiving but lean starts later. Lower: lean is snappier but tip-toe may flick sideways. 0 disables the window.")]
        public float leanChordSeconds = 0.06f;

        /// <summary>Whether sprint works while the key is held or by toggling.</summary>
        [Tooltip("Hold: sprint while the key is down. Toggle: press once to start and again to stop.")]
        public ActivationMode sprintMode = ActivationMode.Hold;
        /// <summary>Whether crouch works while the key is held or by toggling.</summary>
        [Tooltip("Hold: crouch only while the key is down. Toggle: tap to crouch and tap again to stand. The approved default is Toggle.")]
        public ActivationMode crouchMode = ActivationMode.Toggle;
        /// <summary>Whether lean works while the key is held or by toggling.</summary>
        [Tooltip("Hold: lean only while the key is down. Toggle: press to latch the lean and press again to release. Tip-toe still uses both keys held.")]
        public ActivationMode leanMode = ActivationMode.Hold;

        /// <summary>Whether the player can lean during a sprint.</summary>
        [Tooltip("When off, lean is ignored while sprinting. When on, the player can lean during a sprint.")]
        public bool allowLeanWhileSprinting = false;
    }
}
