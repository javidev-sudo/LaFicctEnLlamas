using UnityEngine;

namespace FicctModulo236.Interaction
{
    /// <summary>
    /// Immutable snapshot of player input controls for a single frame.
    /// Decouples physical input hardware (keyboard, mouse, gamepad) from character simulation.
    /// </summary>
    public struct PlayerInputState
    {
        public Vector2 Move;                 // X: Strafe (-1..1), Y: Forward/Backward (-1..1)
        public Vector2 Look;                 // X: Yaw Delta, Y: Pitch Delta
        public bool Sprint;                  // True if sprint key/trigger is held
        public bool Crouch;                  // True if crouch key/button is held
        public bool Jump;                    // True if jump triggered this frame
        public bool Interact;                // True if interact triggered this frame
        public bool ToggleFlashlight;        // True if flashlight toggle triggered this frame
        public bool TogglePerspective;       // True if perspective toggle (1st/3rd) triggered this frame
        public bool ToggleCursorLock;        // True if escape or lock toggle triggered this frame
        public bool CaptureCursor;           // True if mouse click requests cursor lock
        public bool ToggleHelp;              // True if help overlay toggle triggered this frame
        public bool ToggleInventory;         // Disabled modal toggle
        public bool UseSelectedItem;         // True if pick up / use selected item triggered this frame (F)
        public bool DropSelectedItem;        // True if drop selected item triggered this frame (Q)
        public int CycleInventoryDelta;      // -1 / +1 when cycling inventory quickbar
        public bool Respawn;                 // True if respawn to parking lot triggered this frame (R)
        public bool HasTeleportRequest;      // True if a debug floor teleport shortcut was triggered
        public int TeleportFloor;            // 0..4 = floor 0..4, 5 = exterior entrance
    }

    /// <summary>
    /// Contract for providing player input snapshots to FirstPersonController and PlayerInteraction.
    /// </summary>
    public interface IPlayerInputProvider
    {
        PlayerInputState GetPlayerInput();
    }
}
