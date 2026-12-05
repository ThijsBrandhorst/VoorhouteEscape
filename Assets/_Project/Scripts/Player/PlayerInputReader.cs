using UnityEngine;
using UnityEngine.InputSystem;

namespace SchoolEscape.Player {
    /// <summary>
    /// Wraps the Input System actions for the player. Actions are created in code,
    /// so no Input Action Asset is required. Requires the Input System package.
    /// Place on the Player root.
    /// </summary>
    public sealed class PlayerInputReader : MonoBehaviour {
        private InputAction _move;
        private InputAction _look;
        private InputAction _sprint;
        private InputAction _jump;
        private InputAction _interact;
        private InputAction _scroll;
        private InputAction _flashlight;

        public Vector2 Move => _move.ReadValue<Vector2>();
        /// <summary>Mouse delta in pixels this frame (do NOT multiply by deltaTime).</summary>
        public Vector2 LookDelta => _look.ReadValue<Vector2>();
        public bool SprintHeld => _sprint.IsPressed();
        public bool JumpPressed => _jump.WasPressedThisFrame();
        /// <summary>Used by the interaction system in Phase 2.</summary>
        public bool InteractPressed => _interact.WasPressedThisFrame();
        /// <summary>Mouse wheel this frame (positive = up).</summary>
        public float ScrollY => _scroll.ReadValue<Vector2>().y;
        public bool FlashlightPressed => _flashlight.WasPressedThisFrame();

        /// <summary>Returns 0..8 when number key 1..9 was pressed this frame, otherwise -1.</summary>
        public int HotbarKeyPressedIndex() {
            Keyboard kb = Keyboard.current;
            if (kb == null) return -1;
            for (int i = 0; i < 9; i++)
                if (kb[(Key)((int)Key.Digit1 + i)].wasPressedThisFrame) return i;
            return -1;
        }

        private void Awake() {
            _move = new InputAction("Move", InputActionType.Value, expectedControlType: "Vector2");
            _move.AddCompositeBinding("2DVector")
                .With("Up", "<Keyboard>/w")
                .With("Down", "<Keyboard>/s")
                .With("Left", "<Keyboard>/a")
                .With("Right", "<Keyboard>/d");
            _move.AddBinding("<Gamepad>/leftStick");

            _look = new InputAction("Look", InputActionType.Value, binding: "<Mouse>/delta", expectedControlType: "Vector2");
            _sprint = new InputAction("Sprint", InputActionType.Button, "<Keyboard>/leftShift");
            _jump = new InputAction("Jump", InputActionType.Button, "<Keyboard>/space");
            _interact = new InputAction("Interact", InputActionType.Button, "<Keyboard>/e");
            _scroll = new InputAction("Scroll", InputActionType.Value, binding: "<Mouse>/scroll", expectedControlType: "Vector2");
            _flashlight = new InputAction("Flashlight", InputActionType.Button, "<Keyboard>/f");
        }

        private void OnEnable() {
            _move.Enable();
            _look.Enable();
            _sprint.Enable();
            _jump.Enable();
            _interact.Enable();
            _scroll.Enable();
            _flashlight.Enable();
        }

        private void OnDisable() {
            _move.Disable();
            _look.Disable();
            _sprint.Disable();
            _jump.Disable();
            _interact.Disable();
            _scroll.Disable();
            _flashlight.Disable();
        }

        private void OnDestroy() {
            _move?.Dispose();
            _look?.Dispose();
            _sprint?.Dispose();
            _jump?.Dispose();
            _interact?.Dispose();
            _scroll?.Dispose();
            _flashlight?.Dispose();
        }
    }
}