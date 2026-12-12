using UnityEngine;

namespace FicctModulo236.Interaction
{
    /// <summary>
    /// World pickup representation for any InventoryItemDefinition.
    /// Disappears cleanly after collection so the same instance cannot be picked up twice.
    /// </summary>
    public sealed class WorldItemPickup : MonoBehaviour, IInteractable
    {
        [SerializeField] private InventoryItemDefinition itemDefinition;

        [Header("Fallback Runtime Config (if no asset assigned)")]
        [SerializeField] private string fallbackItemId;
        [SerializeField] private string fallbackDisplayName;
        [SerializeField] private string fallbackDescription;
        [SerializeField] private InventoryItemCategory fallbackCategory = InventoryItemCategory.Mission;
        [SerializeField] private string fallbackUseHint = "[F] Usar objeto";
        [SerializeField] private Color fallbackAccent = new Color(0.85f, 0.25f, 0.25f, 1f);

        private bool _collected;

        public InventoryItemDefinition ItemDefinition => itemDefinition;
        public bool IsCollected => _collected;

        private string EffectiveName =>
            itemDefinition != null ? itemDefinition.DisplayName :
            (!string.IsNullOrEmpty(fallbackDisplayName) ? fallbackDisplayName : gameObject.name);

        public string PromptLabel => _collected ? string.Empty : $"<b>[F] Recoger {EffectiveName}</b>";

        public void Configure(InventoryItemDefinition definition)
        {
            itemDefinition = definition;
        }

        public void DropAt(Vector3 groundPosition)
        {
            _collected = false;
            float halfH = 0.15f;
            var col = GetComponentInChildren<Collider>();
            if (col != null)
                halfH = Mathf.Max(0.05f, col.bounds.extents.y);
            transform.position = groundPosition + Vector3.up * halfH;
            gameObject.SetActive(true);
        }

        public void Interact(GameObject interactor)
        {
            if (_collected || interactor == null) return;

            var inv = interactor.GetComponent<PlayerInventory>() ?? interactor.AddComponent<PlayerInventory>();
            var def = itemDefinition != null
                ? itemDefinition
                : InventoryItemDefinition.CreateRuntime(
                    string.IsNullOrEmpty(fallbackItemId) ? gameObject.name.ToLowerInvariant() : fallbackItemId,
                    EffectiveName,
                    fallbackDescription,
                    fallbackCategory,
                    fallbackUseHint,
                    fallbackAccent);

            if (inv.AddItem(def, 1, this))
            {
                _collected = true;
                gameObject.SetActive(false);
            }
        }
    }
}
