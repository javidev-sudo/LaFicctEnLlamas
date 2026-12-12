using UnityEngine;

namespace FicctModulo236.Interaction
{
    /// <summary>
    /// Attached to exterior call panels and interior cab control panels for raycast interaction.
    /// Own file required so Unity serializes a valid MonoScript GUID in Standalone builds.
    /// </summary>
    public sealed class ElevatorButtonInteractable : MonoBehaviour, IInteractable
    {
        [SerializeField] private ElevatorController controller;
        [SerializeField] private int floor;
        [SerializeField] private bool isInteriorCabPanel;

        public string PromptLabel
        {
            get
            {
                if (controller == null)
                    return isInteriorCabPanel ? "[E] Panel Ascensor" : "[E] Botón Llamar Ascensor";

                return isInteriorCabPanel
                    ? $"[E] Subir/Bajar ascensor (actual: {(controller.CurrentFloor == 0 ? "PB" : "P" + controller.CurrentFloor)})"
                    : $"[E] Llamar ascensor {(controller.ElevatorIndex + 1)}";
            }
        }

        public void Configure(ElevatorController ctrl, int floorIndex, bool interior)
        {
            controller = ctrl;
            floor = floorIndex;
            isInteriorCabPanel = interior;
        }

        public void Activate()
        {
            if (controller == null) return;
            if (isInteriorCabPanel)
                controller.CycleNextFloor();
            else
                controller.CallToFloor(floor);
        }

        public void Interact(GameObject interactor)
        {
            Activate();
        }

        public void SelectSpecificFloor(int specificFloor)
        {
            if (controller != null)
                controller.CallToFloor(specificFloor);
        }
    }
}
