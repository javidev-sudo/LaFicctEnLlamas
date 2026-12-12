using UnityEngine;
using UnityEngine.InputSystem;

namespace FicctModulo236.Interaction
{
    /// <summary>
    /// Unified input provider implementing IPlayerInputProvider.
    /// Supports Keyboard/Mouse and DualShock 3 (PS3) Gamepad seamlessly via Unity New Input System,
    /// with graceful fallback to legacy Input when devices are absent.
    /// </summary>
    public class UnifiedInputProvider : MonoBehaviour, IPlayerInputProvider
    {
        [Header("Tuning")]
        [SerializeField] private float mouseSensitivity = 0.12f;
        [SerializeField] private float gamepadLookSensitivity = 120.0f;
        [SerializeField] private float keyboardTurnSpeed = 110.0f;
        [SerializeField] private float deadzone = 0.15f;

        public PlayerInputState GetPlayerInput()
        {
            var state = new PlayerInputState();

            // 1. Locomotion (Move)
            Vector2 move = Vector2.zero;
            var keyboard = Keyboard.current;
            if (keyboard != null)
            {
                if (keyboard.dKey.isPressed) move.x += 1f;
                if (keyboard.aKey.isPressed) move.x -= 1f;
                if (keyboard.wKey.isPressed) move.y += 1f;
                if (keyboard.sKey.isPressed) move.y -= 1f;
            }
            else
            {
                // Fallback to legacy Input
                if (Input.GetKey(KeyCode.D)) move.x += 1f;
                if (Input.GetKey(KeyCode.A)) move.x -= 1f;
                if (Input.GetKey(KeyCode.W)) move.y += 1f;
                if (Input.GetKey(KeyCode.S)) move.y -= 1f;
            }

            var gamepad = Gamepad.current;
            if (gamepad != null)
            {
                Vector2 stick = gamepad.leftStick.ReadValue();
                if (stick.magnitude > deadzone)
                {
                    move.x += stick.x;
                    move.y += stick.y;
                }

                // D-Pad locomotion support
                if (gamepad.dpad.right.isPressed) move.x += 1f;
                if (gamepad.dpad.left.isPressed) move.x -= 1f;
                if (gamepad.dpad.up.isPressed) move.y += 1f;
                if (gamepad.dpad.down.isPressed) move.y -= 1f;
            }

            move.x = Mathf.Clamp(move.x, -1f, 1f);
            move.y = Mathf.Clamp(move.y, -1f, 1f);
            state.Move = move;

            // 2. Look (Yaw & Pitch delta)
            Vector2 look = Vector2.zero;
            var mouse = Mouse.current;
            if (mouse != null)
            {
                Vector2 mouseDelta = mouse.delta.ReadValue();
                look.x += mouseDelta.x * mouseSensitivity;
                look.y -= mouseDelta.y * mouseSensitivity;
            }
            else
            {
                // Fallback to legacy mouse
                look.x += Input.GetAxisRaw("Mouse X") * 2.0f;
                look.y -= Input.GetAxisRaw("Mouse Y") * 2.0f;
            }

            // Keyboard arrow keys look
            float keyYaw = 0f;
            float keyPitch = 0f;
            if (keyboard != null)
            {
                if (keyboard.rightArrowKey.isPressed) keyYaw += 1f;
                if (keyboard.leftArrowKey.isPressed) keyYaw -= 1f;
                if (keyboard.downArrowKey.isPressed) keyPitch += 1f;
                if (keyboard.upArrowKey.isPressed) keyPitch -= 1f;
            }
            else
            {
                if (Input.GetKey(KeyCode.RightArrow)) keyYaw += 1f;
                if (Input.GetKey(KeyCode.LeftArrow)) keyYaw -= 1f;
                if (Input.GetKey(KeyCode.DownArrow)) keyPitch += 1f;
                if (Input.GetKey(KeyCode.UpArrow)) keyPitch -= 1f;
            }
            look.x += keyYaw * keyboardTurnSpeed * Time.deltaTime;
            look.y += keyPitch * keyboardTurnSpeed * Time.deltaTime;

            // Gamepad (DualShock 3 Right Stick look)
            if (gamepad != null)
            {
                Vector2 rStick = gamepad.rightStick.ReadValue();
                if (rStick.magnitude > deadzone)
                {
                    look.x += rStick.x * gamepadLookSensitivity * Time.deltaTime;
                    look.y -= rStick.y * gamepadLookSensitivity * Time.deltaTime;
                }
            }
            state.Look = look;

            // 3. Actions
            // Sprint (Shift / L1 / L3)
            bool sprint = false;
            if (keyboard != null && keyboard.leftShiftKey.isPressed) sprint = true;
            else if (Input.GetKey(KeyCode.LeftShift)) sprint = true;
            if (gamepad != null && (gamepad.leftShoulder.isPressed || gamepad.leftStickButton.isPressed)) sprint = true;
            state.Sprint = sprint;

            // Crouch (C / LeftCtrl / Circle)
            bool crouch = false;
            if (keyboard != null && (keyboard.cKey.isPressed || keyboard.leftCtrlKey.isPressed)) crouch = true;
            else if (Input.GetKey(KeyCode.C) || Input.GetKey(KeyCode.LeftControl)) crouch = true;
            if (gamepad != null && gamepad.buttonEast.isPressed) crouch = true; // Circle (O) on PS3
            state.Crouch = crouch;

            // Jump (Space / Cross 'X')
            bool jump = false;
            if (keyboard != null && keyboard.spaceKey.wasPressedThisFrame) jump = true;
            else if (Input.GetKeyDown(KeyCode.Space)) jump = true;
            if (gamepad != null && gamepad.buttonSouth.wasPressedThisFrame) jump = true; // Cross (X) on PS3
            state.Jump = jump;

            // Interact (E / Square '[]')
            bool interact = false;
            if (keyboard != null && keyboard.eKey.wasPressedThisFrame) interact = true;
            else if (Input.GetKeyDown(KeyCode.E)) interact = true;
            if (gamepad != null && gamepad.buttonWest.wasPressedThisFrame) interact = true; // Square ([]) on PS3
            state.Interact = interact;

            // Toggle Flashlight (F / Triangle '^')
            bool flashlight = false;
            if (keyboard != null && keyboard.fKey.wasPressedThisFrame) flashlight = true;
            else if (Input.GetKeyDown(KeyCode.F)) flashlight = true;
            if (gamepad != null && gamepad.buttonNorth.wasPressedThisFrame) flashlight = true; // Triangle on PS3
            state.ToggleFlashlight = flashlight;

            // Toggle Perspective (V / R1)
            bool perspective = false;
            if (keyboard != null && keyboard.vKey.wasPressedThisFrame) perspective = true;
            else if (Input.GetKeyDown(KeyCode.V)) perspective = true;
            if (gamepad != null && gamepad.rightShoulder.wasPressedThisFrame) perspective = true; // R1 on PS3
            state.TogglePerspective = perspective;

            // Cursor Lock / Pause (Escape / Start)
            bool pause = false;
            if (keyboard != null && keyboard.escapeKey.wasPressedThisFrame) pause = true;
            else if (Input.GetKeyDown(KeyCode.Escape)) pause = true;
            if (gamepad != null && gamepad.startButton.wasPressedThisFrame) pause = true;
            state.ToggleCursorLock = pause;

            // Capture cursor on mouse click
            bool captureCursor = false;
            if (mouse != null && (mouse.leftButton.wasPressedThisFrame || mouse.rightButton.wasPressedThisFrame)) captureCursor = true;
            else if (Input.GetMouseButtonDown(0) || Input.GetMouseButtonDown(1)) captureCursor = true;
            state.CaptureCursor = captureCursor;

            // Toggle Help overlay (H / Select)
            bool toggleHelp = false;
            if (keyboard != null && keyboard.hKey.wasPressedThisFrame) toggleHelp = true;
            else if (Input.GetKeyDown(KeyCode.H)) toggleHelp = true;
            if (gamepad != null && gamepad.selectButton.wasPressedThisFrame) toggleHelp = true;
            state.ToggleHelp = toggleHelp;

            // Respawn to Parking Lot (R)
            bool respawn = false;
            if (keyboard != null && keyboard.rKey.wasPressedThisFrame) respawn = true;
            else if (Input.GetKeyDown(KeyCode.R)) respawn = true;
            state.Respawn = respawn;

            // Inventory modal [I] disabled per user request
            state.ToggleInventory = false;

            // Pick up / Use Selected Item / Object (F)
            bool useItem = false;
            if (keyboard != null && keyboard.fKey.wasPressedThisFrame) useItem = true;
            else if (Input.GetKeyDown(KeyCode.F)) useItem = true;
            state.UseSelectedItem = useItem;

            // Drop Selected Item on ground where aimed (Q)
            bool dropItem = false;
            if (keyboard != null && keyboard.qKey.wasPressedThisFrame) dropItem = true;
            else if (Input.GetKeyDown(KeyCode.Q)) dropItem = true;
            state.DropSelectedItem = dropItem;

            // Cycle Inventory Quickbar (Mouse ScrollWheel)
            float scrollY = 0f;
            if (mouse != null) scrollY = mouse.scroll.ReadValue().y;
            else scrollY = Input.mouseScrollDelta.y;
            state.CycleInventoryDelta = scrollY > 0.05f ? -1 : (scrollY < -0.05f ? 1 : 0);

            // Debug floor teleportation shortcuts (Alpha0..Alpha5)
            int teleportFloor = 0;
            bool hasTeleport = false;
            if (keyboard != null)
            {
                if (keyboard.digit0Key.wasPressedThisFrame) { hasTeleport = true; teleportFloor = 0; }
                else if (keyboard.digit1Key.wasPressedThisFrame) { hasTeleport = true; teleportFloor = 1; }
                else if (keyboard.digit2Key.wasPressedThisFrame) { hasTeleport = true; teleportFloor = 2; }
                else if (keyboard.digit3Key.wasPressedThisFrame) { hasTeleport = true; teleportFloor = 3; }
                else if (keyboard.digit4Key.wasPressedThisFrame) { hasTeleport = true; teleportFloor = 4; }
                else if (keyboard.digit5Key.wasPressedThisFrame) { hasTeleport = true; teleportFloor = 5; }
            }
            else
            {
                for (int f = 0; f <= 5; f++)
                {
                    if (Input.GetKeyDown(KeyCode.Alpha0 + f))
                    {
                        hasTeleport = true;
                        teleportFloor = f;
                        break;
                    }
                }
            }
            state.HasTeleportRequest = hasTeleport;
            state.TeleportFloor = teleportFloor;

            return state;
        }
    }
}
