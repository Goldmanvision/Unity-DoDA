using UnityEngine;

namespace DoDA.TestRoom
{
    // Ticket 01 test only: facing-relative movement with a CharacterController.
    // Aim box off: mouse delta turns the player (yaw) and pitches the camera (mouselook).
    // Aim box on (Ticket 03): mouse movement pushing against the aim box edge turns the player and
    // pitches the camera, in degrees per mouse count. No mouse movement means no turn.
    [RequireComponent(typeof(CharacterController))]
    public class TestRoomPlayerMover : MonoBehaviour
    {
        [SerializeField] private FieldInputRouter input;
        [SerializeField] private ReticleAim aim;
        [SerializeField] private Transform spawnPoint;
        [SerializeField] private float moveSpeed = 4f;
        [SerializeField] private float gravity = -20f;
        [SerializeField] private float edgeYawGain = 0.1f;
        [SerializeField] private float edgePitchGain = 0.1f;
        [SerializeField] private float maxPitch = 80f;
        [SerializeField] private float mouseLookSensitivity = 0.1f;

        private CharacterController controller;
        private Transform cameraTransform;
        private float verticalVelocity;
        private float pitch;

        private void Awake()
        {
            controller = GetComponent<CharacterController>();
            if (input == null) input = FindFirstObjectByType<FieldInputRouter>();
            if (aim == null) aim = FindFirstObjectByType<ReticleAim>();
            Camera cam = GetComponentInChildren<Camera>();
            if (cam != null) cameraTransform = cam.transform;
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
            if (pitchDelta != 0f)
            {
                pitch = Mathf.Clamp(pitch + pitchDelta, -maxPitch, maxPitch);
                if (cameraTransform != null) cameraTransform.localRotation = Quaternion.Euler(pitch, 0f, 0f);
            }

            Vector2 move = input != null ? input.Move : Vector2.zero;
            Vector3 horizontal = (transform.right * move.x + transform.forward * move.y) * moveSpeed;

            if (controller.isGrounded && verticalVelocity < 0f) verticalVelocity = -2f;
            verticalVelocity += gravity * Time.deltaTime;

            controller.Move((horizontal + Vector3.up * verticalVelocity) * Time.deltaTime);
        }
    }
}