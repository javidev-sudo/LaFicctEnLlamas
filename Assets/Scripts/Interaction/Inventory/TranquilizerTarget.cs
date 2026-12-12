using UnityEngine;
using UnityEngine.Events;

namespace FicctModulo236.Interaction
{
    /// <summary>
    /// Contextual test target for the fictional tranquilizer item.
    /// Consumes the tranquilizer only when used successfully; ignores incompatible items safely.
    /// </summary>
    public sealed class TranquilizerTarget : MonoBehaviour, IInteractable, IItemUseTarget
    {
        [SerializeField] private string targetDisplayName = "Caimán de prueba";
        [SerializeField] private string requiredItemId = "tranquilizante";
        [SerializeField] private UnityEvent onNeutralized;

        private bool _neutralized;

        public bool IsNeutralized => _neutralized;

        public string PromptLabel => _neutralized
            ? $"{targetDisplayName} (Neutralizado)"
            : $"<b>[F] Usar Tranquilizante</b> en {targetDisplayName}";

        public string UsePromptLabel => _neutralized ? string.Empty : $"[F] Neutralizar {targetDisplayName}";

        public void Configure(string displayName, string itemId = "tranquilizante")
        {
            targetDisplayName = displayName;
            requiredItemId = itemId;
        }

        public void Interact(GameObject interactor)
        {
            var inv = interactor != null ? interactor.GetComponent<PlayerInventory>() : null;
            if (_neutralized)
            {
                inv?.Notify($"{targetDisplayName} ya está neutralizado.", false);
                return;
            }

            if (inv != null && inv.HasItem(requiredItemId))
                inv.Notify($"Selecciona el Tranquilizante [I] y presiona [F] para neutralizar.", false);
            else
                inv?.Notify($"Necesitas un Tranquilizante ficticio para neutralizar a {targetDisplayName}.", true);
        }

        public bool TryUseItem(GameObject interactor, InventoryItemDefinition item, out string feedbackMessage)
        {
            if (_neutralized)
            {
                feedbackMessage = $"{targetDisplayName} ya fue neutralizado.";
                return false;
            }

            if (item == null)
            {
                feedbackMessage = "No tienes ningún objeto seleccionado. Abre el inventario [I].";
                return false;
            }

            if (item.ItemId != requiredItemId)
            {
                feedbackMessage = $"{item.DisplayName} no tiene efecto sobre {targetDisplayName}.";
                return false;
            }

            var inv = interactor != null ? interactor.GetComponent<PlayerInventory>() : null;
            if (inv != null && item.Category == InventoryItemCategory.Consumable)
                inv.ConsumeItem(item.ItemId, 1);

            _neutralized = true;
            // Subtle provisional visual feedback (lower/tilt body until Codex animation is hooked)
            transform.localRotation = Quaternion.Euler(0f, transform.localEulerAngles.y, 90f);
            var rend = GetComponentInChildren<Renderer>();
            if (rend != null && rend.material != null)
                rend.material.color = new Color(0.35f, 0.45f, 0.48f, 1f);

            onNeutralized?.Invoke();
            feedbackMessage = $"{targetDisplayName} neutralizado. {item.DisplayName} consumido.";
            return true;
        }
    }
}
