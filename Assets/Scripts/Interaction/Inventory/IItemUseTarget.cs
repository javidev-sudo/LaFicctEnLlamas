using UnityEngine;

namespace FicctModulo236.Interaction
{
    /// <summary>
    /// Contextual target that responds to using a selected inventory item (key [F]).
    /// </summary>
    public interface IItemUseTarget
    {
        string UsePromptLabel { get; }
        bool TryUseItem(GameObject interactor, InventoryItemDefinition item, out string feedbackMessage);
    }
}
