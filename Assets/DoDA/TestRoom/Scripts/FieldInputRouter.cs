using DoDA.Gameplay;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace DoDA.TestRoom
{
    /// <summary>
    /// Which part of the game receives the player's input. Field: the player controls the character in the
    /// world. UI: a panel has taken over, and the field actions such as move and fire read as idle.
    /// </summary>
    public enum FieldInputMode { Field, UI }

    /// <summary>
    /// The input router of the test room (Ticket 01, reworked in Ticket 22). It keeps the Field and UI
    /// modes and the cursor handling, and reads its actions from the InputSystem_Actions asset (Player map,
    /// Keyboard and Mouse bindings only). Left Ctrl, Q and E tell a tap from a hold (see the Input Bindings
    /// page); the timings are placeholders set in the Inspector. TestRoomSceneBuilder adds it to a systems
    /// object of the TestRoom scene.
    /// </summary>
    public class FieldInputRouter : MonoBehaviour
    {
        [Tooltip("Text label used to show the current input mode.")]
        [SerializeField] private Text modeLabel;
        [Tooltip("Input Actions asset used by this router.")]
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

        /// <summary>The current mode, Field or UI.</summary>
        public FieldInputMode Mode { get; private set; } = FieldInputMode.Field;

        /// <summary>Raised with the new mode when the mode changes.</summary>
        public event System.Action<FieldInputMode> ModeChanged;

        /// <summary>The UI owner name of the TAPLINE panel.</summary>
        public const string OwnerTapline = "TAPLINE";
        /// <summary>The UI owner name of the FOIMS-X panel.</summary>
        public const string OwnerFoimsX = "FOIMS-X";
        /// <summary>
        /// The name of the panel that owns UI mode, or null in Field mode (Ticket 26). A panel names itself
        /// when it asks for UI mode; Field mode clears it.
        /// </summary>
        public string UiOwner { get; private set; }
        private InputAction foimsXAction;

        private bool FieldActive { get { return ready && Mode == FieldInputMode.Field; } }

        /// <summary>The move input as a vector, or zero outside Field mode.</summary>
        public Vector2 Move { get { return FieldActive ? moveAction.ReadValue<Vector2>() : Vector2.zero; } }
        /// <summary>True while the aim button is held in Field mode.</summary>
        public bool AimHeld { get { return FieldActive && aimAction.IsPressed(); } }
        /// <summary>True while the sprint button is held in Field mode.</summary>
        public bool SprintHeld { get { return FieldActive && sprintAction.IsPressed(); } }
        /// <summary>True on the frame the sprint button is pressed in Field mode.</summary>
        public bool SprintPressed { get { return FieldActive && sprintAction.WasPressedThisFrame(); } }
        /// <summary>True on the frame the prone button is pressed in Field mode.</summary>
        public bool PronePressed { get { return FieldActive && proneAction.WasPressedThisFrame(); } }
        /// <summary>True on the frame the walk and run toggle is pressed in Field mode.</summary>
        public bool WalkRunTogglePressed { get { return FieldActive && walkRunAction.WasPressedThisFrame(); } }

        /// <summary>True while the crouch button is held in Field mode.</summary>
        public bool CrouchHeld { get { return FieldActive && crouchAction.IsPressed(); } }
        /// <summary>True on the frame a short press of the crouch button is released, which counts as a tap.</summary>
        public bool CrouchTapped { get { RefreshTimers(); return crouchTimer.Tapped; } }
        /// <summary>True on the frame a long press of the crouch button becomes a hold.</summary>
        public bool CrouchHoldStarted { get { RefreshTimers(); return crouchTimer.HoldStarted; } }

        /// <summary>True while the left lean key is held long enough to count as a hold.</summary>
        public bool LeanLeftHeld { get { RefreshTimers(); return leanLeftTimer.HeldLong; } }
        /// <summary>True on the frame the left lean key press becomes a hold.</summary>
        public bool LeanLeftPressed { get { RefreshTimers(); return leanLeftTimer.HoldStarted; } }
        /// <summary>True while the right lean key is held long enough to count as a hold.</summary>
        public bool LeanRightHeld { get { RefreshTimers(); return leanRightTimer.HeldLong; } }
        /// <summary>True on the frame the right lean key press becomes a hold.</summary>
        public bool LeanRightPressed { get { RefreshTimers(); return leanRightTimer.HoldStarted; } }

        /// <summary>
        /// True on the frame the fire button is pressed in Field mode. The Attack action (left mouse) is the
        /// placeholder Fire input, and a shot needs a new press (Ticket 23).
        /// </summary>
        public bool FirePressed { get { return FieldActive && attackAction.WasPressedThisFrame(); } }

        /// <summary>
        /// True on the frame the Interact action (F) is pressed in Field mode, and false when the actions asset
        /// has no Interact action. It started as the temporary pickup command of Ticket 27; the interaction
        /// system of Ticket 28 uses F to interact.
        /// </summary>
        public bool InteractPressed { get { return FieldActive && interactAction != null && interactAction.WasPressedThisFrame(); } }

        /// <summary>
        /// True on the frame the Holster action (H) is pressed in Field mode, and false when the actions asset
        /// has no Holster action. It toggles between empty hands and the weapon (Ticket 28).
        /// </summary>
        public bool HolsterPressed { get { return FieldActive && holsterAction != null && holsterAction.WasPressedThisFrame(); } }

        /// <summary>The mouse look movement of this frame.</summary>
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

        /// <summary>Sets the mode with no owner.</summary>
        public void SetMode(FieldInputMode mode)
        {
            SetMode(mode, null);
        }

        /// <summary>
        /// Sets the mode. In UI mode owner names the panel that asks for it (see UiOwner). Field mode clears
        /// the owner and holds look input back for one frame.
        /// </summary>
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
