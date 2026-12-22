using UnityEngine;

namespace DoDA.TestRoom
{
    /// <summary>
    /// Ticket 01, test only, reworked in Ticket 03: the aim box and reticle exist only while the aim button
    /// is held. EdgeTurn is the mouse movement (reticle units) that the box clamp absorbed this frame, per
    /// axis. It is zero whenever the mouse is still or moving inward, so turning stops when the mouse
    /// stops. TestRoomSceneBuilder adds it to a systems object, and the TestRoom scene has it.
    /// </summary>
    public class ReticleAim : MonoBehaviour
    {
        [Tooltip("FieldInputRouter that supplies the aiming input.")]
        [SerializeField] private FieldInputRouter input;
        [Tooltip("RectTransform of the reticle graphic.")]
        [SerializeField] private RectTransform reticle;
        [Tooltip("RectTransform that defines the reticle bounds.")]
        [SerializeField] private RectTransform bounds;
        [Tooltip("Reticle movement sensitivity (default 1).")]
        [SerializeField] private float sensitivity = 1f;

        private Vector2 position;

        /// <summary>True while the aim box and reticle are shown.</summary>
        public bool AimActive { get; private set; }
        /// <summary>
        /// The mouse movement, in reticle units, that the box clamp absorbed this frame, per axis. Zero when
        /// the mouse is still or moving inward.
        /// </summary>
        public Vector2 EdgeTurn { get; private set; }
        /// <summary>
        /// Set by TestRoomPlayerMover while leaning (Ticket 22): leaning shows the aim box like holding aim.
        /// </summary>
        public bool ForceAim { get; set; }

        /// <summary>
        /// Ticket 23: the reticle position across the aim box, -1 at the left edge to 1 at the right edge. 0
        /// while the box is closed.
        /// </summary>
        public float ReticleNormalizedX
        {
            get
            {
                if (bounds == null || !AimActive) return 0f;
                Rect r = bounds.rect;
                float half = r.width * 0.5f;
                if (half <= 0f) return 0f;
                return Mathf.Clamp((position.x - r.center.x) / half, -1f, 1f);
            }
        }

        /// <summary>
        /// Ticket 23: the screen position of the reticle in pixels, used by the shot. It is the screen center
        /// while the aim box is closed.
        /// </summary>
        public Vector2 ReticleScreenPoint
        {
            get
            {
                if (reticle == null) return new Vector2(Screen.width * 0.5f, Screen.height * 0.5f);
                Canvas canvas = reticle.GetComponentInParent<Canvas>();
                Camera cam = null;
                if (canvas != null)
                {
                    canvas = canvas.rootCanvas;
                    if (canvas.renderMode != RenderMode.ScreenSpaceOverlay) cam = canvas.worldCamera;
                }
                return RectTransformUtility.WorldToScreenPoint(cam, reticle.position);
            }
        }

        private void Awake()
        {
            if (input == null) input = FindFirstObjectByType<FieldInputRouter>();
        }

        private void Start()
        {
            position = Vector2.zero;
            if (bounds != null) bounds.gameObject.SetActive(false);
        }

        private void Update()
        {
            if (input == null || reticle == null || bounds == null) return;

            bool held = input.AimHeld || ForceAim;
            if (held != AimActive)
            {
                AimActive = held;
                EdgeTurn = Vector2.zero;
                bounds.gameObject.SetActive(held);
                Apply(Vector2.zero);
            }
            if (!held) return;

            Vector2 target = position + input.LookDelta * sensitivity;
            Apply(target);
            EdgeTurn = target - position;
        }

        private void Apply(Vector2 target)
        {
            Rect r = bounds.rect;
            position.x = Mathf.Clamp(target.x, r.xMin, r.xMax);
            position.y = Mathf.Clamp(target.y, r.yMin, r.yMax);
            reticle.anchoredPosition = position;
        }
    }
}