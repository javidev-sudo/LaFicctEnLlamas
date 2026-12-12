using UnityEngine;

namespace FicctModulo236.Interaction
{
    /// <summary>
    /// Simple interactive hinged door (press E when nearby to toggle open/closed).
    /// Supports optional key lock integration with PlayerInventory.
    /// </summary>
    public sealed class DoorController : MonoBehaviour, IInteractable, IItemUseTarget
    {
        [SerializeField] private float openAngle = 88f;
        [SerializeField] private float speed = 5f;

        [Header("Key Lock (Optional)")]
        [SerializeField] private bool isLocked;
        [SerializeField] private string requiredKeyItemId;
        [SerializeField] private string requiredKeyDisplayName = "Llave del regente";

        private bool _isOpen;
        private Quaternion _closedRot;
        private Quaternion _openRot;

        public bool IsLocked => isLocked;
        public bool IsOpen => _isOpen;
        public string RequiredKeyItemId => requiredKeyItemId;

        public string PromptLabel
        {
            get
            {
                if (isLocked)
                    return $"<b>[E] Puerta cerrada</b> (Requiere {requiredKeyDisplayName})";
                return _isOpen ? "[E] Cerrar puerta" : "[E] Abrir puerta";
            }
        }

        public string UsePromptLabel => isLocked ? $"[F] Usar objeto en cerradura ({requiredKeyDisplayName})" : string.Empty;

        private void Awake()
        {
            _closedRot = transform.localRotation;
            _openRot = _closedRot * Quaternion.Euler(0f, openAngle, 0f);
        }

        public void Configure(float angle)
        {
            openAngle = angle;
            _closedRot = transform.localRotation;
            _openRot = _closedRot * Quaternion.Euler(0f, openAngle, 0f);
        }

        public void ConfigureLock(bool locked, string keyItemId, string keyDisplayName = "Llave del regente")
        {
            isLocked = locked;
            requiredKeyItemId = keyItemId;
            if (!string.IsNullOrEmpty(keyDisplayName))
                requiredKeyDisplayName = keyDisplayName;
        }

        public void Toggle()
        {
            _isOpen = !_isOpen;
        }

        public void Interact(GameObject interactor)
        {
            if (!isLocked)
            {
                Toggle();
                return;
            }

            var inv = interactor != null ? interactor.GetComponent<PlayerInventory>() : null;
            if (inv != null && !string.IsNullOrEmpty(requiredKeyItemId) && inv.HasItem(requiredKeyItemId))
            {
                isLocked = false;
                Toggle();
                inv.Notify($"Puerta desbloqueada con {requiredKeyDisplayName}", false);
                return;
            }

            inv?.Notify($"Puerta cerrada: necesitas {requiredKeyDisplayName}", true);
        }

        public bool TryUseItem(GameObject interactor, InventoryItemDefinition item, out string feedbackMessage)
        {
            if (!isLocked)
            {
                feedbackMessage = "La puerta ya está desbloqueada.";
                return false;
            }

            if (item != null && !string.IsNullOrEmpty(requiredKeyItemId) && item.ItemId == requiredKeyItemId)
            {
                isLocked = false;
                Toggle();
                feedbackMessage = $"Puerta desbloqueada con {item.DisplayName}";
                return true;
            }

            feedbackMessage = item == null
                ? $"Selecciona {requiredKeyDisplayName} en el inventario [I] o recógela primero."
                : $"{item.DisplayName} no abre esta puerta.";
            return false;
        }

        private void Update()
        {
            Quaternion target = _isOpen ? _openRot : _closedRot;
            if (Quaternion.Angle(transform.localRotation, target) > 0.1f)
                transform.localRotation = Quaternion.Slerp(transform.localRotation, target, Time.deltaTime * speed);
        }
    }
}
