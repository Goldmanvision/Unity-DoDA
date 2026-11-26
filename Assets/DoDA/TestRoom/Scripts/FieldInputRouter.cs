using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace DoDA.TestRoom
{
    public enum FieldInputMode { Field, UI }

    // Ticket 01 test only: owns field input and a temporary Field/UI toggle (Tab).
    public class FieldInputRouter : MonoBehaviour
    {
        [SerializeField] private Text modeLabel;

        private InputAction moveAction;
        private InputAction lookAction;
        private InputAction aimAction;
        private InputAction toggleAction;
        private int lookBlockedThroughFrame = -1;

        public FieldInputMode Mode { get; private set; } = FieldInputMode.Field;

        public event System.Action<FieldInputMode> ModeChanged;

        public Vector2 Move
        {
            get { return Mode == FieldInputMode.Field ? moveAction.ReadValue<Vector2>() : Vector2.zero; }
        }

        public bool AimHeld
        {
            get { return Mode == FieldInputMode.Field && aimAction.IsPressed(); }
        }

        public Vector2 LookDelta
        {
            get
            {
                if (Mode != FieldInputMode.Field || Time.frameCount <= lookBlockedThroughFrame) return Vector2.zero;
                return lookAction.ReadValue<Vector2>();
            }
        }

        private void Awake()
        {
            moveAction = new InputAction("Move", InputActionType.Value);
            moveAction.AddCompositeBinding("2DVector")
                .With("Up", "<Keyboard>/w")
                .With("Down", "<Keyboard>/s")
                .With("Left", "<Keyboard>/a")
                .With("Right", "<Keyboard>/d");
            lookAction = new InputAction("Look", InputActionType.Value, "<Mouse>/delta");
            aimAction = new InputAction("Aim", InputActionType.Button, "<Mouse>/rightButton");
            toggleAction = new InputAction("ToggleMode", InputActionType.Button, "<Keyboard>/tab");
        }

        private void OnEnable()
        {
            moveAction.Enable();
            lookAction.Enable();
            aimAction.Enable();
            toggleAction.Enable();
            toggleAction.performed += OnTogglePerformed;
            lookBlockedThroughFrame = Time.frameCount + 1;
            ApplyMode();
        }

        private void OnDisable()
        {
            toggleAction.performed -= OnTogglePerformed;
            moveAction.Disable();
            lookAction.Disable();
            aimAction.Disable();
            toggleAction.Disable();
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }

        private void OnDestroy()
        {
            if (moveAction != null) moveAction.Dispose();
            if (lookAction != null) lookAction.Dispose();
            if (aimAction != null) aimAction.Dispose();
            if (toggleAction != null) toggleAction.Dispose();
        }

        private void OnApplicationFocus(bool hasFocus)
        {
            if (!hasFocus) return;
            lookBlockedThroughFrame = Time.frameCount + 1;
            ApplyMode();
        }

        private void OnTogglePerformed(InputAction.CallbackContext context)
        {
            SetMode(Mode == FieldInputMode.Field ? FieldInputMode.UI : FieldInputMode.Field);
        }

        public void SetMode(FieldInputMode mode)
        {
            Mode = mode;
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
                modeLabel.text = field ? "FIELD  (hold RMB: aim | Tab: UI mode)" : "UI MODE  (Tab: field mode)";
            }
        }
    }
}
