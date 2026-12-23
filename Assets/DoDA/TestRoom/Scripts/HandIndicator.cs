using System;
using DoDA.Gameplay;
using UnityEngine;

namespace DoDA.TestRoom
{
    /// <summary>
    /// Where the hand sprite placeholder sits. One block per weapon later, so the sprite positions can be
    /// tuned on the fly.
    /// </summary>
    [Serializable]
    public class HandSpriteLayout
    {
        /// <summary>
        /// The circle diameter as a fraction of the screen height. Higher: a bigger sprite. Lower: a smaller
        /// sprite.
        /// </summary>
        [Tooltip("Circle diameter as a fraction of the screen height. Higher: a bigger sprite. Lower: a smaller sprite.")]
        [Range(0.05f, 0.6f)] public float diameterFraction = 0.25f;

        /// <summary>
        /// How far sideways the circle travels at the aim box edge, as a fraction of the screen width from the
        /// center.
        /// </summary>
        [Tooltip("How far sideways the circle travels at the aim box edge, as a fraction of the screen width from the center. Higher: the sprite swings farther to the sides. Lower: it stays nearer the middle.")]
        [Range(0.05f, 0.5f)] public float travelFraction = 0.35f;

        /// <summary>
        /// Where the circle center sits relative to the crosshair, as a fraction of the screen height (x right,
        /// y up). The default puts it below the crosshair.
        /// </summary>
        [Tooltip("Where the circle center sits relative to the crosshair, as a fraction of the screen height (x right, y up). The default (0, -0.425) puts it below the crosshair. A less negative y moves the sprite up toward the crosshair. A negative x moves it left, a positive x moves it right.")]
        public Vector2 offsetFromCrosshair = new Vector2(0f, -0.425f);
    }

    /// <summary>
    /// Ticket 23, test only: a large placeholder circle that stands in for the hand sprite. The shot, its
    /// line and its sound start at the circle. The circle follows the crosshair sideways and up and down,
    /// and its letter and color show the hand sprite to use: R right hand, L left hand, C center grip. It
    /// is created automatically when a scene with a TestRoomShooter starts. To keep Inspector changes, add
    /// this component to an object in the scene yourself, and the automatic one is skipped.
    /// </summary>
    public class HandIndicator : MonoBehaviour
    {
        [Tooltip("TestRoomShooter this indicator reads from.")]
        [SerializeField] private TestRoomShooter shooter;
        [Tooltip("ReticleAim this indicator reads from.")]
        [SerializeField] private ReticleAim aim;
        [Tooltip("Sprite layout settings for the hand indicator.")]
        [SerializeField] private HandSpriteLayout layout = new HandSpriteLayout();
        [Tooltip("How fast the circle follows the crosshair. Higher: snappier. Lower: smoother.")]
        [SerializeField, Min(0f)] private float followSpeed = 20f;
        [Tooltip("Color of the circle while the hand sprite to use is the left hand (letter L).")]
        [SerializeField] private Color leftColor = new Color(0.35f, 0.6f, 0.95f, 0.5f);
        [Tooltip("Color of the circle while the hand sprite to use is the right hand (letter R).")]
        [SerializeField] private Color rightColor = new Color(0.95f, 0.6f, 0.2f, 0.5f);
        [Tooltip("Color of the circle while the hand sprite to use is the center grip (letter C).")]
        [SerializeField] private Color centerColor = new Color(0.45f, 0.8f, 0.45f, 0.5f);
        [Tooltip("Color of the circle while the hand is empty in the occupied-hand sequence (letter E).")]
        [SerializeField] private Color emptyColor = new Color(0.6f, 0.6f, 0.6f, 0.5f);

        private Texture2D disc;
        private GUIStyle letterStyle;
        private float norm;
        private float yFrac;
        private Color shown;
        private Vector2 screenPoint;
        private Vector2 reachTarget;
        private float reachAmount;
        private bool reachLower;
        private bool reachEmpty;

        /// <summary>The placement settings of the circle.</summary>
        public HandSpriteLayout Layout
        {
            get { return layout; }
            set { if (value != null) layout = value; }
        }

        /// <summary>
        /// The placeholder movement for the half-reach and the lower-and-rise (Ticket 28). amount runs 0 to 1,
        /// and targetScreen is in pixels, y up. lower selects the lower-and-rise form, and empty is true while
        /// the hand holds nothing.
        /// </summary>
        public void SetReach(Vector2 targetScreen, float amount, bool lower, bool empty = false)
        {
            reachTarget = targetScreen;
            reachAmount = Mathf.Clamp01(amount);
            reachLower = lower;
            reachEmpty = empty;
        }

        /// <summary>
        /// Returns true and the circle center in screen pixels, y up, as used by Camera.ScreenPointToRay.
        /// </summary>
        public bool TryGetScreenPoint(out Vector2 point)
        {
            point = screenPoint;
            return disc != null;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void AutoCreate()
        {
            if (FindFirstObjectByType<TestRoomShooter>() == null) return;
            if (FindFirstObjectByType<HandIndicator>() != null) return;
            new GameObject("HandIndicator").AddComponent<HandIndicator>();
        }

        private void Awake()
        {
            if (shooter == null) shooter = FindFirstObjectByType<TestRoomShooter>();
            if (aim == null) aim = FindFirstObjectByType<ReticleAim>();
            shown = centerColor;
            yFrac = 0.5f + layout.offsetFromCrosshair.y;
            const int size = 128;
            disc = new Texture2D(size, size, TextureFormat.RGBA32, false);
            disc.filterMode = FilterMode.Bilinear;
            float r = size * 0.5f;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float d = Mathf.Sqrt((x + 0.5f - r) * (x + 0.5f - r) + (y + 0.5f - r) * (y + 0.5f - r)) / r;
                    disc.SetPixel(x, y, new Color(1f, 1f, 1f, Mathf.Clamp01((1f - d) * 20f)));
                }
            }
            disc.Apply();
            float cx;
            float cy;
            float sz;
            Place(out cx, out cy, out sz);
            screenPoint = new Vector2(cx, Screen.height - cy);
        }

        private void OnDestroy()
        {
            if (disc != null) Destroy(disc);
        }

        // cx and cy are in GUI pixels (y down). The circle center is kept on screen.
        private void Place(out float cx, out float cy, out float size)
        {
            size = Screen.height * layout.diameterFraction;
            cx = Screen.width * 0.5f + norm * Screen.width * layout.travelFraction + layout.offsetFromCrosshair.x * Screen.height;
            cx = Mathf.Clamp(cx, 0f, Screen.width);
            float up = Mathf.Clamp(yFrac * Screen.height, 0f, Screen.height);
            cy = Screen.height - up;
            if (reachAmount > 0f)
            {
                if (reachLower) cy += reachAmount * Screen.height * 0.35f;
                else
                {
                    float f = reachAmount * 0.5f;
                    cx = Mathf.Lerp(cx, reachTarget.x, f);
                    cy = Mathf.Lerp(cy, Screen.height - reachTarget.y, f);
                }
            }
        }

        private char Letter()
        {
            if (reachEmpty) return 'E';
            if (shooter == null || shooter.HandCentered) return 'C';
            return shooter.ActiveHand == HandSide.Left ? 'L' : 'R';
        }

        private Color StateColor()
        {
            char l = Letter();
            if (l == 'E') return emptyColor;
            if (l == 'L') return leftColor;
            if (l == 'R') return rightColor;
            return centerColor;
        }

        private void Update()
        {
            float targetX = 0f;
            float crossY = Screen.height * 0.5f;
            bool tipToe = shooter != null && shooter.TipToeNow;
            if (aim != null && aim.AimActive)
            {
                if (!tipToe) targetX = aim.ReticleNormalizedX;
                crossY = aim.ReticleScreenPoint.y;
            }
            float targetY = crossY / Mathf.Max(1f, Screen.height) + layout.offsetFromCrosshair.y;
            float dt = Time.unscaledDeltaTime;
            float k = 1f - Mathf.Exp(-followSpeed * dt);
            norm = Mathf.Lerp(norm, targetX, k);
            yFrac = Mathf.Lerp(yFrac, targetY, k);
            shown = Color.Lerp(shown, StateColor(), 1f - Mathf.Exp(-12f * dt));
            float cx;
            float cy;
            float size;
            Place(out cx, out cy, out size);
            screenPoint = new Vector2(cx, Screen.height - cy);
        }

        private void OnGUI()
        {
            if (disc == null || Event.current.type != EventType.Repaint) return;
            float cx;
            float cy;
            float size;
            Place(out cx, out cy, out size);
            Rect rect = new Rect(cx - size * 0.5f, cy - size * 0.5f, size, size);
            GUI.color = shown;
            GUI.DrawTexture(rect, disc);
            GUI.color = Color.white;
            if (letterStyle == null)
            {
                letterStyle = new GUIStyle(GUI.skin.label);
                letterStyle.alignment = TextAnchor.MiddleCenter;
                letterStyle.fontStyle = FontStyle.Bold;
            }
            letterStyle.fontSize = Mathf.RoundToInt(size * 0.5f);
            letterStyle.normal.textColor = new Color(1f, 1f, 1f, 0.95f);
            GUI.Label(rect, Letter().ToString(), letterStyle);
        }
    }
}