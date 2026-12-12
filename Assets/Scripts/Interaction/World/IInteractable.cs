using UnityEngine;

namespace FicctModulo236.Interaction
{
    /// <summary>
    /// Contrato agnóstico para cualquier elemento interactuable por raycast o proximidad.
    /// No acopla a ningún controlador específico, permitiendo interacción desde el jugador, NPCs o entidades.
    /// </summary>
    public interface IInteractable
    {
        string PromptLabel { get; }
        void Interact(GameObject interactor);
    }
}
