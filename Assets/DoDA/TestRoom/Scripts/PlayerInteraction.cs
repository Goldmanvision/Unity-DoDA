using DoDA.Gameplay;
using UnityEngine;

namespace DoDA.TestRoom
{
    /// <summary>The setting that chooses when the hand reach starts: OnPress or WhileLooking.</summary>
    public enum ReachTrigger { OnPress, WhileLooking }

    /// <summary>
    /// Ticket 28: the interaction system. F, or a left click while aiming with empty hands, interacts with
    /// what the player looks at. H toggles holstered (empty hands) and weapon out. A left click fires only
    /// while the weapon is out. The hand circle plays a placeholder half-reach (empty hands) or a four-step
    /// put-away, empty grab, put-away and raise animation (hands occupied). It creates itself when a scene
    /// with a FieldInputRouter starts. Add it to an object yourself to keep Inspector changes.
    /// </summary>
    public sealed class PlayerInteraction : MonoBehaviour
    {
        [Tooltip("When the animation starts. OnPress: when F or the click is used on something in reach, and the interaction happens at the first peak. WhileLooking: while the player looks at something in reach, as a hint, and F or the click interacts at once. The final choice is still open (GDD-1011).")]
        [SerializeField] private ReachTrigger trigger = ReachTrigger.OnPress;
        [Tooltip("Seconds the hand takes to reach the peak. Higher: a slower reach. Lower: a snappier reach.")]
        [SerializeField, Min(0.05f)] private float reachOutSeconds = 0.25f;
        [Tooltip("Seconds the hand takes to return. Higher: a slower return. Lower: a quicker return.")]
        [SerializeField, Min(0.05f)] private float reachBackSeconds = 0.35f;
        [Tooltip("True: the hands are empty (weapon holstered). H toggles it while playing. Placeholder until weapons exist.")]
        [SerializeField] private bool holstered = false;
        [Tooltip("Spawn a test switch on the floor in front of the player when play starts. It changes color when used.")]
        [SerializeField] private bool spawnTestSwitch = true;
        [Tooltip("Supplies the field inputs (fire, aim, interact, holster) and the current input mode. Empty: the first Field Input Router in the scene is used.")]
        [SerializeField] private FieldInputRouter router;

        private HalfReachLogic logic;
        private ReticleAim reticle;
        private PlayerInventory inventory;
        private TestRoomShooter shooter;
        private HandIndicator indicator;
        private Transform ownerRoot;
        private readonly RaycastHit[] buffer = new RaycastHit[32];
        private IInteractable target;
        private IInteractable pending;
        private Vector2 targetScreen;
        private bool hintSuppressed;
        private string message = string.Empty;
        private float messageUntil;

        /// <summary>True while the hands are empty (holstered), and false while the weapon is out.</summary>
        public bool Holstered { get { return holstered; } }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void AutoCreate()
        {
            if (FindFirstObjectByType<FieldInputRouter>() == null) return;
            if (FindFirstObjectByType<PlayerInteraction>() != null) return;
            new GameObject("PlayerInteraction").AddComponent<PlayerInteraction>();
        }

        private void Awake()
        {
            logic = new HalfReachLogic(reachOutSeconds, reachBackSeconds);
            if (router == null) router = FindFirstObjectByType<FieldInputRouter>();
        }

        private void Start()
        {
            if (!spawnTestSwitch) return;
            Camera cam = Camera.main;
            if (cam == null) return;
            Vector3 flat = cam.transform.forward;
            flat.y = 0f;
            if (flat.sqrMagnitude < 0.0001f) flat = Vector3.forward;
            flat.Normalize();
            Vector3 right = Vector3.Cross(Vector3.up, flat);
            GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = "TestSwitch";
            go.transform.position = cam.transform.position + flat * 2.0f - right * 2.0f + Vector3.down * 0.5f;
            go.transform.localScale = new Vector3(0.3f, 0.6f, 0.3f);
            go.AddComponent<Rigidbody>();
            go.AddComponent<TestSwitch>();
        }

        private void OnDestroy()
        {
            if (shooter != null) shooter.FireBlocker = null;
        }

        private bool BlockFire()
        {
            return holstered || (logic != null && logic.BlocksFire);
        }

        private void Say(string text)
        {
            message = text;
            messageUntil = Time.time + 2.5f;
        }

        private void Update()
        {
            if (router == null) router = FindFirstObjectByType<FieldInputRouter>();
            Camera cam = Camera.main;
            if (router == null || cam == null) return;
            if (inventory == null) inventory = FindFirstObjectByType<PlayerInventory>();
            if (indicator == null) indicator = FindFirstObjectByType<HandIndicator>();
            if (shooter == null)
            {
                shooter = FindFirstObjectByType<TestRoomShooter>();
                if (shooter != null) shooter.FireBlocker = BlockFire;
            }

            bool field = router.Mode == FieldInputMode.Field;
            if (field && router.HolsterPressed)
            {
                holstered = !holstered;
                Say(holstered ? "Hands empty (holstered)." : "Weapon out.");
            }

            target = field ? FindTarget(cam) : null;
            bool hasTarget = target != null;
            if (!hasTarget) hintSuppressed = false;
            bool clickInteract = holstered && router.AimHeld && router.FirePressed;
            bool press = router.InteractPressed || clickInteract;
            bool fired = !holstered && router.FirePressed;
            if (fired) hintSuppressed = true;
            ReachStyle style = holstered ? ReachStyle.Reach : ReachStyle.LowerRise;

            if (press && !hasTarget) Say("Nothing to interact with within reach.");
            if (trigger == ReachTrigger.OnPress)
            {
                if (!logic.Active && press && hasTarget)
                {
                    pending = target;
                    // Owner decision, December 19, 2026: one lower-and-rise (or reach) per press. It no longer repeats while the player keeps looking at the target.
                    logic.Start(style, false);
                }
            }
            else
            {
                if (press && hasTarget) target.Interact(this);
                if (!logic.Active && hasTarget && !hintSuppressed && (style == ReachStyle.Reach || press)) logic.Start(style, true);
            }

            bool valid = hasTarget && (trigger == ReachTrigger.WhileLooking || ReferenceEquals(target, pending));
            logic.Update(Time.deltaTime, valid, fired);
            if (logic.ConsumePeak() && trigger == ReachTrigger.OnPress && pending != null)
            {
                IInteractable p = pending;
                p.Interact(this);
            }
            if (!logic.Active) pending = null;
            if (indicator != null) indicator.SetReach(targetScreen, logic.Amount, logic.Style == ReachStyle.LowerRise, logic.HandEmpty);
        }

        private IInteractable FindTarget(Camera cam)
        {
            if (reticle == null) reticle = FindFirstObjectByType<ReticleAim>();
            if (ownerRoot == null)
            {
                TestRoomPlayerMover mover = FindFirstObjectByType<TestRoomPlayerMover>();
                if (mover != null) ownerRoot = mover.transform;
            }
            Ray ray = new Ray(cam.transform.position, cam.transform.forward);
            if (router.AimHeld && reticle != null) ray = cam.ScreenPointToRay(reticle.ReticleScreenPoint);
            float reach = inventory != null ? inventory.Reach : 2.5f;
            int n = Physics.RaycastNonAlloc(ray, buffer, reach, ~0, QueryTriggerInteraction.Ignore);
            float best = float.MaxValue;
            int bestIndex = -1;
            for (int i = 0; i < n; i++)
            {
                Collider c = buffer[i].collider;
                if (c == null) continue;
                if (ownerRoot != null && c.transform.IsChildOf(ownerRoot)) continue;
                if (buffer[i].distance < best)
                {
                    best = buffer[i].distance;
                    bestIndex = i;
                }
            }
            if (bestIndex < 0) return null;
            IInteractable found = buffer[bestIndex].collider.GetComponentInParent<IInteractable>();
            if (found != null) targetScreen = cam.WorldToScreenPoint(buffer[bestIndex].point);
            return found;
        }

        private void OnGUI()
        {
            if (router == null) return;
            GUI.Label(new Rect(Screen.width - 290f, 8f, 282f, 24f), holstered ? "HANDS EMPTY (holstered)  H: weapon" : "WEAPON OUT  H: holster");
            if (target != null && router.Mode == FieldInputMode.Field)
            {
                GUI.Label(new Rect(Screen.width * 0.5f - 220f, Screen.height - 120f, 440f, 28f), "F  " + target.Prompt);
            }
            if (message.Length > 0 && Time.time <= messageUntil)
            {
                GUI.Label(new Rect(Screen.width * 0.5f - 220f, Screen.height - 150f, 440f, 28f), message);
            }
        }
    }
}