using UnityEngine;

namespace DoDA.TestRoom
{
    // Ticket 01 test only, reworked in Ticket 03: aim box and reticle exist only while the aim button is held.
    // EdgeTurn is the mouse movement (reticle units) that the box clamp absorbed this frame, per axis.
    // It is zero whenever the mouse is still or moving inward, so turning stops when the mouse stops.
    public class ReticleAim : MonoBehaviour
    {
        [SerializeField] private FieldInputRouter input;
        [SerializeField] private RectTransform reticle;
        [SerializeField] private RectTransform bounds;
        [SerializeField] private float sensitivity = 1f;

        private Vector2 position;

        public bool AimActive { get; private set; }
        public Vector2 EdgeTurn { get; private set; }
        // Set by TestRoomPlayerMover while leaning (Ticket 22): leaning shows the aim box like holding aim.
        public bool ForceAim { get; set; }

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