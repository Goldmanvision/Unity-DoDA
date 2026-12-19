using DoDA.Gameplay;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace DoDA.TestRoom
{
    public enum FieldInputMode { Field, UI }

    // Ticket 01 test router, reworked in Ticket 22: it keeps its public members and the Field/UI mode and cursor handling,
    // and reads its actions from the InputSystem_Actions asset (Player map, Keyboard&Mouse bindings only).
    // Left Ctrl, Q and E tell a tap from a hold (Input Bindings page); the timings are placeholders set in the Inspector.
    public class FieldInputRouter : MonoBehaviour
    {
        [SerializeField] private Text modeLabel;
        [SerializeField] private InputActionAsset actions;
        [Header("Tap and hold timing per key (seconds)")]
    [Tooltip("Left Ctrl tap max: longest press in seconds that still counts as a tap, which toggles crouch. Higher: slower presses still crouch, but the key also feels less crisp. Lower: only quick presses crouch. Keep at or below Crouch Hold Seconds.")]
    [SerializeField, Min(0f)] private float crouchTapMaxSeconds = 0.25f;
    [Tooltip("Left Ctrl hold: seconds the key must stay down before it counts as a hold, which goes prone. Higher: prone needs a longer press and accidental prone is rarer. Lower: prone triggers sooner but is easier to trigger by mistake.")]
    [SerializeField, Min(0f)] private float crouchHoldSeconds = 0.25f;
    [Tooltip("Q tap max: longest press in seconds that still counts as a tap. Reserved for weapon activation in later tickets. Lean itself uses the held state and Lean Chord Seconds. Higher: slower presses count as taps. Lower: only quick presses count.")]
    [SerializeField, Min(0f)] private float leanLeftTapMaxSeconds = 0.25f;
    [Tooltip("Q hold: seconds the key must stay down before it counts as a hold. Reserved for weapon aim and handling in later tickets. Higher: the hold fires later. Lower: it fires sooner but a tap is more likely to be read as a hold.")]
    [SerializeField, Min(0f)] private float leanLeftHoldSeconds = 0.25f;
    [Tooltip("E tap max: longest press in seconds that still counts as a tap. Reserved for weapon activation in later tickets. Lean itself uses the held state and Lean Chord Seconds. Higher: slower presses count as taps. Lower: only quick presses count.")]
    [SerializeField, Min(0f)] private float leanRightTapMaxSeconds = 0.25f;
        [Tooltip("E hold: seconds the key must stay down before it counts as a hold. Reserved for weapon aim and handling in later tickets. Higher: the hold fires later. Lower: it fires sooner but a tap is more likely to be read as a hold.")]
    [SerializeField, Min(0f)] private float leanRightHoldSeconds = 0.25f;

        private InputActionAsset actionsInstance;
        private InputActionMap playerMap;
        private InputAction moveAction;
        private InputAction lookAction;
        private InputAction aimAction;
        private InputAction toggleAction;
        private InputAction sprintAction;
        private InputAction crouchAction;
        private InputAction proneAction;
        private InputAction walkRunAction;
        private InputAction leanLeftAction;
        private InputAction leanRightAction;
        private InputAction attackAction;
        private InputAction interactAction;
        private InputAction holsterAction;
        private readonly PressTimer crouchTimer = new PressTimer();
        private readonly PressTimer leanLeftTimer = new PressTimer();
        private readonly PressTimer leanRightTimer = new PressTimer();
        private int timerFrame = -1;
        private bool ready;
        private int lookBlockedThroughFrame = -1;

        public FieldInputMode Mode { get; private set; } = FieldInputMode.Field;

        public event System.Action<FieldInputMode> ModeChanged;

        // Ticket 26: the panel that owns UI mode. Panels name themselves when they ask for UI mode; Field mode clears it.
        public const string OwnerTapline = "TAPLINE";
        public const string OwnerFoimsX = "FOIMS-X";
        public string UiOwner { get; private set; }
        private InputAction foimsXAction;

        private bool FieldActive { get { return ready && Mode == FieldInputMode.Field; } }

        public Vector2 Move { get { return FieldActive ? moveAction.ReadValue<Vector2>() : Vector2.zero; } }
        public bool AimHeld { get { return FieldActive && aimAction.IsPressed(); } }
        public bool SprintHeld { get { return FieldActive && sprintAction.IsPressed(); } }
        public bool SprintPressed { get { return FieldActive && sprintAction.WasPressedThisFrame(); } }
        public bool PronePressed { get { return FieldActive && proneAction.WasPressedThisFrame(); } }
        public bool WalkRunTogglePressed { get { return FieldActive && walkRunAction.WasPressedThisFrame(); } }

        public bool CrouchHeld { get { return FieldActive && crouchAction.IsPressed(); } }
        public bool CrouchTapped { get { RefreshTimers(); return crouchTimer.Tapped; } }
        public bool CrouchHoldStarted { get { RefreshTimers(); return crouchTimer.HoldStarted; } }

        public bool LeanLeftHeld { get { RefreshTimers(); return leanLeftTimer.HeldLong; } }
        public bool LeanLeftPressed { get { RefreshTimers(); return leanLeftTimer.HoldStarted; } }
        public bool LeanRightHeld { get { RefreshTimers(); return leanRightTimer.HeldLong; } }
        public bool LeanRightPressed { get { RefreshTimers(); return leanRightTimer.HoldStarted; } }

        // Ticket 23: the Attack action (left mouse) is the placeholder Fire input; a shot needs a new press.
        public bool FirePressed { get { return FieldActive && attackAction.WasPressedThisFrame(); } }

        // Ticket 27: the Interact action (F) is the temporary pickup command until the Ticket 28 interaction system.
        public bool InteractPressed { get { return FieldActive && interactAction != null && interactAction.WasPressedThisFrame(); } }

        // Ticket 28: the Holster action (H) toggles between empty hands and the weapon.
        public bool HolsterPressed { get { return FieldActive && holsterAction != null && holsterAction.WasPressedThisFrame(); } }

        public Vector2 LookDelta
        {
            get
            {
                if (!FieldActive || Time.frameCount <= lookBlockedThroughFrame) return Vector2.zero;
                return lookAction.ReadValue<Vector2>();
            }
        }

        private void RefreshTimers()
        {
            if (timerFrame == Time.frameCount) return;
            timerFrame = Time.frameCount;
            bool active = FieldActive;
            float dt = Time.deltaTime;
            crouchTimer.Update(active && crouchAction.IsPressed(), dt, crouchTapMaxSeconds, crouchHoldSeconds);
            leanLeftTimer.Update(active && leanLeftAction.IsPressed(), dt, leanLeftTapMaxSeconds, leanLeftHoldSeconds);
            leanRightTimer.Update(active && leanRightAction.IsPressed(), dt, leanRightTapMaxSeconds, leanRightHoldSeconds);
        }

        private InputAction Find(string actionName)
        {
            InputAction found = playerMap.FindAction(actionName, false);
            if (found == null) Debug.LogError("FieldInputRouter: action Player/" + actionName + " not found in the Actions asset.");
            return found;
        }

        private void Awake()
        {
            if (actions == null)
            {
                Debug.LogError("FieldInputRouter: assign the InputSystem_Actions asset to the Actions field.");
                return;
            }
            actionsInstance = Instantiate(actions);
            actionsInstance.bindingMask = InputBinding.MaskByGroup("Keyboard&Mouse");
            playerMap = actionsInstance.FindActionMap("Player", false);
            if (playerMap == null)
            {
                Debug.LogError("FieldInputRouter: Player action map not found in the Actions asset.");
                return;
            }
            moveAction = Find("Move");
            lookAction = Find("Look");
            aimAction = Find("Aim");
            toggleAction = Find("ToggleMode");
            sprintAction = Find("Sprint");
            crouchAction = Find("Crouch");
            proneAction = Find("Prone");
            walkRunAction = Find("WalkRunToggle");
            leanLeftAction = Find("LeanLeft");
            leanRightAction = Find("LeanRight");
            attackAction = Find("Attack");
            interactAction = playerMap.FindAction("Interact", false);
            holsterAction = playerMap.FindAction("Holster", false);
            ready = moveAction != null && lookAction != null && aimAction != null && toggleAction != null
                && sprintAction != null && crouchAction != null && proneAction != null && walkRunAction != null
                && leanLeftAction != null && leanRightAction != null && attackAction != null;
        }

        private void OnEnable()
        {
            if (ready)
            {
                playerMap.Enable();
                toggleAction.performed += OnTogglePerformed;
                foimsXAction = new InputAction("OpenFoimsX", InputActionType.Button, "<Keyboard>/f1");
                foimsXAction.performed += OnFoimsXPerformed;
                foimsXAction.Enable();
            }
            lookBlockedThroughFrame = Time.frameCount + 1;
            ApplyMode();
        }

        private void OnDisable()
        {
            if (ready)
            {
                toggleAction.performed -= OnTogglePerformed;
                if (foimsXAction != null)
                {
                    foimsXAction.performed -= OnFoimsXPerformed;
                    foimsXAction.Disable();
                    foimsXAction.Dispose();
                    foimsXAction = null;
                }
                playerMap.Disable();
            }
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }

        private void OnDestroy()
        {
            if (actionsInstance != null) Destroy(actionsInstance);
        }

        private void OnApplicationFocus(bool hasFocus)
        {
            if (!hasFocus) return;
            lookBlockedThroughFrame = Time.frameCount + 1;
            ApplyMode();
        }

        private void OnTogglePerformed(InputAction.CallbackContext context)
        {
            if (Mode == FieldInputMode.Field) SetMode(FieldInputMode.UI, OwnerTapline); else SetMode(FieldInputMode.Field, null);
        }

        private void OnFoimsXPerformed(InputAction.CallbackContext context)
        {
            if (Mode == FieldInputMode.Field) SetMode(FieldInputMode.UI, OwnerFoimsX);
            else if (UiOwner == OwnerFoimsX) SetMode(FieldInputMode.Field, null);
        }

        public void SetMode(FieldInputMode mode)
        {
            SetMode(mode, null);
        }

        public void SetMode(FieldInputMode mode, string owner)
        {
            Mode = mode;
            UiOwner = mode == FieldInputMode.UI ? owner : null;
            if (mode == FieldInputMode.Field) lookBlockedThroughFrame = Time.frameCount + 1;
            if (ModeChanged != null) ModeChanged(mode);
            ApplyMode();
        }

        private void ApplyMode()
        {
            bool field = Mode == FieldInputMode.Field;
            Cursor.lockState = field ? CursorLockMode.Locked : CursorLockMode.None;
            Cursor.visible = !field;
            if (modeLabel != null)
            {
                modeLabel.text = field ? "FIELD  (hold RMB: aim | Tab: inventory | F1: FOIMS-X)" : "UI MODE  (Tab: field mode)";
            }
        }
    }
}
