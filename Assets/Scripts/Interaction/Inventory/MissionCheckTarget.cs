using UnityEngine;

namespace FicctModulo236.Interaction
{
    /// <summary>
    /// Verifies whether the player possesses the required narrative mission items
    /// (e.g. lighter + mission materials) without triggering the full fire/endgame sequence yet.
    /// </summary>
    public sealed class MissionCheckTarget : MonoBehaviour, IInteractable, IItemUseTarget
    {
        [SerializeField] private string checkTitle = "Punto de evento (Incendio ficticio)";
        [SerializeField] private string[] requiredItemIds = { "encendedor", "material_mision" };
        [SerializeField] private string[] requiredItemNames = { "Encendedor", "Materiales de misión" };

        private bool _verified;

        public bool IsVerified => _verified;

        public string PromptLabel => _verified
            ? $"{checkTitle} (Objetos listos)"
            : $"<b>[E / F] Comprobar objetos</b> · {checkTitle}";

        public string UsePromptLabel => PromptLabel;

        public void Configure(string title, string[] itemIds, string[] itemNames)
        {
            checkTitle = title;
            requiredItemIds = itemIds;
            requiredItemNames = itemNames;
        }

        public void Interact(GameObject interactor)
        {
            Evaluate(interactor, out string msg);
            interactor?.GetComponent<PlayerInventory>()?.Notify(msg, !_verified);
        }

        public bool TryUseItem(GameObject interactor, InventoryItemDefinition item, out string feedbackMessage)
        {
            bool ok = Evaluate(interactor, out feedbackMessage);
            // Mission materials check does not consume items yet
            return ok;
        }

        private bool Evaluate(GameObject interactor, out string feedbackMessage)
        {
            var inv = interactor != null ? interactor.GetComponent<PlayerInventory>() : null;
            if (inv == null)
            {
                feedbackMessage = "No hay inventario disponible.";
                return false;
            }

            if (inv.HasAllItems(requiredItemIds))
            {
                _verified = true;
                feedbackMessage = "Objetos de misión completos (Encendedor + Materiales). Evento listo para futura secuencia.";
                return true;
            }

            var missing = new System.Collections.Generic.List<string>();
            for (int i = 0; i < requiredItemIds.Length; i++)
            {
                if (!inv.HasItem(requiredItemIds[i]))
                {
                    string label = (requiredItemNames != null && i < requiredItemNames.Length)
                        ? requiredItemNames[i]
                        : requiredItemIds[i];
                    missing.Add(label);
                }
            }
            _verified = false;
            feedbackMessage = "Faltan objetos de misión: " + string.Join(", ", missing);
            return false;
        }
    }
}
