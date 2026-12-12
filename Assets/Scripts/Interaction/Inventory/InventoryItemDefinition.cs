using UnityEngine;

namespace FicctModulo236.Interaction
{
    public enum InventoryItemCategory
    {
        Reusable,
        Consumable,
        Mission
    }

    /// <summary>
    /// Configurable definition for any collectable/usable inventory item.
    /// Decouples gameplay identity and behavior from physical 3D models or UI sprites.
    /// </summary>
    [CreateAssetMenu(fileName = "NewInventoryItem", menuName = "FICCT/Inventory/Item Definition")]
    public class InventoryItemDefinition : ScriptableObject
    {
        [Header("Identity")]
        [SerializeField] private string itemId = "item_id";
        [SerializeField] private string displayName = "Objeto";
        [TextArea(2, 4)]
        [SerializeField] private string description = "Descripción del objeto.";
        [SerializeField] private InventoryItemCategory category = InventoryItemCategory.Mission;

        [Header("Usage & Presentation")]
        [SerializeField] private string useHint = "[F] Usar sobre un objetivo compatible";
        [SerializeField] private Sprite icon;
        [SerializeField] private Color accentColor = new Color(0.85f, 0.25f, 0.25f, 1f);
        [SerializeField] private GameObject worldPrefab;

        public string ItemId => itemId;
        public string DisplayName => displayName;
        public string Description => description;
        public InventoryItemCategory Category => category;
        public string UseHint => useHint;
        public Color AccentColor => accentColor;
        public GameObject WorldPrefab => worldPrefab;

        public Sprite Icon => icon != null ? icon : InventoryIconFactory.GetOrCreateIcon(itemId, accentColor);

        public string CategoryLabel => category switch
        {
            InventoryItemCategory.Reusable => "Reutilizable",
            InventoryItemCategory.Consumable => "Consumible",
            InventoryItemCategory.Mission => "Misión",
            _ => "Objeto"
        };

        public static InventoryItemDefinition CreateRuntime(
            string id,
            string name,
            string desc,
            InventoryItemCategory cat,
            string hint,
            Color accent,
            Sprite customIcon = null)
        {
            var def = CreateInstance<InventoryItemDefinition>();
            def.itemId = id;
            def.displayName = name;
            def.description = desc;
            def.category = cat;
            def.useHint = hint;
            def.accentColor = accent;
            def.icon = customIcon;
            def.name = id;
            return def;
        }
    }
}
