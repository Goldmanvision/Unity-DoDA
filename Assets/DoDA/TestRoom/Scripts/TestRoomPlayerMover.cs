using DoDA.Gameplay;
using UnityEngine;

namespace DoDA.TestRoom
{
    /// <summary>
    /// The test mover (Ticket 01), extended in Ticket 22 with walk, run, sprint, crouch, prone, lean and
    /// tip-toe. Aim box off: mouse delta turns the player (yaw) and pitches the camera (mouselook). Aim box
    /// on (Ticket 03): mouse movement pushing against the aim box edge turns the player and pitches the
    /// camera, in degrees per mouse count. No mouse movement means no turn. Stance, speed and lean rules
    /// live in DoDA.Gameplay.PlayerMovementLogic; speeds and sizes are placeholders. TestRoomSceneBuilder
    /// adds it to the Player object, and it needs a CharacterController.
    /// </summary>
    [RequireComponent(typeof(CharacterController))]
    public class TestRoomPlayerMover : MonoBehaviour
    {
        [Tooltip("The field input router that supplies movement, look, lean and stance input.")]
        [SerializeField] private FieldInputRouter input;
        [Tooltip("The reticle aim component. Leaning and tip-toe force its aim box on. Leave empty for no aim box.")]
        [SerializeField] private ReticleAim aim;
        [Tooltip("Where the player is placed when the scene starts or the player is reset.")]
        [SerializeField] private Transform spawnPoint;
        [Tooltip("All stance, speed, lean and tip-toe values for the player. Each field inside has its own tooltip.")]
        [SerializeField] private PlayerMovementSettings movement = new PlayerMovementSettings();
        [Tooltip("Downward acceleration in units per second squared. Negative values pull down. Larger magnitude: falls faster.")]
        [SerializeField] private float gravity = -20f;
        [Tooltip("How fast the view turns sideways while the reticle is pushed against the aim box edge. Higher: faster turn. Lower: slower turn.")]
        [SerializeField] private float edgeYawGain = 0.1f;
        [Tooltip("How fast the view looks up or down while the reticle is pushed against the aim box edge. Higher: faster. Lower: slower.")]
        [SerializeField] private float edgePitchGain = 0.1f;
        [Tooltip("Furthest the view can look up or down, in degrees from level. Higher: more range, 90 is straight up or down. Lower: a tighter limit.")]
        [SerializeField] private float maxPitch = 80f;
        [Tooltip("Scale applied to mouse movement for looking. Higher: the view turns more for the same mouse movement. Lower: slower, finer control.")]
        [SerializeField] private float mouseLookSensitivity = 0.1f;
        [Tooltip("Radius of the sphere that checks for walls beside the player when leaning and for ceilings during tip-toe. Larger: blocks earlier and needs more room. Smaller: allows closer to thin objects but may clip.")]
        [SerializeField] private float leanProbeRadius = 0.15f;
        [Tooltip("Extra distance beyond the lean offset that the wall check looks ahead. Larger: the lean stops earlier and leaves a bigger gap to walls. 0: the camera may touch the wall surface.")]
        [SerializeField] private float leanWallMargin = 0.1f;

        private CharacterController controller;
        private Transform cameraTransform;
        private Vector3 cameraBasePosition;
        private PlayerMovementLogic logic;
        private readonly Collider[] overlapBuffer = new Collider[8];
        private float baseRadius;
        private float verticalVelocity;
        private float pitch;

        /// <summary>
        /// Ticket 23: the side the player is leaning to now (-1 left, 0 none, 1 right), used to pick the weapon
        /// hand.
        /// </summary>
        public int LeanSide { get { return logic != null ? logic.LeanDirection : 0; } }

        /// <summary>
        /// Ticket 23: true while tip-toe (Q and E together) has risen past half way. Shots then start at the
        /// bottom center.
        /// </summary>
        public bool TipToeActive { get { return logic != null && logic.TipToeAmount > 0.5f; } }

        private void Awake()
        {
            controller = GetComponent<CharacterController>();
            baseRadius = controller.radius;
            if (input == null) input = FindFirstObjectByType<FieldInputRouter>();
            if (aim == null) aim = FindFirstObjectByType<ReticleAim>();
            Camera cam = GetComponentInChildren<Camera>();
            if (cam != null)
            {
                cameraTransform = cam.transform;
                cameraBasePosition = cameraTransform.localPosition;
            }
            logic = new PlayerMovementLogic(movement);
            if (spawnPoint != null)
            {
                controller.enabled = false;
                transform.SetPositionAndRotation(spawnPoint.position, Quaternion.identity);
                controller.enabled = true;
            }
        }

        private void Update()
        {
            float yawDelta = 0f;
            float pitchDelta = 0f;

            if (aim != null && aim.AimActive)
            {
                Vector2 t = aim.EdgeTurn;
                yawDelta = t.x * edgeYawGain;
                pitchDelta = -t.y * edgePitchGain;
            }
            else if (input != null)
            {
                Vector2 look = input.LookDelta;
                yawDelta = look.x * mouseLookSensitivity;
                pitchDelta = -look.y * mouseLookSensitivity;
            }

            if (yawDelta != 0f) transform.Rotate(0f, yawDelta, 0f, Space.World);
            if (pitchDelta != 0f) pitch = Mathf.Clamp(pitch + pitchDelta, -maxPitch, maxPitch);

            Vector2 move = input != null ? input.Move : Vector2.zero;
            logic.Step(BuildInput(move), Time.deltaTime);
            if (aim != null) aim.ForceAim = logic.LeanAimActive;
            ApplyBody();

            Vector3 direction = Vector3.ClampMagnitude(transform.right * move.x + transform.forward * move.y, 1f);
            Vector3 horizontal = direction * logic.Speed;

            if (controller.isGrounded && verticalVelocity < 0f) verticalVelocity = -2f;
            verticalVelocity += gravity * Time.deltaTime;

            controller.Move((horizontal + Vector3.up * verticalVelocity) * Time.deltaTime);
            ApplyCamera();
        }

        private MovementInput BuildInput(Vector2 move)
        {
            MovementInput mi = new MovementInput();
            mi.MoveForward = move.y;
            mi.MoveRight = move.x;
            if (input != null)
            {
                mi.SprintHeld = input.SprintHeld;
                mi.SprintPressed = input.SprintPressed;
                mi.CrouchHeld = input.CrouchHeld;
                mi.CrouchTapped = input.CrouchTapped;
                mi.CrouchHoldStarted = input.CrouchHoldStarted;
                mi.PronePressed = input.PronePressed;
                mi.WalkRunTogglePressed = input.WalkRunTogglePressed;
                mi.LeanLeftHeld = input.LeanLeftHeld;
                mi.LeanLeftPressed = input.LeanLeftPressed;
                mi.LeanRightHeld = input.LeanRightHeld;
                mi.LeanRightPressed = input.LeanRightPressed;
            }
            mi.StandBlocked = logic.Stance != Stance.Standing && HeadBlocked(logic.HeightFor(Stance.Standing));
            mi.CrouchBlocked = logic.Stance == Stance.Prone && HeadBlocked(logic.HeightFor(Stance.Crouching));
            mi.LeanLeftBlocked = LeanBlocked(-1f);
            mi.LeanRightBlocked = LeanBlocked(1f);
            mi.TipToeBlocked = TipToeBlocked();
            return mi;
        }

        private bool IsOwn(Collider c)
        {
            return c == controller || c.transform.IsChildOf(transform);
        }

        private bool HeadBlocked(float stanceHeight)
        {
            Vector3 head = transform.position + Vector3.up * (stanceHeight - baseRadius);
            int count = Physics.OverlapSphereNonAlloc(head, baseRadius * 0.9f, overlapBuffer, ~0, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < count; i++)
            {
                if (!IsOwn(overlapBuffer[i])) return true;
            }
            return false;
        }

        private bool TipToeBlocked()
        {
            Vector3 point = transform.position + Vector3.up * logic.TipToeEyeHeightFor(logic.Stance);
            int count = Physics.OverlapSphereNonAlloc(point, leanProbeRadius, overlapBuffer, ~0, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < count; i++)
            {
                if (!IsOwn(overlapBuffer[i])) return true;
            }
            return false;
        }

        private bool LeanBlocked(float side)
        {
            Vector3 origin = transform.position + Vector3.up * logic.EyeHeight;
            RaycastHit hit;
            if (!Physics.SphereCast(origin, leanProbeRadius, transform.right * side, out hit, movement.leanOffset + leanWallMargin, ~0, QueryTriggerInteraction.Ignore)) return false;
            return !IsOwn(hit.collider);
        }

        // A CharacterController height cannot be less than twice its radius, so the radius shrinks with the stance.
        private void ApplyBody()
        {
            float h = logic.Height;
            controller.height = h;
            controller.radius = Mathf.Min(baseRadius, h * 0.5f);
            controller.height = h;
            controller.center = new Vector3(0f, h * 0.5f, 0f);
        }

        private void ApplyCamera()
        {
            if (cameraTransform == null) return;
            Vector3 p = cameraBasePosition;
            p.x += logic.LeanOffset;
            p.y = logic.EyeHeight;
            cameraTransform.localPosition = p;
            cameraTransform.localRotation = Quaternion.Euler(pitch, 0f, logic.LeanRollDegrees);
        }
    }
}
